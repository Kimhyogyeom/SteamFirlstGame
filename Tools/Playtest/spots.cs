// 숨긴 물건 자리 시험: 모든 자리를 하나씩 놓고, 걸어가서 보고 집을 수 있는지. 준비: Play 모드. 약 20초. 자리마다 사진을 남긴다.
using RecordedRoom.Chapter; using RecordedRoom.Player; using UnityEngine.AI;
var log = new System.Text.StringBuilder(); var dir = System.IO.Path.Combine(Application.dataPath, "../Temp/shots/"); System.IO.Directory.CreateDirectory(dir);
try { for (int i = 0; i < 3; i++) {
  Chapter1Builder.ForcedSpot = i; UnityEngine.SceneManagement.SceneManager.LoadScene("Chapter1"); await System.Threading.Tasks.Task.Delay(2500);
  foreach (var d in HauntedDoor.All) if (d.Id != "front") d.Snap(true);
  var eye = new GameObject("SpotCam").AddComponent<Camera>(); eye.fieldOfView = 60; eye.nearClipPlane = 0.05f;
  var lamp = eye.gameObject.AddComponent<Light>(); lamp.range = 6; lamp.intensity = 1.5f;
  NavMesh.SamplePosition(new Vector3(5.75f, 0, 13f), out var from, 2f, -1);
  foreach (var p in UnityEngine.Object.FindObjectsByType<Pickup>(FindObjectsSortMode.None)) {
    if (p.Id == "recorder") continue; var t = p.transform.position; bool ok = false; Vector3 stand = default; float best = 9f;
    for (int a = 0; a < 24; a++) for (float r = 0.6f; r <= 1.4f; r += 0.2f) {
      var q = t + Quaternion.Euler(0, a * 15f, 0) * Vector3.forward * r; q.y = 0.05f; if (!NavMesh.SamplePosition(q, out var h, 0.2f, -1)) continue;
      var path = new NavMeshPath(); var target = p.Id == "mastertape" ? new Vector3(8f, 0, 32f) : from.position; NavMesh.SamplePosition(target, out var s, 1f, -1);
      NavMesh.CalculatePath(s.position, h.position, -1, path); if (path.status != NavMeshPathStatus.PathComplete) continue;
      var e = h.position + Vector3.up * 1.6f; var c = p.GetComponent<BoxCollider>(); var aim = p.transform.TransformPoint(c.center);
      if (Physics.Raycast(e, aim - e, out var hit, 2.4f, ~0, QueryTriggerInteraction.Ignore) && hit.collider == c && (e - aim).magnitude < best) { ok = true; best = (e - aim).magnitude; stand = e; } }
    log.Append(i + " " + p.Id + " " + t.ToString("F2") + (ok ? " ok " + best.ToString("0.0") + "m" : " FAIL") + "\n");
    if (ok) { eye.transform.position = stand; eye.transform.LookAt(t); var rt = new RenderTexture(480, 270, 24); eye.targetTexture = rt; eye.Render(); RenderTexture.active = rt; var tex = new Texture2D(480, 270); tex.ReadPixels(new Rect(0, 0, 480, 270), 0, 0); RenderTexture.active = null; eye.targetTexture = null;
      System.IO.File.WriteAllBytes(dir + "spot_" + i + "_" + t.z.ToString("00") + ".png", tex.EncodeToPNG()); }
  } } } finally { Chapter1Builder.ForcedSpot = -1; }
return log.ToString();
