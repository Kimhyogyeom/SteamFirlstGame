// 추격전을 키보드 입력으로 실제 탈출해 보는 시험. Play 모드 + 체크포인트 2에서 실행. Play를 누르고 6초쯤 뒤 바로 돌린다(늦으면 가만히 서 있다 잡힌다).
using UnityEngine.InputSystem; using UnityEngine.InputSystem.LowLevel; using UnityEngine.AI;
var old = InputSystem.settings.backgroundBehavior; var oldE = InputSystem.settings.editorInputBehaviorInPlayMode;
InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
var sb = new System.Text.StringBuilder(); var gd = RecordedRoom.GameDirector.Instance; var o = RecordedRoom.Chapter.ChapterObjectives.Instance;
var pl = GameObject.Find("Player").transform; var pr = UnityEngine.Object.FindFirstObjectByType<RecordedRoom.Gameplay.Presence>();
float Len(Vector3 a, Vector3 b, out NavMeshPathStatus st){ var p=new NavMeshPath(); NavMesh.SamplePosition(a,out var x,2f,-1); NavMesh.SamplePosition(b,out var y,2f,-1); NavMesh.CalculatePath(x.position,y.position,-1,p); st=p.status; float l=0; for(int k=1;k<p.corners.Length;k++) l+=Vector3.Distance(p.corners[k-1],p.corners[k]); return l; }
try {
 var r=new[]{new Vector3(6,0,1.6f),new Vector3(15,0,3.5f),new Vector3(1.2f,0,15),new Vector3(1.2f,0,23),new Vector3(0,0,33),new Vector3(5.5f,0,12.3f),new Vector3(1.2f,0,23),new Vector3(6,0,32),new Vector3(6,0,1.2f)};
 float tot=0; for(int k=1;k<r.Length;k++){ var l=Len(r[k-1],r[k],out var st); tot+=l; sb.Append(l.ToString("0")+(st==NavMeshPathStatus.PathComplete?"":"(!)")+" "); } sb.Append("total="+tot.ToString("0")+"m walk="+(tot/2.2f).ToString("0")+"s\n");
 float lim = Time.realtimeSinceStartup + 14; while (!o.ExitUnlocked && Time.realtimeSinceStartup < lim) await System.Threading.Tasks.Task.Delay(50);
 float t0 = Time.time; sb.Append("start t="+Time.timeSinceLevelLoad.ToString("0.0")+" gap="+pr.DistanceToPlayer.ToString("0.0")+" monster="+pr.transform.position.ToString("F1")+" p="+pl.position.ToString("F1")+"\n"); await System.Threading.Tasks.Task.Delay(800);
 var path = new NavMeshPath(); NavMesh.SamplePosition(new Vector3(5.9f,0,32f), out var a, 1.5f, -1); NavMesh.SamplePosition(new Vector3(6f,0,1f), out var b, 1.5f, -1); NavMesh.CalculatePath(a.position, b.position, -1, path);
 var wps = new System.Collections.Generic.List<Vector3>{ new Vector3(8f,0,32f), new Vector3(5.9f,0,32f) }; wps.AddRange(path.corners); sb.Append("path="+path.status+"\n");
 float minD = 99, nextLog = 0; int i = 0;
 while (i < wps.Count && Time.time - t0 < 25 && gd.IsPlaying) {
  var d = wps[i] - pl.position; d.y = 0; if (d.magnitude < 0.4f) { i++; continue; }
  pl.rotation = Quaternion.LookRotation(d); InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(Key.W, Key.LeftShift));
  minD = Mathf.Min(minD, pr.DistanceToPlayer); if (Time.time - t0 > nextLog) { nextLog += 1.5f; sb.Append("z"+pl.position.z.ToString("0")+" gap"+pr.DistanceToPlayer.ToString("0.0")+" | "); }
  await System.Threading.Tasks.Task.Delay(15);
 }
 sb.Append("\nend t="+(Time.time-t0).ToString("0.0")+" wp="+i+"/"+wps.Count+" alive="+gd.IsPlaying+" minGap="+minD.ToString("0.0")+" monster="+pr.transform.position.ToString("F1")+" p="+pl.position.ToString("F1"));
 pl.rotation = Quaternion.Euler(0,180,0); await System.Threading.Tasks.Task.Delay(60);
 InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(Key.E)); await System.Threading.Tasks.Task.Delay(150); sb.Append(" afterE playing="+gd.IsPlaying+" cp="+PlayerPrefs.GetInt("ch1.checkpoint",0));
} finally { InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState()); InputSystem.settings.backgroundBehavior = old; InputSystem.settings.editorInputBehaviorInPlayMode = oldE; }
return sb.ToString();
