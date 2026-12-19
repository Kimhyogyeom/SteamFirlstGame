using System.Collections;
using System.Collections.Generic;
using RecordedRoom.Audio;
using RecordedRoom.Gameplay;
using RecordedRoom.Player;
using UnityEngine;
using UnityEngine.AI;

namespace RecordedRoom.Chapter
{
    /// <summary>지하에서 다루는 것 묶음. Chapter1Builder가 채운다.</summary>
    public class BasementSet
    {
        public List<GameObject> Upper, Lower;
        public List<Valve> Valves;
        public List<SongToy> Toys;
        public SongLock Lock;
        public GameObject Shutter, Gate;
        public LiftPanel Call, Motor;
        public List<Renderer> LiftLamps;
        public Light LiftLight;
        public List<PresenceBody> Discarded, Cast;
        public Vector3 Landing, TunnelFar;
        public Rect Cabin;
    }

    /// <summary>
    /// 지하 구역의 흐름.
    /// 바닥이 무너짐 → 밸브 3개(뭉이가 깨고, 촬영장의 '대역'이 움직이기 시작) → 오리 노래를 순서대로 → 승강기를 부르고 버티기 → 탈출.
    /// </summary>
    public class Basement : MonoBehaviour
    {
        [Tooltip("승강기가 내려오는 데 걸리는 시간 (초)")]
        [SerializeField] float liftSeconds = 45f;
        [Tooltip("이만큼 내려왔을 때 모터가 한 번 멈춘다 (0~1)")]
        [SerializeField] float stallAt = 0.45f;
        [SerializeField] float wakeDelay = 9f;

        BasementSet set;
        ChapterObjectives objectives;
        FirstPersonController player;
        Flashlight torch;
        Presence mungi;
        Watcher watcher;
        MaterialPropertyBlock block;
        bool stalled;

        public int ValvesOpen { get; private set; }
        public Watcher Watcher => watcher;
        public BasementSet Set => set;
        static GameDirector Director => GameDirector.Instance;
        static ScareDirector Scares => GameDirector.Instance.Scares;

        public void Init(BasementSet stage)
        {
            set = stage;
            objectives = GetComponent<ChapterObjectives>();
            objectives.Basement = this;
            watcher = gameObject.AddComponent<Watcher>();
            watcher.Init(set.Cast[0]);
        }

        void Start()
        {
            player = FindFirstObjectByType<FirstPersonController>();
            torch = player.GetComponent<Flashlight>();
            mungi = FindFirstObjectByType<Presence>();
            block = new MaterialPropertyBlock();
            foreach (var v in set.Valves) v.Opened += OnValveOpened;
            set.Lock.Solved += () => StartCoroutine(ShutterRises());
            set.Call.Used += () => StartCoroutine(LiftComesDown());
            set.Motor.Used += () => stalled = false;
            foreach (var f in set.Discarded) f.SetVisible(true);
            // 대역들은 그을린 듯 어둡다
            var burnt = new MaterialPropertyBlock();
            burnt.SetColor("_BaseColor", new Color(0.3f, 0.25f, 0.23f));
            foreach (var f in set.Cast)
            {
                f.SetVisible(true);
                foreach (var r in f.GetComponentsInChildren<SkinnedMeshRenderer>(true)) r.SetPropertyBlock(burnt);
                foreach (var r in f.GetComponentsInChildren<MeshRenderer>(true)) r.SetPropertyBlock(burnt);
            }
            ShowLift(0f);
        }

        // ---------- 떨어진다 ----------

        /// <summary>현관에 닿았지만 열리지 않고, 바닥이 무너진다.</summary>
        public void Fall() => StartCoroutine(FallRoutine());

        IEnumerator FallRoutine()
        {
            objectives.Quiet = true;
            player.InputEnabled = false;
            mungi.EndChase();
            mungi.Dormant = true;
            var front = HauntedDoor.Find("front");
            for (int i = 0; i < 3; i++)
            {
                front.Pound(1.3f); // 잠긴 문을 어깨로 들이받는다
                yield return new WaitForSeconds(0.28f);
            }
            Sfx.PlayAt("distant", player.transform.position, 1f, 30f);
            CaptionBus.Show("cap.floor", player.transform.position, CaptionStyle.Live);
            player.Shake = 1f;
            yield return new WaitForSeconds(0.7f);

            Scares.Jolt(1f, true);
            Sfx.PlayAt("door_slam", player.transform.position, 1f, 30f);
            Director.Blackout(true, 0.3f);
            player.enabled = false;
            player.GetComponent<CharacterController>().enabled = false;
            for (float t = 0f; t < 0.35f; t += Time.deltaTime)
            {
                player.transform.position += Vector3.down * (4f * Time.deltaTime);
                yield return null;
            }
            PlayerPrefs.SetInt(ChapterObjectives.CheckpointKey, 3);
            yield return new WaitForSeconds(0.5f);
            Sfx.PlayAt("distant", player.transform.position, 1f, 30f);
            MoveDown();
            yield return new WaitForSeconds(2.6f);
            player.InputEnabled = true;
            Director.Blackout(false, 2.5f);
            torch.Cut(1.6f);
            yield return new WaitForSeconds(3f);
            objectives.Quiet = false;
            objectives.Goto(ChapterObjectives.Stage.Valves);
        }

        void MoveDown()
        {
            foreach (var w in set.Upper) w.SetActive(false);
            foreach (var w in set.Lower) w.SetActive(true);
            player.enabled = false;
            var cc = player.GetComponent<CharacterController>();
            cc.enabled = false;
            player.transform.SetPositionAndRotation(set.Landing, Quaternion.identity);
            cc.enabled = true;
            player.enabled = true;
            player.Shake = 0f;
            player.Adrenaline = false;
            mungi.EndChase();
            mungi.RefreshPoints();
            mungi.WakeAt(set.TunnelFar);
            mungi.Dormant = true; // 첫 밸브를 열 때까지는 모습을 드러내지 않는다
        }

        /// <summary>체크포인트에서 이어 하기. 3: 막 떨어진 뒤, 4: 밸브를 다 연 뒤.</summary>
        public void Resume(int checkpoint)
        {
            MoveDown();
            objectives.Goto(ChapterObjectives.Stage.Valves);
            if (checkpoint < 4) return;
            foreach (var v in set.Valves) v.Restore();
            ValvesOpen = set.Valves.Count;
            PowerTheLock();
            StartCoroutine(WakeMungi());
            watcher.Activate();
        }

        // ---------- 밸브 ----------

        void OnValveOpened(Valve valve)
        {
            ValvesOpen++;
            set.Lock.ShowValves(ValvesOpen);
            if (ValvesOpen == 1) StartCoroutine(WakeMungi());
            if (valve.transform.position.x > 106.5f) StartCoroutine(CastTurns());
            else StartCoroutine(PipesAnswer(valve.transform.position));
            if (ValvesOpen >= set.Valves.Count)
            {
                PlayerPrefs.SetInt(ChapterObjectives.CheckpointKey, 4);
                if (!watcher.Active) watcher.Activate();
                PowerTheLock();
            }
            else objectives.Refresh();
        }

        void PowerTheLock()
        {
            set.Lock.PowerUp();
            objectives.Goto(ChapterObjectives.Stage.SongOrder);
        }

        IEnumerator WakeMungi()
        {
            yield return new WaitForSeconds(wakeDelay);
            while (!Director.IsPlaying) yield return null;
            Vector3 best = set.TunnelFar;
            foreach (var w in set.Lower)
                if ((w.transform.position - player.transform.position).sqrMagnitude > (best - player.transform.position).sqrMagnitude
                    && NavMesh.SamplePosition(w.transform.position, out var hit, 1.5f, NavMesh.AllAreas) && Reachable(hit.position)) best = hit.position;
            mungi.WakeAt(best);
            Sfx.PlayAt("laugh", best + Vector3.up, 1f, 40f);
            CaptionBus.Show("cap.itsHere", best, CaptionStyle.Live);
        }

        bool Reachable(Vector3 p)
        {
            var path = new NavMeshPath();
            return NavMesh.SamplePosition(player.transform.position, out var me, 1.5f, NavMesh.AllAreas)
                   && NavMesh.CalculatePath(me.position, p, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete;
        }

        // 배관을 두드리는 소리가 나를 향해 달려온다
        IEnumerator PipesAnswer(Vector3 valve)
        {
            yield return new WaitForSeconds(1.2f);
            Vector3 from = valve + Vector3.forward * 12f;
            for (int i = 0; i < 9; i++)
            {
                Vector3 p = Vector3.Lerp(from, player.transform.position, i / 9f) + Vector3.up * 2.2f;
                Sfx.PlayAt("knock", p, 0.5f + i * 0.06f, 25f);
                if (i % 4 == 0) CaptionBus.Show("cap.pipes", p, CaptionStyle.Live);
                yield return new WaitForSeconds(Mathf.Lerp(0.45f, 0.1f, i / 8f));
            }
            Blackout(1.4f);
            Scares.Jolt(0.8f, true);
            Sfx.PlayAt("door_slam", player.transform.position + Vector3.up * 2f, 1f, 20f);
        }

        // 불이 나갔다 들어오면 대역들이 모두 나를 보고 있다. 그중 하나는 진짜로 움직인다
        IEnumerator CastTurns()
        {
            yield return new WaitForSeconds(0.6f);
            Blackout(1.1f);
            yield return new WaitForSeconds(0.6f);
            foreach (var f in set.Cast)
            {
                Vector3 to = player.transform.position - f.Mover.position;
                to.y = 0f;
                f.Mover.rotation = Quaternion.LookRotation(to);
                f.Animate(0.4f);
            }
            yield return new WaitForSeconds(0.5f);
            Scares.Jolt(0.7f, true);
            Director.Hint("ch1.watcher", 6f);
            yield return new WaitForSeconds(2.5f);
            watcher.Activate();
        }

        // ---------- 셔터 ----------

        IEnumerator ShutterRises()
        {
            objectives.Goto(ChapterObjectives.Stage.CallLift);
            set.Call.Ready = true;
            NoiseBus.Emit(set.Shutter.transform.position, 14f);
            CaptionBus.Show("cap.shutter", set.Shutter.transform.position, CaptionStyle.Live);
            yield return Raise(set.Shutter, 2.05f, 2.4f);
        }

        static IEnumerator Raise(GameObject door, float height, float seconds)
        {
            Sfx.PlayAt("closet", door.transform.position, 1f, 25f);
            Vector3 from = door.transform.position;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                door.transform.position = from + Vector3.up * (height * t / seconds);
                yield return null;
            }
            door.GetComponent<NavMeshObstacle>().enabled = false;
            door.transform.position = from + Vector3.up * height;
        }

        // ---------- 승강기 ----------

        IEnumerator LiftComesDown()
        {
            objectives.Goto(ChapterObjectives.Stage.WaitLift);
            objectives.Quiet = true; // 이제부터는 진짜만 온다
            if (!watcher.Active) watcher.Activate();
            mungi.Dormant = false;
            Vector3 winch = set.Motor.transform.position;
            var hum = Sfx.Source3D(set.Motor.gameObject, 22f, 2f);
            hum.clip = Sfx.Get("lamp_hum");
            hum.loop = true;
            hum.pitch = 0.55f;
            hum.Play();

            bool tripped = false;
            float nextNoise = 0f;
            for (float done = 0f; done < 1f;)
            {
                if (!tripped && done > stallAt)
                {
                    tripped = stalled = true;
                    hum.Pause();
                    set.Motor.Ready = true;
                    Blackout(1.2f);
                    Scares.Jolt(0.5f, true);
                    Sfx.PlayAt("door_slam", winch, 1f, 30f);
                    CaptionBus.Show("cap.motorDies", winch, CaptionStyle.Live);
                    Director.Hint("ch1.motor", 5f);
                    while (stalled) yield return null;
                    hum.UnPause();
                    Sfx.PlayAt("power_on", winch, 1f);
                    nextNoise = 0f;
                }
                done += Time.deltaTime / liftSeconds;
                ShowLift(done);
                if (Time.time >= nextNoise)
                {
                    nextNoise = Time.time + 1.5f;
                    NoiseBus.Emit(winch, 45f);
                    CaptionBus.Show("cap.motor", winch, CaptionStyle.Live);
                    if (Random.value < 0.35f) Scares.KillLightsNear(player.transform.position, 12f, 0.15f);
                }
                yield return null;
            }

            hum.Stop();
            Vector3 gate = set.Gate.transform.position;
            set.LiftLight.enabled = true;
            Sfx.PlayAt("jingle", gate, 0.9f, 30f);
            CaptionBus.Show("cap.liftHere", gate, CaptionStyle.Live);
            Director.Hint("ch1.lift", 4f);
            yield return Raise(set.Gate, 2.05f, 1.2f);
            NoiseBus.Emit(gate, 45f);
            player.Adrenaline = true;
            while (!set.Cabin.Contains(new Vector2(player.transform.position.x, player.transform.position.z)))
            {
                if (!Director.IsPlaying) yield break;
                yield return null;
            }
            yield return DoorsClose();
        }

        // 문이 닫히는 순간, 바로 앞까지 온 얼굴
        IEnumerator DoorsClose()
        {
            mungi.Dormant = true;
            watcher.Retire();
            var gate = set.Gate.transform;
            Vector3 up = gate.position, down = up + Vector3.down * 2.05f;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.5f)
            {
                gate.position = Vector3.Lerp(up, down, t);
                yield return null;
            }
            gate.position = down;
            Scares.Jolt(0.8f, true);
            for (int i = 0; i < 8; i++)
            {
                Sfx.PlayAt("door_slam", down, 1f, 20f);
                gate.position = down + Vector3.forward * 0.05f;
                Scares.KillLightsNear(down, 8f, 0.06f);
                yield return new WaitForSeconds(0.07f);
                gate.position = down;
                yield return new WaitForSeconds(Random.Range(0.1f, 0.28f));
            }
            CaptionBus.Show("cap.pound", down, CaptionStyle.Live);
            yield return new WaitForSeconds(1.6f);
            Director.Win();
        }

        void ShowLift(float done)
        {
            for (int i = 0; i < set.LiftLamps.Count; i++)
                LiftPanel.Paint(set.LiftLamps[i], block, done > i / (float)set.LiftLamps.Count ? new Color(1f, 0.7f, 0.25f) * 1.8f : new Color(0.05f, 0.04f, 0.03f));
        }

        void Blackout(float seconds)
        {
            Scares.KillLightsNear(player.transform.position, 60f, seconds);
            torch.Cut(seconds);
        }

        // ---------- 길 안내 ----------

        /// <summary>지금 가야 할 곳 (지하 단계).</summary>
        public Component Target()
        {
            switch (objectives.Current)
            {
                case ChapterObjectives.Stage.Valves:
                    Valve best = null;
                    foreach (var v in set.Valves)
                        if (!v.Open && (!best || (v.transform.position - player.transform.position).sqrMagnitude < (best.transform.position - player.transform.position).sqrMagnitude)) best = v;
                    return best;
                case ChapterObjectives.Stage.SongOrder: return set.Lock;
                case ChapterObjectives.Stage.CallLift: return set.Call;
                case ChapterObjectives.Stage.WaitLift: return set.Motor.Ready ? set.Motor : (Component)set.Gate.transform;
                default: return null;
            }
        }
    }
}
