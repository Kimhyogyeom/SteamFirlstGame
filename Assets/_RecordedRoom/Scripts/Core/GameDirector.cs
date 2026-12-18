using System.Collections;
using RecordedRoom.Audio;
using RecordedRoom.Gameplay;
using RecordedRoom.Player;
using RecordedRoom.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace RecordedRoom
{
    /// <summary>한 판(의뢰 1건)의 진행: 도입 연출, 유품 수집, 승패, 재시작, 분위기.</summary>
    [RequireComponent(typeof(Hud))]
    public class GameDirector : MonoBehaviour
    {
        public const string LogTag = "[RecordedRoom]";
        enum Phase { Intro, Playing, Won, Lost }

        [Header("소리")]
        [SerializeField] float roomToneVolume = 0.22f;
        [SerializeField] float heartbeatMaxVolume = 0.8f;

        [Header("연출")]
        [SerializeField] float introSeconds = 4.5f;
        [SerializeField] float controlsHintSeconds = 14f;
        [Tooltip("이 거리 안으로 그것이 오면 화면이 일그러지기 시작한다 (m)")]
        [SerializeField] float dreadRange = 6f;

        public static GameDirector Instance { get; private set; }

        Hud hud;
        FirstPersonController player;
        TapeRecorder recorder;
        Interactor interactor;
        Flashlight flashlight;
        EchoVisualizer visualizer;
        DreadEffect dread;
        Presence[] presences;
        AudioSource heartbeat;
        AudioSource oneShot;
        int total;
        int collected;
        float heartbeatCaptionTimer;
        Phase phase;

        public bool AllCollected => collected >= total;

        void Awake()
        {
            Instance = this;
            hud = GetComponent<Hud>();
        }

        void OnEnable() => Loc.Changed += OnLanguageChanged;
        void OnDisable() => Loc.Changed -= OnLanguageChanged;

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        IEnumerator Start()
        {
            player = FindFirstObjectByType<FirstPersonController>();
            recorder = player.GetComponent<TapeRecorder>();
            interactor = player.GetComponent<Interactor>();
            flashlight = player.GetComponent<Flashlight>();
            visualizer = player.GetComponent<EchoVisualizer>();
            dread = FindFirstObjectByType<DreadEffect>();
            presences = FindObjectsByType<Presence>(FindObjectsSortMode.None);
            total = FindObjectsByType<Keepsake>(FindObjectsSortMode.None).Length;

            MakeSource(ProcAudio.RoomTone, true, roomToneVolume).Play();
            heartbeat = MakeSource(ProcAudio.Heartbeat, true, 0f);
            heartbeat.Play();
            oneShot = MakeSource(null, false, 1f);

            LockCursor(true);
            UpdateObjective();
            Debug.Log($"{LogTag} 의뢰 시작: 유품 {total}개, 그것 {presences.Length}");

            // 도입: 검은 화면에 장소 소개 → 서서히 밝아짐
            phase = Phase.Intro;
            player.InputEnabled = false;
            hud.ShowIntro(Loc.T("intro.title"), Loc.T("intro.sub"), introSeconds);
            yield return new WaitForSeconds(introSeconds);
            if (phase != Phase.Intro) yield break;
            phase = Phase.Playing;
            player.InputEnabled = true;
            hud.ShowHint(Loc.T("hint.controls"), controlsHintSeconds);
        }

        void Update()
        {
            var kb = Keyboard.current;
            var mouse = Mouse.current;

            if (kb != null && kb.f2Key.wasPressedThisFrame) Loc.Toggle();

            if (phase == Phase.Won || phase == Phase.Lost)
            {
                if (kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)) Restart();
                return;
            }

            if (kb != null && kb.escapeKey.wasPressedThisFrame) LockCursor(false);
            if (mouse != null && mouse.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked) LockCursor(true);
            if (phase != Phase.Playing) return;

            hud.SetPrompt(interactor.CurrentPrompt);
            hud.UpdateRecorder(recorder);
            UpdateTension();
        }

        void UpdateTension()
        {
            bool hunted = false;
            float closeness = 0f;
            foreach (var p in presences)
            {
                hunted |= p.IsHunting;
                closeness = Mathf.Max(closeness, Mathf.InverseLerp(dreadRange, 1.2f, p.DistanceToPlayer));
            }

            float tension = hunted ? Mathf.Max(0.75f, closeness) : closeness * 0.7f;
            if (dread) dread.SetTarget(tension);
            flashlight.SetInterference(closeness);
            player.Shake = hunted ? 0.6f : closeness * 0.3f;

            float dt = Time.deltaTime;
            heartbeat.volume = Mathf.MoveTowards(heartbeat.volume, hunted ? heartbeatMaxVolume : 0f, dt * 0.8f);
            heartbeatCaptionTimer -= dt;
            if (hunted && heartbeatCaptionTimer <= 0f)
            {
                heartbeatCaptionTimer = 3f;
                CaptionBus.Show("cap.heartbeat", player.transform.position, CaptionStyle.Live);
            }
        }

        public void CollectKeepsake(Keepsake keepsake)
        {
            collected++;
            UpdateObjective();
            hud.ShowHint(AllCollected ? Loc.T("keepsake.all") : string.Format(Loc.T("keepsake.collected"), keepsake.DisplayName), 4f);
        }

        public void OnCaught(Presence presence)
        {
            if (phase != Phase.Playing) return;
            phase = Phase.Lost;
            EndRun();
            StartCoroutine(CaughtSequence(presence.transform.position));
            Debug.Log($"{LogTag} 패배");
        }

        IEnumerator CaughtSequence(Vector3 presencePos)
        {
            // 그것 쪽으로 고개가 돌아가고, 눈앞에 검은 형체가 나타난 뒤 암전
            Vector3 eye = presencePos + Vector3.up * 1.6f;
            Vector3 toward = presencePos - player.transform.position;
            toward.y = 0f;
            Vector3 silhouette = player.transform.position + toward.normalized * 0.75f;
            visualizer.ShowDeathSilhouette(silhouette);
            oneShot.PlayOneShot(ProcAudio.Sting);
            if (dread) dread.SetTarget(1f);
            player.Shake = 1f;

            for (float t = 0f; t < 0.35f; t += Time.deltaTime)
            {
                player.LookToward(eye, t / 0.35f);
                yield return null;
            }
            player.LookToward(eye, 1f);
            yield return new WaitForSeconds(0.5f);
            hud.ShowEnd(Loc.T("end.caught"), Loc.T("end.caught.sub"), 0.25f);
        }

        public void Win()
        {
            if (phase != Phase.Playing) return;
            phase = Phase.Won;
            EndRun();
            if (dread) dread.SetTarget(0f);
            hud.ShowEnd(Loc.T("end.win"), Loc.T("end.win.sub"), 1.5f);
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

        void OnLanguageChanged()
        {
            UpdateObjective();
            if (phase == Phase.Playing) hud.ShowHint(Loc.T("hint.controls"), controlsHintSeconds);
        }

        void UpdateObjective() => hud.SetObjective(string.Format(Loc.T("objective"), collected, total));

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
