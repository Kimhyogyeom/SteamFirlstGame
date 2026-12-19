using System;
using System.Collections;
using System.Collections.Generic;
using RecordedRoom.Audio;
using RecordedRoom.Gameplay;
using RecordedRoom.Player;
using UnityEngine;
using Random = UnityEngine.Random;

namespace RecordedRoom.Chapter
{
    /// <summary>
    /// 큰 사건 사이를 채우는 작은 이상 현상. 문이 닫히고 열리고, 불이 차례로 꺼지고, 물건이 날아가고, 문틈에서 엿본다.
    /// 같은 일이 연달아 나오지 않으며, 쫓기거나 큰 사건 중일 때는 쉰다.
    /// </summary>
    public class Hauntings : MonoBehaviour
    {
        [SerializeField] Vector2 interval = new Vector2(13f, 26f);
        [Tooltip("쫓기거나 큰 사건이 끝난 뒤 쉬는 시간 (초)")]
        [SerializeField] float restSeconds = 6f;

        readonly List<Transform> loose = new List<Transform>();
        Func<bool>[] events;
        FlickerLight[] lamps;
        PresenceBody peeker;
        ChapterObjectives objectives;
        FirstPersonController player;
        Flashlight torch;
        Collider playerBody;
        Transform cam;
        float next;
        int last = -1;

        public void Init(PresenceBody figure, List<Transform> looseProps)
        {
            peeker = figure;
            loose.AddRange(looseProps);
        }

        void Start()
        {
            objectives = ChapterObjectives.Instance;
            player = FindFirstObjectByType<FirstPersonController>();
            torch = player.GetComponent<Flashlight>();
            playerBody = player.GetComponent<CharacterController>();
            cam = Camera.main.transform;
            lamps = FindObjectsByType<FlickerLight>(FindObjectsSortMode.None);
            peeker.SetVisible(false);
            events = new Func<bool>[] { SlamBehind, OpenAhead, RattleNearby, LightsGoOut, Peek, Throw, StepsBehind };
        }

        void Update()
        {
            var director = GameDirector.Instance;
            if (!director || !director.IsPlaying) return;
            if (!objectives.HasRecorder || objectives.Quiet || objectives.ExitUnlocked || director.InTutorial || director.AnyHunting || player.IsHidden)
            {
                next = Mathf.Max(next, Time.time + restSeconds);
                return;
            }
            if (Time.time < next) return;
            next = Time.time + 0.3f; // 지금 할 수 없는 일이면 곧 다른 일을 고른다
            Trigger(Random.Range(0, events.Length));
        }

        /// <summary>한 가지 일을 일으킨다. 지금 할 수 없거나 방금 한 일이면 false.</summary>
        public bool Trigger(int index)
        {
            if (index == last || !events[index]()) return false;
            last = index;
            next = Time.time + Random.Range(interval.x, interval.y);
            return true;
        }

        // ---------- 문 ----------

        bool SlamBehind()
        {
            var d = PickDoor(x => x.IsOpen && !Sees(cam, x.Center), 2.5f, 12f);
            if (!d) return false;
            d.Slam();
            GameDirector.Instance.Scares.Jolt(0.25f, true);
            return true;
        }

        bool OpenAhead()
        {
            var d = PickDoor(x => x.IsClosed && SeesDoor(x), 2f, 12f);
            if (!d) return false;
            d.Creak();
            CaptionBus.Show("cap.doorOpens", d.Center, CaptionStyle.Live);
            return true;
        }

        bool RattleNearby()
        {
            var d = PickDoor(x => x.IsClosed, 1f, 7f);
            if (!d) return false;
            StartCoroutine(RattleThenHit(d));
            return true;
        }

        static IEnumerator RattleThenHit(HauntedDoor d)
        {
            yield return d.Rattle(1.8f);
            yield return new WaitForSeconds(1.2f);
            if (d.IsClosed) d.Pound(1.3f);
        }

        HauntedDoor PickDoor(Predicate<HauntedDoor> match, float min, float max)
        {
            HauntedDoor best = null;
            int seen = 0;
            foreach (var d in HauntedDoor.All)
            {
                if (d.Locked || d.Id == "front") continue;
                float dist = Vector3.Distance(d.transform.position, player.transform.position);
                if (dist < min || dist > max || !match(d)) continue;
                if (Random.Range(0, ++seen) == 0) best = d;
            }
            return best;
        }

        // ---------- 등 뒤의 발소리 ----------

        bool StepsBehind()
        {
            Vector3 p = player.transform.position - player.transform.forward * 3f + Vector3.up;
            CaptionBus.Show("cap.footstep", p, CaptionStyle.Live);
            StartCoroutine(Steps(p));
            return true;
        }

        static IEnumerator Steps(Vector3 from)
        {
            for (int i = 0; i < 4; i++)
            {
                Sfx.PlayAt("monster_step", from, 0.7f + i * 0.1f, 12f);
                yield return new WaitForSeconds(0.45f);
            }
        }

        // ---------- 불 ----------

        // 먼 쪽부터 차례로 꺼지며 다가온다
        bool LightsGoOut()
        {
            Vector3 me = player.transform.position;
            var row = new List<FlickerLight>();
            foreach (var l in lamps)
                if (l && l.GetComponent<Light>().enabled && Vector3.Distance(l.transform.position, me) < 24f) row.Add(l);
            if (row.Count < 3) return false;
            row.Sort((a, b) => (b.transform.position - me).sqrMagnitude.CompareTo((a.transform.position - me).sqrMagnitude));
            StartCoroutine(Cascade(row));
            return true;
        }

        IEnumerator Cascade(List<FlickerLight> row)
        {
            float gap = Mathf.Min(0.35f, 3f / row.Count), total = gap * row.Count;
            for (int i = 0; i < row.Count; i++)
            {
                row[i].ForceDropout(total - i * gap + 1.6f);
                Sfx.PlayAt("switch", row[i].transform.position, 0.6f, 25f);
                yield return new WaitForSeconds(gap);
            }
            torch.Cut(1.2f);
        }

        // ---------- 문틈에서 엿보기 ----------

        bool Peek()
        {
            if (objectives.MonsterAwake) return false; // 진짜가 돌아다니면 둘로 보인다
            var d = PickDoor(x => x.IsOpen && SeesDoor(x), 5f, 15f);
            if (!d) return false;
            // 플레이어에게서 먼 쪽 문설주 뒤에서 몸을 반쯤 내민다
            Vector3 to = player.transform.position - d.transform.position;
            Vector3 side = Vector3.Cross(Vector3.up, d.Inward);
            if (Vector3.Dot(side, to) > 0f) side = -side;
            float into = Vector3.Dot(to, d.Inward) > 0f ? -1f : 1f;
            StartCoroutine(PeekRoutine(d.transform.position + d.Inward * (0.05f * into) + side * 0.2f, d.Inward * into));
            return true;
        }

        IEnumerator PeekRoutine(Vector3 spot, Vector3 retreat)
        {
            spot.y = 0f;
            var t = peeker.Mover;
            Vector3 to = player.transform.position - spot;
            to.y = 0f;
            t.SetPositionAndRotation(spot, Quaternion.LookRotation(to));
            peeker.SetVisible(true);
            for (float end = Time.time + 6f; Time.time < end && Vector3.Distance(t.position, player.transform.position) > 3.5f;)
            {
                if (Vector3.Angle(cam.forward, t.position + Vector3.up * 1.4f - cam.position) < 14f) break;
                yield return null;
            }
            yield return new WaitForSeconds(0.55f);
            GameDirector.Instance.Scares.Jolt(0.4f, true);
            for (float s = 0f; s < 0.25f; s += Time.deltaTime) // 스윽 물러난다
            {
                t.position += retreat * (4.5f * Time.deltaTime);
                yield return null;
            }
            peeker.SetVisible(false);
        }

        // ---------- 물건이 날아간다 ----------

        bool Throw()
        {
            for (int i = 0; i < loose.Count; i++)
            {
                var item = loose[i];
                float dist = Vector3.Distance(item.position, player.transform.position);
                if (dist < 1.8f || dist > 8f || Vector3.Angle(cam.forward, item.position - cam.position) > 40f) continue;
                loose.RemoveAt(i);
                var body = item.gameObject.AddComponent<Rigidbody>();
                body.mass = 3f;
                foreach (var c in item.GetComponentsInChildren<Collider>()) Physics.IgnoreCollision(playerBody, c); // 길을 막지 않는다
                Vector3 across = Vector3.Cross(Vector3.up, item.position - player.transform.position).normalized * (Random.value < 0.5f ? 1f : -1f);
                body.linearVelocity = across * 3.2f + Vector3.up * 3f;
                body.angularVelocity = Random.insideUnitSphere * 7f;
                Sfx.PlayAt("distant", item.position, 1f, 18f);
                GameDirector.Instance.Scares.Jolt(0.35f, true);
                return true;
            }
            return false;
        }

        // ---------- 도우미 ----------

        // 문설주와 문짝에 가리지 않도록 문간에서 내 쪽으로 살짝 나온 점을 본다
        bool SeesDoor(HauntedDoor d) => Sees(cam, d.Center + d.Inward * (Vector3.Dot(player.transform.position - d.transform.position, d.Inward) > 0f ? 0.35f : -0.35f));

        /// <summary>화면 안에 있고 벽에 가리지 않았는지.</summary>
        public static bool Sees(Transform cam, Vector3 point)
        {
            if (Vector3.Angle(cam.forward, point - cam.position) > 50f) return false;
            return !Physics.Linecast(cam.position, point, ~0, QueryTriggerInteraction.Ignore);
        }
    }
}
