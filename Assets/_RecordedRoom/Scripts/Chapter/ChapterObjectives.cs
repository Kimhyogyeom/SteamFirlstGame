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
        public enum Stage { FindRecorder, FindFuses, InsertFuses, RecordPassword, PlayPassword, TakeTape, Escape }

        public const int FusesNeeded = 3;
        const string CheckpointKey = "ch1.checkpoint";

        public static ChapterObjectives Instance { get; private set; }

        public Stage Current { get; private set; }
        public int FusesFound { get; private set; }
        public bool PowerOn { get; private set; }
        public bool ExitUnlocked => Current == Stage.Escape;
        public event Action Changed;

        List<Light> poweredLights;
        List<GameObject> chaseBlocks;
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
                return Current == Stage.FindFuses ? string.Format(text, FusesFound, FusesNeeded) : text;
            }
        }

        public void Init(List<Light> powered, List<GameObject> blocks, VoiceLock lockDevice, Vector3 chaseSpawnPoint, Vector3 controlPoint)
        {
            Instance = this;
            poweredLights = powered;
            chaseBlocks = blocks;
            voiceLock = lockDevice;
            chaseSpawn = chaseSpawnPoint;
            controlRoomPoint = controlPoint;
            foreach (var l in poweredLights) l.enabled = false;
            foreach (var b in chaseBlocks) b.SetActive(false);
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

            int checkpoint = PlayerPrefs.GetInt(CheckpointKey, 0);
            if (checkpoint >= 1) RestorePower();
            if (checkpoint >= 2)
            {
                voiceLock.Unlock(true);
                RemovePickups("mastertape");
                TeleportPlayer(controlRoomPoint);
                yield return new WaitForSeconds(5.5f); // 도입 화면이 끝난 뒤
                StartChase();
            }
            Notify();
        }

        // ---------- 진행 ----------

        public void OnPickup(string id)
        {
            switch (id)
            {
                case "recorder":
                    recorder.Owned = true;
                    Advance(Stage.FindFuses);
                    if (GameDirector.Instance) GameDirector.Instance.OnRecorderObtained();
                    StartCoroutine(WakeLater(12f));
                    break;
                case "fuse":
                    FusesFound++;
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
            RestorePower();
            PlayerPrefs.SetInt(CheckpointKey, 1);
            CaptionBus.Show("cap.powerOn", player.transform.position, CaptionStyle.Live);
            if (GameDirector.Instance) GameDirector.Instance.Scares.Jolt(0.6f, true);
            // 불이 들어오는 소리에 뭉이가 반응한다
            NoiseBus.Emit(player.transform.position, 18f);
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
            foreach (var b in chaseBlocks) b.SetActive(true);
            foreach (var lamp in FindObjectsByType<FlickerLight>(FindObjectsSortMode.None)) lamp.Configure(0.75f, new Vector2(0.4f, 1.5f));
            player.Adrenaline = true;
            if (presence) presence.StartChase(chaseSpawn);
            if (GameDirector.Instance) GameDirector.Instance.OnChaseStarted();
        }

        /// <summary>챕터를 끝내면 체크포인트를 지운다.</summary>
        public void Complete() => PlayerPrefs.DeleteKey(CheckpointKey);

        void RestorePower()
        {
            PowerOn = true;
            FusesFound = FusesNeeded;
            recorder.Owned = true;
            RemovePickups("recorder");
            RemovePickups("fuse");
            foreach (var l in poweredLights) l.enabled = true;
            voiceLock.SetPowered();
            if (presence) presence.Dormant = false;
            if (Current < Stage.RecordPassword) Current = Stage.RecordPassword;
        }

        IEnumerator WakeLater(float seconds)
        {
            yield return new WaitForSeconds(seconds);
            // 튜토리얼 중이면 튜토리얼이 끝날 때 깨운다
            if (presence && GameDirector.Instance && !GameDirector.Instance.InTutorial) presence.Dormant = false;
        }

        void Advance(Stage next)
        {
            if (next <= Current) return;
            Current = next;
            Notify();
        }

        void Notify() => Changed?.Invoke();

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
