// 챕터 1을 키보드 입력만으로 진행하는 자동 시험. 약 25초씩 끊어 실행하며, 다시 실행하면 이어서 한다.
// 준비: Play 모드, PlayerPrefs tutorialDone=1, ch1.checkpoint 삭제. 추격 전까지 뭉이는 재워 두고 "길과 퍼즐이 막히지 않는지"를 본다.
using UnityEngine.InputSystem; using UnityEngine.InputSystem.LowLevel; using UnityEngine.AI;
using RecordedRoom.Chapter; using RecordedRoom.Player; using RecordedRoom.Gameplay;
var old = InputSystem.settings.backgroundBehavior; var oldE = InputSystem.settings.editorInputBehaviorInPlayMode;
InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
var log = new System.Text.StringBuilder(); var o = ChapterObjectives.Instance; var gd = RecordedRoom.GameDirector.Instance;
var fp = UnityEngine.Object.FindFirstObjectByType<FirstPersonController>(); var pl = fp.transform; var cam = Camera.main.transform; var rec = fp.GetComponent<TapeRecorder>();
var pr = UnityEngine.Object.FindFirstObjectByType<Presence>(); var pitch = typeof(FirstPersonController).GetField("pitch", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
float end = Time.realtimeSinceStartup + 25f; int doors = 0;
void Keys(params Key[] k) => InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(k));
async System.Threading.Tasks.Task Tap(Key k) { Keys(k); await System.Threading.Tasks.Task.Delay(60); Keys(); await System.Threading.Tasks.Task.Delay(60); }
void Aim(Vector3 p) { var d = p - cam.position; pl.rotation = Quaternion.LookRotation(new Vector3(d.x, 0, d.z)); pitch.SetValue(fp, -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg); }
bool Spot(Vector3 target, float reach, bool needSight, out NavMeshPath best) {
  best = null; float bestLen = 1e9f; NavMesh.SamplePosition(pl.position, out var from, 1.5f, -1);
  for (int r = 0; r < 5; r++) for (int a = 0; a < 16; a++) {
    float rad = 0.6f + r * (reach - 0.6f) / 4f; var q = target + Quaternion.Euler(0, a * 22.5f, 0) * Vector3.forward * rad; q.y = 0.05f;
    if (!NavMesh.SamplePosition(q, out var h, 0.25f, -1)) continue;
    if (needSight && Physics.Linecast(h.position + Vector3.up * 1.6f, target, out var hit, ~0, QueryTriggerInteraction.Ignore) && (hit.collider.transform.position - target).magnitude > 0.1f) continue;
    var p = new NavMeshPath(); if (!NavMesh.CalculatePath(from.position, h.position, -1, p) || p.status != NavMeshPathStatus.PathComplete) continue;
    float l = 0; for (int i = 1; i < p.corners.Length; i++) l += Vector3.Distance(p.corners[i - 1], p.corners[i]); if (l < bestLen) { bestLen = l; best = p; } }
  return best != null; }
async System.Threading.Tasks.Task<bool> Walk(NavMeshPath path, bool run) {
  float stuck = 0; var last = pl.position;
  for (int i = 1; i < path.corners.Length;) {
    if (Time.realtimeSinceStartup > end || !gd.IsPlaying) { Keys(); return false; }
    var d = path.corners[i] - pl.position; d.y = 0; if (d.magnitude < 0.25f) { i++; continue; }
    // 닫힌 문은 E로 열고, 사건으로 잠긴 문은 기다린다
    if (Physics.Raycast(cam.position, d.normalized, out var dh, 1.1f, ~0, QueryTriggerInteraction.Ignore) && dh.collider.TryGetComponent<DoorLeaf>(out var leaf) && leaf.Door.IsClosed) {
      Keys(); stuck = 0; Aim(dh.point); await System.Threading.Tasks.Task.Delay(60); if (!leaf.Door.Locked) { await Tap(Key.E); doors++; } await System.Threading.Tasks.Task.Delay(350); continue; }
    pl.rotation = Quaternion.LookRotation(d); pitch.SetValue(fp, 0f); if (run) Keys(Key.W, Key.LeftShift); else Keys(Key.W);
    await System.Threading.Tasks.Task.Delay(15);
    stuck = (pl.position - last).magnitude < 0.004f ? stuck + 1 : 0; last = pl.position; if (stuck > 60) { log.Append(" STUCK@" + pl.position.ToString("F1")); Keys(); return false; } }
  Keys(); return true; }
Time.timeScale = 2f; if (fp.IsHidden) await Tap(Key.E);
try {
  while (Time.realtimeSinceStartup < end && gd.IsPlaying) {
    bool chase = o.Current == ChapterObjectives.Stage.Escape; if (!chase) pr.Dormant = true; if (o.InBasement && o.Basement.Watcher.Active) o.Basement.Watcher.Retire();
    if (o.Quiet && !gd.ScriptedHunt && (!chase || !fp.InputEnabled) && o.Current != ChapterObjectives.Stage.WaitLift) { await System.Threading.Tasks.Task.Delay(50); continue; } // 큰 사건이 끝나기를 기다린다
    if (o.Current == ChapterObjectives.Stage.WaitLift && !o.Basement.Set.Motor.Ready) {
      var gate = o.Basement.Set.Gate.transform.position; if (gate.y < 3f) { await System.Threading.Tasks.Task.Delay(50); continue; }
      if (NavMesh.SamplePosition(new Vector3(108.5f, 0, 39.1f), out var cabin, 0.5f, -1)) { var cp = new NavMeshPath(); NavMesh.CalculatePath(pl.position, cabin.position, -1, cp); await Walk(cp, true); log.Append(" cabin " + cp.status); while (gd.IsPlaying && Time.realtimeSinceStartup < end) await System.Threading.Tasks.Task.Delay(50); } break; }
    if (o.Current == ChapterObjectives.Stage.SongOrder) {
      int want = o.Basement.Set.Lock.Order[o.Basement.Set.Lock.Progress]; SongToy toy = null; foreach (var s in o.Basement.Set.Toys) if (s.Note == want) toy = s;
      if (!Spot(toy.transform.position, 1.5f, true, out var toToy)) { log.Append(" UNREACHABLE toy" + want); break; } if (!await Walk(toToy, false)) break;
      Aim(toy.transform.position); await System.Threading.Tasks.Task.Delay(80); await Tap(Key.R); await Tap(Key.E); await System.Threading.Tasks.Task.Delay(700); await Tap(Key.R);
      if (!Spot(o.Basement.Set.Lock.transform.position, 1.4f, true, out var toLock) || !await Walk(toLock, false)) break;
      int had = o.Basement.Set.Lock.Progress; await Tap(Key.Q); await System.Threading.Tasks.Task.Delay(1000); log.Append((o.Basement.Set.Lock.Progress > had ? " ok" : " FAIL") + " song" + want); if (o.Basement.Set.Lock.Progress == had) break; continue; }
    if (!o.FindTarget(out var t)) { log.Append(" NO TARGET"); break; }
    var before = o.Current; int fuses = o.FusesFound; bool far = before == ChapterObjectives.Stage.RecordPassword || before == ChapterObjectives.Stage.PlayPassword;
    if (!Spot(t, far ? 2.6f : t.y < 0.3f ? 1.1f : 1.7f, !far, out var path)) { log.Append(" UNREACHABLE " + before + " " + t.ToString("F1")); break; }
    if (!await Walk(path, chase)) break;
    Aim(t); await System.Threading.Tasks.Task.Delay(80);
    if (before == ChapterObjectives.Stage.RecordPassword) { await Tap(Key.R); float lim = Time.realtimeSinceStartup + 6; while (o.Current == before && Time.realtimeSinceStartup < lim) await System.Threading.Tasks.Task.Delay(50); await Tap(Key.R); }
    else if (before == ChapterObjectives.Stage.PlayPassword) { await Tap(Key.Q); float lim = Time.realtimeSinceStartup + 8; while (o.Current == before && Time.realtimeSinceStartup < lim) await System.Threading.Tasks.Task.Delay(50); }
    else if (before == ChapterObjectives.Stage.Valves) { int open = o.Basement.ValvesOpen; for (int i = 0; i < 4; i++) { Aim(t); await Tap(Key.E); await System.Threading.Tasks.Task.Delay(500); } if (o.Basement.ValvesOpen == open) { log.Append(" FAIL valve"); break; } log.Append(" ok valve"); continue; }
    else if (before == ChapterObjectives.Stage.WaitLift) { await Tap(Key.E); await System.Threading.Tasks.Task.Delay(200); log.Append(o.Basement.Set.Motor.Ready ? " FAIL motor" : " ok motor"); continue; }
    else if (chase) { await Tap(Key.E); while (o.Current == before && gd.IsPlaying && Time.realtimeSinceStartup < end) await System.Threading.Tasks.Task.Delay(50); }
    else await Tap(Key.E);
    await System.Threading.Tasks.Task.Delay(100);
    log.Append((o.Current == before && o.FusesFound == fuses && gd.IsPlaying ? " FAIL " : " ok ") + before + "@" + Time.timeSinceLevelLoad.ToString("0") + "s");
    if (o.Current == before && o.FusesFound == fuses) break;
  }
} finally { Keys(); Time.timeScale = 1f; InputSystem.settings.backgroundBehavior = old; InputSystem.settings.editorInputBehaviorInPlayMode = oldE; }
return log + " doorsOpened=" + doors + " quiet=" + o.Quiet + "\nstage=" + o.Current + " fuses=" + o.FusesFound + " playing=" + gd.IsPlaying + " player=" + pl.position.ToString("F1") + " gap=" + pr.DistanceToPlayer.ToString("0.0");
