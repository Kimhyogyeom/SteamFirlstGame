# SteamFirlstGame 프로젝트 규칙

## Git 동기화 (회사·집 PC 번갈아 작업)
- 원격: https://github.com/Kimhyogyeom/SteamFirlstGame.git (브랜치 `main`)
- **작업 시작 전**: `git pull --rebase` 로 다른 PC에서 올린 내용을 먼저 받는다. 충돌이 나면 멈추고 사용자에게 알린다.
- **작업이 끝날 때마다**: 묻지 않고 바로 `git add -A` → 커밋(한국어로 무엇을 했는지 한 줄) → `git push`. (사용자가 상시 허락함)
- Unity 씬·프리팹은 저장(Ctrl+S / MCP save)한 뒤 커밋한다. 저장 안 한 변경은 올라가지 않는다.
- 100MB 넘는 파일은 GitHub에 못 올린다. 큰 파일이 생기면 커밋 전에 알린다.

## 게임: 「녹음된 방」 (가제, 3D 1인칭 공포, 싱글)
- 플레이어는 유품정리사. 밤에 집에 들어가 유품을 수습하고 나간다.
- 핵심 장치: 녹음기. R로 녹음하면 주변 기척이 위치와 함께 기록되고, Q로 재생하면 그 소리가 원래 자리에서 다시 들린다. 재생 소리는 "그것"도 듣는다.
- "그것"(Presence): 보이지 않고 눈이 없다. 소리(NoiseBus)를 듣고 다가오고, 아주 가까우면 기척으로 추적한다.
- 도망: 달리기 체력, 옷장·벽장·찬장(HidingSpot)에 숨기, 숨은 동안 Space로 숨 참기(BreathControl). 놀래키기는 ScareDirector.
- 처음 하는 사람용 따라 하기 튜토리얼(TutorialDirector, 한 번만, Tab 건너뛰기, 메뉴 `RecordedRoom/Reset Tutorial`로 초기화). Esc = 일시정지 + 조작법.
- 디버그: 에디터·개발 빌드에서 Ctrl+M → 마우스 해제 + 그것 상태 표시.
- 목표 구조: 매일 밤 무작위 의뢰(방 조합), 귀신 여러 종, 장비 업그레이드, 여러 엔딩 → 플레이타임 6~15시간.

## 본편: 챕터형 (파피 플레이타임처럼 '구조'만 참고, 내용은 전부 오리지널)
- 챕터 1 「방송 종료」: 문 닫은 '해바라기 어린이 방송국'(1999). 마스코트 '뭉이'(눈이 꿰매진 구름 양 인형, 노래를 따라 움직임).
- 씬 `Assets/_RecordedRoom/Scenes/Chapter1.unity`, 메뉴 `RecordedRoom/Build Chapter 1 Scene`. 맵 배치는 `Chapter/Chapter1Builder.cs`(ApartmentGenerator 상속).
- 진행: 녹음기 → 퓨즈 3개 → 두꺼비집(전기) → 음향실 암호 녹음 → 조정실 음성잠금 → 마스터 테이프 → 추격전·현관 탈출. `ChapterObjectives`가 단계·체크포인트(전기, 추격) 관리.
- 스피커(TapeDeck)에 테이프를 틀면 뭉이를 유인할 수 있다.
- 무작위 집(밤) 모드는 `Main.unity`로 남겨 둠(덤 모드).
- 괴물 모델: Mixamo로 교체 예정(사용자가 직접 다운로드 필요).

## 코드 구조
- `Assets/_RecordedRoom/Scripts/` (asmdef `RecordedRoom`, 에디터는 `RecordedRoom.Editor`), namespace `RecordedRoom.*`, 로그 태그 `[RecordedRoom]`.
- 게임 씬은 `Assets/_RecordedRoom/Scenes/Main.unity`, 메뉴 `RecordedRoom/Build Main Scene`으로 다시 만든다 (손으로 고친 내용은 덮어써짐).
- 집은 실행할 때마다 `ApartmentGenerator`가 새로 만든다 (방 수·크기·종류·가구·유품·조명 무작위, 밤마다 커짐). 가구 목록은 이 파일의 `Templates`, 밤 진행은 `NightProgress`(메뉴 Reset Night Progress / Skip To Next Night).
- 3D 에셋: Poly Haven(CC0). `python -I Tools/fetch_polyhaven.py`로 받고 메뉴 `RecordedRoom/Setup Poly Haven Assets`로 재질 연결. FBX 루트 회전·크기를 덮어쓰지 말 것(빈 부모로 감싸서 배치). 모델 앞쪽은 +Z.
- UI 문구는 `Loc.cs` 번역표(영어 기본, 한국어). 새 문구는 키로 추가한다. 소리는 항상 자막(CaptionBus)과 화면 흔적(EchoVisualizer)으로도 보여준다 (스피커 없이도 플레이 가능해야 함).
- 문틀·문·조리대 질감은 `ProceduralTextures`가 코드로 그린 PNG(메뉴 `RecordedRoom/Regenerate Textures`).
- 효과음은 `Audio/Sfx`가 `Audio/Resources/Sfx/이름/`에서 꺼낸다. 원본은 OpenGameArt CC0(출처 `Audio/CREDITS.md`), `Tools/build_sfx.py`로 겹쳐 만든다. `ProcAudio`는 이름표(없을 때만 합성음).

## 화면·빛
- 방마다 조명 층(rendering layer)을 나눠 빛이 벽을 뚫지 않는다(`Chapter1Builder.SeparateRoomLighting`). 층 이름은 TagManager에 등록돼야 동작한다.
- 포스터·아이 그림은 `Tools/make_posters.py`로 그린다.
- 낡은 자국(물·곰팡이·금·손자국·낙서)과 손전등 무늬는 `Tools/make_decals.py`로 그리고 메뉴 `RecordedRoom/Build Decal Materials`로 재질을 만든다. 배치와 천장 틀·들보·막·셔터는 `Chapter1Builder.Detail.cs`(부딪히지 않는 장식만).
- 화면을 고치면 `Tools/Playtest/survey.cs`(12곳 사진+프레임 시간) → `python Tools/Playtest/contact_sheet.py v_ 2` → `Temp/shots/sheet.png`로 전후를 비교한다.
- 사용자는 소리를 잘 못 듣는 환경, Claude도 못 듣는다. 소리는 음량·깨짐을 숫자로 재고, 들어봐야 아는 것은 그렇게 말한다.

## 품질 기준 (판매용 게임이 목표)
- 길찾기 agentHeight는 1.8 유지 (2.0이면 2.1m 문이 전부 막혀 그것이 방을 못 나온다). 집을 만들 때 "그것이 갈 수 없는 방" 경고가 뜨면 반드시 고친다.
- 화면 흔들림과 발소리는 `FirstPersonController.gait` 하나로 움직인다. 따로 나누지 말 것.
- 챕터 1 배치는 전부 손 배치(`Chapter1Builder`의 Furnish*). 무작위로 되돌리지 말 것. 큰 사건 순서는 `ChapterStory`, 사이사이 작은 이상 현상은 `Hauntings`, 문은 `HauntedDoor`(id로 찾음), 쪽지 글은 `Loc`.
- 화면 글자는 최소로: 빛나는 간판 글자 금지(방 이름은 `make_posters.py`의 낡은 명패), 목표는 바뀔 때만 잠깐 + Tab, 설명 대신 문·불·소리로 이끈다. 챕터 번호를 화면에 쓰지 않고 제목은 첫 추격 뒤에 띄운다.
- 길 안내는 세 가지로 한다: 시작할 때 의뢰서(처음 하는 사람만), [Tab] 종이 지도(`UI/FieldMap`), 가야 할 방 문 위에만 켜지는 비상등(`Chapter/FloorPlan`). 단계를 바꾸면 `ChapterObjectives.FindTargets`와 `Loc`의 obj.*·step.*·room.*을 같이 고치고 `Tools/Playtest/guide.cs`로 확인한다.
- 첫 추격(`Introduced`) 전에는 무작위 이상 현상을 내지 않는다. 놀래킨 물건을 이유 없이 없애지 않는다.
- 글꼴은 나눔명조(화면)·나눔펜(쪽지), OFL 라이선스 `Fonts/`.
- 첫 추격은 죽이지 않지만 반드시 결과가 있다: 문 뒤로 피하면 문을 두드리고, 숨으면 냄새를 맡고 가고, 붙잡히면 분장실에서 깨어나 "내가 켜지 않은 녹음"을 듣는다. 시험 `Tools/Playtest/first_charge.cs`(붙잡힘), `first_charge_escape.cs`(피함·숨음). 녹음 재생은 `EchoVisualizer`가 빛나는 뭉이 형체와 발자국으로 보여 준다(벽 너머로도 비침). 가둘 때는 `HauntedDoor.LockIn()`(이미 닫힌 문은 잠기는 소리만).
- 사건 시험: `Tools/Playtest/events.cs` (갇힘·녹음기 안내·엿보기·문 부수기).
- 퓨즈·테이프 자리는 판마다 바뀐다(`Chapter1Builder`의 *Spots, 직전 판과 다른 자리). 자리를 고치면 `Tools/Playtest/spots.cs`로 전부 집을 수 있는지 본다.
- 놀람 시험: `Tools/Playtest/scares.cs` (문 뒤 매복·어둠 속 얼굴·복도 질주·매달린 인형·등 뒤). 코앞까지 오는 큰 놀람은 첫 추격 뒤부터, `Hauntings.bigScareGap`(70초) 간격으로만.
- 지하 구역(추격 뒤 바닥이 무너져 떨어짐): 배치 `Chapter1Builder.Basement.cs`(x 92~120, 위층과 떨어진 곳), 흐름 `Basement`, 밸브·오리·노래 자물쇠·승강기 `BasementDevices`, 안 볼 때만 다가오는 '대역' `Watcher`. 체크포인트 3=떨어진 뒤, 4=밸브 완료.
- 지하 시험: `Tools/Playtest/basement_look.cs`(길·사진), `basement_monsters.cs`(대역·뭉이). `playthrough.cs`는 지하까지 끝까지 간다.
- 뭉이 모형은 `MascotSculptor`(수식으로 빚은 메시)로 만든다. Mixamo는 움직임이 더 필요할 때만.
- 뭉이 몸짓은 `PresenceBody`(걸음은 실제 이동 거리 기준, 디딘 발은 바닥에 고정)와 `MascotRig`(실행할 때 관절 심기)가 맡는다. 발소리는 `Steps`에 맞춘다. 고치면 `Tools/Playtest/motion.cs`로 사진과 발 미끄러짐을 본다.
- 처음부터 끝까지 자동 완주 시험: `Tools/Playtest/playthrough.cs` (PlayerPrefs tutorialDone=1, 체크포인트 삭제, 끝날 때까지 반복 실행). 맵을 고칠 때마다 돌린다.
- "동작한다"고 보고하기 전에 키보드 입력 시험으로 실제 플레이해 본다: `Tools/Playtest/chase_escape.cs` (Play 모드, PlayerPrefs ch1.checkpoint=2, script_eval file). 끝나면 체크포인트를 지운다.
