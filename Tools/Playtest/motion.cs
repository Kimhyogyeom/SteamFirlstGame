// 뭉이 몸짓 시험: 서 있기·걷기·달리기·비명·잡기를 옆과 앞에서 찍고, 디딘 발이 미끄러진 거리와 무릎이 꺾인 방향을 잰다.
// 준비: Play 모드, PlayerPrefs tutorialDone=1, ch1.checkpoint=1. 약 25초. 사진은 Temp/shots/m_*.png
using RecordedRoom.Chapter; using RecordedRoom.Player; using RecordedRoom.Gameplay;
var gd = RecordedRoom.GameDirector.Instance; var o = ChapterObjectives.Instance; var log = new System.Text.StringBuilder();
while (!gd.IsPlaying) await System.Threading.Tasks.Task.Delay(50);
UnityEngine.Object.FindFirstObjectByType<Presence>().Dormant = true; o.Quiet = true;
var dir = System.IO.Path.Combine(Application.dataPath, "../Temp/shots/"); System.IO.Directory.CreateDirectory(dir);
var F = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
var body = (PresenceBody)typeof(Hauntings).GetField("peeker", F).GetValue(UnityEngine.Object.FindFirstObjectByType<Hauntings>());
var rig = (MascotRig)typeof(PresenceBody).GetField("rig", F).GetValue(body);
var fp = UnityEngine.Object.FindFirstObjectByType<FirstPersonController>(); fp.enabled = false; var cam = Camera.main.transform; var mover = body.Mover;
foreach (var r in cam.GetComponentsInChildren<Renderer>()) r.enabled = false;
var lamp = new GameObject("TestLamp").AddComponent<Light>(); lamp.type = LightType.Point; lamp.range = 12; lamp.intensity = 5;
async System.Threading.Tasks.Task Frame() { int f = Time.frameCount; while (Time.frameCount == f) await System.Threading.Tasks.Task.Yield(); }
// 카메라가 같이 움직이며 본다. view: 몸에서 본 카메라 자리
async System.Threading.Tasks.Task Run(string name, float speed, float s01, float seconds, Vector3 view, int shots, System.Action begin = null) {
  mover.SetPositionAndRotation(new Vector3(8.3f, 0, 16f), Quaternion.Euler(0, 0, 0)); body.SetVisible(true); begin?.Invoke();
  float t0 = Time.time, next = t0 + seconds * 0.45f, slip = 0, worst = 0, high = 0; int shot = 0, steps = body.Steps, frames = 0; var last = new Vector3[2]; bool bent = true;
  while (Time.time - t0 < seconds) {
    mover.position += mover.forward * speed * Time.deltaTime; body.Focus = mover.position + mover.forward * 5f + Vector3.up * 1.6f; body.Animate(s01);
    cam.position = mover.TransformPoint(view); cam.LookAt(mover.position + Vector3.up * (view.z < 1f && view.x == 0f ? 1.6f : 1.05f)); lamp.transform.position = cam.position + Vector3.up * 0.8f;
    for (int i = 0; i < 2; i++) { var a = rig.Foot[i].position; float d = Vector3.Distance(a, last[i]); if (frames > 10 && Time.deltaTime < 0.05f && a.y < 0.085f && last[i].y < 0.085f) { slip += d; worst = Mathf.Max(worst, d); } last[i] = a; high = Mathf.Max(high, a.y);
      var line = Vector3.Lerp(rig.Thigh[i].position, a, 0.5f); if (Vector3.Dot(rig.Shin[i].position - line, mover.forward) < -0.02f) bent = false; }
    frames++;
    if (shot < shots && Time.time >= next) { next += 0.17f; ScreenCapture.CaptureScreenshot(dir + "m_" + name + shot++ + ".png"); }
    await Frame(); }
  log.Append(name + ": steps " + (body.Steps - steps) + " in " + seconds + "s, slip " + (slip * 100).ToString("0.0") + "cm (worst frame " + (worst * 100).ToString("0.0") + "), foot height " + high.ToString("0.00") + ", knees forward " + bent + "\n"); await System.Threading.Tasks.Task.Delay(80); }
var side = new Vector3(1.9f, 1.1f, 0.3f); var front = new Vector3(0.5f, 1.45f, 2.3f);
await Run("1idle", 0, 0, 2f, front, 2); await Run("2walk", 0.8f, 0.28f, 2.4f, side, 4); await Run("3run", 3.8f, 1f, 1.9f, side, 4); await Run("4runf", 3.8f, 1f, 1.9f, front, 2);
await Run("5scream", 0, 0, 1.2f, front, 2, () => body.Scream(1.1f)); await Run("6grab", 0, 1, 1.2f, new Vector3(0, 1.6f, 0.95f), 2, () => body.Grab(1.2f));
body.SetVisible(false); UnityEngine.Object.Destroy(lamp.gameObject); return log.ToString();
