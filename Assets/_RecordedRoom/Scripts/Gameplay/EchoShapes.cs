using System.Collections.Generic;
using UnityEngine;

namespace RecordedRoom.Gameplay
{
    /// <summary>테이프 흔적의 모양: 그것의 서 있는 형체와 발자국.</summary>
    public static class EchoShapes
    {
        static Mesh footprint;

        /// <summary>실제 모형을 굳혀 하나의 메시로 만든다. 원점은 발밑, 앞은 +Z.</summary>
        public static Mesh Silhouette(PresenceBody body)
        {
            var parts = new List<CombineInstance>();
            Matrix4x4 toLocal = body.Mover.worldToLocalMatrix;
            foreach (var r in body.GetComponentsInChildren<Renderer>(true))
            {
                Mesh mesh = null;
                if (r is SkinnedMeshRenderer skin)
                {
                    mesh = new Mesh();
                    skin.BakeMesh(mesh, true);
                }
                else if (r.TryGetComponent(out MeshFilter filter)) mesh = filter.sharedMesh;
                if (!mesh || !mesh.isReadable) continue;
                for (int i = 0; i < mesh.subMeshCount; i++)
                    parts.Add(new CombineInstance { mesh = mesh, subMeshIndex = i, transform = toLocal * r.transform.localToWorldMatrix });
            }
            if (parts.Count == 0) return null;
            var whole = new Mesh { name = "EchoSilhouette", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            whole.CombineMeshes(parts.ToArray(), true, true);
            whole.RecalculateBounds();
            foreach (var p in parts)
                if (string.IsNullOrEmpty(p.mesh.name)) Object.Destroy(p.mesh); // 방금 구운 것만
            return whole;
        }

        /// <summary>바닥에 눕힌 발자국: 둥근 발바닥과 발가락 셋.</summary>
        public static Mesh Footprint
        {
            get
            {
                if (footprint) return footprint;
                var points = new List<Vector3>();
                var triangles = new List<int>();
                Oval(points, triangles, new Vector2(0f, -0.04f), new Vector2(0.085f, 0.14f));
                for (int i = -1; i <= 1; i++) Oval(points, triangles, new Vector2(i * 0.068f, 0.155f - Mathf.Abs(i) * 0.025f), new Vector2(0.03f, 0.045f));
                footprint = new Mesh { name = "EchoFootprint" };
                footprint.SetVertices(points);
                footprint.SetTriangles(triangles, 0);
                footprint.RecalculateNormals();
                return footprint;
            }
        }

        static void Oval(List<Vector3> points, List<int> triangles, Vector2 center, Vector2 radius)
        {
            const int n = 20;
            int first = points.Count;
            points.Add(new Vector3(center.x, 0f, center.y));
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2f / n;
                points.Add(new Vector3(center.x + Mathf.Sin(a) * radius.x, 0f, center.y + Mathf.Cos(a) * radius.y));
                triangles.Add(first);
                triangles.Add(first + 1 + i);
                triangles.Add(first + 1 + (i + 1) % n);
            }
        }
    }
}
