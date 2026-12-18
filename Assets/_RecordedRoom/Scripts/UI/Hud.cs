using RecordedRoom.Player;
using UnityEngine;
using UnityEngine.UI;

namespace RecordedRoom.UI
{
    /// <summary>시제품용 화면 표시. 런타임에 직접 만들어 씬 설정을 단순하게 유지한다.</summary>
    public class Hud : MonoBehaviour
    {
        static readonly Color RecordColor = new Color(1f, 0.3f, 0.3f);
        static readonly Color PlayColor = new Color(1f, 0.8f, 0.4f);
        static readonly Color IdleColor = new Color(0.8f, 0.8f, 0.8f);

        Font font;
        Text objective, recorderText, prompt, hint, endTitle, endSub;
        Image fade;
        string promptCache;
        int recorderKey = -1;
        float hintUntil;
        float fadeTarget;
        float fadeSpeed = 1f;

        void Awake()
        {
            // 한글이 나오도록 OS 폰트를 쓴다 (시제품 한정, 출시 전 폰트 에셋으로 교체)
            font = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "Arial" }, 32);

            var canvasGo = new GameObject("HUD", typeof(Canvas), typeof(CanvasScaler));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            var root = canvasGo.transform;

            var dot = MakeImage(root, "Dot", new Color(1f, 1f, 1f, 0.5f));
            dot.rectTransform.sizeDelta = new Vector2(5f, 5f);

            objective = MakeText(root, new Vector2(0f, 1f), new Vector2(40f, -36f), 30, TextAnchor.UpperLeft, IdleColor);
            recorderText = MakeText(root, new Vector2(0f, 0f), new Vector2(40f, 36f), 30, TextAnchor.LowerLeft, IdleColor);
            prompt = MakeText(root, new Vector2(0.5f, 0.5f), new Vector2(0f, -90f), 28, TextAnchor.MiddleCenter, Color.white);
            hint = MakeText(root, new Vector2(0.5f, 0f), new Vector2(0f, 120f), 24, TextAnchor.LowerCenter, new Color(0.85f, 0.85f, 0.85f));

            fade = MakeImage(root, "Fade", new Color(0f, 0f, 0f, 0f));
            fade.rectTransform.anchorMin = Vector2.zero;
            fade.rectTransform.anchorMax = Vector2.one;
            fade.rectTransform.sizeDelta = Vector2.zero;

            endTitle = MakeText(root, new Vector2(0.5f, 0.5f), new Vector2(0f, 50f), 72, TextAnchor.MiddleCenter, new Color(0.9f, 0.85f, 0.8f));
            endSub = MakeText(root, new Vector2(0.5f, 0.5f), new Vector2(0f, -50f), 28, TextAnchor.UpperCenter, IdleColor);
            endTitle.gameObject.SetActive(false);
            endSub.gameObject.SetActive(false);
        }

        void Update()
        {
            if (hint.text.Length > 0 && Time.time > hintUntil) hint.text = string.Empty;

            var c = fade.color;
            if (!Mathf.Approximately(c.a, fadeTarget))
            {
                c.a = Mathf.MoveTowards(c.a, fadeTarget, Time.deltaTime * fadeSpeed);
                fade.color = c;
            }
        }

        public void SetObjective(string text) => objective.text = text;

        public void SetPrompt(string text)
        {
            if (ReferenceEquals(text, promptCache)) return;
            promptCache = text;
            prompt.text = text ?? string.Empty;
        }

        public void ShowHint(string text, float seconds)
        {
            hint.text = text;
            hintUntil = Time.time + seconds;
        }

        public void UpdateRecorder(TapeRecorder rec)
        {
            // 0.1초 단위로 바뀔 때만 문자열을 새로 만든다
            int tenths = Mathf.FloorToInt(rec.Elapsed * 10f);
            int key = (int)rec.CurrentMode * 1000000 + tenths * 1000 + Mathf.FloorToInt(rec.TapeLength * 10f);
            if (key == recorderKey) return;
            recorderKey = key;

            switch (rec.CurrentMode)
            {
                case TapeRecorder.Mode.Recording:
                    recorderText.color = RecordColor;
                    recorderText.text = $"● 녹음 중  {rec.Elapsed:00.0} / {rec.MaxRecordSeconds:0}초   [R] 정지";
                    break;
                case TapeRecorder.Mode.Playing:
                    recorderText.color = PlayColor;
                    recorderText.text = $"▶ 재생 중  {rec.Elapsed:00.0} / {rec.TapeLength:00.0}초   [Q] 정지";
                    break;
                default:
                    recorderText.color = IdleColor;
                    recorderText.text = rec.HasTape
                        ? $"녹음기  테이프 {rec.TapeLength:0.0}초   [Q] 재생   [R] 새로 녹음"
                        : "녹음기  [R] 녹음 시작";
                    break;
            }
        }

        public void ShowEnd(string title, string sub, float fadeSeconds)
        {
            SetPrompt(null);
            hint.text = string.Empty;
            recorderText.text = string.Empty;
            fadeTarget = 0.92f;
            fadeSpeed = 1f / Mathf.Max(0.05f, fadeSeconds);
            endTitle.text = title;
            endSub.text = sub;
            endTitle.gameObject.SetActive(true);
            endSub.gameObject.SetActive(true);
            endTitle.transform.SetAsLastSibling();
            endSub.transform.SetAsLastSibling();
        }

        Text MakeText(Transform parent, Vector2 anchor, Vector2 position, int size, TextAnchor align, Color color)
        {
            var go = new GameObject("Text", typeof(RectTransform), typeof(Text), typeof(Shadow));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
            rt.anchoredPosition = position;
            rt.sizeDelta = new Vector2(1400f, 200f);
            var t = go.GetComponent<Text>();
            t.font = font;
            t.fontSize = size;
            t.alignment = align;
            t.color = color;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.text = string.Empty;
            go.GetComponent<Shadow>().effectColor = new Color(0f, 0f, 0f, 0.8f);
            return t;
        }

        static Image MakeImage(Transform parent, string name, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return img;
        }
    }
}
