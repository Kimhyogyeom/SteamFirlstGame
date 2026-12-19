using System.Collections;
using System.Collections.Generic;
using RecordedRoom.Audio;
using RecordedRoom.Gameplay;
using RecordedRoom.Player;
using UnityEngine;
using UnityEngine.AI;

namespace RecordedRoom.Chapter
{
    /// <summary>사건이 다루는 무대 소품 묶음. Chapter1Builder가 채운다.</summary>
    public class StageSet
    {
        public PresenceBody Standee, Costume, Performer;
        public List<Transform> Audience, Gnomes;
        public Light Television, Moonlight, HallSpot;
        public Transform Wheelchair;
        public Vector3 HallEnd;
        public float HallX0, HallX1, HallZ0, HallZ1;
    }

    /// <summary>
    /// 정해진 순서의 큰 사건.
    /// 현관이 닫힘 → 경비실에 갇힘 → 복도 끝에서 다가와 달려듦(첫 추격) → 퓨즈마다 다른 사건 → 무대 → 마지막 추격.
    /// 사이사이의 작은 사건은 Hauntings가 맡는다.
    /// </summary>
    public class ChapterStory : MonoBehaviour
    {
        [SerializeField] float stageSightDistance = 11f;
        [Tooltip("첫 추격: 바짝 붙었을 때 / 멀어졌을 때 속도. 플레이어 달리기는 3.8")]
        [SerializeField] Vector2 chargeSpeed = new Vector2(3.2f, 5f);
        [SerializeField] float chargeSeconds = 18f;

        // 첫 추격에서 붙잡히면 깨어나는 곳 (분장실 가운데)
        static readonly Vector3 WakeSpot = new Vector3(1.2f, 0.05f, 15.4f);
        static readonly WaitForSeconds Beat = new WaitForSeconds(0.1f);

        StageSet set;
        Presence mungi;
        Transform cam;
        FirstPersonController player;
        Flashlight torch;
        ChapterObjectives objectives;
        bool chargeDone;

        static GameDirector Director => GameDirector.Instance;
        static ScareDirector Scares => GameDirector.Instance.Scares;

        public void Init(StageSet stage) => set = stage;

        void Start()
        {
            objectives = ChapterObjectives.Instance;
            player = FindFirstObjectByType<FirstPersonController>();
            torch = player.GetComponent<Flashlight>();
            cam = Camera.main.transform;
            mungi = FindFirstObjectByType<Presence>();
            set.Standee.SetVisible(true);
            set.Costume.SetVisible(true);
            set.Performer.SetVisible(false);
            set.Television.enabled = false;
            set.HallSpot.enabled = false;

            objectives.RecorderTaken += OnRecorderTaken;
            objectives.FuseTaken += OnFuseTaken;
            objectives.PowerRestored += OnPowerRestored;
            objectives.MonsterWoke += OnMonsterWoke;
            objectives.ChaseStarted += OnChaseStarted;
            TutorialDirector.Listening += OnListening;
            StartCoroutine(FrontDoorShuts());
        }

        void OnDestroy()
        {
            TutorialDirector.Listening -= OnListening;
            if (!objectives) return;
            objectives.RecorderTaken -= OnRecorderTaken;
            objectives.FuseTaken -= OnFuseTaken;
            objectives.PowerRestored -= OnPowerRestored;
            objectives.MonsterWoke -= OnMonsterWoke;
            objectives.ChaseStarted -= OnChaseStarted;
        }

        // 진짜가 돌아다니기 시작하면 로비 인형은 더 보이지 않는다
        void OnMonsterWoke()
        {
            objectives.Introduced = true;
            chargeDone = true;
            set.Standee.SetVisible(false);
            set.HallSpot.enabled = false;
        }

        // ---------- 1: 들어온 문이 닫힌다 ----------

        IEnumerator FrontDoorShuts()
        {
            var front = HauntedDoor.Find("front");
            front.Locked = true;
            while (!Director || !Director.IsPlaying) yield return null;
            if (objectives.PowerOn) yield break;

            float patience = Time.time + 14f;
            while (Distance(front.transform.position) < 3.4f && Time.time < patience) yield return null;
            front.Slam();
            while (!front.IsClosed) yield return null;
            set.Moonlight.enabled = false; // 바깥 달빛이 끊긴다
            Scares.Jolt(0.5f, true);
            Scares.KillLightsNear(player.transform.position, 40f, 0.9f);
            yield return new WaitForSeconds(1.6f);
            if (!objectives.HasRecorder) Director.RemindObjective();

            // 인형은 안 보는 사이에만 고개를 돌려 나를 본다
            while (!objectives.PowerOn && !objectives.HasRecorder)
            {
                if (!Sees(set.Standee.Mover.position)) Face(set.Standee.Mover, player.transform.position);
                yield return Beat;
            }
        }

        // ---------- 2: 경비실에 갇힌다 ----------

        void OnRecorderTaken()
        {
            objectives.Quiet = true;
            StartCoroutine(LockedInOffice());
        }

        IEnumerator LockedInOffice()
        {
            var office = HauntedDoor.Find("office");
            office.LockIn();
            yield return new WaitForSeconds(0.12f);
            Scares.Jolt(0.6f, true);
            Scares.KillLightsNear(office.transform.position, 9f, 2.4f);
            yield return new WaitForSeconds(3f);

            // 천천히 세 번, 그리고 미친 듯이
            for (int i = 0; i < 3; i++)
            {
                office.Pound(0.6f + i * 0.2f);
                CaptionBus.Show("cap.pound", office.Center, CaptionStyle.Live);
                yield return new WaitForSeconds(1f - i * 0.15f);
            }
            yield return new WaitForSeconds(0.9f);
            for (int i = 0; i < 9; i++)
            {
                office.Pound(1.3f);
                Scares.KillLightsNear(office.transform.position, 9f, 0.07f);
                yield return new WaitForSeconds(Random.Range(0.1f, 0.2f));
            }
            Scares.KillLightsNear(office.transform.position, 9f, 1.2f);
            yield return new WaitForSeconds(2.6f);

            Director.BeginRecorderTutorial();
            float patience = Time.time + 60f;
            while (Director.InTutorial && Time.time < patience) yield return null;

            // 조용해진 뒤 저절로 열린다. 로비의 인형은 없어졌다
            set.Standee.SetVisible(false);
            TurnOnTelevision();
            HauntedDoor.Find("lobby").Snap(false);
            yield return new WaitForSeconds(1f);
            office.Creak();
            CaptionBus.Show("cap.doorOpens", office.Center, CaptionStyle.Live);
            objectives.Quiet = false;
            StartCoroutine(FirstCharge());
        }

        void TurnOnTelevision()
        {
            if (set.Television.enabled) return;
            set.Television.enabled = true;
            var src = Sfx.Source3D(set.Television.gameObject, 9f);
            src.clip = Sfx.Get("tv_static");
            src.loop = true;
            src.volume = 0.45f;
            src.Play();
            Sfx.PlayAt("jingle", set.Television.transform.position, 1f, 22f);
        }

        // ---------- 3: 복도 끝에서 다가와 달려든다 ----------

        IEnumerator FirstCharge()
        {
            var hallDoor = HauntedDoor.Find("lobby");
            while (Distance(hallDoor.transform.position) > 4f) yield return Beat;
            if (chargeDone) yield break;
            MoveTo(set.Standee, set.HallEnd, player.transform.position);
            set.Standee.SetVisible(true);
            set.HallSpot.enabled = true;
            hallDoor.Creak();

            while (!chargeDone && (PlayerZ < set.HallZ0 + 2f || !InHall(player.transform.position) || !Sees(set.HallEnd))) yield return null;
            if (chargeDone) yield break;
            chargeDone = true;
            objectives.Quiet = true;
            yield return new WaitForSeconds(0.9f);

            // 불이 꺼졌다 켜질 때마다 가까워진다
            foreach (float gap in new[] { 12f, 9.5f, 7.5f })
            {
                Blackout(0.45f);
                set.HallSpot.enabled = false;
                yield return new WaitForSeconds(0.2f);
                float z = Mathf.Min(PlayerZ + gap, set.HallEnd.z);
                MoveTo(set.Standee, new Vector3(set.HallEnd.x, 0f, z), player.transform.position);
                set.HallSpot.transform.position = SpotOver(set.Standee.Mover.position);
                yield return new WaitForSeconds(0.25f);
                set.HallSpot.enabled = true;
                Scares.Jolt(0.3f, true);
                yield return new WaitForSeconds(0.85f);
            }
            yield return Charge();
        }

        IEnumerator Charge()
        {
            var runner = set.Standee;
            var body = runner.Mover;
            Sfx.PlayAt("screech", body.position + Vector3.up * 1.5f, 1f, 35f);
            CaptionBus.Show("cap.itsComing", body.position, CaptionStyle.Live);
            Scares.Jolt(1f, true);
            Director.ScriptedHunt = true;
            Director.Hint("ch1.run", 4f);
            player.Adrenaline = true;

            // 비명을 지르며 몸을 떠는 동안이 도망칠 틈
            runner.Scream(0.8f);
            for (float t = 0f; t < 0.9f; t += Time.deltaTime)
            {
                runner.Animate(0f);
                yield return null;
            }

            var path = new NavMeshPath();
            int corner = 1;
            int step = runner.Steps;
            float repath = 0f, until = Time.time + chargeSeconds;
            HauntedDoor refuge = null;
            bool sniff = false;
            while (Time.time < until + 10f && Director.IsPlaying)
            {
                float dt = Time.deltaTime;
                Vector3 me = body.position;
                float gap = Distance(me);
                if (player.IsHidden && gap < 2.2f)
                {
                    sniff = true;
                    break;
                }
                if (gap < 1.15f) break;
                if (!InHall(player.transform.position) && gap > 1.6f && !player.IsHidden)
                {
                    refuge = DoorBetween(me);
                    if (refuge) break;
                }
                repath -= dt;
                if (repath <= 0f)
                {
                    repath = 0.15f;
                    corner = 1;
                    if (NavMesh.SamplePosition(me, out var a, 1f, NavMesh.AllAreas) && NavMesh.SamplePosition(player.transform.position, out var b, 1.5f, NavMesh.AllAreas))
                        NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, path);
                }
                var corners = path.corners;
                Vector3 goal = corner < corners.Length ? corners[corner] : player.transform.position;
                goal.y = me.y;
                if ((goal - me).sqrMagnitude < 0.04f) corner++;
                float speed = Mathf.Lerp(chargeSpeed.x, chargeSpeed.y, Mathf.InverseLerp(2.5f, 7f, gap));
                if (Time.time > until) speed = 7.5f; // 끝없이 빙빙 돌 수는 없다
                body.position = Vector3.MoveTowards(me, goal, speed * dt);
                if ((goal - me).sqrMagnitude > 0.01f)
                    body.rotation = Quaternion.RotateTowards(body.rotation, Quaternion.LookRotation(goal - me), 540f * dt);
                runner.Animate(1f);
                if (runner.Steps != step)
                {
                    step = runner.Steps;
                    Sfx.PlayAt("monster_run", me, 1f, 22f);
                }
                set.HallSpot.transform.position = SpotOver(me);
                yield return null;
            }

            if (refuge) yield return RefugeHolds(refuge);
            else if (sniff || player.IsHidden) yield return SniffsAndLeaves();
            else yield return DraggedAway();

            Director.ScriptedHunt = false;
            player.Adrenaline = false;
            runner.SetVisible(false);
            set.HallSpot.enabled = false;
            yield return new WaitForSeconds(1.5f);
            Director.ShowTitle();
            yield return new WaitForSeconds(5f);
            objectives.Quiet = false;
            objectives.Introduced = true;
            Director.RemindObjective();
        }

        // 뛰어든 방의 문이 등 뒤에서 닫히고, 밖에서 부술 듯이 두드린다
        IEnumerator RefugeHolds(HauntedDoor door)
        {
            door.Slam();
            door.Locked = true;
            yield return new WaitForSeconds(0.35f);
            set.Standee.SetVisible(false);
            for (int i = 0; i < 12; i++)
            {
                door.Pound(1.4f);
                if (i % 3 == 0) CaptionBus.Show("cap.pound", door.Center, CaptionStyle.Live);
                Scares.KillLightsNear(door.transform.position, 9f, 0.06f);
                yield return new WaitForSeconds(Random.Range(0.14f, 0.34f));
            }
            yield return new WaitForSeconds(1.2f);
            door.Pound(0.5f);
            yield return new WaitForSeconds(1.5f);
            door.Locked = false;
        }

        // 숨었으면 바로 앞까지 와서 냄새를 맡다가 돌아간다
        IEnumerator SniffsAndLeaves()
        {
            var runner = set.Standee;
            Vector3 me = runner.Mover.position;
            Sfx.PlayAt("monster_breath", me + Vector3.up * 1.5f, 1f, 18f);
            CaptionBus.Show("cap.breath", me, CaptionStyle.Live);
            for (float t = 0f; t < 4f; t += Time.deltaTime)
            {
                Face(runner.Mover, player.transform.position);
                runner.Animate(0f);
                yield return null;
            }
            Blackout(1.4f);
            yield return new WaitForSeconds(0.3f);
            runner.SetVisible(false);
            Sfx.PlayAt("laugh", set.HallEnd, 0.9f, 30f);
            yield return new WaitForSeconds(1.2f);
        }

        // 첫 추격은 죽이지 않는다. 대신 붙잡혀 분장실로 끌려가고, 내가 켜지 않은 녹음이 남는다
        IEnumerator DraggedAway()
        {
            var runner = set.Standee;
            player.InputEnabled = false;
            Vector3 from = player.transform.position;
            Vector3 toward = runner.Mover.position - from;
            toward.y = 0f;
            toward = toward.sqrMagnitude > 0.01f ? toward.normalized : FlatForward();
            Vector3 spot = from + toward * 0.8f;
            spot.y = 0f;
            MoveTo(runner, spot, from);
            runner.Grab(1.5f);
            Scares.Jolt(1f, true);
            Vector3 face = spot + Vector3.up * 1.6f;
            Scares.LightFace(face, 1.3f);
            for (float t = 0f; t < 1.25f; t += Time.deltaTime)
            {
                player.LookToward(face, Mathf.Clamp01(t / 0.25f));
                yield return null;
            }

            Director.Blackout(true, 0.05f);
            Sfx.PlayAt("laugh", from, 1f, 15f);
            yield return new WaitForSeconds(0.4f);
            runner.SetVisible(false);
            set.HallSpot.enabled = false;
            Director.ScriptedHunt = false;
            player.Adrenaline = false;
            HauntedDoor.Find("dressing").Snap(true);
            Vector3 costume = set.Costume.Mover.position;
            Vector3 look = costume - WakeSpot;
            player.Teleport(WakeSpot, Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg);
            player.PoseLying(0f);
            Face(set.Costume.Mover, WakeSpot);
            PlantTape(from, costume);
            yield return new WaitForSeconds(2.4f);

            // 바닥에서 눈을 뜬다
            Director.Blackout(false, 1.6f);
            yield return new WaitForSeconds(1.8f);
            for (float t = 0f; t < 2.2f; t += Time.deltaTime)
            {
                player.PoseLying(Mathf.SmoothStep(0f, 1f, t / 2.2f));
                yield return null;
            }
            player.PoseLying(1f);
            player.InputEnabled = true;

            Director.Hint("rec.planted", 12f);
            var recorder = player.GetComponent<TapeRecorder>();
            for (float end = Time.time + 25f; Time.time < end && recorder.CurrentMode != TapeRecorder.Mode.Playing;) yield return null;
            Director.ClearHint(); // 테이프 자막과 겹치지 않게
            while (recorder.CurrentMode == TapeRecorder.Mode.Playing) yield return null;
            if (!set.Costume.IsVisible) yield break;

            // 테이프 속 발소리는 저 인형탈 앞에서 끝났다
            Blackout(0.5f);
            for (float t = 0f; t < 1.2f; t += Time.deltaTime)
            {
                set.Costume.Animate(0f);
                yield return null;
            }
        }

        // 끌고 온 길을 따라 발소리와 끌리는 소리, 그리고 인형탈 쪽으로 걸어가 멈춘 숨소리
        void PlantTape(Vector3 from, Vector3 costume)
        {
            var events = new List<TapeRecorder.TapeEvent>();
            float time = 0.4f;
            void Add(EchoSound sound, Vector3 p, float wait)
            {
                events.Add(new TapeRecorder.TapeEvent { Sound = sound, Position = p, Time = time, Volume = 1f });
                time += wait;
            }
            var path = new NavMeshPath();
            if (NavMesh.SamplePosition(from, out var a, 1.5f, NavMesh.AllAreas) && NavMesh.SamplePosition(WakeSpot, out var b, 1.5f, NavMesh.AllAreas)
                && NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, path))
            {
                var points = new List<Vector3>();
                for (int i = 1; i < path.corners.Length; i++)
                {
                    Vector3 p = path.corners[i - 1], q = path.corners[i];
                    int n = Mathf.Max(1, Mathf.RoundToInt(Vector3.Distance(p, q) / 0.9f));
                    for (int k = 0; k < n; k++) points.Add(Vector3.Lerp(p, q, k / (float)n));
                }
                for (int i = Mathf.Max(0, points.Count - 10); i < points.Count; i++)
                {
                    Add(EchoSound.HeavyStep, points[i], 0.22f);
                    Add(EchoSound.Rustle, points[i], 0.22f);
                }
            }
            time += 0.7f;
            for (int i = 1; i <= 3; i++) Add(EchoSound.HeavyStep, Vector3.Lerp(WakeSpot, costume, i * 0.28f), 0.55f);
            time += 0.4f;
            Add(EchoSound.Breath, costume + Vector3.up * 1.5f, 1.4f);
            player.GetComponent<TapeRecorder>().Plant(events, time);
        }

        // 녹음기를 배우는 동안, 문밖에 있던 것이 복도 쪽으로 걸어간다 (테이프에만 담긴다)
        void OnListening() => StartCoroutine(WalksAway());

        IEnumerator WalksAway()
        {
            bool here = Distance(HauntedDoor.Find("office").transform.position) < 7f;
            Vector3 from = here ? new Vector3(11.1f, 0f, 3.5f) : player.transform.position + FlatForward() * 2f;
            Vector3 to = here ? new Vector3(6f, 0f, 9f) : from + FlatForward() * 4f;
            yield return new WaitForSeconds(0.5f);
            EchoBus.Emit(EchoSound.Breath, from + Vector3.up * 1.5f, 1f);
            yield return new WaitForSeconds(0.6f);
            for (int i = 0; i <= 6; i++)
            {
                EchoBus.Emit(EchoSound.HeavyStep, Vector3.Lerp(from, to, i / 6f), 1f);
                yield return new WaitForSeconds(0.4f);
            }
        }

        // ---------- 4: 퓨즈마다 다른 사건 ----------

        void OnFuseTaken(Vector3 where)
        {
            if (where.z > 27f) StartCoroutine(GnomesGather());
            else if (where.z > 19f) StartCoroutine(DoorsGoMad());
            else if (set.Costume.IsVisible) StartCoroutine(CostumeCloses());
        }

        // 분장실: 불이 나갈 때마다 인형탈이 가까워진다
        IEnumerator CostumeCloses()
        {
            objectives.Quiet = true;
            var figure = set.Costume;
            var door = HauntedDoor.Find("dressing");
            var back = HauntedDoor.Find("dressing-sound");
            yield return new WaitForSeconds(0.8f);
            door.Slam();
            back.Slam();
            door.Locked = back.Locked = true;
            yield return new WaitForSeconds(0.5f);

            Vector3 from = figure.Mover.position;
            Blackout(0.8f);
            yield return new WaitForSeconds(0.4f);
            Face(figure.Mover, player.transform.position);
            CaptionBus.Show("cap.cloth", from, CaptionStyle.Live);
            Sfx.PlayAt("cloth", from);
            yield return LookedAt(from, 6f);
            yield return new WaitForSeconds(1.1f);

            foreach (float left in new[] { 0.6f, 0.3f })
            {
                Blackout(0.7f);
                yield return new WaitForSeconds(0.3f);
                Vector3 spot = Vector3.Lerp(player.transform.position, from, left);
                if (NavMesh.SamplePosition(spot, out var hit, 1f, NavMesh.AllAreas)) spot = hit.position;
                spot.y = 0f;
                MoveTo(figure, spot, player.transform.position);
                Sfx.PlayAt("monster_step", spot);
                yield return new WaitForSeconds(0.45f);
                Scares.Jolt(0.35f, true);
                yield return LookedAt(spot, 3f);
                yield return new WaitForSeconds(0.9f);
            }

            Blackout(0.9f);
            yield return new WaitForSeconds(0.9f);
            FaceToFace(figure);
            Sfx.PlayAt("screech", figure.Mover.position + Vector3.up * 1.5f, 1f, 20f);
            Scares.Jolt(1f, true);
            yield return new WaitForSeconds(0.4f);
            figure.SetVisible(false);
            Blackout(1.2f);
            yield return new WaitForSeconds(1.5f);
            back.Locked = false;
            door.Burst();
            objectives.Quiet = false;
        }

        // 음향실: 둘레의 문이 전부 제멋대로 여닫힌다
        IEnumerator DoorsGoMad()
        {
            objectives.Quiet = true;
            yield return new WaitForSeconds(0.7f);
            var near = new List<HauntedDoor>();
            foreach (var d in HauntedDoor.All)
                if (!d.Locked && Distance(d.transform.position) < 16f) near.Add(d);

            foreach (var d in near) d.Slam();
            Scares.Jolt(0.6f, true);
            Scares.KillLightsNear(player.transform.position, 20f, 0.6f);
            yield return new WaitForSeconds(1.6f);
            CaptionBus.Show("cap.doorsMad", player.transform.position, CaptionStyle.Live);
            for (float end = Time.time + 5f; Time.time < end;)
            {
                var d = near[Random.Range(0, near.Count)];
                if (d.IsClosed) d.Burst(); else if (d.IsOpen) d.Slam();
                if (Random.value < 0.35f) Scares.KillLightsNear(player.transform.position, 14f, 0.08f);
                yield return new WaitForSeconds(Random.Range(0.12f, 0.3f));
            }
            // 한꺼번에 닫히고, 정적. 그리고 하나만 천천히 열린다
            foreach (var d in near) d.Slam();
            yield return new WaitForSeconds(0.2f);
            Scares.Jolt(0.5f, true);
            Blackout(1f);
            yield return new WaitForSeconds(3f);
            HauntedDoor.Find("sound").Creak(0.6f);
            objectives.Quiet = false;
        }

        // 소품 창고: 불이 돌아오면 난쟁이들이 나를 둘러싸고 있다. 복도로 나서면 휠체어가 굴러온다
        IEnumerator GnomesGather()
        {
            objectives.Quiet = true;
            HauntedDoor.Find("props").Slam();
            yield return new WaitForSeconds(1f);
            Blackout(1.3f);
            yield return new WaitForSeconds(0.6f);
            // 나가려고 돌아서면 길을 막고 서 있다
            Vector3 outward = HauntedDoor.Find("props").transform.position;
            var way = new NavMeshPath();
            if (NavMesh.SamplePosition(player.transform.position, out var from, 1.5f, NavMesh.AllAreas)
                && NavMesh.SamplePosition(outward, out var exit, 1.5f, NavMesh.AllAreas)
                && NavMesh.CalculatePath(from.position, exit.position, NavMesh.AllAreas, way) && way.corners.Length > 1) outward = way.corners[1];
            outward -= player.transform.position;
            outward.y = 0f;
            outward.Normalize();
            for (int i = 0; i < set.Gnomes.Count; i++)
            {
                var g = set.Gnomes[i];
                SetSolid(g, false); // 길을 막지 않는다
                float a = (i - (set.Gnomes.Count - 1) * 0.5f) * 30f;
                Vector3 dir = Quaternion.Euler(0f, a, 0f) * outward;
                float reach = 1.9f;
                if (Physics.Raycast(player.transform.position + Vector3.up * 0.4f, dir, out var hit, reach, ~0, QueryTriggerInteraction.Ignore)) reach = Mathf.Max(0.7f, hit.distance - 0.3f);
                Vector3 p = player.transform.position + dir * reach;
                p.y = g.position.y;
                g.position = p;
                Face(g, player.transform.position);
            }
            Sfx.PlayAt("laugh", player.transform.position + outward * 2f, 0.9f, 14f);
            yield return new WaitForSeconds(0.8f);
            Scares.Jolt(0.6f, true);
            objectives.Quiet = false;

            while (!InHall(player.transform.position)) yield return Beat;
            yield return RollWheelchair();
        }

        IEnumerator RollWheelchair()
        {
            var chair = set.Wheelchair;
            if (!chair || PlayerZ > chair.position.z - 4f) yield break;
            SetSolid(chair, false);
            Sfx.PlayAt("distant", chair.position, 1f, 30f);
            CaptionBus.Show("cap.wheels", chair.position, CaptionStyle.Live);
            float stop = Mathf.Max(PlayerZ + 1.8f, set.HallZ0 + 3f);
            while (chair.position.z > stop)
            {
                float speed = Mathf.Lerp(0.1f, 2.6f, Mathf.InverseLerp(stop, stop + 3f, chair.position.z));
                chair.position += Vector3.back * (speed * Time.deltaTime);
                yield return null;
            }
        }

        // ---------- 5: 무대 ----------

        void OnPowerRestored(bool fromCheckpoint)
        {
            chargeDone = true;
            set.Standee.SetVisible(false);
            set.Costume.SetVisible(false);
            set.HallSpot.enabled = false;
            set.Moonlight.enabled = false;
            TurnOnTelevision();
            if (fromCheckpoint)
            {
                HauntedDoor.Find("front").Snap(false);
                return;
            }
            set.Performer.SetVisible(true);
            mungi.Dormant = true; // 무대에 서 있는 동안은 쫓아오지 않는다 (숨 돌릴 틈)
            StartCoroutine(StageReveal());
        }

        IEnumerator StageReveal()
        {
            Vector3 stage = set.Performer.Mover.position;
            while (!Sees(stage) || Distance(stage) > stageSightDistance)
            {
                // 스튜디오에 들르지 않고 암호부터 땄다면 조용히 무대를 비운다
                if (objectives.Current >= ChapterObjectives.Stage.PlayPassword)
                {
                    set.Performer.SetVisible(false);
                    if (!objectives.ExitUnlocked) mungi.WakeAt(stage);
                    yield break;
                }
                // 관객 인형들이 몰래 나를 따라본다
                set.Performer.Animate(0f);
                foreach (var duck in set.Audience)
                    if (!Sees(duck.position)) Face(duck, player.transform.position);
                yield return null;
            }
            yield return new WaitForSeconds(0.8f);
            Scares.Jolt(0.7f, true);
            HauntedDoor.Find("studio-a").Slam();
            HauntedDoor.Find("studio-b").Slam();
            Blackout(1.2f);
            yield return new WaitForSeconds(0.2f);
            set.Performer.SetVisible(false);
            yield return new WaitForSeconds(4f);
            if (!objectives.ExitUnlocked) mungi.WakeAt(stage);
        }

        // ---------- 6: 마지막 추격 ----------

        void OnChaseStarted() => StartCoroutine(HallTearsItselfApart());

        // 달리는 동안 잠긴 문들이 안쪽에서 터질 듯 흔들리고, 앞쪽 불이 깜빡 나간다
        IEnumerator HallTearsItselfApart()
        {
            HauntedDoor.Find("lobby").Snap(true);
            while (Director.IsPlaying && objectives.ExitUnlocked)
            {
                foreach (var d in HauntedDoor.All)
                    if (d.Locked && d.IsClosed && Random.value < 0.5f && Distance(d.transform.position) < 7f) d.Pound(1.5f);
                Scares.KillLightsNear(player.transform.position + FlatForward() * 5f, 3.5f, 0.25f);
                yield return new WaitForSeconds(0.3f);
            }
        }

        // ---------- 도우미 ----------

        float PlayerZ => player.transform.position.z;
        float Distance(Vector3 p) => Vector3.Distance(player.transform.position, new Vector3(p.x, player.transform.position.y, p.z));
        bool InHall(Vector3 p) => p.x > set.HallX0 - 0.1f && p.x < set.HallX1 + 0.1f && p.z > set.HallZ0 - 0.1f && p.z < set.HallZ1;
        static Vector3 SpotOver(Vector3 p) => new Vector3(p.x, 2.35f, p.z - 0.7f);

        void Blackout(float seconds)
        {
            Scares.KillLightsNear(player.transform.position, 60f, seconds);
            torch.Cut(seconds);
        }

        // 나와 쫓아오는 것 사이에 있는 문
        HauntedDoor DoorBetween(Vector3 chaser)
        {
            HauntedDoor best = null;
            foreach (var d in HauntedDoor.All)
            {
                if (d.Id == "front" || Distance(d.transform.position) > 3.2f) continue;
                float mine = Vector3.Dot(player.transform.position - d.transform.position, d.Inward);
                float its = Vector3.Dot(chaser - d.transform.position, d.Inward);
                if (mine * its >= 0f || Mathf.Abs(mine) < 0.5f || Mathf.Abs(its) < 0.4f) continue;
                if (!best || Distance(d.transform.position) < Distance(best.transform.position)) best = d;
            }
            return best;
        }

        IEnumerator LookedAt(Vector3 spot, float patience)
        {
            for (float end = Time.time + patience; Time.time < end && !Sees(spot);) yield return null;
        }

        void FaceToFace(PresenceBody figure)
        {
            Vector3 p = player.transform.position + FlatForward() * 0.75f;
            p.y = 0f;
            MoveTo(figure, p, player.transform.position);
            figure.SetVisible(true);
            Scares.LightFace(p + Vector3.up * 1.6f, 0.45f);
        }

        Vector3 FlatForward()
        {
            Vector3 f = cam.forward;
            f.y = 0f;
            return f.sqrMagnitude > 0.001f ? f.normalized : player.transform.forward;
        }

        static void SetSolid(Transform t, bool solid)
        {
            foreach (var c in t.GetComponentsInChildren<Collider>()) c.enabled = solid;
        }

        bool Sees(Vector3 floorPoint) => Hauntings.Sees(cam, floorPoint + Vector3.up * 1.4f);

        static void MoveTo(PresenceBody figure, Vector3 point, Vector3 lookAt)
        {
            figure.Mover.position = point;
            Face(figure.Mover, lookAt);
        }

        static void Face(Transform t, Vector3 lookAt)
        {
            Vector3 dir = lookAt - t.position;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.01f) t.rotation = Quaternion.LookRotation(dir);
        }
    }
}
