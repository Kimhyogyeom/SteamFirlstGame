using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using Random = System.Random;

namespace RecordedRoom.EditorTools
{
    /// <summary>
    /// 시제품용 질감(벽지, 나무 바닥, 천장, 상자, 신문)을 코드로 그려 PNG로 저장한다.
    /// 실제 에셋을 들이면 이 파일은 필요 없어진다.
    /// </summary>
    public static class ProceduralTextures
    {
        public const string Folder = "Assets/_RecordedRoom/Art/Textures";

        [MenuItem("RecordedRoom/Regenerate Textures")]
        public static void RegenerateAll()
        {
            foreach (var name in new[] { "Wallpaper", "WoodFloor", "Ceiling", "DarkWood", "Cardboard", "Newspaper", "Door" })
                AssetDatabase.DeleteAsset($"{Folder}/{name}.png");
            EnsureAll();
            Debug.Log($"{GameDirector.LogTag} 질감 다시 생성 완료");
        }

        public static void EnsureAll()
        {
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/_RecordedRoom/Art", "Textures");
            Ensure("Wallpaper", 512, 1024, Wallpaper);
            Ensure("WoodFloor", 512, 512, WoodFloor);
            Ensure("Ceiling", 512, 512, Ceiling);
            Ensure("DarkWood", 256, 256, DarkWood);
            Ensure("Cardboard", 256, 256, Cardboard);
            Ensure("Newspaper", 256, 256, Newspaper);
            Ensure("Door", 256, 512, Door);
        }

        public static Texture2D Load(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{Folder}/{name}.png");

        static void Ensure(string name, int w, int h, Func<int, int, int, int, Color> pixel)
        {
            string path = $"{Folder}/{name}.png";
            if (File.Exists(path)) return;

            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    px[y * w + x] = pixel(x, y, w, h);
            tex.SetPixels(px);
            File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.anisoLevel = 4;
            importer.maxTextureSize = 1024;
            importer.SaveAndReimport();
        }

        // ---------- 무늬 ----------

        static Color Wallpaper(int x, int y, int w, int h)
        {
            var c = new Color(0.56f, 0.53f, 0.46f);
            if (x % 64 < 5) c *= 0.93f;                                   // 세로 줄무늬
            if ((x + 32) % 64 == 0 && y % 48 < 24) c *= 0.9f;             // 작은 무늬
            float stain = TileNoise(x, y, w, h, 170f, 11);
            if (stain > 0.58f) c = Color.Lerp(c, new Color(0.38f, 0.31f, 0.2f), (stain - 0.58f) * 1.6f);
            float drip = TileNoise(x, y, w, h, 6f, 23, 0.02f);            // 위에서 흘러내린 자국
            c *= 1f - Mathf.Max(0f, drip - 0.65f) * 0.5f;
            float v = (float)y / h;
            c *= Mathf.Lerp(0.55f, 1f, Mathf.SmoothStep(0f, 0.12f, v));   // 바닥쪽 때
            c *= Mathf.Lerp(1f, 0.8f, Mathf.SmoothStep(0.9f, 1f, v));      // 천장쪽 그을음
            return Grain(c, x, y, 0.04f);
        }

        static Color WoodFloor(int x, int y, int w, int h)
        {
            const int plank = 64;
            int row = y / plank;
            var rnd = new Random(row * 7919 + 3);
            float tone = 0.85f + (float)rnd.NextDouble() * 0.3f;
            int seam = rnd.Next(0, w);
            var c = new Color(0.36f, 0.24f, 0.15f) * tone;
            float grain = TileNoise(x, y + row * 37, w, h, 0f, 31, 0.012f, 0.25f);
            c *= 0.8f + grain * 0.35f;
            int inRow = y % plank;
            if (inRow < 2 || Mathf.Abs(x - seam) < 2) c *= 0.35f;          // 판자 사이 틈
            float wear = TileNoise(x, y, w, h, 120f, 41);
            c = Color.Lerp(c, new Color(0.3f, 0.26f, 0.2f), Mathf.Max(0f, wear - 0.6f));
            return Grain(c, x, y, 0.03f);
        }

        static Color Ceiling(int x, int y, int w, int h)
        {
            var c = new Color(0.6f, 0.59f, 0.56f);
            c *= 0.92f + TileNoise(x, y, w, h, 40f, 51) * 0.12f;
            float cx = x - w * 0.35f, cy = y - h * 0.6f;
            float r = Mathf.Sqrt(cx * cx + cy * cy) / (w * 0.22f) + (TileNoise(x, y, w, h, 30f, 52) - 0.5f) * 0.5f;
            if (r < 1f) c = Color.Lerp(c, new Color(0.5f, 0.42f, 0.27f), (1f - r) * 0.6f);   // 물 샌 얼룩
            if (Mathf.Abs(r - 1f) < 0.03f) c *= 0.8f;
            return Grain(c, x, y, 0.03f);
        }

        static Color DarkWood(int x, int y, int w, int h)
        {
            var c = new Color(0.2f, 0.14f, 0.1f);
            c *= 0.8f + TileNoise(x, y, w, h, 0f, 61, 0.02f, 0.3f) * 0.4f;
            return Grain(c, x, y, 0.03f);
        }

        static Color Cardboard(int x, int y, int w, int h)
        {
            var c = new Color(0.55f, 0.42f, 0.27f);
            c *= 0.9f + TileNoise(x, y, w, h, 25f, 71) * 0.15f;
            if (Mathf.Abs(x - w / 2) < 18) c = new Color(0.64f, 0.53f, 0.36f) * (0.95f + TileNoise(x, y, w, h, 8f, 72) * 0.1f); // 테이프
            if (x < 3 || y < 3 || x > w - 4 || y > h - 4) c *= 0.7f;
            return Grain(c, x, y, 0.03f);
        }

        static Color Newspaper(int x, int y, int w, int h)
        {
            var c = new Color(0.72f, 0.7f, 0.63f);
            bool margin = x < 14 || x > w - 14 || y < 14 || y > h - 14;
            bool gutter = x % 82 > 76;
            bool headline = y > h - 50 && y < h - 22;
            if (!margin && !gutter)
            {
                if (headline && x % 23 < 18) c *= 0.35f;
                else if (!headline && y < h - 60 && y % 7 < 2 && (x * 13 + y * 7) % 41 > 5) c *= 0.55f;
            }
            c *= 0.9f + TileNoise(x, y, w, h, 60f, 81) * 0.15f;           // 누렇게 바램
            return c;
        }

        static Color Door(int x, int y, int w, int h)
        {
            var c = new Color(0.28f, 0.13f, 0.08f);
            c *= 0.85f + TileNoise(x, y, w, h, 0f, 91, 0.01f, 0.2f) * 0.3f;
            bool inPanel = (x > 40 && x < w - 40) && ((y > 40 && y < h / 2 - 20) || (y > h / 2 + 20 && y < h - 40));
            bool edge = inPanel && (x < 48 || x > w - 48 || Mathf.Abs(y - 40) < 8 || Mathf.Abs(y - (h / 2 - 20)) < 8
                                    || Mathf.Abs(y - (h / 2 + 20)) < 8 || Mathf.Abs(y - (h - 40)) < 8);
            if (edge) c *= 0.6f;
            return Grain(c, x, y, 0.03f);
        }

        // ---------- 도우미 ----------

        // 좌우·상하로 이어 붙여도 이음매가 보이지 않는 노이즈
        static float TileNoise(int x, int y, int w, int h, float scale, int seed, float sx = 0f, float sy = 0f)
        {
            float fx = scale > 0f ? 1f / scale : sx;
            float fy = scale > 0f ? 1f / scale : sy;
            float a = (float)x / w, b = (float)y / h;
            float n00 = Fbm(x * fx, y * fy, seed);
            float n10 = Fbm((x - w) * fx, y * fy, seed);
            float n01 = Fbm(x * fx, (y - h) * fy, seed);
            float n11 = Fbm((x - w) * fx, (y - h) * fy, seed);
            return Mathf.Lerp(Mathf.Lerp(n00, n10, a), Mathf.Lerp(n01, n11, a), b);
        }

        static float Fbm(float x, float y, int seed)
        {
            float sum = 0f, amp = 0.5f, freq = 1f;
            for (int i = 0; i < 4; i++)
            {
                sum += Mathf.PerlinNoise(x * freq + seed * 13.1f, y * freq + seed * 7.7f) * amp;
                amp *= 0.5f;
                freq *= 2f;
            }
            return sum / 0.9375f;
        }

        static Color Grain(Color c, int x, int y, float amount)
        {
            uint hsh = (uint)(x * 73856093) ^ (uint)(y * 19349663);
            hsh = hsh * 1103515245u + 12345u;
            float r = ((hsh >> 8) & 0xFFFF) / 65535f - 0.5f;
            c *= 1f + r * amount * 2f;
            c.a = 1f;
            return c;
        }
    }
}
