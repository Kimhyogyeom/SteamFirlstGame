// 화면 점검: 정해진 자리마다 사진을 찍고, 프레임 시간을 잰다. 준비: Play 모드, tutorialDone=1, ch1.checkpoint=1(전기 켜진 위층). 약 30초.
using RecordedRoom.Chapter; using RecordedRoom.Player; using RecordedRoom.Gameplay;
var gd = RecordedRoom.GameDirector.Instance; var o = ChapterObjectives.Instance; var log = new System.Text.StringBuilder();
var fp = UnityEngine.Object.FindFirstObjectByType<FirstPersonController>(); var cc = fp.GetComponent<CharacterController>(); var pr = UnityEngine.Object.FindFirstObjectByType<Presence>();
var dir = System.IO.Path.Combine(Application.dataPath, "../Temp/shots/"); System.IO.Directory.CreateDirectory(dir);
while (!gd.IsPlaying) await System.Threading.Tasks.Task.Delay(50);
pr.Dormant = true; o.Quiet = true; foreach (var d in HauntedDoor.All) if (d.Id != "front") d.Snap(true);
async System.Threading.Tasks.Task Look(string n, float x, float z, float yaw) {
  pr.Dormant = true; cc.enabled = false; fp.transform.SetPositionAndRotation(new Vector3(x, 0.05f, z), Quaternion.Euler(0, yaw, 0)); cc.enabled = true;
  await System.Threading.Tasks.Task.Delay(1100); int f0 = Time.frameCount; float t0 = Time.realtimeSinceStartup; await System.Threading.Tasks.Task.Delay(500);
  log.Append(n + " " + ((Time.realtimeSinceStartup - t0) * 1000f / Mathf.Max(1, Time.frameCount - f0)).ToString("0.0") + "ms  ");
  ScreenCapture.CaptureScreenshot(dir + "v_" + n + ".png"); await System.Threading.Tasks.Task.Delay(120); }
await Look("01lobby", 6f, 1.2f, 10f); await Look("02office", 12.6f, 3.4f, 80f); await Look("03hall", 5.75f, 11f, 0f); await Look("04dressing", 4f, 15f, -60f);
await Look("05sound", 4f, 23f, -75f); await Look("06props", 4f, 31f, -40f); await Look("07studio", 8f, 15f, 60f); await Look("08control", 8f, 32f, 70f);
await Look("09pit", 105f, 1.2f, 10f); await Look("10tunnel", 105f, 10f, 0f); await Look("11boiler", 102.6f, 12.6f, -70f); await Look("12lift", 103f, 31.2f, 25f);
var beam = fp.GetComponentInChildren<Light>(); foreach (var l in fp.GetComponentsInChildren<Light>()) if (l.type == LightType.Spot) beam = l;
log.Append("\nbeam vs cam angle " + Vector3.Angle(beam.transform.forward, Camera.main.transform.forward).ToString("0.0") + " camPitch " + Camera.main.transform.eulerAngles.x.ToString("0.0") + " beamPitch " + beam.transform.eulerAngles.x.ToString("0.0") + " res " + Screen.width + "x" + Screen.height);
return log.ToString();
