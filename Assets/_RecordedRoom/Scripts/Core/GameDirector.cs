using RecordedRoom.Audio;
using RecordedRoom.Gameplay;
using RecordedRoom.Player;
using RecordedRoom.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace RecordedRoom
{
    /// <summary>한 판(의뢰 1건)의 진행: 유품 수집, 승패, 재시작, 분위기 소리.</summary>
    [RequireComponent(typeof(Hud))]
    public class GameDirector : MonoBehaviour
    {
        public const string LogTag = "[RecordedRoom]";
        enum Phase { Playing, Won, Lost }

        [SerializeField] float roomToneVolume = 0.22f;
        [SerializeField] float heartbeatMaxVolume = 0.8f;
        [SerializeField] float introHintSeconds = 14f;

        public static GameDirector Instance { get; private set; }

        Hud hud;
        FirstPersonController player;
        TapeRecorder recorder;
        Interactor interactor;
        Presence[] presences;
        AudioSource heartbeat;
        AudioSource oneShot;
        int total;
        int collected;
        Phase phase;

        public bool AllCollected => collected >= total;

        void Awake()
        {
            Instance = this;
            hud = GetComponent<Hud>();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Start()
        {
            player = FindFirstObjectByType<FirstPersonController>();
            recorder = player.GetComponent<TapeRecorder>();
            interactor = player.GetComponent<Interactor>();
            presences = FindObjectsByType<Presence>(FindObjectsSortMode.None);
            total = FindObjectsByType<Keepsake>(FindObjectsSortMode.None).Length;

            var tone = MakeSource(ProcAudio.RoomTone, true, roomToneVolume);
            tone.Play();
            heartbeat = MakeSource(ProcAudio.Heartbeat, true, 0f);
            heartbeat.Play();
            oneShot = MakeSource(null, false, 1f);

            LockCursor(true);
            UpdateObjective();
            hud.ShowHint("[WASD] 이동  [Shift] 달리기  [Ctrl] 숙이기  [F] 손전등  [E] 줍기\n" +
                         "[R] 녹음 시작/정지  [Q] 녹음 재생 — 녹음을 들으면 '그것'이 어디 있었는지 알 수 있다.\n" +
                         "그것은 눈이 없다. 소리를 낸 곳으로 온다.", introHintSeconds);
            Debug.Log($"{LogTag} 의뢰 시작: 유품 {total}개, 그것 {presences.Length}");
        }

        void Update()
        {
            var kb = Keyboard.current;
            var mouse = Mouse.current;

            if (phase != Phase.Playing)
            {
                if (kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)) Restart();
                return;
            }

            if (kb != null && kb.escapeKey.wasPressedThisFrame) LockCursor(false);
            if (mouse != null && mouse.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked) LockCursor(true);

            hud.SetPrompt(interactor.CurrentPrompt);
            hud.UpdateRecorder(recorder);

            bool hunted = false;
            foreach (var p in presences) hunted |= p.IsHunting;
            heartbeat.volume = Mathf.MoveTowards(heartbeat.volume, hunted ? heartbeatMaxVolume : 0f, Time.deltaTime * 0.8f);
        }

        public void CollectKeepsake(Keepsake keepsake)
        {
            collected++;
            UpdateObjective();
            hud.ShowHint(AllCollected ? "모든 유품을 수습했다. 현관으로 나가자." : $"{keepsake.DisplayName}을(를) 수습했다.", 4f);
        }

        public void OnCaught()
        {
            if (phase != Phase.Playing) return;
            phase = Phase.Lost;
            EndRun();
            oneShot.PlayOneShot(ProcAudio.Sting);
            hud.ShowEnd("붙잡혔다", "[Enter] 다시 시작", 6f);
            Debug.Log($"{LogTag} 패배");
        }

        public void Win()
        {
            if (phase != Phase.Playing) return;
            phase = Phase.Won;
            EndRun();
            hud.ShowEnd("정리 완료", "이 집의 유품을 모두 수습했다.\n[Enter] 다시 시작", 1.5f);
            Debug.Log($"{LogTag} 승리");
        }

        void EndRun()
        {
            player.InputEnabled = false;
            recorder.StopAll();
            recorder.enabled = false;
            foreach (var p in presences) p.Freeze();
            heartbeat.Stop();
            hud.SetPrompt(null);
        }

        void UpdateObjective() => hud.SetObjective($"유품 수습  {collected} / {total}");

        static void Restart() => SceneManager.LoadScene(SceneManager.GetActiveScene().name);

        static void LockCursor(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        AudioSource MakeSource(AudioClip clip, bool loop, float volume)
        {
            var src = gameObject.AddComponent<AudioSource>();
            src.clip = clip;
            src.loop = loop;
            src.volume = volume;
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            return src;
        }
    }
}
