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
            ["intro.title"] = ("NIGHT {0} — UNIT {1}", "{0}번째 밤 — {1}호"),
            ["intro.sub.1"] = ("The deceased lived here alone for eleven years.\nRecover what was left behind.",
                               "고인은 이곳에서 11년을 혼자 살았다.\n남겨진 것을 수습하자."),
            ["intro.sub.2"] = ("Neighbours said the radio played every night. Nobody lived there.\nRecover what was left behind.",
                               "이웃들은 밤마다 라디오 소리가 났다고 했다. 그 집엔 아무도 살지 않았다.\n남겨진 것을 수습하자."),
            ["intro.sub.3"] = ("The family moved out in a single night and never came back.\nRecover what was left behind.",
                               "가족은 하룻밤 만에 이사를 갔고, 다시 돌아오지 않았다.\n남겨진 것을 수습하자."),
            ["intro.sub.4"] = ("Every tenant of this unit left a cassette behind.\nRecover what was left behind.",
                               "이 집의 세입자들은 모두 카세트테이프를 남기고 떠났다.\n남겨진 것을 수습하자."),
            ["intro.sub.5"] = ("The last job. The address is the one on every tape.\nRecover what was left behind.",
                               "마지막 의뢰. 주소는 모든 테이프에 적혀 있던 그 집이다.\n남겨진 것을 수습하자."),

            ["objective"] = ("Keepsakes recovered   {0} / {1}", "유품 수습   {0} / {1}"),
            ["keepsake.prompt"] = ("[E] Recover the {0}", "[E] {0} 수습하기"),
            ["keepsake.collected"] = ("Recovered: {0}.", "{0}을(를) 수습했다."),
            ["keepsake.all"] = ("Everything is recovered. Head for the front door.", "모든 유품을 수습했다. 현관으로 나가자."),
            ["item.photo"] = ("framed family photo", "가족사진 액자"),
            ["item.diary"] = ("handwritten notebook", "손으로 쓴 공책"),
            ["item.clock"] = ("mantel clock", "탁상시계"),
            ["item.watch"] = ("stopped pocket watch", "멈춘 회중시계"),
            ["item.tape"] = ("old cassette player", "낡은 카세트 플레이어"),

            ["exit.ready"] = ("[E] Leave the apartment", "[E] 집을 나간다"),
            ["exit.locked"] = ("Not finished here yet.", "아직 정리가 끝나지 않았다."),

            ["end.caught"] = ("CAUGHT", "붙잡혔다"),
            ["end.caught.sub"] = ("[Enter] Try again", "[Enter] 다시 시작"),
            ["end.win"] = ("JOB COMPLETE", "정리 완료"),
            ["end.win.sub"] = ("Every keepsake in this home has been recovered.\n[Enter] Next night",
                               "이 집의 유품을 모두 수습했다.\n[Enter] 다음 밤으로"),
            ["end.final.sub"] = ("You survived every night. Thank you for playing this prototype.\n[Enter] Play again",
                                 "모든 밤을 버텨냈다. 시제품을 플레이해 주셔서 감사합니다.\n[Enter] 다시 시작"),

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
            ["cap.panting"] = ("[you are out of breath]", "[숨이 턱까지 찬다]"),
            ["cap.gasp"] = ("[you gasp for air]", "[숨을 몰아쉰다]"),

            ["hide.prompt"] = ("[E] Hide in the {0}", "[E] {0}에 숨기"),
            ["hide.wardrobe"] = ("wardrobe", "옷장"),
            ["hide.closet"] = ("closet", "벽장"),
            ["hide.pantry"] = ("pantry", "찬장"),
            ["hide.hint"] = ("[Space] Hold your breath   [E] Get out\nWhile hiding, it can only find you by your breathing.",
                             "[Space] 숨 참기   [E] 나가기\n숨어 있으면 그것은 숨소리로만 나를 찾는다."),
            ["tut.skip"] = ("[Tab] Skip tutorial", "[Tab] 튜토리얼 건너뛰기"),
            ["tut.move"] = ("Move with [W] [A] [S] [D]. Look around with the mouse.",
                            "[W] [A] [S] [D]로 움직이고, 마우스로 주위를 둘러보세요."),
            ["tut.flashlight"] = ("Press [F] to switch your flashlight.", "[F]를 눌러 손전등을 켜고 꺼 보세요."),
            ["tut.record"] = ("Something lives in this apartment. You can't see it — but your recorder can hear it.\nPress [R] to start recording.",
                              "이 집에는 '그것'이 있습니다. 눈에 보이지 않지만 녹음기에는 소리가 담깁니다.\n[R]을 눌러 녹음을 시작하세요."),
            ["tut.stop"] = ("Recording... wait a few seconds, then press [R] again to stop.",
                            "녹음 중... 몇 초 기다린 뒤 [R]을 한 번 더 눌러 멈추세요."),
            ["tut.play"] = ("Press [Q] to play the tape back.", "[Q]를 눌러 녹음을 재생하세요."),
            ["tut.watch"] = ("Watch the room. Glowing footprints and ripples appear where IT was while you recorded.\nCaptions show the direction:  ▲ ahead   ◀ ▶ sides   ▼ behind",
                             "주위를 잘 보세요. 녹음하는 동안 '그것'이 있던 자리에 빛나는 발자국과 파동이 나타납니다.\n아래 자막은 소리가 난 방향을 알려줍니다:  ▲ 앞   ◀ ▶ 옆   ▼ 뒤"),
            ["tut.noise"] = ("IT has no eyes — it hunts by sound.\n[Shift] Running is loud.   [Ctrl] Crouch-walking is almost silent.   Playing the tape makes noise too.",
                             "'그것'은 눈이 없고 소리로 사냥합니다.\n[Shift] 달리기는 시끄럽고, [Ctrl] 숙여 걸으면 거의 소리가 안 납니다. 녹음 재생 소리도 들립니다."),
            ["tut.hide"] = ("If IT chases you, hide in a wardrobe or closet with [E].\nWhile hiding, hold [Space] to hold your breath when it comes close.",
                            "쫓기면 옷장이나 벽장에 [E]로 숨으세요.\n숨어 있을 때 그것이 가까이 오면 [Space]를 눌러 숨을 참으세요."),
            ["tut.go"] = ("Find the 3 keepsakes and recover them with [E], then leave through the front door.     [Esc] Controls",
                          "유품 3개를 찾아 [E]로 수습한 뒤 현관으로 나가세요.     [Esc] 조작법"),

            ["pause.title"] = ("PAUSED", "일시정지"),
            ["pause.body"] = (
                "[W] [A] [S] [D]    Move\n[Mouse]    Look\n[Shift]    Run — loud, uses stamina\n[Ctrl]    Crouch — quiet\n[Right mouse]    Look back while running\n[F]    Flashlight\n" +
                "[E]    Pick up  /  Hide  /  Get out\n[R]    Record (start / stop)\n[Q]    Play the tape\n[Space]    Hold your breath (while hiding)\n[F2]    한국어\n\n" +
                "GOAL — Recover every keepsake, then leave through the front door.\n" +
                "IT is invisible and blind. It comes to sounds. Record, then play the tape to see where it has been.",
                "[W] [A] [S] [D]    이동\n[마우스]    둘러보기\n[Shift]    달리기 — 시끄러움, 체력 소모\n[Ctrl]    숙이기 — 조용함\n[마우스 오른쪽]    달리며 뒤돌아보기\n[F]    손전등\n" +
                "[E]    줍기  /  숨기  /  나가기\n[R]    녹음 (시작 / 정지)\n[Q]    녹음 재생\n[Space]    숨 참기 (숨어 있을 때)\n[F2]    English\n\n" +
                "목표 — 유품을 모두 수습하고 현관으로 나가기.\n" +
                "'그것'은 보이지 않고 눈도 없다. 소리가 난 곳으로 온다. 녹음한 뒤 재생하면 그것이 있던 곳이 보인다."),
            ["pause.footer"] = ("[Esc] Resume        [T] Show the tutorial again        [Enter] Restart", "[Esc] 계속하기        [T] 튜토리얼 다시 보기        [Enter] 처음부터"),
            // ---------- 챕터 1 「방송 종료」 ----------
            ["ch1.title"] = ("CHAPTER 1 — SIGN-OFF", "챕터 1 — 방송 종료"),
            ["ch1.sub"] = ("Sunflower Kids Broadcasting went off the air in a single night in 1999.\nTonight, someone has to bring back its master tape.",
                           "1999년, 해바라기 어린이 방송국은 하룻밤 사이에 방송을 멈췄다.\n오늘 밤, 누군가는 그 마스터 테이프를 가져와야 한다."),
            ["obj.FindRecorder"] = ("Find the security office. Something in there is still recording.", "경비실을 찾아라. 그곳에서 무언가 아직 녹음 중이다."),
            ["obj.FindFuses"] = ("The power is dead. Find fuses for the fuse box   {0} / {1}", "전기가 끊겼다. 두꺼비집에 꽂을 퓨즈를 찾아라   {0} / {1}"),
            ["obj.InsertFuses"] = ("Put the fuses into the fuse box in the hallway.", "복도의 두꺼비집에 퓨즈를 꽂아라."),
            ["obj.RecordPassword"] = ("The control room is voice-locked. A speaker in the sound room repeats the password — record it up close.",
                                      "조정실 문은 음성 잠금이다. 음향실 스피커가 암호를 반복한다 — 가까이에서 녹음하라."),
            ["obj.PlayPassword"] = ("Play the recording next to the control room lock.", "조정실 잠금 장치 옆에서 녹음을 재생하라."),
            ["obj.TakeTape"] = ("Take the master tape.", "마스터 테이프를 챙겨라."),
            ["obj.Escape"] = ("RUN. Get out through the front door!", "달려라. 현관으로 빠져나가라!"),

            ["pickup.prompt"] = ("[E] Take the {0}", "[E] {0} 챙기기"),
            ["pickup.recorder"] = ("tape recorder", "녹음기"),
            ["pickup.fuse"] = ("fuse", "퓨즈"),
            ["pickup.mastertape"] = ("master tape", "마스터 테이프"),
            ["fusebox.missing"] = ("Fuse box — fuses {0} / {1}", "두꺼비집 — 퓨즈 {0} / {1}"),
            ["fusebox.insert"] = ("[E] Insert the fuses", "[E] 퓨즈 꽂기"),
            ["fusebox.done"] = ("The power is back on.", "전기가 들어왔다."),
            ["voicelock.nopower"] = ("Voice lock — no power", "음성 잠금 — 전원 없음"),
            ["voicelock.ready"] = ("Voice lock — play the password here", "음성 잠금 — 여기서 암호를 재생하라"),
            ["deck.ready"] = ("[E] Play your tape on this speaker — it will draw Mungi here", "[E] 이 스피커로 테이프 틀기 — 뭉이를 이곳으로 끌어들인다"),
            ["deck.empty"] = ("Speaker — record something first", "스피커 — 먼저 무언가를 녹음하라"),
            ["deck.playing"] = ("The speaker is blaring...", "스피커가 쩌렁쩌렁 울린다..."),

            ["cap.voice"] = ("[speaker: \"Sing along with Mungi!\" — a music-box tune]", "[스피커: \"뭉이랑 같이 노래해요!\" — 오르골 멜로디]"),
            ["cap.lockBeep"] = ("[the lock beeps: \"Say the password.\"]", "[잠금 장치: \"암호를 말씀하세요.\"]"),
            ["cap.lockDead"] = ("[the lock is dead]", "[잠금 장치는 꺼져 있다]"),
            ["cap.unlocked"] = ("[the lock clicks open]", "[철컥 — 잠금이 풀렸다]"),
            ["cap.speaker"] = ("[the speaker blares your tape]", "[스피커에서 테이프 소리가 쩌렁쩌렁 울린다]"),
            ["cap.powerOn"] = ("[the power hums back on... and something laughs]", "[윙 — 전기가 돌아왔다... 어디선가 웃음소리]"),
            ["end.caught.checkpoint"] = ("[Enter] Try again from the last checkpoint", "[Enter] 마지막 체크포인트부터 다시"),
            ["end.ch1"] = ("CHAPTER 1 COMPLETE", "챕터 1 완료"),
            ["end.ch1.sub"] = ("You got out with the master tape.\nBut Mungi heard your voice. Mungi remembers voices.\n[Enter] Play again",
                               "마스터 테이프를 들고 빠져나왔다.\n하지만 뭉이는 당신의 목소리를 들었다. 뭉이는 목소리를 기억한다.\n[Enter] 다시 하기"),

            ["debug.on"] = ("DEBUG — cursor free  [Ctrl+M]", "디버그 — 마우스 해제  [Ctrl+M]"),
        };
    }
}
