// 사건 시험: 처음 하는 사람의 경비실 갇힘+녹음기 안내, 문틈 엿보기, 깨어난 뭉이가 닫힌 문을 부수는지.
// 준비: Play 모드, PlayerPrefs tutorialDone·ch1.checkpoint 삭제. 약 50초.
using RecordedRoom.Chapter; using RecordedRoom.Player; using RecordedRoom.Gameplay; using UnityEngine.InputSystem; using UnityEngine.InputSystem.LowLevel;
var oldB = InputSystem.settings.backgroundBehavior; var oldE = InputSystem.settings.editorInputBehaviorInPlayMode;
InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
var log = new System.Text.StringBuilder(); var gd = RecordedRoom.GameDirector.Instance; var o = ChapterObjectives.Instance; var h = UnityEngine.Object.FindFirstObjectByType<Hauntings>();
var dir = System.IO.Path.Combine(Application.dataPath, "../Temp/shots/"); System.IO.Directory.CreateDirectory(dir);
var fp = UnityEngine.Object.FindFirstObjectByType<FirstPersonController>(); var pl = fp.transform; var cc = fp.GetComponent<CharacterController>(); var pr = UnityEngine.Object.FindFirstObjectByType<Presence>();
void Keys(params Key[] k) => InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(k));
async System.Threading.Tasks.Task Wait(float s) { float t = Time.time + s; while (Time.time < t) await System.Threading.Tasks.Task.Delay(15); }
async System.Threading.Tasks.Task Tap(Key k) { Keys(k); await Wait(0.08f); Keys(); await Wait(0.08f); }
void At(float x, float z, float yaw) { cc.enabled = false; pl.SetPositionAndRotation(new Vector3(x, 0.05f, z), Quaternion.Euler(0, yaw, 0)); cc.enabled = true; }
async System.Threading.Tasks.Task Shot(string n) { ScreenCapture.CaptureScreenshot(dir + n + ".png"); await System.Threading.Tasks.Task.Delay(100); }
try {
  while (!gd.IsPlaying) await System.Threading.Tasks.Task.Delay(50);
  await System.Threading.Tasks.Task.Delay(600); bool sheet = Time.timeScale == 0f; await Shot("00_jobsheet"); Keys(Key.E); await System.Threading.Tasks.Task.Delay(150); Keys(); await System.Threading.Tasks.Task.Delay(300); log.Append("jobsheet=" + sheet + " closed=" + (Time.timeScale == 1f) + " | ");
  At(15.8f, 3.3f, -90); await Wait(0.5f);
  foreach (var p in UnityEngine.Object.FindObjectsByType<Pickup>(FindObjectsSortMode.None)) if (p.Id == "recorder") { p.Interact(); break; }
  float lim = Time.time + 16; while (!gd.InTutorial && Time.time < lim) await System.Threading.Tasks.Task.Delay(30);
  var office = HauntedDoor.Find("office"); log.Append("tutorial=" + gd.InTutorial + " doorLocked=" + office.Locked); await Wait(0.3f); await Shot("01_tut");
  await Tap(Key.R); await Wait(5f); await Tap(Key.R); await Wait(1f); await Tap(Key.Q); await Wait(0.9f); await Shot("02_tape1"); await Wait(1.2f); await Shot("02_tape2"); await Wait(1.1f); await Shot("02_tape3"); await Wait(4f); await Shot("02_uses");
  lim = Time.time + 22; while (gd.InTutorial && Time.time < lim) await System.Threading.Tasks.Task.Delay(30); await Wait(5f);
  log.Append(" | done=" + !gd.InTutorial + " doorOpen=" + office.IsOpen);
  HauntedDoor.Find("props").Snap(true); At(5.75f, 23f, 0); await Wait(0.2f); bool peek = h.Trigger(4); await Wait(0.35f); await Shot("03_peek"); log.Append(" | peek=" + peek); await Wait(1.6f);
  // 닫힌 음향실 안의 뭉이가 복도의 발소리를 듣고 문을 부순다
  var door = HauntedDoor.Find("sound"); door.Snap(false); HauntedDoor.Find("sound-props").Snap(false); HauntedDoor.Find("dressing-sound").Snap(false);
  At(5.75f, 23f, -90); pr.WakeAt(new Vector3(2.2f, 0, 23f)); await Wait(0.3f); float t0 = Time.time; bool early = false;
  while (door.IsClosed && Time.time - t0 < 9 && gd.IsPlaying) { RecordedRoom.NoiseBus.Emit(pl.position, 8f); await Wait(0.25f); }
  log.Append(" | burst=" + !door.IsClosed + " after " + (Time.time - t0).ToString("0.0") + "s alive=" + gd.IsPlaying); await Wait(0.3f); await Shot("04_burst");
  for (float t = Time.time + 6; Time.time < t && gd.IsPlaying;) { RecordedRoom.NoiseBus.Emit(pl.position, 8f); await Wait(0.2f); }
  log.Append(" caught=" + !gd.IsPlaying); await Wait(0.3f); await Shot("05_caught");
} finally { Keys(); InputSystem.settings.backgroundBehavior = oldB; InputSystem.settings.editorInputBehaviorInPlayMode = oldE; }
return log.ToString();
