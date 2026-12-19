using System;
using System.Collections;
using System.Collections.Generic;
using RecordedRoom.Audio;
using RecordedRoom.Gameplay;
using RecordedRoom.Player;
using UnityEngine;

namespace RecordedRoom.Chapter
{
    /// <summary>
    /// 챕터 1의 진행 단계. 녹음기 → 퓨즈 3개 → 전기 복구 → 암호 녹음 → 음성 잠금 해제 → 마스터 테이프 → 추격·탈출.
    /// 전기 복구와 추격 시작에서 체크포인트를 저장한다.
    /// </summary>
    public class ChapterObjectives : MonoBehaviour
    {
        public enum Stage { FindRecorder, FindFuses, InsertFuses, RecordPassword, PlayPassword, TakeTape, Escape, Valves, SongOrder, CallLift, WaitLift }

        public const int FusesNeeded = 3;
        public const string CheckpointKey = "ch1.checkpoint";

        public static ChapterObjectives Instance { get; private set; }

        public Stage Current { get; private set; }
        public int FusesFound { get; private set; }
        public bool PowerOn { get; private set; }
        public bool InBasement => Current > Stage.Escape;
        public Basement Basement { get; set; }
        public bool ExitUnlocked => Current == Stage.Escape;
        public event Action Changed;
        public event Action RecorderTaken;
        public event Action<Vector3> FuseTaken;
        /// <summary>전기 복구. true면 체크포인트에서 이어 하는 경우.</summary>
        public event Action<bool> PowerRestored;
        public event Action MonsterWoke;
        public event Action ChaseStarted;
        /// <summary>큰 사건이 벌어지는 중. 목표 안내와 작은 이상 현상을 멈춘다.</summary>
        public bool Quiet { get; set; }
        /// <summary>첫 추격까지 겪었다. 이때부터 코앞에 나타나는 놀람이 시작된다.</summary>
        public bool Introduced { get; set; }
        public bool HasRecorder => recorder && recorder.Owned;
        public bool MonsterAwake { get; private set; }

        [Tooltip("이만큼 진전이 없으면 다음 목표 쪽에서 소리가 나게 해 방향을 알려준다 (초)")]
        [SerializeField] float lostSeconds = 45f;
        [SerializeField] float hintInterval = 20f;
        float nextHint;

        List<Light> poweredLights;
        VoiceLock voiceLock;
        Vector3 chaseSpawn;
        Vector3 controlRoomPoint;
        Presence presence;
        FirstPersonController player;
        TapeRecorder recorder;

        public string Text
        {
            get
            {
                string text = Loc.T("obj." + Current);
                if (Current == Stage.Valves) return string.Format(text, Basement.ValvesOpen, Basement.Set.Valves.Count);
                return Current == Stage.FindFuses ? string.Format(text, FusesFound, FusesNeeded) : text;
            }
        }

        public void Init(List<Light> powered, VoiceLock lockDevice, Vector3 chaseSpawnPoint, Vector3 controlPoint)
        {
            Instance = this;
            poweredLights = powered;
            voiceLock = lockDevice;
            chaseSpawn = chaseSpawnPoint;
            controlRoomPoint = controlPoint;
            foreach (var l in poweredLights) l.enabled = false;
        }

        void OnEnable() => TapeRecorder.VoiceCaptured += OnVoiceCaptured;

        void OnDisable() => TapeRecorder.VoiceCaptured -= OnVoiceCaptured;

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        IEnumerator Start()
        {
            player = FindFirstObjectByType<FirstPersonController>();
            recorder = player.GetComponent<TapeRecorder>();
            presence = FindFirstObjectByType<Presence>();
            recorder.Owned = false;
            if (presence) presence.Dormant = true;
            nextHint = Time.time + lostSeconds;
            yield return null; // ChapterStory가 이벤트를 구독한 뒤에 복구한다

            int checkpoint = PlayerPrefs.GetInt(CheckpointKey, 0);
            if (checkpoint >= 1) RestorePower(true);
            if (checkpoint >= 2)
            {
                voiceLock.Unlock(true);
                RemovePickups("mastertape");
                if (checkpoint >= 3)
                {
                    Basement.Resume(checkpoint);
                    yield break;
                }
                TeleportPlayer(controlRoomPoint);
                yield return new WaitForSeconds(5.5f); // 도입 화면이 끝난 뒤
                StartChase();
            }
            Notify();
        }

        // ---------- 진행 ----------

        public void OnPickup(string id, Vector3 position)
        {
            switch (id)
            {
                case "recorder":
                    recorder.Owned = true;
                    RecorderTaken?.Invoke();
                    Advance(Stage.FindFuses);
                    break;
                case "fuse":
                    FusesFound++;
                    FuseTaken?.Invoke(position);
                    if (FusesFound == 1) StartCoroutine(WakeLater(6f));
                    if (FusesFound >= FusesNeeded) Advance(Stage.InsertFuses);
                    else Notify();
                    break;
                case "mastertape":
                    StartChase();
                    break;
            }
        }

        public void InsertFuses()
        {
            RestorePower(false);
            PlayerPrefs.SetInt(CheckpointKey, 1);
            Sfx.PlayAt("power_on", player.transform.position, 1f);
            Sfx.PlayAt("laugh", player.transform.position + player.transform.forward * 9f, 0.9f, 25f);
            CaptionBus.Show("cap.powerOn", player.transform.position, CaptionStyle.Live);
            if (GameDirector.Instance) GameDirector.Instance.Scares.Jolt(0.6f, true);
            Notify();
        }

        void OnVoiceCaptured()
        {
            if (Current == Stage.RecordPassword) Advance(Stage.PlayPassword);
        }

        public void OnDoorUnlocked()
        {
            if (Current < Stage.TakeTape) Advance(Stage.TakeTape);
        }

        void StartChase()
        {
            PlayerPrefs.SetInt(CheckpointKey, 2);
            Advance(Stage.Escape);
            StartCoroutine(SlamDoors());
            ChaseStarted?.Invoke();
            foreach (var lamp in FindObjectsByType<FlickerLight>(FindObjectsSortMode.None)) lamp.Configure(0.75f, new Vector2(0.4f, 1.5f));
            player.Adrenaline = true;
            if (presence) presence.StartChase(chaseSpawn);
            if (GameDirector.Instance) GameDirector.Instance.OnChaseStarted();
        }

        // 뭉이 쪽(복도 끝)부터 차례로 닫혀 소리가 내게 다가온다
        IEnumerator SlamDoors()
        {
            foreach (string id in new[] { "props", "studio-b", "sound", "dressing", "studio-a" })
            {
                HauntedDoor.Find(id).Seal();
                yield return new WaitForSeconds(0.28f);
            }
        }

        /// <summary>현관에 닿았다. 문은 열리지 않고 바닥이 무너진다.</summary>
        public void ReachExit()
        {
            if (ExitUnlocked && !Quiet) Basement.Fall();
        }

        public void Goto(Stage stage) => Advance(stage);

        /// <summary>같은 단계 안에서 숫자만 바뀌었을 때.</summary>
        public void Refresh() => Notify();

        /// <summary>챕터를 끝내면 체크포인트를 지운다.</summary>
        public void Complete() => PlayerPrefs.DeleteKey(CheckpointKey);

        void RestorePower(bool fromCheckpoint)
        {
            PowerOn = true;
            FusesFound = FusesNeeded;
            recorder.Owned = true;
            RemovePickups("recorder");
            RemovePickups("fuse");
            foreach (var l in poweredLights) l.enabled = true;
            voiceLock.SetPowered();
            if (Current < Stage.RecordPassword) Current = Stage.RecordPassword;
            PowerRestored?.Invoke(fromCheckpoint);
            if (fromCheckpoint) Wake();
        }

        IEnumerator WakeLater(float seconds)
        {
            yield return new WaitForSeconds(seconds);
            // 큰 사건과 겹치지 않게, 4초 동안 조용했을 때 깨운다
            for (float calm = 0f; calm < 4f; calm += Time.deltaTime)
            {
                if (Quiet || (GameDirector.Instance && GameDirector.Instance.InTutorial)) calm = 0f;
                yield return null;
            }
            Wake();
            if (GameDirector.Instance) GameDirector.Instance.OnMonsterAwake();
        }

        // 플레이어에게서 가장 먼 배회 지점에서 깨운다 (갑자기 옆에 나타나 억울하게 죽지 않도록)
        void Wake()
        {
            if (MonsterAwake || !presence) return;
            MonsterAwake = true;
            MonsterWoke?.Invoke();
            Vector3 best = presence.transform.position;
            foreach (var p in FindObjectsByType<WanderPoint>(FindObjectsSortMode.None))
                if ((p.transform.position - player.transform.position).sqrMagnitude > (best - player.transform.position).sqrMagnitude)
                    best = p.transform.position;
            presence.WakeAt(best);
        }

        // ---------- 길 잃음 방지 ----------

        void Update()
        {
            if (Time.time < nextHint || ExitUnlocked || Quiet) return;
            nextHint = Time.time + hintInterval;
            if (GameDirector.Instance && GameDirector.Instance.IsPlaying && !GameDirector.Instance.InTutorial && FindTarget(out Vector3 target))
            {
                LeadTo(target);
                GameDirector.Instance.RemindObjective();
            }
        }

        // 글 대신 목적지 쪽 문이 스르르 열린다
        void LeadTo(Vector3 target)
        {
            if (InBasement)
            {
                Sfx.PlayAt("closet", target, 1f, 30f);
                CaptionBus.Show("cap.lead", target, CaptionStyle.Live);
                return;
            }
            HauntedDoor best = null;
            foreach (var d in HauntedDoor.All)
                if (!d.Locked && d.Id != "front" && (!best || (d.transform.position - target).sqrMagnitude < (best.transform.position - target).sqrMagnitude)) best = d;
            if (best && best.IsClosed) best.Creak();
            else Sfx.PlayAt("closet", target, 1f, 30f);
            CaptionBus.Show("cap.lead", target, CaptionStyle.Live);
        }

        /// <summary>지금 가야 할 곳.</summary>
        public bool FindTarget(out Vector3 target)
        {
            target = default;
            Component found = null;
            switch (Current)
            {
                case Stage.FindRecorder: found = NearestPickup("recorder"); break;
                case Stage.FindFuses: found = NearestPickup("fuse"); break;
                case Stage.InsertFuses: found = FindFirstObjectByType<FuseBox>(); break;
                case Stage.RecordPassword: found = FindFirstObjectByType<VoiceSource>(); break;
                case Stage.PlayPassword: found = voiceLock; break;
                case Stage.TakeTape: found = NearestPickup("mastertape"); break;
                case Stage.Escape: found = FindFirstObjectByType<ExitDoor>(); break;
                default: found = Basement.Target(); break;
            }
            if (!found) return false;
            target = found.transform.position;
            return true;
        }

        /// <summary>가도 되는 곳 전부 (지도와 비상등용). 순서가 상관없는 일은 여러 곳이 나온다.</summary>
        public void FindTargets(List<Vector3> result)
        {
            result.Clear();
            if (Current == Stage.FindFuses)
            {
                foreach (var p in FindObjectsByType<Pickup>(FindObjectsSortMode.None))
                    if (p.Id == "fuse") result.Add(p.transform.position);
            }
            else if (Current == Stage.Valves)
            {
                foreach (var v in Basement.Set.Valves)
                    if (!v.Open) result.Add(v.transform.position);
            }
            else if (FindTarget(out Vector3 one))
            {
                result.Add(one);
                if (Current != Stage.SongOrder) return;
                foreach (var toy in Basement.Set.Toys) result.Add(toy.transform.position);
            }
        }

        Pickup NearestPickup(string id)
        {
            Pickup best = null;
            foreach (var p in FindObjectsByType<Pickup>(FindObjectsSortMode.None))
                if (p.Id == id && (!best || (p.transform.position - player.transform.position).sqrMagnitude < (best.transform.position - player.transform.position).sqrMagnitude))
                    best = p;
            return best;
        }

        void Advance(Stage next)
        {
            if (next <= Current) return;
            Current = next;
            Notify();
        }

        void Notify()
        {
            nextHint = Time.time + lostSeconds;
            Changed?.Invoke();
        }

        void RemovePickups(string id)
        {
            foreach (var p in FindObjectsByType<Pickup>(FindObjectsSortMode.None))
                if (p.Id == id) Destroy(p.gameObject);
        }

        void TeleportPlayer(Vector3 point)
        {
            var cc = player.GetComponent<CharacterController>();
            cc.enabled = false;
            player.transform.position = point;
            cc.enabled = true;
        }
    }
}
