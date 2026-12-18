using System;
using System.Collections.Generic;
using UnityEngine;

namespace RecordedRoom
{
    public enum Language { English, Korean }

    /// <summary>
    /// 시제품용 간단 번역표. 기본은 영어, OS가 한국어면 한국어. F2로 전환.
    /// 문구가 많아지면 Unity Localization 패키지로 옮긴다.
    /// </summary>
    public static class Loc
    {
        const string PrefKey = "language";

        static bool initialized;
        static Language current;

        /// <summary>언어가 바뀔 때마다 올라간다. 문자열 캐시 무효화용.</summary>
        public static int Version { get; private set; }

        public static event Action Changed;

        public static Language Current
        {
            get { Init(); return current; }
        }

        public static void Toggle() => Set(Current == Language.English ? Language.Korean : Language.English);

        public static void Set(Language language)
        {
            Init();
            if (current == language) return;
            current = language;
            PlayerPrefs.SetInt(PrefKey, (int)language);
            Version++;
            Changed?.Invoke();
        }

        public static string T(string key)
        {
            if (Table.TryGetValue(key, out var entry)) return Current == Language.Korean ? entry.ko : entry.en;
            Debug.LogWarning($"{GameDirector.LogTag} 번역 키 없음: {key}");
            return key;
        }

        static void Init()
        {
            if (initialized) return;
            initialized = true;
            int saved = PlayerPrefs.GetInt(PrefKey, -1);
            current = saved >= 0 ? (Language)saved
                : Application.systemLanguage == SystemLanguage.Korean ? Language.Korean : Language.English;
        }

        static readonly Dictionary<string, (string en, string ko)> Table = new Dictionary<string, (string en, string ko)>
        {
            ["intro.title"] = ("NIGHT 1 — UNIT 302", "첫째 밤 — 302호"),
            ["intro.sub"] = ("The deceased lived here alone for eleven years.\nRecover what was left behind.",
                             "고인은 이곳에서 11년을 혼자 살았다.\n남겨진 것을 수습하자."),
            ["hint.controls"] = (
                "[WASD] Move   [Shift] Run (stamina)   [Ctrl] Crouch   [F] Flashlight   [E] Pick up   [F2] 한국어\n" +
                "[R] Record   [Q] Play tape — the tape reveals where it has been.\n" +
                "It has no eyes. It goes where it hears sound. Hide in wardrobes and closets.",
                "[WASD] 이동   [Shift] 달리기   [Ctrl] 숙이기   [F] 손전등   [E] 줍기   [F2] English\n" +
                "[R] 녹음   [Q] 테이프 재생 — 테이프를 들으면 그것이 어디 있었는지 알 수 있다.\n" +
                "그것은 눈이 없다. 소리가 난 곳으로 온다. 옷장이나 벽장에 숨을 수 있다."),

            ["objective"] = ("Keepsakes recovered   {0} / {1}", "유품 수습   {0} / {1}"),
            ["keepsake.prompt"] = ("[E] Recover the {0}", "[E] {0} 수습하기"),
            ["keepsake.collected"] = ("Recovered: {0}.", "{0}을(를) 수습했다."),
            ["keepsake.all"] = ("Everything is recovered. Head for the front door.", "모든 유품을 수습했다. 현관으로 나가자."),
            ["item.photoalbum"] = ("old photo album", "낡은 사진첩"),
            ["item.watch"] = ("stopped wristwatch", "멈춘 손목시계"),
            ["item.tape"] = ("unlabeled cassette", "이름 없는 테이프"),

            ["exit.ready"] = ("[E] Leave the apartment", "[E] 집을 나간다"),
            ["exit.locked"] = ("Not finished here yet.", "아직 정리가 끝나지 않았다."),

            ["end.caught"] = ("CAUGHT", "붙잡혔다"),
            ["end.caught.sub"] = ("[Enter] Try again", "[Enter] 다시 시작"),
            ["end.win"] = ("JOB COMPLETE", "정리 완료"),
            ["end.win.sub"] = ("Every keepsake in this home has been recovered.\n[Enter] Play again",
                               "이 집의 유품을 모두 수습했다.\n[Enter] 다시 시작"),

            ["rec.empty"] = ("RECORDER   [R] Record", "녹음기   [R] 녹음 시작"),
            ["rec.idle"] = ("RECORDER   Tape {0:0.0}s   [Q] Play   [R] New recording", "녹음기   테이프 {0:0.0}초   [Q] 재생   [R] 새로 녹음"),
            ["rec.recording"] = ("● REC   {0:00.0} / {1:0}s   [R] Stop", "● 녹음 중   {0:00.0} / {1:0}초   [R] 정지"),
            ["rec.playing"] = ("▶ PLAY   {0:00.0} / {1:00.0}s   [Q] Stop", "▶ 재생 중   {0:00.0} / {1:00.0}초   [Q] 정지"),

            ["cap.tape"] = ("TAPE", "테이프"),
            ["cap.footstep"] = ("[slow footsteps]", "[느린 발소리]"),
            ["cap.heavystep"] = ("[heavy footsteps, running]", "[무거운 발소리, 달려온다]"),
            ["cap.breath"] = ("[breathing]", "[숨소리]"),
            ["cap.whisper"] = ("[whispering]", "[속삭임]"),
            ["cap.knock"] = ("[knocking]", "[노크 소리]"),
            ["cap.rustle"] = ("[rustling]", "[부스럭거림]"),
            ["cap.playerstep"] = ("[your footsteps]", "[내 발소리]"),
            ["cap.nearBreath"] = ("[breathing — very close]", "[숨소리 — 아주 가까이]"),
            ["cap.heartbeat"] = ("[your heartbeat pounds]", "[심장이 세게 뛴다]"),
            ["cap.itsComing"] = ("[IT'S COMING]", "[그것이 온다]"),
            ["cap.somethingThere"] = ("[something is standing there]", "[무언가 서 있다]"),
            ["cap.yourBreath"] = ("[your breathing]", "[내 숨소리]"),
            ["cap.gasp"] = ("[you gasp for air]", "[숨을 몰아쉰다]"),

            ["hide.prompt"] = ("[E] Hide in the {0}", "[E] {0}에 숨기"),
            ["hide.wardrobe"] = ("wardrobe", "옷장"),
            ["hide.closet"] = ("closet", "벽장"),
            ["hide.pantry"] = ("pantry", "찬장"),
            ["hide.hint"] = ("[Space] Hold your breath   [E] Get out\nWhile hiding, it can only find you by your breathing.",
                             "[Space] 숨 참기   [E] 나가기\n숨어 있으면 그것은 숨소리로만 나를 찾는다."),
            ["debug.on"] = ("DEBUG — cursor free  [Ctrl+M]", "디버그 — 마우스 해제  [Ctrl+M]"),
        };
    }
}
