// 첫 추격 시험: 이미 닫은 문이 또 닫히는 소리를 내지 않는지, 가만히 서 있다 붙잡히면 분장실에서 깨어나 테이프가 남는지 본다.
// 준비: Play 모드, PlayerPrefs tutorialDone=1, ch1.checkpoint 삭제. 약 50초. 사진은 Temp/shots/c_*.png
using RecordedRoom.Chapter; using RecordedRoom.Player; using RecordedRoom.Gameplay;
var gd = RecordedRoom.GameDirector.Instance; var o = ChapterObjectives.Instance; var log = new System.Text.StringBuilder();
var F = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
var story = UnityEngine.Object.FindFirstObjectByType<ChapterStory>(); var set = (StageSet)typeof(ChapterStory).GetField("set", F).GetValue(story);
var fp = UnityEngine.Object.FindFirstObjectByType<FirstPersonController>(); var pl = fp.transform; var cc = fp.GetComponent<CharacterController>();
var dir = System.IO.Path.Combine(Application.dataPath, "../Temp/shots/"); System.IO.Directory.CreateDirectory(dir);
async System.Threading.Tasks.Task Wait(float s) { float t = Time.time + s; while (Time.time < t) await System.Threading.Tasks.Task.Delay(15); }
void At(float x, float z, float yaw) { cc.enabled = false; pl.SetPositionAndRotation(new Vector3(x, 0.05f, z), Quaternion.Euler(0, yaw, 0)); cc.enabled = true; }
while (!gd.IsPlaying) await System.Threading.Tasks.Task.Delay(50);
At(15.8f, 3.3f, -90); await Wait(0.5f); var office = HauntedDoor.Find("office"); office.Snap(false);
foreach (var p in UnityEngine.Object.FindObjectsByType<Pickup>(FindObjectsSortMode.None)) if (p.Id == "recorder") { p.Interact(); break; }
bool slam = false; for (float t = Time.time + 2.5f; Time.time < t;) { foreach (var a in UnityEngine.Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None)) slam |= a.name == "Sfx_door_slam" && Vector3.Distance(a.transform.position, office.Center) < 2f; await System.Threading.Tasks.Task.Delay(30); } log.Append("slamOnShutDoor=" + slam + " locked=" + office.Locked + "\n");
float lim = Time.time + 25; while (!office.IsOpen && Time.time < lim) await Wait(0.1f); log.Append("officeOpen=" + office.IsOpen + "\n");
var lobby = HauntedDoor.Find("lobby"); At(set.HallEnd.x, lobby.transform.position.z - 2f, 0); await Wait(2f);
At(set.HallEnd.x, set.HallZ0 + 2.4f, 0); lim = Time.time + 8; while (!gd.ScriptedHunt && Time.time < lim) await Wait(0.05f); log.Append("hunt=" + gd.ScriptedHunt + "\n");
float t0 = Time.time; int n = 0; var rec = fp.GetComponent<TapeRecorder>(); bool played = false; string last = "";
while (Time.time - t0 < 32f) { var m = set.Standee; string now = "vis " + m.IsVisible + " hunt " + gd.ScriptedHunt + " input " + fp.InputEnabled + " tape " + rec.HasTape + " quiet " + o.Quiet + " intro " + o.Introduced + " " + rec.CurrentMode;
  if (now != last) { log.Append((Time.time - t0).ToString("0.0") + "s " + now + " p " + pl.position + "\n"); last = now; }
  if (!played && rec.HasTape && fp.InputEnabled && !gd.ScriptedHunt) { played = true; await Wait(0.8f); ScreenCapture.CaptureScreenshot(dir + "c_hint.png"); await Wait(0.3f); typeof(TapeRecorder).GetMethod("StartPlayback", F).Invoke(rec, null); }
  if (n < 24) ScreenCapture.CaptureScreenshot(dir + "c_" + (n++).ToString("00") + ".png"); await Wait(n < 8 ? 0.4f : 0.9f); }
return log.ToString();
