using System.Collections.Generic;
using UnityEngine;

namespace RecordedRoom.World
{
    /// <summary>
    /// 크기를 메시에 직접 구운 상자. UV를 월드 미터 단위로 계산해서 벽·바닥 질감이 늘어나지 않고 이어진다.
    /// </summary>
    public static class BoxMesh
    {
        static readonly Vector3[] FaceNormals = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };

        public static Mesh Build(Vector3 worldCenter, Vector3 size)
        {
            var verts = new List<Vector3>(24);
            var uvs = new List<Vector2>(24);
            var tris = new List<int>(36);
            Vector3 h = size * 0.5f;

            foreach (var n in FaceNormals)
            {
                Vector3 t1 = Mathf.Abs(n.y) > 0.5f ? Vector3.right : Vector3.up;
                Vector3 t2 = Vector3.Cross(n, t1);
                Vector3 baseP = Vector3.Scale(n, h);
                Vector3 a1 = Vector3.Scale(t1, h), a2 = Vector3.Scale(t2, h);
                Vector3 q0 = baseP - a1 - a2, q1 = baseP - a1 + a2, q2 = baseP + a1 + a2, q3 = baseP + a1 - a2;

                int start = verts.Count;
                AddVertex(verts, uvs, q0, worldCenter, n);
                AddVertex(verts, uvs, q1, worldCenter, n);
                AddVertex(verts, uvs, q2, worldCenter, n);
                AddVertex(verts, uvs, q3, worldCenter, n);

                // 면이 바깥을 보도록 감는 방향을 맞춘다
                if (Vector3.Dot(Vector3.Cross(q1 - q0, q2 - q0), n) < 0f)
                    tris.AddRange(new[] { start, start + 2, start + 1, start, start + 3, start + 2 });
                else
                    tris.AddRange(new[] { start, start + 1, start + 2, start, start + 2, start + 3 });
            }

            var mesh = new Mesh { name = "Box" };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        static void AddVertex(List<Vector3> verts, List<Vector2> uvs, Vector3 local, Vector3 center, Vector3 n)
        {
            verts.Add(local);
            Vector3 w = center + local;
            uvs.Add(Mathf.Abs(n.x) > 0.5f ? new Vector2(w.z, w.y) : Mathf.Abs(n.z) > 0.5f ? new Vector2(w.x, w.y) : new Vector2(w.x, w.z));
        }
    }
}
