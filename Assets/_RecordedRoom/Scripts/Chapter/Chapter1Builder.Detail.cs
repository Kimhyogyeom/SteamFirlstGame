using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace RecordedRoom.Chapter
{
    /// <summary>
    /// 낡은 건물의 세부: 물 자국·곰팡이·금·손자국·낙서, 바닥의 종이와 부스러기, 천장 틀과 들보, 스튜디오 조명대와 막.
    /// 모두 부딪히지 않는 장식이라 길찾기와 진행에는 영향이 없다.
    /// </summary>
    public partial class Chapter1Builder
    {
        const float StudioHeight = 4.2f, HallHeight = 3.6f;

        readonly Dictionary<string, Material> decals = new Dictionary<string, Material>();
        Material decalBase;

        void RaiseCeilings()
        {
            studio.Height = StudioHeight;
            foreach (var s in new[] { pit, boiler, oldSet, liftHall }) s.Height = HallHeight;
        }

        float HeightOf(Space s) => s.Height > 0f ? s.Height : wallHeight;

        float CeilingAt(Vector3 p)
        {
            foreach (var r in rooms)
                if (p.x >= r.X0 && p.x <= r.X1 && p.z >= r.Z0 && p.z <= r.Z1) return HeightOf(r);
            return wallHeight;
        }

        void AddDetail()
        {
            Physics.SyncTransforms();
            decalBase = Resources.Load<Material>("Decals/Decal");
            var all = new List<Space>(rooms) { corridor };
            foreach (var s in all)
            {
                bool under = IsBasement(s);
                float walls = 2f * (s.X1 - s.X0 + s.Z1 - s.Z0);
                WallDecals(s, "leak", Mathf.RoundToInt(walls * (under ? 0.2f : 0.15f)), new Vector2(1.1f, 2.1f), 0f, true);
                WallDecals(s, "mold", Mathf.RoundToInt(walls * (under ? 0.14f : 0.07f)), new Vector2(0.8f, 1.8f), 0.6f);
                WallDecals(s, "crack", Mathf.RoundToInt(walls * 0.07f), new Vector2(0.8f, 1.6f), 1.5f);
                FloorDecals(s, "dirt", Mathf.RoundToInt(s.Area * 0.09f), new Vector2(1.2f, 2.8f));
                if (under) FloorDecals(s, "puddle", Mathf.RoundToInt(s.Area * 0.035f), new Vector2(0.8f, 2.2f));
                if (s != lobby && s != office) WallDecals(s, "hands", Mathf.Max(1, Mathf.RoundToInt(walls * 0.025f)), new Vector2(0.6f, 0.8f), 0.95f);
                WallDecals(s, "scribble", s == lobby ? 0 : 1, new Vector2(0.6f, 0.85f), 0.95f);
                CeilingDecals(s, Mathf.RoundToInt(s.Area * 0.04f));
                Papers(s, Mathf.RoundToInt(s.Area * (under ? 0.05f : 0.12f)));
                Rubble(s, Mathf.RoundToInt(walls * (under ? 0.7f : 0.3f)));
                if (under) Beams(s);
                else if (s != studio && s != props && s != sound) CeilingGrid(s);
            }
            StudioRig();
            Curtain(studio, new Vector3(7.6f, 0f, 27.75f), new Vector3(16.5f, 0f, 27.75f), 3.5f);
            Curtain(studio, new Vector3(20.75f, 0f, 12.3f), new Vector3(20.75f, 0f, 15.8f), 3.5f);
            Curtain(studio, new Vector3(20.75f, 0f, 24.3f), new Vector3(20.75f, 0f, 27.6f), 3.5f);
            Curtain(oldSet, new Vector3(119.75f, 0f, 10.6f), new Vector3(119.75f, 0f, 16.6f), 3.1f);
        }

        // ---------- 자국 ----------

        void WallDecals(Space s, string kind, int count, Vector2 size, float height, bool fromTop = false)
        {
            for (int i = 0, tries = 0; i < count && tries < count * 6; tries++)
            {
                float w = Random.Range(size.x, size.y);
                float y = fromTop ? HeightOf(s) - w * 0.5f - 0.02f : Mathf.Max(w * 0.5f, height + Random.Range(-0.2f, 0.3f));
                var from = new Vector3(Random.Range(s.X0 + 0.4f, s.X1 - 0.4f), y, Random.Range(s.Z0 + 0.4f, s.Z1 - 0.4f));
                Vector3 dir = Quaternion.Euler(0f, 90f * Random.Range(0, 4), 0f) * Vector3.forward;
                if (!Physics.Raycast(from, dir, out var hit, 30f, ~0, QueryTriggerInteraction.Ignore) || hit.collider.name != "Wall") continue;
                // 양 끝도 같은 벽이어야 문이나 모서리 밖으로 삐져나오지 않는다
                Vector3 side = Vector3.Cross(Vector3.up, dir) * (w * 0.5f);
                if (!SameWall(from + side, dir, hit) || !SameWall(from - side, dir, hit)) continue;
                i++;
                // 벽 아래쪽 페인트 판보다 살짝 앞에
                Decal(s, kind, hit.point + hit.normal * 0.034f, Quaternion.LookRotation(-hit.normal) * Quaternion.Euler(0f, 0f, kind == "crack" ? Random.Range(0f, 360f) : 0f), w);
            }
        }

        static bool SameWall(Vector3 from, Vector3 dir, RaycastHit hit) =>
            Physics.Raycast(from, dir, out var other, 30f, ~0, QueryTriggerInteraction.Ignore) && other.collider == hit.collider;

        void FloorDecals(Space s, string kind, int count, Vector2 size)
        {
            for (int i = 0; i < count; i++)
            {
                float w = Random.Range(size.x, size.y), m = w * 0.5f + 0.08f;
                if (s.X1 - s.X0 < m * 2f || s.Z1 - s.Z0 < m * 2f) continue;
                var p = new Vector3(Random.Range(s.X0 + m, s.X1 - m), 0.004f + i * 0.0003f + (kind == "puddle" ? 0.004f : 0f), Random.Range(s.Z0 + m, s.Z1 - m));
                Decal(s, kind, p, Quaternion.Euler(90f, Random.Range(0f, 360f), 0f), w);
            }
        }

        void CeilingDecals(Space s, int count)
        {
            for (int i = 0; i < count; i++)
            {
                float w = Random.Range(0.8f, 1.9f), m = w * 0.5f + 0.1f;
                if (s.X1 - s.X0 < m * 2f) continue;
                var p = new Vector3(Random.Range(s.X0 + m, s.X1 - m), HeightOf(s) - 0.004f - i * 0.0003f, Random.Range(s.Z0 + m, s.Z1 - m));
                Decal(s, Random.value < 0.6f ? "mold" : "dirt", p, Quaternion.Euler(-90f, Random.Range(0f, 360f), 0f), w);
            }
        }

        void Decal(Space s, string kind, Vector3 p, Quaternion facing, float width)
        {
            string name = kind + "_" + Random.Range(0, 2);
            if (!decals.TryGetValue(name, out var m))
            {
                var tex = Resources.Load<Texture2D>("Decals/" + name);
                if (!tex || !decalBase) return;
                m = new Material(decalBase) { name = name };
                m.SetTexture("_BaseMap", tex);
                m.SetFloat("_Smoothness", kind == "puddle" ? 0.92f : 0.12f);
                decals[name] = m;
            }
            var t = Primitive(PrimitiveType.Quad, s.Root, m);
            t.name = "Decal";
            t.SetPositionAndRotation(p, facing);
            t.localScale = new Vector3(width, width, 1f);
            t.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        // ---------- 바닥에 흩어진 것 ----------

        void Papers(Space s, int count)
        {
            for (int i = 0; i < count; i++)
            {
                var from = new Vector3(Random.Range(s.X0 + 0.3f, s.X1 - 0.3f), 1.9f, Random.Range(s.Z0 + 0.3f, s.Z1 - 0.3f));
                if (!Physics.Raycast(from, Vector3.down, out var hit, 2.2f, ~0, QueryTriggerInteraction.Ignore) || hit.collider.name != "Floor") continue;
                var t = Primitive(PrimitiveType.Quad, s.Root, catalog.paper);
                t.name = "Paper";
                t.SetPositionAndRotation(hit.point + Vector3.up * (0.008f + i * 0.0002f), Quaternion.Euler(90f + Random.Range(-2f, 2f), Random.Range(0f, 360f), 0f));
                t.localScale = new Vector3(0.21f, 0.297f, 1f);
            }
        }

        // 벽에서 떨어진 부스러기는 벽을 따라 쌓인다
        void Rubble(Space s, int count)
        {
            for (int i = 0; i < count; i++)
            {
                bool alongX = Random.value < (s.X1 - s.X0) / (s.X1 - s.X0 + s.Z1 - s.Z0);
                float inset = 0.14f + Random.value * Random.value * 0.5f;
                bool near = Random.value < 0.5f;
                float x = alongX ? Random.Range(s.X0 + 0.2f, s.X1 - 0.2f) : near ? s.X0 + inset : s.X1 - inset;
                float z = !alongX ? Random.Range(s.Z0 + 0.2f, s.Z1 - 0.2f) : near ? s.Z0 + inset : s.Z1 - inset;
                float size = Random.Range(0.02f, 0.085f);
                var t = Primitive(PrimitiveType.Cube, s.Root, Random.value < 0.5f ? catalog.plaster : catalog.concrete);
                t.name = "Rubble";
                t.SetPositionAndRotation(new Vector3(x, size * 0.25f, z), Random.rotation);
                t.localScale = new Vector3(size, size * Random.Range(0.3f, 0.8f), size * Random.Range(0.5f, 1f));
            }
        }

        // ---------- 천장 ----------

        // 사무실 천장 틀. 군데군데 판이 빠지고 매달려 있다
        void CeilingGrid(Space s)
        {
            const float tile = 1.2f;
            float y = HeightOf(s) - 0.012f;
            for (float x = s.X0 + tile * 0.5f; x < s.X1; x += tile)
                Box("CeilingBar", s.Root, new Vector3(x, y, s.Center.z), new Vector3(0.035f, 0.024f, s.Z1 - s.Z0 - 0.2f), catalog.trim, false);
            for (float z = s.Z0 + tile * 0.5f; z < s.Z1; z += tile)
                Box("CeilingBar", s.Root, new Vector3(s.Center.x, y, z), new Vector3(s.X1 - s.X0 - 0.2f, 0.022f, 0.035f), catalog.trim, false);

            int holes = Mathf.RoundToInt(s.Area * 0.05f);
            int nx = Mathf.FloorToInt((s.X1 - s.X0 - tile * 0.5f) / tile), nz = Mathf.FloorToInt((s.Z1 - s.Z0 - tile * 0.5f) / tile);
            for (int i = 0; i < holes && nx > 0 && nz > 0; i++)
            {
                var c = new Vector3(s.X0 + tile * (1f + Random.Range(0, nx)), y, s.Z0 + tile * (1f + Random.Range(0, nz)));
                if (c.x > s.X1 - 0.6f || c.z > s.Z1 - 0.6f) continue;
                Box("CeilingHole", s.Root, c + Vector3.up * 0.004f, new Vector3(tile - 0.04f, 0.004f, tile - 0.04f), Black, false);
                if (Random.value > 0.45f) continue;
                // 한쪽만 걸린 채 늘어진 천장판 (사람 머리보다 위)
                var flap = Primitive(PrimitiveType.Cube, s.Root, catalog.ceiling);
                float angle = Random.Range(12f, 22f);
                flap.rotation = Quaternion.Euler(angle, 90f * Random.Range(0, 4), Random.Range(-3f, 3f));
                flap.position = c + Vector3.down * (Mathf.Sin(angle * Mathf.Deg2Rad) * tile * 0.5f + 0.01f);
                flap.localScale = new Vector3(tile - 0.08f, 0.018f, tile - 0.08f);
            }
        }

        Material black;
        Material Black => black ? black : black = new Material(Resources.Load<Material>("Decals/Dull")) { color = new Color(0.008f, 0.008f, 0.009f) };

        // 지하 천장의 콘크리트 들보
        void Beams(Space s)
        {
            float top = HeightOf(s);
            bool acrossX = s.X1 - s.X0 <= s.Z1 - s.Z0;
            float from = acrossX ? s.Z0 : s.X0, to = acrossX ? s.Z1 : s.X1;
            for (float a = from + 1.4f; a < to - 0.5f; a += 2.8f)
            {
                var c = acrossX ? new Vector3(s.Center.x, top - 0.11f, a) : new Vector3(a, top - 0.11f, s.Center.z);
                var size = acrossX ? new Vector3(s.X1 - s.X0 - 0.2f, 0.22f, 0.24f) : new Vector3(0.24f, 0.22f, s.Z1 - s.Z0 - 0.2f);
                Box("Beam", s.Root, c, size, catalog.concrete, false);
            }
        }

        // 스튜디오 천장의 조명대
        void StudioRig()
        {
            var metal = Black;
            foreach (float y in new[] { 3.45f, 3.75f })
                foreach (float x in new[] { 10f, 14f, 18f })
                    Pipe(studio, new Vector3(x, y, 12.3f), new Vector3(x, y, 27.7f), 0.03f, metal);
            for (float z = 13.5f; z < 27.5f; z += 3.5f)
            {
                Pipe(studio, new Vector3(9.5f, 3.6f, z), new Vector3(18.5f, 3.6f, z), 0.025f, metal);
                foreach (float x in new[] { 10f, 14f, 18f }) Pipe(studio, new Vector3(x, 3.75f, z), new Vector3(x, StudioHeight, z), 0.012f, metal);
            }
            for (int i = 0; i < 9; i++)
            {
                // 무대를 향해 기운 꺼진 조명들
                var p = new Vector3(10f + i % 3 * 4f, 3.2f, 14.5f + i / 3 * 5.4f);
                Pipe(studio, p, p + Vector3.up * 0.25f, 0.015f, metal);
                var can = Primitive(PrimitiveType.Cylinder, studio.Root, metal);
                can.position = p + Vector3.down * 0.08f;
                can.rotation = Quaternion.FromToRotation(Vector3.up, new Vector3(17.5f, 0.8f, 20f) - p);
                can.localScale = new Vector3(0.24f, 0.17f, 0.24f);
                var lens = Primitive(PrimitiveType.Cylinder, can, catalog.glass);
                lens.localPosition = Vector3.up * 1.01f;
                lens.localScale = new Vector3(0.86f, 0.01f, 0.86f);
            }
        }

        // 주름진 막
        void Curtain(Space s, Vector3 a, Vector3 b, float height)
        {
            float length = (b - a).magnitude;
            Vector3 along = (b - a) / length, out_ = Vector3.Cross(Vector3.up, along);
            int n = Mathf.CeilToInt(length / 0.045f);
            var v = new Vector3[(n + 1) * 2];
            var uv = new Vector2[v.Length];
            var tri = new int[n * 12];
            for (int i = 0; i <= n; i++)
            {
                float d = length * i / n;
                float fold = Mathf.Sin(d * 19f + Mathf.Sin(d * 2.3f) * 2f);
                v[i * 2] = a + along * d + out_ * (fold * 0.085f) + Vector3.up * 0.03f;
                v[i * 2 + 1] = a + along * d + out_ * (fold * 0.045f) + Vector3.up * height;
                uv[i * 2] = new Vector2(d, 0f);
                uv[i * 2 + 1] = new Vector2(d, height);
                if (i == n) break;
                int k = i * 12, q = i * 2;
                // 앞뒤 어느 쪽에서 봐도 보이게 양면
                tri[k] = q; tri[k + 1] = q + 1; tri[k + 2] = q + 2; tri[k + 3] = q + 1; tri[k + 4] = q + 3; tri[k + 5] = q + 2;
                tri[k + 6] = q; tri[k + 7] = q + 2; tri[k + 8] = q + 1; tri[k + 9] = q + 1; tri[k + 10] = q + 2; tri[k + 11] = q + 3;
            }
            var mesh = new Mesh { name = "Curtain" };
            // 앞면과 뒷면은 법선이 달라야 하므로 꼭짓점을 나눈다
            int m = v.Length;
            var v2 = new Vector3[m * 2];
            var uv2 = new Vector2[m * 2];
            v.CopyTo(v2, 0); v.CopyTo(v2, m);
            uv.CopyTo(uv2, 0); uv.CopyTo(uv2, m);
            for (int i = 0; i < tri.Length; i += 12)
                for (int j = 6; j < 12; j++) tri[i + j] += m;
            mesh.vertices = v2;
            mesh.uv = uv2;
            mesh.triangles = tri;
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            var go = new GameObject("Curtain", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(s.Root, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = CurtainCloth;
            Pipe(s, a + Vector3.up * (height + 0.03f), b + Vector3.up * (height + 0.03f), 0.025f, Black);
        }

        Material cloth;
        Material CurtainCloth => cloth ? cloth : cloth = new Material(Resources.Load<Material>("Decals/Dull")) { color = new Color(0.34f, 0.045f, 0.045f) };

        // ---------- 문짝 ----------

        // 골이 진 철제 셔터. 아래엔 위험 줄무늬
        void ShutterSlats(Transform parent, Vector3 center, Vector3 size, float depth)
        {
            const float slat = 0.095f;
            float bottom = center.y - size.y * 0.5f;
            for (float y = slat * 0.5f + 0.13f; y < size.y; y += slat)
            {
                var t = Primitive(PrimitiveType.Cylinder, parent, catalog.appliance);
                t.SetPositionAndRotation(new Vector3(center.x, bottom + y, center.z), Quaternion.Euler(0f, 0f, 90f));
                t.localScale = new Vector3(slat * 0.98f, size.x * 0.5f, depth);
            }
            var yellow = Paint(new Color(0.75f, 0.56f, 0.08f));
            int stripes = Mathf.RoundToInt(size.x / 0.14f);
            float w = size.x / stripes;
            for (int i = 0; i < stripes; i++)
            {
                var t = Primitive(PrimitiveType.Cube, parent, i % 2 == 0 ? yellow : Black);
                t.position = new Vector3(center.x - size.x * 0.5f + w * (i + 0.5f), bottom + 0.065f, center.z);
                t.localScale = new Vector3(w, 0.13f, depth * 1.05f);
            }
        }

        // 안이 들여다보이는 창살문
        void GateBars(Transform parent, Vector3 center, Vector3 size)
        {
            var steel = catalog.appliance;
            int bars = Mathf.RoundToInt(size.x / 0.16f);
            for (int i = 0; i <= bars; i++)
            {
                var t = Primitive(PrimitiveType.Cylinder, parent, steel);
                t.position = new Vector3(center.x - size.x * 0.5f + size.x * i / bars, center.y, center.z);
                t.localScale = new Vector3(0.028f, size.y * 0.5f, 0.028f);
            }
            foreach (float y in new[] { -0.48f, -0.1f, 0.48f })
            {
                var t = Primitive(PrimitiveType.Cube, parent, steel);
                t.position = center + Vector3.up * (y * size.y);
                t.localScale = new Vector3(size.x, 0.06f, 0.05f);
            }
        }
    }
}
