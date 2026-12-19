// 지하 괴물 시험: 대역은 볼 때 멈추고 안 볼 때 다가와 잡는지, 뭉이는 밸브 소리를 듣고 오는지. 준비: Play 모드, tutorialDone=1, ch1.checkpoint=3. 약 45초.
using RecordedRoom.Chapter; using RecordedRoom.Player; using RecordedRoom.Gameplay; using UnityEngine.AI;
var gd = RecordedRoom.GameDirector.Instance; var b = UnityEngine.Object.FindFirstObjectByType<Basement>(); var w = b.Watcher; var log = new System.Text.StringBuilder();
var fp = UnityEngine.Object.FindFirstObjectByType<FirstPersonController>(); var cc = fp.GetComponent<CharacterController>(); var pr = UnityEngine.Object.FindFirstObjectByType<Presence>();
var dir = System.IO.Path.Combine(Application.dataPath, "../Temp/shots/");
async System.Threading.Tasks.Task Wait(float s) { float t = Time.time + s; while (Time.time < t) await System.Threading.Tasks.Task.Delay(10); }
void At(float x, float z, float yaw) { cc.enabled = false; fp.transform.SetPositionAndRotation(new Vector3(x, 0.05f, z), Quaternion.Euler(0, yaw, 0)); cc.enabled = true; }
while (!gd.IsPlaying) await System.Threading.Tasks.Task.Delay(50);
// 1) 뭉이: 멀리서 깨어나 밸브 소리를 듣고 오는지
pr.WakeAt(new Vector3(105f, 0, 25f)); Valve near = null; foreach (var v in b.Set.Valves) if (v.transform.position.z < 16f) near = v;
At(near.transform.position.x + near.transform.forward.x * 0.8f, near.transform.position.z + near.transform.forward.z * 0.8f, near.transform.eulerAngles.y + 180f); await Wait(0.3f);
float d0 = pr.DistanceToPlayer; near.Interact(); await Wait(0.3f); string heardFar = pr.DebugState; pr.WakeAt(new Vector3(102f, 0, 15f)); await Wait(0.8f); near.Interact(); await Wait(0.4f);
log.Append("mungi far " + d0.ToString("0") + "m: " + heardFar + " | near " + pr.DistanceToPlayer.ToString("0") + "m: " + pr.DebugState); await Wait(1.8f); log.Append(" after1.8s " + pr.DistanceToPlayer.ToString("0.0") + "m\n"); pr.Dormant = true;
// 2) 대역: 보고 있으면 멈춘다
At(105.2f, 12.5f, 65f); w.Activate(); await Wait(0.3f);
fp.transform.rotation = Quaternion.Euler(0, -115f, 0); float a0 = w.Distance; await Wait(2.5f); float a1 = w.Distance; log.Append("unseen " + a0.ToString("0.0") + " -> " + a1.ToString("0.0"));
var fig = b.Set.Cast[0].Mover; void Face() { var t = fig.position - fp.transform.position; fp.transform.rotation = Quaternion.LookRotation(new Vector3(t.x, 0, t.z)); }
for (int i = 0; i < 40 && w.Distance > 4.2f; i++) await Wait(0.2f); Face(); await Wait(0.25f); float s0 = w.Distance; ScreenCapture.CaptureScreenshot(dir + "w1.png"); await Wait(1.5f); log.Append(" | seen=" + w.Seen + " " + s0.ToString("0.00") + " -> " + w.Distance.ToString("0.00"));
// 3) 오래 노려보면 물러난다
for (int i = 0; i < 40 && w.Distance < 6.5f; i++) await Wait(0.2f); log.Append(" | stare -> " + w.Distance.ToString("0.0") + "m");
// 4) 등을 돌리면 결국 잡힌다
for (float t = Time.time + 20f; Time.time < t && gd.IsPlaying;) { var away = fp.transform.position - fig.position; fp.transform.rotation = Quaternion.LookRotation(new Vector3(away.x, 0, away.z)); await Wait(0.1f); }
log.Append(" | caught=" + !gd.IsPlaying); await Wait(0.2f); ScreenCapture.CaptureScreenshot(dir + "w2.png"); await Wait(0.3f);
return log.ToString();
