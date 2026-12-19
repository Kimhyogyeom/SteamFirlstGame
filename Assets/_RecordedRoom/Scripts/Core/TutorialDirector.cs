using System;
using System.Collections;
using RecordedRoom.Gameplay;
using RecordedRoom.Player;
using RecordedRoom.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RecordedRoom
{
    /// <summary>
    /// 처음 하는 사람을 위한 따라 하기 튜토리얼. 한 번에 한 가지씩 시키고, 해내면 다음으로 넘어간다.
    /// 튜토리얼 동안 그것은 공격하지 않는다(Dormant). 한 번 끝내면 다시 나오지 않는다. Tab으로 건너뛰기.
    /// </summary>
    public class TutorialDirector : MonoBehaviour
    {
        const string DoneKey = "tutorialDone";

        [SerializeField] float moveDistance = 2f;
        [SerializeField] float stepPause = 0.7f;
        [SerializeField] float infoSeconds = 8f;

        Hud hud;
        FirstPersonController player;
        TapeRecorder recorder;
        Flashlight flashlight;
        Presence[] presences;
        string currentKey;
        bool recorderOnly;
        bool[] wasDormant;

        /// <summary>녹음이 돌아가는 중. 테이프에 담길 기척을 낼 때다.</summary>
        public static event Action Listening;

        public static bool IsDone => PlayerPrefs.GetInt(DoneKey, 0) == 1;
        public bool Running { get; private set; }

        void Awake() => hud = GetComponent<Hud>();
        void OnEnable() => Loc.Changed += Refresh;
        void OnDisable() => Loc.Changed -= Refresh;

        /// <param name="onlyRecorder">챕터처럼 이동을 이미 익힌 뒤라면 녹음기 사용법만 가르친다.</param>
        public void Begin(FirstPersonController p, TapeRecorder r, Flashlight f, Presence[] ps, bool onlyRecorder = false)
        {
            recorderOnly = onlyRecorder;
            player = p;
            recorder = r;
            flashlight = f;
            presences = ps;
            StartCoroutine(Run());
        }

        /// <summary>Esc 메뉴에서 [T]: 튜토리얼을 처음부터 다시 보여준다.</summary>
        public void Replay()
        {
            if (!player || !recorder.Owned) return;
            if (Running) SetDormant(false);
            StopAllCoroutines();
            StartCoroutine(Run());
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (Running && kb != null && kb.tabKey.wasPressedThisFrame)
            {
                StopAllCoroutines();
                Finish();
            }
        }

        IEnumerator Run()
        {
            Running = true;
            SetDormant(true);

            if (!recorderOnly)
            {
                Vector3 start = player.transform.position;
                yield return Step("tut.move", () => (player.transform.position - start).sqrMagnitude > moveDistance * moveDistance);

                bool lightWas = flashlight.IsOn;
                yield return Step("tut.flashlight", () => flashlight.IsOn != lightWas);
            }

            yield return Step(recorderOnly ? "tut.record.ch1" : "tut.record", () => recorder.CurrentMode == TapeRecorder.Mode.Recording);

            // 녹음에 반드시 무언가 담기도록 그것이 기척을 낸다
            if (recorderOnly)
            {
                Show("tut.listen");
                Listening?.Invoke();
                for (float t = 0f; t < 4f && recorder.CurrentMode == TapeRecorder.Mode.Recording; t += Time.deltaTime) yield return null;
            }
            else
            {
                Show("tut.stop");
                yield return new WaitForSeconds(1.2f);
                foreach (var p in presences) p.EmitTell();
            }
            yield return Step("tut.stop", () => recorder.CurrentMode != TapeRecorder.Mode.Recording && recorder.HasTape);

            yield return Step("tut.play", () => recorder.CurrentMode == TapeRecorder.Mode.Playing);
            yield return Step("tut.watch", () => recorder.CurrentMode != TapeRecorder.Mode.Playing);

            if (recorderOnly)
            {
                Show("tut.uses");
                yield return new WaitForSeconds(infoSeconds);
                Finish(); // 숨기·소음은 뭉이가 깨어날 때 알려준다
                yield break;
            }

            Show("tut.noise");
            yield return new WaitForSeconds(infoSeconds);
            Show("tut.hide");
            yield return new WaitForSeconds(infoSeconds);

            Finish();
        }

        IEnumerator Step(string key, Func<bool> done)
        {
            Show(key);
            while (!done()) yield return null;
            hud.PulseTutorial();
            yield return new WaitForSeconds(stepPause);
        }

        void Show(string key)
        {
            currentKey = key;
            hud.SetTutorial(Loc.T(key), Loc.T("tut.skip"));
        }

        void Refresh()
        {
            if (Running && currentKey != null) hud.SetTutorial(Loc.T(currentKey), Loc.T("tut.skip"));
        }

        void Finish()
        {
            Running = false;
            currentKey = null;
            SetDormant(false);
            PlayerPrefs.SetInt(DoneKey, 1);
            hud.SetTutorial(null, null);
            var chapter = Chapter.ChapterObjectives.Instance;
            if (!chapter) hud.ShowHint(Loc.T("tut.go"), 8f);
            else if (!chapter.Quiet) hud.ShowHint(chapter.Text, 8f);
        }

        // 가르치는 동안만 재우고, 끝나면 원래 상태로 되돌린다
        void SetDormant(bool dormant)
        {
            if (dormant) wasDormant = System.Array.ConvertAll(presences, p => p.Dormant);
            for (int i = 0; i < presences.Length; i++) presences[i].Dormant = dormant || wasDormant[i];
        }

#if UNITY_EDITOR
        [UnityEditor.MenuItem("RecordedRoom/Reset Tutorial")]
        static void ResetTutorial()
        {
            PlayerPrefs.DeleteKey(DoneKey);
            Debug.Log($"{GameDirector.LogTag} 튜토리얼 초기화: 다음 플레이에서 다시 나온다");
        }
#endif
    }
}
