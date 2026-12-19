using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace RecordedRoom.EditorTools
{
    /// <summary>
    /// 뭉이의 몸을 수식(거리 함수)으로 빚어 하나로 이어진 메시로 만든다. 솜뭉치 굴곡과 보풀이 표면에 새겨진다.
    /// </summary>
    public static class MascotSculptor
    {
        const string Folder = "Assets/_RecordedRoom/Art/Meshes";

        public static Mesh Torso() => Build("Mascot_Torso", new Bounds(new Vector3(0f, 1.3f, 0.02f), new Vector3(1f, 1.1f, 0.9f)), 0.024f, p =>
        {
            float d = Ball(p, 0f, 1.28f, 0f, 0.31f);
            d = Blend(d, Ball(p, -0.18f, 1.4f, 0.04f, 0.2f), 0.07f);
            d = Blend(d, Ball(p, 0.19f, 1.38f, 0.02f, 0.21f), 0.07f);
            d = Blend(d, Ball(p, 0f, 1.52f, 0.02f, 0.2f), 0.08f);
            d = Blend(d, Ball(p, -0.13f, 1.08f, 0.05f, 0.2f), 0.07f);
            d = Blend(d, Ball(p, 0.14f, 1.06f, -0.02f, 0.2f), 0.07f);
            d = Blend(d, Rod(p, new Vector3(0f, 1.5f, 0f), new Vector3(0f, 1.82f, 0.05f), 0.065f), 0.06f);
            return d - Wool(p, 0.03f);
        });

        public static Mesh Head() => Build("Mascot_Head", new Bounds(new Vector3(0f, 0.22f, 0f), new Vector3(0.9f, 0.8f, 0.75f)), 0.016f, p =>
        {
            float d = Egg(p, new Vector3(0f, 0.2f, 0f), new Vector3(0.27f, 0.25f, 0.23f));
            d = Blend(d, Ball(p, -0.15f, 0.42f, -0.07f, 0.11f), 0.05f);
            d = Blend(d, Ball(p, 0.02f, 0.46f, -0.06f, 0.12f), 0.05f);
            d = Blend(d, Ball(p, 0.17f, 0.41f, -0.07f, 0.11f), 0.05f);
            d = Blend(d, Rod(p, new Vector3(-0.22f, 0.24f, 0f), new Vector3(-0.36f, 0.1f, 0.01f), 0.05f), 0.04f);
            d = Blend(d, Rod(p, new Vector3(0.22f, 0.24f, 0f), new Vector3(0.36f, 0.13f, 0.01f), 0.05f), 0.04f);
            d -= Wool(p, 0.014f);
            // 귀 쪽으로 휘어 올라간 입과 움푹 꺼진 눈자리를 파낸다
            var m = new Vector3(p.x, p.y - MouthY(p.x), p.z);
            d = Carve(d, Egg(m, new Vector3(0f, 0f, 0.22f), new Vector3(0.2f, 0.05f, 0.13f)), 0.012f);
            d = Carve(d, Ball(p, -0.1f, 0.25f, 0.25f, 0.055f), 0.03f);
            d = Carve(d, Ball(p, 0.1f, 0.25f, 0.25f, 0.055f), 0.03f);
            return d;
        });

        public static Mesh Arm() => Build("Mascot_Arm", new Bounds(new Vector3(0f, -0.65f, 0.03f), new Vector3(0.45f, 1.6f, 0.45f)), 0.022f, p =>
        {
            float d = Rod(p, Vector3.zero, new Vector3(0f, -0.58f, -0.02f), 0.06f);
            d = Blend(d, Rod(p, new Vector3(0f, -0.58f, -0.02f), new Vector3(0f, -1.14f, 0.05f), 0.045f), 0.03f);
            d = Blend(d, Egg(p, new Vector3(0f, -1.23f, 0.06f), new Vector3(0.08f, 0.1f, 0.06f)), 0.03f);
            for (int i = -1; i <= 1; i++)
                d = Blend(d, Rod(p, new Vector3(i * 0.045f, -1.28f, 0.07f), new Vector3(i * 0.06f, -1.38f, 0.1f), 0.024f), 0.015f);
            return d - Wool(p, 0.008f);
        });

        public static Mesh Leg() => Build("Mascot_Leg", new Bounds(new Vector3(0f, -0.5f, 0.05f), new Vector3(0.45f, 1.3f, 0.55f)), 0.022f, p =>
        {
            float d = Rod(p, Vector3.zero, new Vector3(0f, -0.48f, 0.03f), 0.075f);
            d = Blend(d, Rod(p, new Vector3(0f, -0.48f, 0.03f), new Vector3(0f, -0.92f, 0f), 0.055f), 0.03f);
            d = Blend(d, Egg(p, new Vector3(0f, -0.95f, 0.07f), new Vector3(0.09f, 0.06f, 0.16f)), 0.03f);
            return d - Wool(p, 0.008f);
        });

        /// <summary>입 중심선 높이. 양 끝이 위로 휜다.</summary>
        public static float MouthY(float x) => 0.085f + 1.6f * x * x;

        /// <summary>얼굴 앞면의 z (이빨·바늘땀을 붙일 때 쓴다).</summary>
        public static float FaceZ(float x, float y)
        {
            float a = x / 0.27f, b = (y - 0.2f) / 0.25f;
            return 0.23f * Mathf.Sqrt(Mathf.Max(0f, 1f - a * a - b * b));
        }

        // ---------- 거리 함수 ----------

        static float Ball(Vector3 p, float x, float y, float z, float r) => (p - new Vector3(x, y, z)).magnitude - r;

        static float Egg(Vector3 p, Vector3 c, Vector3 r)
        {
            Vector3 q = p - c;
            float k0 = new Vector3(q.x / r.x, q.y / r.y, q.z / r.z).magnitude;
            float k1 = new Vector3(q.x / (r.x * r.x), q.y / (r.y * r.y), q.z / (r.z * r.z)).magnitude;
            return k1 < 1e-5f ? -Mathf.Min(r.x, Mathf.Min(r.y, r.z)) : k0 * (k0 - 1f) / k1;
        }

        static float Rod(Vector3 p, Vector3 a, Vector3 b, float r)
        {
            Vector3 ab = b - a;
            float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / ab.sqrMagnitude);
            return (p - a - ab * t).magnitude - r;
        }

        static float Blend(float a, float b, float k)
        {
            float h = Mathf.Max(k - Mathf.Abs(a - b), 0f) / k;
            return Mathf.Min(a, b) - h * h * k * 0.25f;
        }

        static float Carve(float body, float hole, float k) => -Blend(-body, hole, k);

        static float Wool(Vector3 p, float lump)
        {
            float n = Mathf.Sin(p.x * 19f + 1.3f) * Mathf.Sin(p.y * 17f + 0.7f) * Mathf.Sin(p.z * 21f + 2.1f);
            float fuzz = Mathf.PerlinNoise(p.x * 38f + p.z * 23f + 50f, p.y * 38f + p.z * 17f + 50f) - 0.5f;
            return n * lump + fuzz * 0.012f;
        }

        // ---------- 메시로 바꾸기 (surface nets) ----------

        static Mesh Build(string name, Bounds area, float cell, Func<Vector3, float> sdf)
        {
            Vector3Int n = Vector3Int.CeilToInt(area.size / cell);
            int sx = n.x + 1, sy = n.y + 1;
            int At(int x, int y, int z) => x + sx * (y + sy * z);
            Vector3 Point(int x, int y, int z) => area.min + new Vector3(x, y, z) * cell;

            var field = new float[sx * sy * (n.z + 1)];
            for (int z = 0; z <= n.z; z++)
                for (int y = 0; y <= n.y; y++)
                    for (int x = 0; x <= n.x; x++)
                        field[At(x, y, z)] = sdf(Point(x, y, z));

            var index = new int[field.Length];
            var verts = new List<Vector3>();
            for (int z = 0; z < n.z; z++)
                for (int y = 0; y < n.y; y++)
                    for (int x = 0; x < n.x; x++)
                    {
                        index[At(x, y, z)] = -1;
                        Vector3 sum = Vector3.zero;
                        int hits = 0;
                        for (int c = 0; c < 8; c++)
                            for (int axis = 0; axis < 3; axis++)
                            {
                                if ((c >> axis & 1) != 0) continue;
                                int e = c | 1 << axis;
                                float a = field[At(x + (c & 1), y + (c >> 1 & 1), z + (c >> 2 & 1))];
                                float b = field[At(x + (e & 1), y + (e >> 1 & 1), z + (e >> 2 & 1))];
                                if (a < 0f == b < 0f) continue;
                                sum += Vector3.Lerp(Point(x + (c & 1), y + (c >> 1 & 1), z + (c >> 2 & 1)),
                                                    Point(x + (e & 1), y + (e >> 1 & 1), z + (e >> 2 & 1)), a / (a - b));
                                hits++;
                            }
                        if (hits == 0) continue;
                        index[At(x, y, z)] = verts.Count;
                        verts.Add(sum / hits);
                    }

            var normals = new List<Vector3>(verts.Count);
            var uvs = new List<Vector2>(verts.Count);
            const float h = 0.006f;
            foreach (var v in verts)
            {
                normals.Add(new Vector3(sdf(v + Vector3.right * h) - sdf(v - Vector3.right * h),
                                        sdf(v + Vector3.up * h) - sdf(v - Vector3.up * h),
                                        sdf(v + Vector3.forward * h) - sdf(v - Vector3.forward * h)).normalized);
                uvs.Add(new Vector2(v.x + v.z * 0.7f, v.y + v.z * 0.3f));
            }

            var tris = new List<int>();
            void Quad(int a, int b, int c, int d)
            {
                Tri(a, b, c);
                Tri(a, c, d);
            }
            void Tri(int a, int b, int c)
            {
                Vector3 face = Vector3.Cross(verts[b] - verts[a], verts[c] - verts[a]);
                if (Vector3.Dot(face, normals[a] + normals[b] + normals[c]) < 0f) (b, c) = (c, b);
                tris.Add(a); tris.Add(b); tris.Add(c);
            }
            for (int z = 1; z < n.z; z++)
                for (int y = 1; y < n.y; y++)
                    for (int x = 1; x < n.x; x++)
                    {
                        bool inside = field[At(x, y, z)] < 0f;
                        if (inside != field[At(x + 1, y, z)] < 0f)
                            Quad(index[At(x, y, z)], index[At(x, y - 1, z)], index[At(x, y - 1, z - 1)], index[At(x, y, z - 1)]);
                        if (inside != field[At(x, y + 1, z)] < 0f)
                            Quad(index[At(x, y, z)], index[At(x - 1, y, z)], index[At(x - 1, y, z - 1)], index[At(x, y, z - 1)]);
                        if (inside != field[At(x, y, z + 1)] < 0f)
                            Quad(index[At(x, y, z)], index[At(x - 1, y, z)], index[At(x - 1, y - 1, z)], index[At(x, y - 1, z)]);
                    }

            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/_RecordedRoom/Art", "Meshes");
            string path = $"{Folder}/{name}.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool isNew = !mesh;
            if (isNew) mesh = new Mesh();
            mesh.Clear();
            mesh.name = name;
            mesh.SetVertices(verts);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            if (isNew) AssetDatabase.CreateAsset(mesh, path);
            EditorUtility.SetDirty(mesh);
            return mesh;
        }
    }
}
