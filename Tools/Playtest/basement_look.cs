// 지하 점검: 모든 방·밸브·오리에 걸어갈 수 있는지 + 방마다 사진. 준비: Play 모드, PlayerPrefs tutorialDone=1, ch1.checkpoint=3. 약 20초.
using RecordedRoom.Chapter; using RecordedRoom.Player; using RecordedRoom.Gameplay; using UnityEngine.AI;
var gd = RecordedRoom.GameDirector.Instance; var b = UnityEngine.Object.FindFirstObjectByType<Basement>(); var log = new System.Text.StringBuilder();
var fp = UnityEngine.Object.FindFirstObjectByType<FirstPersonController>(); var cc = fp.GetComponent<CharacterController>();
var dir = System.IO.Path.Combine(Application.dataPath, "../Temp/shots/"); System.IO.Directory.CreateDirectory(dir);
while (!gd.IsPlaying) await System.Threading.Tasks.Task.Delay(50);
await System.Threading.Tasks.Task.Delay(2500);
log.Append("player=" + fp.transform.position.ToString("F1") + " stage=" + ChapterObjectives.Instance.Current + "\n");
bool Reach(Vector3 t, float r) { NavMesh.SamplePosition(b.Set.Landing, out var a, 2f, -1); for (int i = 0; i < 24; i++) { var q = t + Quaternion.Euler(0, i * 15, 0) * Vector3.forward * r; q.y = 0.05f; if (!NavMesh.SamplePosition(q, out var h, 0.25f, -1)) continue; var p = new NavMeshPath(); NavMesh.CalculatePath(a.position, h.position, -1, p); if (p.status == NavMeshPathStatus.PathComplete) return true; } return false; }
foreach (var v in b.Set.Valves) log.Append("valve " + v.transform.position.ToString("F1") + " " + Reach(v.transform.position, 0.8f) + "\n");
foreach (var t in b.Set.Toys) log.Append("toy" + t.Note + " " + t.transform.position.ToString("F1") + " " + Reach(t.transform.position, 1f) + "\n");
foreach (var w in b.Set.Lower) log.Append("wander " + w.transform.position.ToString("F1") + " " + Reach(w.transform.position, 0.2f) + "\n");
log.Append("lock " + Reach(b.Set.Lock.transform.position, 0.9f) + " call " + Reach(b.Set.Call.transform.position, 0.8f) + "(막혀 있어야 함) order=" + string.Join(",", b.Set.Lock.Order) + "\n");
async System.Threading.Tasks.Task Look(string n, float x, float z, float yaw) { cc.enabled = false; fp.transform.SetPositionAndRotation(new Vector3(x, 0.05f, z), Quaternion.Euler(0, yaw, 0)); cc.enabled = true; await System.Threading.Tasks.Task.Delay(900); ScreenCapture.CaptureScreenshot(dir + "b_" + n + ".png"); await System.Threading.Tasks.Task.Delay(120); }
await Look("1pit", 105f, 1.2f, 10f); await Look("2tunnel", 105f, 9f, 0f); await Look("3boiler", 102.6f, 12.6f, -70f); await Look("4pump", 102.6f, 26f, -100f);
await Look("5set", 108.4f, 13f, 50f); await Look("6lock", 105.6f, 27.6f, 8f); await Look("7lift", 103f, 31.2f, 25f); await Look("8valve", b.Set.Valves[0].transform.position.x + b.Set.Valves[0].transform.forward.x * 1.3f, b.Set.Valves[0].transform.position.z + b.Set.Valves[0].transform.forward.z * 1.3f, b.Set.Valves[0].transform.eulerAngles.y + 180f);
return log.ToString();
