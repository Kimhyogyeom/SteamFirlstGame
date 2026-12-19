// 안내 시험: 처음 하는 사람이 보는 순서대로 의뢰서 → 로비 → 지도 → 복도의 비상등 → 일시정지 화면을 찍고, 등이 맞는 방에만 켜지는지 센다.
// 준비: Play 모드, PlayerPrefs tutorialDone·ch1.checkpoint 삭제. 약 20초. 사진은 Temp/shots/g_*.png
using RecordedRoom.Chapter; using RecordedRoom.Player; using RecordedRoom.Gameplay; using UnityEngine.InputSystem; using UnityEngine.InputSystem.LowLevel;
var oldB = InputSystem.settings.backgroundBehavior; var oldE = InputSystem.settings.editorInputBehaviorInPlayMode;
InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
var log = new System.Text.StringBuilder(); var gd = RecordedRoom.GameDirector.Instance; var o = ChapterObjectives.Instance;
var dir = System.IO.Path.Combine(Application.dataPath, "../Temp/shots/"); System.IO.Directory.CreateDirectory(dir);
var fp = UnityEngine.Object.FindFirstObjectByType<FirstPersonController>(); var pl = fp.transform; var cc = fp.GetComponent<CharacterController>();
void Keys(params Key[] k) => InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(k));
async System.Threading.Tasks.Task Real(int ms) => await System.Threading.Tasks.Task.Delay(ms);
async System.Threading.Tasks.Task Shot(string n) { ScreenCapture.CaptureScreenshot(dir + "g_" + n + ".png"); await Real(200); }
async System.Threading.Tasks.Task Map(string n) { Keys(Key.Tab); await Real(900); await Shot(n); Keys(); await Real(500); }
void At(float x, float z, float yaw) { cc.enabled = false; pl.SetPositionAndRotation(new Vector3(x, 0.05f, z), Quaternion.Euler(0, yaw, 0)); cc.enabled = true; }
string Lamps() { int n = 0; string s = ""; foreach (var l in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l.name == "GuideLight" && l.enabled) { n++; s += l.transform.position.ToString("F0"); } return n + s; }
try {
  while (!gd.IsPlaying) await Real(50);
  await Real(600); log.Append("sheet=" + (Time.timeScale == 0f)); await Shot("1sheet"); Keys(Key.E); await Real(150); Keys(); await Real(3200);
  log.Append(" closed=" + (Time.timeScale == 1f) + "\nlobby lamps " + Lamps()); await Shot("2lobby"); await Map("3map_start");
  fp.GetComponent<TapeRecorder>().Owned = true; o.Goto(ChapterObjectives.Stage.FindFuses); o.Quiet = true; HauntedDoor.Find("lobby").Snap(true);
  At(5.75f, 8.4f, 0); await Real(900); log.Append("\nfuses, in lobby " + Lamps()); await Shot("4to_hall");
  At(5.75f, 11f, 0); await Real(900); log.Append("\nfuses, in hall " + Lamps()); await Shot("5hall"); await Map("6map_fuses");
  o.Goto(ChapterObjectives.Stage.PlayPassword); await Real(700); log.Append("\npassword, in hall " + Lamps()); await Map("7map_lock");
  Keys(Key.Escape); await Real(150); Keys(); await Real(300); await Shot("8pause"); Keys(Key.Escape); await Real(150); Keys(); await Real(200); log.Append("\nresumed=" + (Time.timeScale == 1f));
} finally { Keys(); InputSystem.settings.backgroundBehavior = oldB; InputSystem.settings.editorInputBehaviorInPlayMode = oldE; }
return log.ToString();
