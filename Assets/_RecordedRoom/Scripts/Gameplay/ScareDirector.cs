using System.Collections;
using RecordedRoom.Audio;
using RecordedRoom.Player;
using RecordedRoom.UI;
using UnityEngine;
using UnityEngine.AI;

namespace RecordedRoom.Gameplay
{
    /// <summary>
    /// 놀래키는 순간들을 관리한다.
    /// - Jolt: 화면이 한순간 어두워짐 + 시야 쪼임 + 효과음 (그것이 쫓아오기 시작할 때 등)
    /// - 복도 끝 환영: 시선 끝에 잠깐 서 있다가 불이 꺼지며 사라진다
    /// - 뒤의 존재: 등 뒤에 서 있다가, 돌아보는 순간 드러나고 사라진다
    /// </summary>
    public class ScareDirector : MonoBehaviour
    {
        [SerializeField] PresenceBody apparition;
        [SerializeField] Vector2 ambientInterval = new Vector2(70f, 130f);
        [SerializeField] float minSightDistance = 5f;
        [SerializeField] float maxSightDistance = 9f;
        [SerializeField] float fovKickDegrees = 12f;
        [SerializeField] float sprintFovBoost = 7f;
        [Tooltip("같은 놀래킴이 너무 잦지 않게 하는 최소 간격 (초)")]
        [SerializeField] float joltCooldown = 6f;

        [SerializeField] float faceLight = 0.9f;

        Hud hud;
        Camera cam;
        FirstPersonController player;
        FlickerLight[] lamps;
        AudioSource audioSource;
        float baseFov;
        float fovKick;
        float sprintFov;
        float nextAmbient;
        float lastJolt = -99f;
        bool busy;

        void Start()
        {
            hud = GetComponent<Hud>();
            cam = Camera.main;
            baseFov = cam.fieldOfView;
            player = FindFirstObjectByType<FirstPersonController>();
            lamps = FindObjectsByType<FlickerLight>(FindObjectsSortMode.None);
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0f;
            nextAmbient = Time.time + Random.Range(ambientInterval.x, ambientInterval.y);
            apparition.SetVisible(false);
        }

        void Update()
        {
            fovKick = Mathf.MoveTowards(fovKick, 0f, Time.deltaTime * fovKickDegrees * 2.5f);
            sprintFov = Mathf.MoveTowards(sprintFov, player.IsSprinting ? sprintFovBoost : 0f, Time.deltaTime * 20f);
            cam.fieldOfView = baseFov - fovKick + sprintFov;

            var director = GameDirector.Instance;
            if (!director || !director.IsPlaying || !director.MonsterAwake || busy || Time.time < nextAmbient) return;
            if (director.AnyHunting || player.IsHidden)
            {
                nextAmbient = Time.time + 10f;
                return;
            }
            nextAmbient = Time.time + (TryCorridorApparition() ? Random.Range(ambientInterval.x, ambientInterval.y) : 6f);
        }

        /// <summary>강한 놀람. strength 0~1.</summary>
        public void Jolt(float strength, bool force = false)
        {
            if (!force && Time.time - lastJolt < joltCooldown) return;
            lastJolt = Time.time;
            fovKick = fovKickDegrees * strength;
            hud.Flash(0.55f * strength);
            audioSource.PlayOneShot(ProcAudio.Sting, Mathf.Lerp(0.3f, 0.75f, strength));
        }

        /// <summary>코앞의 얼굴이 어둠에 묻히지 않게 아래에서 잠깐 비춘다.</summary>
        public void LightFace(Vector3 face, float seconds)
        {
            var go = new GameObject("FaceLight");
            go.transform.position = Vector3.Lerp(face, cam.transform.position, 0.7f) + Vector3.down * 0.2f;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1f, 0.82f, 0.68f);
            l.intensity = faceLight;
            l.range = 2.5f;
            l.shadows = LightShadows.None;
            Destroy(go, seconds);
        }

        /// <summary>주변 불을 잠깐 끈다 (그것이 쫓아오기 시작할 때).</summary>
        public void KillLightsNear(Vector3 position, float radius, float seconds)
        {
            if (lamps == null) return;
            float r2 = radius * radius;
            foreach (var lamp in lamps)
                if (lamp && (lamp.transform.position - position).sqrMagnitude < r2) lamp.ForceDropout(seconds);
        }

        /// <summary>등 뒤에 무언가를 세워 둔다. 돌아보면 드러난다.</summary>
        public void ScheduleBehind(float delay)
        {
            if (!busy) StartCoroutine(BehindRoutine(delay));
        }

        bool TryCorridorApparition()
        {
            Vector3 eye = cam.transform.position;
            Vector3 forward = cam.transform.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.01f) return false;
            forward.Normalize();

            float reach = maxSightDistance;
            if (Physics.Raycast(eye, forward, out RaycastHit hit, maxSightDistance, ~0, QueryTriggerInteraction.Ignore))
                reach = hit.distance - 0.6f;
            if (reach < minSightDistance) return false;

            if (!NavMesh.SamplePosition(eye + forward * reach - Vector3.up * 1.5f, out NavMeshHit nav, 1f, NavMesh.AllAreas)) return false;
            StartCoroutine(CorridorRoutine(nav.position));
            return true;
        }

        IEnumerator CorridorRoutine(Vector3 position)
        {
            busy = true;
            PlaceApparition(position);
            CaptionBus.Show("cap.somethingThere", position, CaptionStyle.Live);
            Jolt(0.45f, true);

            for (float t = 0f; t < 1.2f; t += Time.deltaTime)
            {
                apparition.SetVisible(Random.value > 0.15f);
                apparition.Animate(0f);
                yield return null;
            }
            foreach (var lamp in lamps) lamp.ForceDropout(0.6f);
            apparition.SetVisible(false);
            busy = false;
        }

        IEnumerator BehindRoutine(float delay)
        {
            busy = true;
            yield return new WaitForSeconds(delay);

            var director = GameDirector.Instance;
            Vector3 back = -player.transform.forward;
            Vector3 eye = cam.transform.position;
            if (director && director.IsPlaying && !director.AnyHunting && !player.IsHidden
                && NavMesh.SamplePosition(player.transform.position + back * 2.4f, out NavMeshHit nav, 1f, NavMesh.AllAreas)
                && !Physics.Linecast(eye, nav.position + Vector3.up * 1.5f, ~0, QueryTriggerInteraction.Ignore))
            {
                PlaceApparition(nav.position);
                apparition.SetVisible(true);

                // 돌아볼 때까지 기다린다 (최대 8초)
                for (float t = 0f; t < 8f; t += Time.deltaTime)
                {
                    Vector3 toIt = nav.position + Vector3.up * 1.4f - cam.transform.position;
                    if (Vector3.Angle(cam.transform.forward, toIt) < 22f)
                    {
                        Jolt(1f, true);
                        LightFace(nav.position + Vector3.up * 1.6f, 0.35f);
                        Sfx.PlayAt("screech", nav.position + Vector3.up * 1.5f, 0.9f, 20f);
                        CaptionBus.Show("cap.somethingThere", nav.position, CaptionStyle.Live);
                        yield return new WaitForSeconds(0.35f);
                        break;
                    }
                    apparition.Animate(0f);
                    yield return null;
                }
                apparition.SetVisible(false);
            }
            busy = false;
        }

        void PlaceApparition(Vector3 position)
        {
            var t = apparition.transform.parent ? apparition.transform.parent : apparition.transform;
            t.position = position;
            Vector3 dir = player.transform.position - position;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.0001f) t.rotation = Quaternion.LookRotation(dir);
        }
    }
}
