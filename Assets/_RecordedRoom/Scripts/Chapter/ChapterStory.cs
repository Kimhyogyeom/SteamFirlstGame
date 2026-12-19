using System.Collections;
using System.Collections.Generic;
using RecordedRoom.Audio;
using RecordedRoom.Gameplay;
using RecordedRoom.Player;
using UnityEngine;

namespace RecordedRoom.Chapter
{
    /// <summary>
    /// 첫 10분의 사건 순서. 조용함 → 작은 이상함 → 확신 → 진짜 위협 순으로 쌓는다.
    /// 1) 로비 인형이 안 보는 사이 복도 끝으로 간다  2) 다가가면 불이 꺼지고 사라진다
    /// 3) 분장실에서 벽을 보던 인형탈이 돌아본다      4) 전기가 들어오면 무대 위에 서 있고 관객이 나를 본다
    /// </summary>
    public class ChapterStory : MonoBehaviour
    {
        [SerializeField] float vanishDistance = 13f;
        [SerializeField] float stageSightDistance = 11f;

        PresenceBody standee, costume, performer;
        Presence mungi;
        List<Transform> audience;
        Light television;
        Vector3 hallwayEnd;
        Transform cam;
        FirstPersonController player;
        ChapterObjectives objectives;
        ScareDirector Scares => GameDirector.Instance.Scares;

        public void Init(PresenceBody lobbyStandee, PresenceBody dressingCostume, PresenceBody stagePerformer,
                         List<Transform> ducks, Light tv, Vector3 farEnd)
        {
            standee = lobbyStandee;
            costume = dressingCostume;
            performer = stagePerformer;
            audience = ducks;
            television = tv;
            hallwayEnd = farEnd;
        }

        void Start()
        {
            objectives = ChapterObjectives.Instance;
            player = FindFirstObjectByType<FirstPersonController>();
            cam = Camera.main.transform;
            standee.SetVisible(true);
            costume.SetVisible(true);
            performer.SetVisible(false);
            television.enabled = false;

            objectives.RecorderTaken += OnRecorderTaken;
            objectives.FuseTaken += OnFuseTaken;
            objectives.PowerRestored += OnPowerRestored;
            objectives.MonsterWoke += OnMonsterWoke;
            mungi = FindFirstObjectByType<Presence>();
        }

        // 진짜가 돌아다니기 시작하면 로비 인형은 더 보이지 않는다
        void OnMonsterWoke() => standee.SetVisible(false);

        void OnDestroy()
        {
            if (!objectives) return;
            objectives.RecorderTaken -= OnRecorderTaken;
            objectives.FuseTaken -= OnFuseTaken;
            objectives.PowerRestored -= OnPowerRestored;
            objectives.MonsterWoke -= OnMonsterWoke;
        }

        // ---------- 1·2: 로비의 인형 ----------

        void OnRecorderTaken() => StartCoroutine(StandeeWalks());

        IEnumerator StandeeWalks()
        {
            // 빈 로비에서 텔레비전이 저절로 켜져 시선을 로비로 돌린다
            yield return new WaitForSeconds(2f);
            TurnOnTelevision();
            Sfx.PlayAt("jingle", television.transform.position, 1f, 22f);
            CaptionBus.Show("cap.tvOn", television.transform.position, CaptionStyle.Live);

            while (Sees(standee.transform.position)) yield return null;
            MoveTo(standee, hallwayEnd, player.transform.position);

            while (!Sees(hallwayEnd) || Distance(hallwayEnd) > vanishDistance)
            {
                if (!standee.IsVisible) yield break;
                yield return null;
            }
            if (!objectives.PowerOn)
            {
                Scares.Jolt(0.35f, true);
                Scares.KillLightsNear(hallwayEnd, 30f, 1.1f);
                yield return new WaitForSeconds(0.25f);
            }
            standee.SetVisible(false);
        }

        void TurnOnTelevision()
        {
            if (television.enabled) return;
            television.enabled = true;
            var src = Sfx.Source3D(television.gameObject, 9f);
            src.clip = Sfx.Get("tv_static");
            src.loop = true;
            src.volume = 0.45f;
            src.Play();
        }

        // ---------- 3: 분장실 인형탈 ----------

        void OnFuseTaken(Vector3 where)
        {
            if (costume.IsVisible && (where - costume.transform.position).sqrMagnitude < 81f) StartCoroutine(CostumeTurns());
        }

        IEnumerator CostumeTurns()
        {
            Vector3 spot = costume.transform.position;
            while (Sees(spot)) yield return null;
            MoveTo(costume, spot, player.transform.position);
            CaptionBus.Show("cap.cloth", spot, CaptionStyle.Live);
            AudioSource.PlayClipAtPoint(ProcAudio.Rustle, spot, 1f);

            float patience = Time.time + 20f;
            while (!Sees(spot) && Time.time < patience) yield return null;
            if (Sees(spot)) Scares.Jolt(0.6f, true);
            yield return new WaitForSeconds(1f);
            while (Sees(spot)) yield return null;
            costume.SetVisible(false); // 다시 보면 옷걸이만 남아 있다
        }

        // ---------- 4: 무대 ----------

        void OnPowerRestored(bool fromCheckpoint)
        {
            standee.SetVisible(false);
            costume.SetVisible(false);
            TurnOnTelevision();
            if (fromCheckpoint) return;
            performer.SetVisible(true);
            mungi.Dormant = true; // 무대에 서 있는 동안은 쫓아오지 않는다 (숨 돌릴 틈)
            StartCoroutine(StageReveal());
        }

        IEnumerator StageReveal()
        {
            Vector3 stage = performer.transform.position;
            while (!Sees(stage) || Distance(stage) > stageSightDistance)
            {
                // 스튜디오에 들르지 않고 암호부터 땄다면 조용히 무대를 비운다
                if (objectives.Current >= ChapterObjectives.Stage.PlayPassword)
                {
                    performer.SetVisible(false);
                    if (!objectives.ExitUnlocked) mungi.WakeAt(stage);
                    yield break;
                }
                // 관객 인형들이 몰래 나를 따라본다
                foreach (var duck in audience)
                    if (!Sees(duck.position)) Face(duck, player.transform.position);
                yield return null;
            }
            CaptionBus.Show("cap.somethingThere", stage, CaptionStyle.Live);
            yield return new WaitForSeconds(0.8f);
            Scares.Jolt(0.7f, true);
            Scares.KillLightsNear(stage, 14f, 1.2f);
            yield return new WaitForSeconds(0.2f);
            performer.SetVisible(false);
            yield return new WaitForSeconds(4f);
            if (!objectives.ExitUnlocked) mungi.WakeAt(stage);
        }

        // ---------- 도우미 ----------

        float Distance(Vector3 p) => Vector3.Distance(player.transform.position, p);

        // 화면 안에 있고 벽에 가리지 않았는지
        bool Sees(Vector3 floorPoint)
        {
            Vector3 target = floorPoint + Vector3.up * 1.4f;
            Vector3 to = target - cam.position;
            if (Vector3.Angle(cam.forward, to) > 55f) return false;
            return !Physics.Linecast(cam.position, target, ~0, QueryTriggerInteraction.Ignore);
        }

        static void MoveTo(PresenceBody figure, Vector3 point, Vector3 lookAt)
        {
            figure.transform.position = point;
            Face(figure.transform, lookAt);
        }

        static void Face(Transform t, Vector3 lookAt)
        {
            Vector3 dir = lookAt - t.position;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.01f) t.rotation = Quaternion.LookRotation(dir);
        }
    }
}
