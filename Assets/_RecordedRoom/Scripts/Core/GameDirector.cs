using System.Collections;
using RecordedRoom.Audio;
using RecordedRoom.Chapter;
using RecordedRoom.Gameplay;
using RecordedRoom.Player;
using RecordedRoom.UI;
using RecordedRoom.World;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace RecordedRoom
{
    /// <summary>한 판(의뢰 1건)의 진행: 도입 연출, 유품 수집, 긴장감, 승패, 재시작, 디버그.</summary>
    [RequireComponent(typeof(Hud), typeof(ScareDirector), typeof(TutorialDirector))]
    public class GameDirector : MonoBehaviour
    {
        public const string LogTag = "[RecordedRoom]";
        enum Phase { Intro, Playing, Won, Lost }

        [Header("소리")]
        [SerializeField] float roomToneVolume = 0.22f;
        [SerializeField] float heartbeatMaxVolume = 0.8f;
        [SerializeField] float chaseMusicVolume = 0.5f;
        [Tooltip("여러 소리가 겹칠 때 깨지지 않도록 남겨 두는 여유")]
        [SerializeField] float masterVolume = 0.75f;

        [Header("연출")]
        [SerializeField] float introSeconds = 4.5f;
        [SerializeField] float controlsHintSeconds = 14f;
        [Tooltip("이 거리 안으로 그것이 오면 화면이 일그러지기 시작한다 (m)")]
        [SerializeField] float dreadRange = 6f;
        [Tooltip("이 개수째 유품을 주우면 등 뒤에 무언가가 선다")]
        [SerializeField] int behindScareOnKeepsake = 2;

        public static GameDirector Instance { get; private set; }

        Hud hud;
        ScareDirector scares;
        ChapterObjectives objectives;
        FieldMap map;
        ApartmentGenerator generator;
        TutorialDirector tutorial;
        FirstPersonController player;
        TapeRecorder recorder;
        Interactor interactor;
        Flashlight flashlight;
        BreathControl breath;
        DreadEffect dread;
        Presence[] presences;
        AudioSource heartbeat;
        AudioSource chaseMusic;
        int night = 1;
        int total;
        int collected;
        float heartbeatCaptionTimer;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        float debugTextTimer;
#endif
        bool wasHidden;
        bool debugCursor;
        bool paused;
        bool readingNote;
        int noteFrame;
        Phase phase;

        public bool AllCollected => objectives ? objectives.ExitUnlocked : collected >= total;
        public ScareDirector Scares => scares;
        public bool IsPlaying => phase == Phase.Playing && !paused;

        /// <summary>그것이 깨어 있어 놀래킴을 섞어도 되는지.</summary>
        public bool MonsterAwake => !InTutorial && (!objectives || objectives.MonsterAwake);
        public bool InTutorial => tutorial.Running;
        /// <summary>정해진 추격 사건 중. 심장 소리·음악·화면 떨림을 켠다.</summary>
        public bool ScriptedHunt { get; set; }
        public bool AnyHunting { get; private set; }
        public float NearestPresenceDistance { get; private set; } = float.MaxValue;

        void Awake()
        {
            Instance = this;
            hud = GetComponent<Hud>();
            scares = GetComponent<ScareDirector>();
            tutorial = GetComponent<TutorialDirector>();
        }

        void OnEnable() => Loc.Changed += OnLanguageChanged;
        void OnDisable() => Loc.Changed -= OnLanguageChanged;

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            Time.timeScale = 1f;
            AudioListener.pause = false;
        }

        IEnumerator Start()
        {
            player = FindFirstObjectByType<FirstPersonController>();
            recorder = player.GetComponent<TapeRecorder>();
            interactor = player.GetComponent<Interactor>();
            flashlight = player.GetComponent<Flashlight>();
            breath = player.GetComponent<BreathControl>();
            dread = FindFirstObjectByType<DreadEffect>();
            presences = FindObjectsByType<Presence>(FindObjectsSortMode.None);
            total = FindObjectsByType<Keepsake>(FindObjectsSortMode.None).Length;
            generator = FindFirstObjectByType<ApartmentGenerator>();
            objectives = FindFirstObjectByType<ChapterObjectives>();
            if (objectives)
            {
                objectives.Changed += OnObjectiveChanged;
                map = hud.CreateMap(player.transform, FloorPlan.Instance);
            }
            int unit = 302;
            if (generator)
            {
                night = generator.Night;
                unit = generator.UnitNumber;
            }
            foreach (var p in presences) p.ApplyNight(night);

            MakeSource(ProcAudio.RoomTone, true, roomToneVolume).Play();
            AudioListener.volume = masterVolume;
            heartbeat = MakeSource(ProcAudio.Heartbeat, true, 0f);
            heartbeat.Play();
            chaseMusic = MakeSource(ProcAudio.ChaseLoop, true, 0f);
            chaseMusic.Play();
            gameObject.AddComponent<DistantNoises>();

            LockCursor(true);
            UpdateObjective();
            Debug.Log($"{LogTag} 의뢰 시작: 유품 {total}개, 그것 {presences.Length}");

            // 도입: 검은 화면에 장소 소개 → 서서히 밝아짐
            phase = Phase.Intro;
            player.InputEnabled = false;
            if (generator) hud.ShowIntro(generator.IntroTitle, generator.IntroSub, introSeconds);
            else hud.ShowIntro(string.Format(Loc.T("intro.title"), night, unit), Loc.T("intro.sub.1"), introSeconds);
            yield return new WaitForSeconds(introSeconds);
            if (phase != Phase.Intro) yield break;
            phase = Phase.Playing;
            player.InputEnabled = true;
            if (objectives)
            {
                hud.ShowHint(objectives.PowerOn ? objectives.Text : Loc.T("ch1.basics"), 10f);
                if (objectives.PowerOn || TutorialDirector.IsDone) yield break;
                // 처음 하는 사람: 왜 왔는지부터. 검은 화면에서 의뢰서를 읽고, 접으면 로비가 보인다
                yield return new WaitForSeconds(0.1f);
                ReadNote(Loc.T("note.job"));
            }
            else if (TutorialDirector.IsDone) hud.ShowHint(Loc.T("tut.go"), controlsHintSeconds);
            else tutorial.Begin(player, recorder, flashlight, presences);
        }

        void Update()
        {
            var kb = Keyboard.current;
            var mouse = Mouse.current;

            if (kb != null && kb.f2Key.wasPressedThisFrame) Loc.Toggle();
            UpdateDebug(kb);

            if (phase == Phase.Won || phase == Phase.Lost)
            {
                if (kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)) Restart();
                return;
            }

            if (readingNote)
            {
                if (kb != null && Time.frameCount != noteFrame && (kb.eKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame))
                    StartCoroutine(CloseNote());
                return;
            }
            if (phase == Phase.Playing && kb != null && kb.escapeKey.wasPressedThisFrame) SetPaused(!paused);
            if (paused)
            {
                if (kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)) Restart();
                if (kb != null && kb.tKey.wasPressedThisFrame)
                {
                    SetPaused(false);
                    tutorial.Replay();
                }
                return;
            }
            if (!debugCursor && mouse != null && mouse.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked) LockCursor(true);
            if (phase != Phase.Playing) return;

            hud.SetPrompt(interactor.CurrentPrompt);
            hud.UpdateRecorder(recorder);
            hud.ShowObjective(!InTutorial && !objectives);
            if (map) map.Show(!InTutorial && !player.IsHidden && kb != null && kb.tabKey.isPressed);
            hud.SetStamina(player.Stamina01);
            hud.SetHiding(player.IsHidden, breath.Breath01, breath.Holding);
            if (player.IsHidden && !wasHidden) hud.ShowHint(Loc.T("hide.hint"), 6f);
            wasHidden = player.IsHidden;
            UpdateTension();
        }

        // ---------- 디버그 (에디터·개발 빌드 전용) ----------

        void UpdateDebug(Keyboard kb)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (kb != null && kb.ctrlKey.isPressed && kb.mKey.wasPressedThisFrame)
            {
                debugCursor = !debugCursor;
                LockCursor(!debugCursor);
                if (!debugCursor) hud.SetDebugText(null);
            }
            if (!debugCursor) return;
            debugTextTimer -= Time.unscaledDeltaTime;
            if (debugTextTimer > 0f) return;
            debugTextTimer = 0.25f;
            var sb = new System.Text.StringBuilder(Loc.T("debug.on"));
            foreach (var p in presences)
                sb.Append('\n').Append(p.name).Append(": ").Append(p.DebugState).Append("  ").Append(p.DistanceToPlayer.ToString("0.0")).Append('m');
            sb.Append("\nPhase: ").Append(phase).Append("  Hidden: ").Append(player.IsHidden);
            hud.SetDebugText(sb.ToString());
#endif
        }

        // ---------- 긴장감 ----------

        void UpdateTension()
        {
            bool hunted = false;
            float nearest = float.MaxValue;
            foreach (var p in presences)
            {
                if (p.Dormant) continue;
                hunted |= p.IsHunting;
                nearest = Mathf.Min(nearest, p.DistanceToPlayer);
            }
            hunted |= ScriptedHunt;
            AnyHunting = hunted;
            NearestPresenceDistance = nearest;
            // 튜토리얼 동안 그것은 공격하지 않으므로 긴장 연출도 끈다
            if (InTutorial) nearest = float.MaxValue;

            float closeness = Mathf.InverseLerp(dreadRange, 1.2f, nearest);
            float tension = hunted ? Mathf.Max(0.75f, closeness) : closeness * 0.7f;
            if (dread) dread.SetTarget(tension);
            flashlight.SetInterference(closeness);
            player.Shake = hunted ? 0.6f : closeness * 0.3f;

            float dt = Time.deltaTime;
            heartbeat.volume = Mathf.MoveTowards(heartbeat.volume, hunted || closeness > 0.5f ? heartbeatMaxVolume : 0f, dt * 0.8f);
            chaseMusic.volume = Mathf.MoveTowards(chaseMusic.volume, hunted ? chaseMusicVolume : 0f, dt * (hunted ? 2f : 0.25f));
            heartbeatCaptionTimer -= dt;
            if ((hunted || closeness > 0.5f) && heartbeatCaptionTimer <= 0f)
            {
                heartbeatCaptionTimer = 3f;
                CaptionBus.Show("cap.heartbeat", player.transform.position, CaptionStyle.Live);
            }
        }

        /// <summary>챕터: 녹음기를 처음 쓰는 사람에게 사용법을 알려준다.</summary>
        public void BeginRecorderTutorial()
        {
            if (!TutorialDirector.IsDone) tutorial.Begin(player, recorder, flashlight, presences, true);
        }

        public void Hint(string key, float seconds) => hud.ShowHint(Loc.T(key), seconds);

        public void ClearHint() => hud.ShowHint(string.Empty, 0f);

        /// <summary>챕터: 첫 추격이 끝난 뒤에야 제목을 띄운다.</summary>
        public void ShowTitle() => hud.ShowTitleCard(Loc.T("ch1.title"), 4.5f);

        /// <summary>화면을 검게 덮거나 걷는다.</summary>
        public void Blackout(bool on, float seconds) => hud.SetBlack(on, seconds);

        public void RemindObjective()
        {
            if (phase == Phase.Playing && objectives) hud.ShowHint(objectives.Text, 8f);
        }

        /// <summary>챕터: 뭉이가 깨어났을 때 살아남는 법을 알려준다.</summary>
        public void OnMonsterAwake()
        {
            scares.Jolt(0.5f, true);
            hud.ShowHint(Loc.T("ch1.awake"), 10f);
        }

        // ---------- 쪽지 ----------

        public void ReadNote(string text)
        {
            readingNote = true;
            noteFrame = Time.frameCount;
            Time.timeScale = 0f;
            player.InputEnabled = false;
            hud.SetPrompt(null);
            hud.ShowNote(text, Loc.T("note.close"));
        }

        IEnumerator CloseNote()
        {
            hud.ShowNote(null, null);
            yield return null; // 닫는 E 입력으로 바로 다시 열리지 않게 한다
            readingNote = false;
            Time.timeScale = 1f;
            player.InputEnabled = true;
        }

        /// <summary>챕터: 마스터 테이프를 집어 추격전이 시작될 때.</summary>
        public void OnChaseStarted()
        {
            scares.Jolt(1f, true);
            foreach (var p in presences) CaptionBus.Show("cap.itsComing", p.transform.position, CaptionStyle.Live);
        }

        void OnObjectiveChanged()
        {
            UpdateObjective();
            if (!InTutorial && !objectives.Quiet) RemindObjective();
        }

        public void OnHuntStarted(Presence presence)
        {
            if (phase != Phase.Playing) return;
            scares.Jolt(1f);
            scares.KillLightsNear(presence.transform.position, 9f, 1.6f);
            CaptionBus.Show("cap.itsComing", presence.transform.position, CaptionStyle.Live);
        }

        // ---------- 진행 ----------

        public void CollectKeepsake(Keepsake keepsake)
        {
            collected++;
            UpdateObjective();
            hud.ShowHint(AllCollected ? Loc.T("keepsake.all") : string.Format(Loc.T("keepsake.collected"), keepsake.DisplayName), 4f);
            if (collected == behindScareOnKeepsake) scares.ScheduleBehind(1.5f);
        }

        public void OnCaught(Presence presence) => OnCaught(presence.transform.position, presence.RevealAt);

        /// <summary>from에 있던 것에게 잡혔다. reveal(자리, 바라볼 곳)로 눈앞에 세운다.</summary>
        public void OnCaught(Vector3 from, System.Action<Vector3, Vector3> reveal)
        {
            if (phase != Phase.Playing) return;
            phase = Phase.Lost;
            EndRun();
            StartCoroutine(CaughtSequence(from, reveal));
            Debug.Log($"{LogTag} 패배");
        }

        IEnumerator CaughtSequence(Vector3 from, System.Action<Vector3, Vector3> reveal)
        {
            if (player.IsHidden) player.ExitHiding();

            // 그것이 눈앞에 나타나고, 고개가 그쪽으로 꺾인 뒤 암전
            Vector3 toward = from - player.transform.position;
            toward.y = 0f;
            if (toward.sqrMagnitude < 0.01f) toward = player.transform.forward;
            Vector3 spot = player.transform.position + toward.normalized * 0.8f;
            reveal(spot, player.transform.position);
            scares.Jolt(1f, true);
            if (dread) dread.SetTarget(1f);
            player.Shake = 1f;

            Vector3 face = spot + Vector3.up * 1.6f;
            scares.LightFace(face, 1.2f);
            for (float t = 0f; t < 0.3f; t += Time.deltaTime)
            {
                player.LookToward(face, t / 0.3f);
                yield return null;
            }
            player.LookToward(face, 1f);
            yield return new WaitForSeconds(0.6f);
            hud.ShowEnd(Loc.T("end.caught"), Loc.T(objectives ? "end.caught.checkpoint" : "end.caught.sub"), 0.2f);
        }

        public void Win()
        {
            if (phase != Phase.Playing) return;
            phase = Phase.Won;
            EndRun();
            if (dread) dread.SetTarget(0f);
            if (objectives)
            {
                objectives.Complete();
                hud.ShowEnd(Loc.T("end.ch1"), Loc.T("end.ch1.sub"), 1.5f);
            }
            else
            {
                bool last = night >= NightProgress.MaxNight;
                if (last) NightProgress.Reset(); else NightProgress.Advance();
                hud.ShowEnd(Loc.T("end.win"), Loc.T(last ? "end.final.sub" : "end.win.sub"), 1.5f);
            }
            Debug.Log($"{LogTag} 승리");
        }

        void EndRun()
        {
            tutorial.StopAllCoroutines();
            player.InputEnabled = false;
            recorder.StopAll();
            recorder.enabled = false;
            foreach (var p in presences) p.Freeze();
            heartbeat.Stop();
            chaseMusic.Stop();
            hud.SetPrompt(null);
            hud.SetHiding(false, 1f, false);
            hud.SetStamina(1f);
        }

        // Esc: 시간을 멈추고 조작법을 보여준다
        void SetPaused(bool value)
        {
            paused = value;
            Time.timeScale = value ? 0f : 1f;
            AudioListener.pause = value;
            player.InputEnabled = !value;
            LockCursor(!value && !debugCursor);
            ShowPausePanel();
        }

        void ShowPausePanel()
        {
            if (paused) hud.ShowPause(Loc.T("pause.title"), objectives ? string.Format(Loc.T("pause.body.ch1"), objectives.Text) : Loc.T("pause.body"), Loc.T("pause.footer"));
            else hud.ShowPause(null, null, null);
        }

        void OnLanguageChanged()
        {
            UpdateObjective();
            if (paused) ShowPausePanel();
            else if (phase == Phase.Playing && !InTutorial && !objectives) hud.ShowHint(Loc.T("tut.go"), controlsHintSeconds);
        }

        void UpdateObjective() => hud.SetObjective(objectives ? objectives.Text : string.Format(Loc.T("objective"), collected, total));

        static void Restart()
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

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
