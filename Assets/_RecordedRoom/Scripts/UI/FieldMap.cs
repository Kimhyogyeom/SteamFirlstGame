using System.Collections.Generic;
using RecordedRoom.Chapter;
using UnityEngine;
using UnityEngine.UI;

namespace RecordedRoom.UI
{
    /// <summary>
    /// [Tab]을 누르는 동안 들어 올리는 종이 지도. 내 자리, 가야 할 곳의 빨간 동그라미, 해낸 일을 손글씨로 보여준다.
    /// 시간은 멈추지 않는다 (들여다보는 동안 앞이 가려지는 것도 긴장이다).
    /// </summary>
    public class FieldMap : MonoBehaviour
    {
        const float Scale = 16.5f; // 1m당 픽셀
        const int Steps = 7;

        static readonly Color Paper = new Color(0.58f, 0.53f, 0.42f);
        static readonly Color Ink = new Color(0.13f, 0.13f, 0.22f);
        static readonly Color Faded = new Color(0.13f, 0.13f, 0.22f, 0.45f);
        static readonly Color Red = new Color(0.66f, 0.08f, 0.07f, 0.95f);

        class Sheet
        {
            public GameObject Root;
            public Vector2 Origin; // 지도 왼쪽 아래의 x, z
            public readonly List<Text> Labels = new List<Text>();
            public readonly List<string> Keys = new List<string>();
        }

        RectTransform panel, me;
        Sheet upper, lower;
        readonly Image[] rings = new Image[6];
        readonly Text[] rows = new Text[Steps];
        readonly Image[] strikes = new Image[Steps];
        readonly List<Vector3> targets = new List<Vector3>();
        Text title, task;
        Font font;
        Sprite ring, arrow;
        FloorPlan plan;
        Transform player;
        float raised, nextRefresh;
        int language = -1;

        public bool IsUp => raised > 0.01f;

        public void Init(Transform root, Font handwriting, Transform viewer, FloorPlan floorPlan, int order)
        {
            font = handwriting;
            player = viewer;
            plan = floorPlan;
            ring = MakeRing();
            arrow = MakeArrow();

            panel = Box(root, "FieldMap", Paper, Vector2.zero, new Vector2(1010f, 800f)).rectTransform;
            panel.localRotation = Quaternion.Euler(0f, 0f, 1.4f);
            panel.SetSiblingIndex(order);
            Stain("Decals/dirt_0", new Vector2(-260f, 160f), 620f);
            Stain("Decals/dirt_1", new Vector2(300f, -170f), 560f);
            // 접었다 편 자국
            Box(panel, "Fold", new Color(0f, 0f, 0f, 0.13f), Vector2.zero, new Vector2(3f, 800f));
            Box(panel, "Fold", new Color(0f, 0f, 0f, 0.13f), new Vector2(0f, 20f), new Vector2(1010f, 3f));

            upper = Draw(false);
            lower = Draw(true);
            for (int i = 0; i < rings.Length; i++)
            {
                rings[i] = Box(panel, "Ring", Red, Vector2.zero, Vector2.one);
                rings[i].sprite = ring;
            }
            me = Box(panel, "Me", Red, Vector2.zero, new Vector2(26f, 30f)).rectTransform;
            me.GetComponent<Image>().sprite = arrow;

            title = Write(panel, new Vector2(255f, 330f), new Vector2(430f, 90f), 46, Red, TextAnchor.MiddleLeft);
            for (int i = 0; i < Steps; i++)
            {
                rows[i] = Write(panel, new Vector2(265f, 255f - i * 48f), new Vector2(410f, 46f), 36, Ink, TextAnchor.MiddleLeft);
                strikes[i] = Box(rows[i].transform, "Strike", Ink, Vector2.zero, new Vector2(10f, 3f));
                strikes[i].rectTransform.localRotation = Quaternion.Euler(0f, 0f, i % 2 == 0 ? 0.9f : -0.7f);
            }
            task = Write(panel, new Vector2(260f, -235f), new Vector2(420f, 250f), 35, Ink, TextAnchor.UpperLeft);
            panel.gameObject.SetActive(false);
        }

        public void Show(bool up)
        {
            float was = raised;
            raised = Mathf.MoveTowards(raised, up ? 1f : 0f, Time.deltaTime * 5f);
            if (raised <= 0f)
            {
                if (was > 0f) panel.gameObject.SetActive(false);
                return;
            }
            if (was <= 0f)
            {
                panel.gameObject.SetActive(true);
                nextRefresh = 0f;
                Audio.Sfx.PlayAt("paper", player.position + Vector3.up, 0.5f);
            }
            float eased = 1f - (1f - raised) * (1f - raised);
            panel.anchoredPosition = new Vector2(0f, Mathf.Lerp(-980f, -10f, eased) + Mathf.Sin(Time.time * 1.7f) * 4f);
            bool below = ChapterObjectives.Instance.InBasement;
            var sheet = below ? lower : upper;
            me.anchoredPosition = Place(sheet, player.position);
            me.localRotation = Quaternion.Euler(0f, 0f, -player.eulerAngles.y);
            if (Time.time < nextRefresh) return;
            nextRefresh = Time.time + 0.4f;
            Refresh(sheet);
        }

        void Refresh(Sheet sheet)
        {
            var objectives = ChapterObjectives.Instance;
            upper.Root.SetActive(sheet == upper);
            lower.Root.SetActive(sheet == lower);
            if (language != Loc.Version)
            {
                language = Loc.Version;
                foreach (var s in new[] { upper, lower })
                    for (int i = 0; i < s.Labels.Count; i++) s.Labels[i].text = Loc.T("room." + s.Keys[i]);
            }

            objectives.FindTargets(targets);
            for (int i = 0; i < rings.Length; i++)
            {
                bool on = i < targets.Count;
                rings[i].enabled = on;
                if (!on) continue;
                var area = plan.At(targets[i]);
                bool spot = area == null || area.Hall; // 복도는 방 전체가 아니라 그 지점만
                Vector3 center = spot ? targets[i] : new Vector3(area.Rect.center.x, 0f, area.Rect.center.y);
                rings[i].rectTransform.anchoredPosition = Place(sheet, center);
                rings[i].rectTransform.sizeDelta = spot ? Vector2.one * 66f : new Vector2(area.Rect.width, area.Rect.height) * (Scale * 1.12f);
                rings[i].rectTransform.localRotation = Quaternion.Euler(0f, 0f, i * 37f % 9f - 4f);
            }

            // 이 층에서 해낸 일과 지금 할 일만 적혀 있다
            title.text = Loc.T(objectives.InBasement ? "map.goal.below" : "map.goal");
            int first = objectives.InBasement ? (int)ChapterObjectives.Stage.Valves : 0, row = 0;
            for (int stage = first; stage <= (int)objectives.Current && row < Steps; stage++, row++)
            {
                bool done = stage < (int)objectives.Current;
                rows[row].text = Loc.T("step." + (ChapterObjectives.Stage)stage);
                rows[row].color = done ? Faded : Ink;
                strikes[row].enabled = done;
                strikes[row].color = Faded;
                float width = rows[row].preferredWidth;
                strikes[row].rectTransform.sizeDelta = new Vector2(width + 12f, 3f);
                strikes[row].rectTransform.anchoredPosition = new Vector2(width * 0.5f - 205f, 0f);
            }
            for (; row < Steps; row++)
            {
                rows[row].text = string.Empty;
                strikes[row].enabled = false;
            }
            task.text = objectives.Text.Replace("[Tab] 지도", string.Empty).Replace("[Tab] Map", string.Empty);
        }

        // ---------- 그리기 ----------

        Vector2 Place(Sheet sheet, Vector3 world) => new Vector2(world.x - sheet.Origin.x, world.z - sheet.Origin.y) * Scale + new Vector2(-470f, -330f);

        Sheet Draw(bool below)
        {
            var sheet = new Sheet { Root = new GameObject(below ? "Lower" : "Upper", typeof(RectTransform)) };
            sheet.Root.transform.SetParent(panel, false);
            var min = new Vector2(float.MaxValue, float.MaxValue);
            foreach (var a in plan.Areas)
                if (a.Below == below) min = Vector2.Min(min, a.Rect.min);
            sheet.Origin = min;

            foreach (var a in plan.Areas)
            {
                if (a.Below != below) continue;
                Vector2 c = Place(sheet, new Vector3(a.Rect.center.x, 0f, a.Rect.center.y)), size = a.Rect.size * Scale;
                // 자로 대충 그은 선
                Line(sheet, c + new Vector2(0f, size.y * 0.5f), new Vector2(size.x + 6f, 3f));
                Line(sheet, c - new Vector2(0f, size.y * 0.5f), new Vector2(size.x + 6f, 3f));
                Line(sheet, c + new Vector2(size.x * 0.5f, 0f), new Vector2(3f, size.y + 6f));
                Line(sheet, c - new Vector2(size.x * 0.5f, 0f), new Vector2(3f, size.y + 6f));
            }
            foreach (var a in plan.Areas)
            {
                if (a.Below != below) continue;
                foreach (var d in a.Doors)
                {
                    // d.y: 1이면 동서로 놓인 벽의 문
                    var gap = d.y > 0.5f ? new Vector2(20f, 9f) : new Vector2(9f, 20f);
                    Box(sheet.Root.transform, "Door", Paper, Place(sheet, d), gap);
                }
                bool narrow = a.Rect.width < 4f;
                var label = Write(sheet.Root.transform, Place(sheet, new Vector3(a.Rect.center.x, 0f, a.Rect.center.y)), (narrow ? new Vector2(a.Rect.height, a.Rect.width) : a.Rect.size) * Scale, 29, Ink, TextAnchor.MiddleCenter);
                if (narrow) label.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                sheet.Labels.Add(label);
                sheet.Keys.Add(a.Name);
            }
            return sheet;
        }

        void Line(Sheet sheet, Vector2 at, Vector2 size)
        {
            var line = Box(sheet.Root.transform, "Line", new Color(Ink.r, Ink.g, Ink.b, 0.8f), at, size);
            line.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(-0.5f, 0.5f));
        }

        void Stain(string resource, Vector2 at, float size)
        {
            var go = new GameObject("Stain", typeof(RectTransform), typeof(RawImage));
            go.transform.SetParent(panel, false);
            var rt = (RectTransform)go.transform;
            rt.anchoredPosition = at;
            rt.sizeDelta = Vector2.one * size;
            var image = go.GetComponent<RawImage>();
            image.texture = Resources.Load<Texture2D>(resource);
            image.color = new Color(1f, 1f, 1f, 0.5f);
            image.raycastTarget = false;
        }

        static Image Box(Transform parent, string name, Color color, Vector2 at, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            image.rectTransform.anchoredPosition = at;
            image.rectTransform.sizeDelta = size;
            return image;
        }

        Text Write(Transform parent, Vector2 at, Vector2 size, int fontSize, Color color, TextAnchor align)
        {
            var go = new GameObject("Text", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<Text>();
            t.rectTransform.anchoredPosition = at;
            t.rectTransform.sizeDelta = size;
            t.font = font;
            t.fontSize = fontSize;
            t.color = color;
            t.alignment = align;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.lineSpacing = 0.9f;
            return t;
        }

        // 색연필로 두 바퀴 돌린 동그라미
        static Sprite MakeRing()
        {
            const int n = 256;
            var pixels = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float u = (x + 0.5f) / n * 2f - 1f, v = (y + 0.5f) / n * 2f - 1f;
                    float r = Mathf.Sqrt(u * u + v * v), a = Mathf.Atan2(v, u);
                    float first = Mathf.Abs(r - (0.9f + 0.035f * Mathf.Sin(a * 2f + 0.6f)));
                    float second = Mathf.Abs(r - (0.86f + 0.045f * Mathf.Sin(a + 2.2f)));
                    float ink = Mathf.Clamp01((0.022f - Mathf.Min(first, second)) * 90f) * (0.65f + 0.35f * Mathf.PerlinNoise(x * 0.35f, y * 0.35f));
                    pixels[y * n + x] = new Color(1f, 1f, 1f, ink);
                }
            return ToSprite(pixels, n);
        }

        static Sprite MakeArrow()
        {
            const int n = 64;
            var pixels = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float u = Mathf.Abs((x + 0.5f) / n * 2f - 1f), v = (y + 0.5f) / n;
                    bool inside = u < (1f - v) * 0.95f && v > 0.28f * (1f - u);
                    pixels[y * n + x] = new Color(1f, 1f, 1f, inside ? 1f : 0f);
                }
            return ToSprite(pixels, n);
        }

        static Sprite ToSprite(Color32[] pixels, int n)
        {
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp };
            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0f, 0f, n, n), Vector2.one * 0.5f);
        }
    }
}
