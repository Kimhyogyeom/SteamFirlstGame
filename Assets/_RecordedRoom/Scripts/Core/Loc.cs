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

            ["exit.ready"] = ("[E]", "[E]"),
            ["exit.locked"] = ("", ""),

            ["end.caught"] = ("CAUGHT", "붙잡혔다"),
            ["end.caught.sub"] = ("[Enter] Try again", "[Enter] 다시 시작"),
            ["end.win"] = ("JOB COMPLETE", "정리 완료"),
            ["end.win.sub"] = ("Every keepsake in this home has been recovered.\n[Enter] Next night",
                               "이 집의 유품을 모두 수습했다.\n[Enter] 다음 밤으로"),
            ["end.final.sub"] = ("You survived every night. Thank you for playing this prototype.\n[Enter] Play again",
                                 "모든 밤을 버텨냈다. 시제품을 플레이해 주셔서 감사합니다.\n[Enter] 다시 시작"),

            ["rec.empty"] = ("[R] Record", "[R] 녹음"),
            ["rec.idle"] = ("[R] Record   [Q] Play  {0:0.0}s", "[R] 녹음   [Q] 재생  {0:0.0}초"),
            ["rec.recording"] = ("●  {0:00.0}   [R]", "●  {0:00.0}   [R]"),
            ["rec.playing"] = ("▶  {0:00.0}   [Q]", "▶  {0:00.0}   [Q]"),

            ["cap.tape"] = ("TAPE", "테이프"),
            ["cap.footstep"] = ("[slow footsteps]", "[느린 발소리]"),
            ["cap.heavystep"] = ("[heavy footsteps, running]", "[무거운 발소리, 달려온다]"),
            ["cap.breath"] = ("[breathing]", "[숨소리]"),
            ["cap.whisper"] = ("[humming a children's song]", "[동요를 흥얼거리는 소리]"),
            ["cap.knock"] = ("[knocking]", "[노크 소리]"),
            ["cap.rustle"] = ("[rustling]", "[부스럭거림]"),
            ["cap.playerstep"] = ("[your footsteps]", "[내 발소리]"),
            ["cap.nearBreath"] = ("[breathing, very close]", "[바로 옆의 숨소리]"),
            ["cap.heartbeat"] = ("[your heartbeat pounds]", "[심장이 세게 뛴다]"),
            ["cap.itsComing"] = ("[it's coming]", "[온다]"),
            ["cap.somethingThere"] = ("[something is standing there]", "[무언가 서 있다]"),
            ["cap.yourBreath"] = ("[your breathing]", "[내 숨소리]"),
            ["cap.panting"] = ("[you are out of breath]", "[숨이 턱까지 찬다]"),
            ["cap.gasp"] = ("[you gasp for air]", "[숨을 몰아쉰다]"),

            ["hide.prompt"] = ("[E] Hide", "[E] 숨기"),
            ["hide.wardrobe"] = ("wardrobe", "옷장"),
            ["hide.closet"] = ("closet", "벽장"),
            ["hide.pantry"] = ("pantry", "찬장"),
            ["hide.hint"] = ("[Space] Hold your breath", "[Space] 숨 참기"),
            ["tut.skip"] = ("[Tab] Skip", "[Tab] 건너뛰기"),
            ["tut.move"] = ("Move with [W] [A] [S] [D]. Look around with the mouse.",
                            "[W] [A] [S] [D]로 움직이고, 마우스로 주위를 둘러보세요."),
            ["tut.flashlight"] = ("Press [F] to switch your flashlight.", "[F]를 눌러 손전등을 켜고 꺼 보세요."),
            ["tut.record"] = ("Something lives in this apartment. You can't see it — but your recorder can hear it.\nPress [R] to start recording.",
                              "이 집에는 '그것'이 있습니다. 눈에 보이지 않지만 녹음기에는 소리가 담깁니다.\n[R]을 눌러 녹음을 시작하세요."),
            ["tut.record.ch1"] = ("Is it gone? The recorder hears what you can't.\n[R] Record", "갔나? 녹음기는 내가 못 듣는 것도 듣는다.\n[R] 녹음"),
            ["tut.listen"] = ("Recording...", "녹음 중..."),
            ["tut.uses"] = ("The recorder shows where Mungi has been.\nIt also opens doors that want a song — and Mungi follows the sound of a tape.",
                            "녹음기는 뭉이가 지나간 자리를 보여 준다.\n노래를 담아 들려주면 잠긴 문이 열리고, 뭉이는 테이프 소리를 따라온다."),
            ["rec.planted"] = ("The recorder was running. I didn't turn it on.\n[Q] Play it back", "녹음기가 돌아가고 있었다. 내가 켠 게 아니다.\n[Q] 들어 보기"),
            ["tut.stop"] = ("Wait...   [R] Stop", "잠시 기다렸다가...   [R] 멈춤"),
            ["tut.play"] = ("[Q] Play it back", "[Q] 들어 보기"),
            ["tut.watch"] = ("That glow — it was standing right there, a moment ago.", "푸르게 빛나는 형체 — 방금 그것이 저기 있었다."),
            ["tut.noise"] = ("IT has no eyes — it hunts by sound.\n[Shift] Running is loud.   [Ctrl] Crouch-walking is almost silent.   Playing the tape makes noise too.",
                             "'그것'은 눈이 없고 소리로 사냥합니다.\n[Shift] 달리기는 시끄럽고, [Ctrl] 숙여 걸으면 거의 소리가 안 납니다. 녹음 재생 소리도 들립니다."),
            ["tut.hide"] = ("If IT chases you, hide in a wardrobe or closet with [E].\nWhile hiding, hold [Space] to hold your breath when it comes close.",
                            "쫓기면 옷장이나 벽장에 [E]로 숨으세요.\n숨어 있을 때 그것이 가까이 오면 [Space]를 눌러 숨을 참으세요."),
            ["tut.go"] = ("Find the 3 keepsakes and recover them with [E], then leave through the front door.     [Esc] Controls",
                          "유품 3개를 찾아 [E]로 수습한 뒤 현관으로 나가세요.     [Esc] 조작법"),

            ["pause.title"] = ("PAUSED", "일시정지"),
            ["pause.body"] = (
                "[W] [A] [S] [D]    Move\n[Mouse]    Look\n[Shift]    Run — loud, uses stamina\n[Ctrl]    Crouch — quiet\n[Right mouse]    Look back while running\n[F]    Flashlight\n[Tab]    Remember what to do\n" +
                "[E]    Pick up  /  Hide  /  Get out\n[R]    Record (start / stop)\n[Q]    Play the tape\n[Space]    Hold your breath (while hiding)\n[F2]    한국어\n\n" +
                "GOAL — Recover every keepsake, then leave through the front door.\n" +
                "IT is invisible and blind. It comes to sounds. Record, then play the tape to see where it has been.",
                "[W] [A] [S] [D]    이동\n[마우스]    둘러보기\n[Shift]    달리기 — 시끄러움, 체력 소모\n[Ctrl]    숙이기 — 조용함\n[마우스 오른쪽]    달리며 뒤돌아보기\n[F]    손전등\n[Tab]    할 일 떠올리기\n" +
                "[E]    줍기  /  숨기  /  나가기\n[R]    녹음 (시작 / 정지)\n[Q]    녹음 재생\n[Space]    숨 참기 (숨어 있을 때)\n[F2]    English\n\n" +
                "목표 — 유품을 모두 수습하고 현관으로 나가기.\n" +
                "'그것'은 보이지 않고 눈도 없다. 소리가 난 곳으로 온다. 녹음한 뒤 재생하면 그것이 있던 곳이 보인다."),
            ["pause.footer"] = ("[Esc] Resume        [T] Show the tutorial again        [Enter] Restart", "[Esc] 계속하기        [T] 튜토리얼 다시 보기        [Enter] 처음부터"),
            // ---------- 챕터 1 「방송 종료」 ----------
            ["ch1.title"] = ("SIGN-OFF", "방송 종료"),
            ["ch1.sub"] = ("1999. The children's channel went dark in a single night.\nI only came for one tape.", "1999년, 어린이 방송은 하룻밤 사이에 끊겼다.\n나는 테이프 하나만 가지러 왔다."),
            ["obj.FindRecorder"] = ("The control room is at the end of the hall. First, the office with the light on.   [Tab] Map", "조정실은 복도 끝이다. 먼저 불이 켜진 경비실에 가 보자.   [Tab] 지도"),
            ["obj.FindFuses"] = ("No power, no control room. Find the fuses — look for the lamps over the doors.   {0} / {1}   [Tab] Map", "전기가 없으면 조정실이 열리지 않는다. 문 위에 등이 켜진 방에서 퓨즈를 찾자.   {0} / {1}   [Tab] 지도"),
            ["obj.InsertFuses"] = ("That is all of them. Put them in the sparking fuse box in the hallway.", "퓨즈를 다 모았다. 불꽃이 튀는 복도 두꺼비집에 끼우자."),
            ["obj.RecordPassword"] = ("The control room opens to a song. Stand by the sound room speaker and record it.   [R]", "조정실은 노래로 열린다. 음향실 스피커 앞에서 녹음하자.   [R]"),
            ["obj.PlayPassword"] = ("Play the tape at the control room door, end of the hallway.   [Q]", "복도 끝 조정실 문 앞에서 들려주자.   [Q]"),
            ["obj.TakeTape"] = ("The control room is open. Find the master tape.", "조정실이 열렸다. 마스터 테이프를 찾자."),
            ["obj.Escape"] = ("RUN — the front door", "도망쳐 — 들어온 문으로"),

            ["map.goal"] = ("Get the master tape", "마스터 테이프 가져오기"),
            ["map.goal.below"] = ("Get out", "밖으로 나가기"),
            ["step.FindRecorder"] = ("Check the security office", "경비실 확인"),
            ["step.FindFuses"] = ("Find 3 fuses", "퓨즈 세 개 찾기"),
            ["step.InsertFuses"] = ("Fuse box", "두꺼비집에 끼우기"),
            ["step.RecordPassword"] = ("Record the song", "노래 녹음하기"),
            ["step.PlayPassword"] = ("Play it to the door", "조정실 문에 들려주기"),
            ["step.TakeTape"] = ("Master tape", "마스터 테이프"),
            ["step.Escape"] = ("RUN", "도망쳐"),
            ["step.Valves"] = ("Open 3 red valves", "빨간 밸브 세 개"),
            ["step.SongOrder"] = ("Three songs for the shutter", "셔터에 노래 세 곡"),
            ["step.CallLift"] = ("Call the lift", "승강기 부르기"),
            ["step.WaitLift"] = ("Hold on", "버티기"),
            ["room.Lobby"] = ("Lobby", "로비"),
            ["room.SecurityOffice"] = ("Security", "경비실"),
            ["room.Hallway"] = ("Hallway", "복도"),
            ["room.DressingRoom"] = ("Dressing", "분장실"),
            ["room.SoundRoom"] = ("Sound", "음향실"),
            ["room.PropStorage"] = ("Props", "소품 창고"),
            ["room.StudioA"] = ("Studio A", "스튜디오 A"),
            ["room.ControlRoom"] = ("Control", "조정실"),
            ["room.PuppetStore"] = ("Puppets", "인형 창고"),
            ["room.Tunnel"] = ("Tunnel", "통로"),
            ["room.BoilerRoom"] = ("Boiler", "보일러실"),
            ["room.PumpRoom"] = ("Pump", "펌프실"),
            ["room.OldSet"] = ("Old set", "옛 촬영장"),
            ["room.LiftHall"] = ("Freight lift", "화물 승강기"),
            ["pause.body.ch1"] = (
                "NOW — {0}\n\n" +
                "[W] [A] [S] [D]    Move          [Mouse]    Look\n[Tab]    Hold up the map (where to go, what is done)\n[E]    Pick up  /  Open  /  Hide          [F]    Flashlight\n[Shift]    Run — loud          [Ctrl]    Crouch — quiet\n[Right mouse]    Look back while running\n" +
                "[R]    Record          [Q]    Play it back — shows where Mungi walked, opens song locks\n[Space]    Hold your breath (while hiding)\n[F2]    한국어\n\n" +
                "Mungi can't see. It hears.\nWalk softly, hide when it comes, or play a tape somewhere else to draw it away.",
                "지금 할 일 — {0}\n\n" +
                "[W] [A] [S] [D]    이동          [마우스]    둘러보기\n[Tab]    지도 들어 보기 (갈 곳과 해낸 일)\n[E]    줍기  /  열기  /  숨기          [F]    손전등\n[Shift]    달리기 — 시끄러움          [Ctrl]    숙이기 — 조용함\n[마우스 오른쪽]    달리며 뒤돌아보기\n" +
                "[R]    녹음          [Q]    들려주기 — 뭉이가 지나간 자리가 보이고, 노래로 잠긴 문이 열린다\n[Space]    숨 참기 (숨어 있을 때)\n[F2]    English\n\n" +
                "뭉이는 보지 못한다. 듣는다.\n살금살금 걷고, 다가오면 숨고, 다른 곳에 테이프를 틀어 꾀어내자."),
            ["ch1.basics"] = ("[WASD]   [Mouse]   [F] Flashlight   [E] Use", "[WASD]   [마우스]   [F] 손전등   [E] 만지기"),
            ["ch1.awake"] = ("It can't see. It hears.\n[Ctrl] Sneak   [E] Hide   [Space] Hold your breath", "그것은 보지 못한다. 듣는다.\n[Ctrl] 살금살금   [E] 숨기   [Space] 숨 참기"),
            ["note.prompt"] = ("[E]", "[E]"),
            ["note.close"] = ("[E] Put it away", "[E] 접어 넣기"),
            ["note.job"] = ("JOB SHEET\n\nPick up one master tape: \"Sing-Along with Mungi — final episode\".\nIt should still be in the CONTROL ROOM, at the far end of the hall.\n\nThe station closed in a single night. Nobody came back for their things.\n\nPay is triple.\nThe client asked me to pass on one thing:\n\"Please don't sing in there.\"\n\n(Map on the back —  [Tab] )",
                            "의뢰서\n\n회수할 물건: 「뭉이의 노래 교실」 마지막 회 마스터 테이프.\n복도 끝 조정실에 아직 있을 것.\n\n방송국은 하룻밤 사이에 문을 닫았다. 짐을 찾으러 온 사람은 아무도 없다.\n\n보수는 세 배.\n의뢰인이 꼭 전해 달라고 한 말이 있다.\n\"안에서 노래는 부르지 마세요.\"\n\n(뒷면에 지도 있음 —  [Tab] )"),
            ["note.guard"] = ("NIGHT LOG — Sept 3, 1999\n\n01:40  Footsteps in Studio A. The cameras show nobody.\n02:10  Left the tape recorder running. Played it back.\n          It WAS there. The tape hears what the cameras can't.\n02:25  Power went out. Someone pulled the fuses\n          and scattered them: dressing room, sound room, props.\n02:31  It is humming the theme song.\n\nTake the recorder. The control room only opens to\na recorded song — and it will follow a tape anywhere.",
                              "야간 일지 — 1999년 9월 3일\n\n01:40  스튜디오 A에서 발소리. 카메라에는 아무도 없음.\n02:10  녹음기를 켜 두었다가 다시 들어 봄.\n          있었다. 카메라가 못 보는 걸 테이프는 듣는다.\n02:25  정전. 누가 퓨즈를 뽑아 흩어 놓았다.\n          분장실, 음향실, 소품 창고.\n02:31  주제가를 흥얼거리고 있다.\n\n녹음기를 챙겨라. 조정실은 녹음한 노래로만 열리고,\n그것은 테이프 소리라면 어디든 따라간다."),
            ["note.costume"] = ("COSTUME DEPT.\n\nAug 12 — The actor says the Mungi suit is tighter every day.\nAug 20 — Children cried at its eyes. We sewed them shut.\nAug 29 — The actor quit. He won't say why.\nSept 2 — Great show tonight! Best Mungi yet.\n\nSept 3 — I checked the schedule.\nNobody was in the suit yesterday.",
                                "의상팀 메모\n\n8월 12일 — 배우 말로는 뭉이 옷이 날마다 조인다고 한다.\n8월 20일 — 아이들이 눈을 보고 울어서 실로 꿰맸다.\n8월 29일 — 배우가 그만뒀다. 이유는 말하지 않는다.\n9월 2일 — 오늘 방송 최고였다! 역대 가장 훌륭한 뭉이.\n\n9월 3일 — 근무표를 확인했다.\n어제 그 옷 안에는 아무도 없었다."),
            ["note.password"] = ("TO ALL STAFF\n\nThe control room door now opens by VOICE only.\nIt accepts one thing: Mungi's greeting song,\nthe one this speaker keeps playing.\n\nDo NOT sing it yourself.\nRecord it, and play it to the door.",
                                 "전 직원 안내\n\n조정실 문은 이제 목소리로만 열립니다.\n통과되는 소리는 단 하나, 이 스피커에서 계속 나오는\n뭉이의 인사 노래입니다.\n\n절대 직접 부르지 마세요.\n녹음해서 문에 들려주세요."),
            ["cap.tvOn"] = ("[a television switches itself on in the lobby]", "[로비에서 텔레비전이 저절로 켜진다]"),
            ["cap.cloth"] = ("[heavy cloth shifts]", "[두꺼운 천이 스친다]"),
            ["cap.lead"] = ("[a creak]", "[삐걱]"),

            ["pickup.prompt"] = ("[E] {0}", "[E] {0}"),
            ["pickup.recorder"] = ("tape recorder", "녹음기"),
            ["pickup.fuse"] = ("fuse", "퓨즈"),
            ["pickup.mastertape"] = ("master tape", "마스터 테이프"),
            ["fusebox.missing"] = ("{0} / {1}", "{0} / {1}"),
            ["fusebox.insert"] = ("[E]", "[E]"),
            ["fusebox.done"] = ("", ""),
            ["voicelock.nopower"] = ("No power", "전원이 없다"),
            ["voicelock.ready"] = ("It is listening", "듣고 있다"),
            ["deck.ready"] = ("[E] Play your tape here", "[E] 여기서 테이프 틀기"),
            ["deck.empty"] = ("Nothing recorded", "녹음한 게 없다"),
            ["deck.playing"] = ("", ""),

            ["cap.voice"] = ("[a speaker sings: \"Sing along with Mungi!\"]", "[스피커가 노래한다: \"뭉이랑 같이 노래해요!\"]"),
            ["cap.lockBeep"] = ("[the lock beeps: \"Say the password.\"]", "[잠금 장치: \"암호를 말씀하세요.\"]"),
            ["cap.lockDead"] = ("[the lock is dead]", "[잠금 장치는 꺼져 있다]"),
            ["cap.unlocked"] = ("[the lock clicks open]", "[철컥 — 잠금이 풀렸다]"),
            ["cap.speaker"] = ("[the speaker blares your tape]", "[스피커에서 테이프 소리가 쩌렁쩌렁 울린다]"),
            ["cap.powerOn"] = ("[the power hums back on... and something laughs]", "[윙 — 전기가 돌아왔다... 어디선가 웃음소리]"),
            ["end.caught.checkpoint"] = ("[Enter] Try again from the last checkpoint", "[Enter] 마지막 체크포인트부터 다시"),
            ["end.ch1"] = ("TO BE CONTINUED", "다음 방송에서 계속"),
            ["end.ch1.sub"] = ("I got out with the tape.\nBut Mungi heard my voice. Mungi remembers voices.\n[Enter]", "테이프를 들고 빠져나왔다.\n하지만 뭉이는 내 목소리를 들었다. 뭉이는 목소리를 기억한다.\n[Enter]"),

            ["ch1.run"] = ("[Shift]  RUN", "[Shift]  도망쳐"),
            ["cap.pound"] = ("[pounding on the door]", "[문을 두드린다]"),
            ["cap.latch"] = ("[the door locks from outside]", "[밖에서 문이 잠긴다]"),
            ["cap.doorOpens"] = ("[a door creaks open]", "[문이 스르르 열린다]"),
            ["cap.doorsMad"] = ("[every door in the building]", "[건물의 모든 문이 울린다]"),
            ["obj.Valves"] = ("No way back up. Get the pressure going — three red valves.   {0} / {1}", "올라갈 길이 없다. 빨간 밸브 세 개를 열자.   {0} / {1}"),
            ["obj.SongOrder"] = ("The shutter wants three songs, left to right. Record the ducks [R], play them to it [Q].", "셔터가 노래 세 곡을 기다린다. 왼쪽 불빛부터. 오리를 녹음해서 [R] 들려주자 [Q]."),
            ["obj.CallLift"] = ("The lift. Call it.", "승강기다. 부르자."),
            ["obj.WaitLift"] = ("Stay alive until it comes.", "올 때까지 버텨."),
            ["ch1.watcher"] = ("Don't look away.", "눈을 떼지 마."),
            ["ch1.motor"] = ("The motor died. Pull the lever.", "모터가 멈췄다. 레버를 당기자."),
            ["ch1.lift"] = ("GET IN", "타"),
            ["cap.floor"] = ("[the floor is cracking]", "[바닥이 갈라진다]"),
            ["cap.valve"] = ("[the valve screams]", "[밸브가 비명을 지른다]"),
            ["cap.pipes"] = ("[something is banging on the pipes]", "[무언가 배관을 두드리며 온다]"),
            ["cap.itsHere"] = ("[it laughs. It came down too.]", "[웃음소리. 그것도 내려왔다]"),
            ["cap.drag"] = ("[cloth dragging on concrete]", "[천이 바닥에 끌린다]"),
            ["cap.shutter"] = ("[the shutter grinds open]", "[셔터가 올라간다]"),
            ["cap.motor"] = ("[the winch roars]", "[모터가 요란하게 돈다]"),
            ["cap.motorDies"] = ("[the winch dies]", "[모터가 꺼졌다]"),
            ["cap.liftHere"] = ("[ding]", "[띵]"),
            ["cap.lockWrong"] = ("[wrong song]", "[틀린 노래]"),
            ["cap.noteRed"] = ("[the red duck sings]", "[빨간 오리의 노래]"),
            ["cap.noteBlue"] = ("[the blue duck sings]", "[파란 오리의 노래]"),
            ["cap.noteYellow"] = ("[the yellow duck sings]", "[노란 오리의 노래]"),
            ["note.understudy"] = ("UNDERSTUDIES\n\nEvery Mungi needs a spare. We keep four downstairs.\n\nThe cleaner says they stand closer together in the mornings.\n\nMungi can only hear you.\nThese can't hear a thing.\n\nThey just don't like it when you look away.", "대역 관리\n\n뭉이는 늘 여벌이 있어야 한다. 지하에 네 벌을 둔다.\n\n청소하시는 분 말로는, 아침마다 서로 조금씩 더 가까이 서 있다고 한다.\n\n뭉이는 소리만 듣는다.\n얘들은 아무것도 못 듣는다.\n\n그저, 눈을 돌리는 걸 싫어할 뿐이다."),
            ["note.ducks"] = ("FREIGHT LIFT\n\nThe shutter needs pressure: boiler, pump, old set.\n\nThen it needs its three songs, in the order of its lights.\nThe order changes every night. Nobody set it to do that.\n\nSqueeze a duck and it sings. Tape it. Play it back.\nOne at a time is fine.", "화물 승강기\n\n셔터는 압력이 있어야 움직인다. 보일러실, 펌프실, 옛 촬영장.\n\n그다음엔 노래 세 곡. 불빛이 켜진 순서대로.\n순서는 매일 밤 바뀐다. 아무도 그렇게 만든 적이 없는데.\n\n오리를 누르면 노래한다. 녹음해서 들려줄 것.\n한 곡씩 해도 된다."),
            ["cap.wheels"] = ("[wheels rolling]", "[바퀴 구르는 소리]"),
            ["debug.on"] = ("DEBUG — cursor free  [Ctrl+M]", "디버그 — 마우스 해제  [Ctrl+M]"),
        };
    }
}
