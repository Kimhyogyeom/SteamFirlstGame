// 놀람 시험: 문 뒤 매복, 어둠 속 얼굴, 복도 질주, 매달린 인형, 등 뒤. 준비: Play 모드, PlayerPrefs tutorialDone=1, ch1.checkpoint 삭제. 약 25초.
using RecordedRoom.Chapter; using RecordedRoom.Player; using RecordedRoom.Gameplay;
var gd = RecordedRoom.GameDirector.Instance; var o = ChapterObjectives.Instance; var h = UnityEngine.Object.FindFirstObjectByType<Hauntings>();
var fp = UnityEngine.Object.FindFirstObjectByType<FirstPersonController>(); var cc = fp.GetComponent<CharacterController>(); var log = new System.Text.StringBuilder();
var F = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance; var big = typeof(Hauntings).GetField("nextBig", F); var next = typeof(Hauntings).GetField("next", F);
var peeker = (PresenceBody)typeof(Hauntings).GetField("peeker", F).GetValue(h);
var dir = System.IO.Path.Combine(Application.dataPath, "../Temp/shots/"); System.IO.Directory.CreateDirectory(dir);
async System.Threading.Tasks.Task Wait(float s) { float t = Time.time + s; while (Time.time < t) await System.Threading.Tasks.Task.Delay(10); }
void At(float x, float z, float yaw) { cc.enabled = false; fp.transform.SetPositionAndRotation(new Vector3(x, 0.05f, z), Quaternion.Euler(0, yaw, 0)); cc.enabled = true; next.SetValue(h, Time.time + 60f); big.SetValue(h, 0f); }
async System.Threading.Tasks.Task Shot(string n) { ScreenCapture.CaptureScreenshot(dir + n + ".png"); await System.Threading.Tasks.Task.Delay(60); }
while (!gd.IsPlaying) await System.Threading.Tasks.Task.Delay(50);
fp.GetComponent<TapeRecorder>().Owned = true; o.Introduced = true;
var door = HauntedDoor.Find("sound"); At(5.7f, 23f, -90); await Wait(0.4f); door.Use(); float lim = Time.time + 2; while (!peeker.IsVisible && Time.time < lim) await System.Threading.Tasks.Task.Delay(5);
log.Append("ambush=" + peeker.IsVisible); await Wait(0.3f);
var face = System.Array.Find(peeker.GetComponentsInChildren<Transform>(), t => t.name == "Head"); var lens = Camera.main.transform;
log.Append(" face y=" + (face.position.y - lens.position.y).ToString("0.00") + " off=" + Vector3.Angle(face.forward, lens.position - face.position).ToString("0") + "deg"); await Shot("s1_ambush"); await Wait(2f); log.Append(" gone=" + !peeker.IsVisible);
At(5.75f, 34f, 180); await Wait(0.4f); log.Append(" | dark=" + h.Trigger(9)); lim = Time.time + 4; while (!peeker.IsVisible && Time.time < lim) await System.Threading.Tasks.Task.Delay(5);
await Wait(0.4f); await Shot("s2_dark"); await Wait(0.55f); await Shot("s2_face"); await Wait(2f); log.Append(" gone=" + !peeker.IsVisible);
At(5.75f, 22f, 180); await Wait(0.4f); log.Append(" | dash=" + h.Trigger(7)); await Wait(0.6f); await Shot("s3_dash"); await Wait(2.5f); log.Append(" gone=" + !peeker.IsVisible);
At(5.75f, 18.5f, 0); await Wait(0.4f); log.Append(" | doll=" + h.Trigger(8)); await Wait(0.9f); await Shot("s4_doll"); await Wait(2.5f); fp.transform.rotation = Quaternion.Euler(0, 180, 0); await Wait(0.3f); log.Append(" stays=" + (bool)GameObject.Find("HangingDoll")); fp.transform.rotation = Quaternion.identity; await Wait(0.5f); await Shot("s4_doll_again");
At(5.75f, 30f, 0); gd.Scares.ScheduleBehind(0f); await Wait(0.5f); fp.transform.rotation = Quaternion.Euler(0, 180, 0); await Wait(0.15f); await Shot("s5_behind"); await Wait(1f);
return log + " playing=" + gd.IsPlaying;
