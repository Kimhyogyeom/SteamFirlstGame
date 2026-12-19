// 첫 추격 시험 2: 방으로 피하면 문이 버티고, 숨으면 냄새만 맡고 가는지 본다. 어느 쪽인지는 EditorPrefs "rr.charge" (door/hide)로 고른다.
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
string mode = UnityEditor.EditorPrefs.GetString("rr.charge", "door"); float t0 = Time.time; string last = "";
var dress = HauntedDoor.Find("dressing"); dress.Snap(true);
if (mode == "hide") { HidingSpot near = null; foreach (var h in UnityEngine.Object.FindObjectsByType<HidingSpot>(FindObjectsSortMode.None)) if (!near || Vector3.Distance(h.transform.position, new Vector3(3.6f, 0, 18.5f)) < Vector3.Distance(near.transform.position, new Vector3(3.6f, 0, 18.5f))) near = h; fp.EnterHiding(near); }
else At(2.2f, 15f, 90);
while (Time.time - t0 < 22f) { string now = "vis " + set.Standee.IsVisible + " hunt " + gd.ScriptedHunt + " hidden " + fp.IsHidden + " door shut " + dress.IsShut + " locked " + dress.Locked + " quiet " + o.Quiet + " intro " + o.Introduced;
  if (now != last) { log.Append((Time.time - t0).ToString("0.0") + "s " + now + " gap " + Vector3.Distance(set.Standee.Mover.position, pl.position).ToString("0.0") + "\n"); last = now; } if (o.Introduced) break; await Wait(0.1f); }
return mode + "\n" + log.ToString();
