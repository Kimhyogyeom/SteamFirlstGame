using RecordedRoom.Player;
using UnityEngine;
using UnityEngine.UI;

namespace RecordedRoom.UI
{
    /// <summary>시제품용 화면 표시. 런타임에 직접 만들어 씬 설정을 단순하게 유지한다.</summary>
    public class Hud : MonoBehaviour
    {
        const int CaptionSlots = 2;
        const float RecorderIdleSeconds = 6f;
        const float CaptionSeconds = 2.6f;

        static readonly Color RecordColor = new Color(1f, 0.32f, 0.3f);
        static readonly Color PlayColor = new Color(1f, 0.8f, 0.4f);
        static readonly Color IdleColor = new Color(0.78f, 0.78f, 0.76f);
        static readonly Color TapeCaptionColor = new Color(0.86f, 0.76f, 0.58f);
        static readonly Color LiveCaptionColor = new Color(0.74f, 0.72f, 0.68f);

        struct Caption
        {
            public string Key;
            public CaptionStyle Style;
            public float Until;
        }

        readonly Caption[] captions = new Caption[CaptionSlots];
        Text[] captionTexts;
        // 내 몸에서 나는 소리까지 글로 알리면 무섭지 않다
        static readonly System.Collections.Generic.HashSet<string> MutedCaptions = new System.Collections.Generic.HashSet<string>
        {
            "cap.heartbeat", "cap.yourBreath", "cap.panting", "cap.gasp", "cap.somethingThere",
        };

        Font font, handwriting;
        Text objective, recorderText, prompt, hint, bigTitle, bigSub;
        Image fade;
        Image flash;
        GameObject slats;
        RectTransform staminaFill, breathFill;
        Image breathFillImage;
        GameObject staminaBar, breathBar;
        Text debugText;
        GameObject tutorialPanel;
        Text tutorialText, tutorialSkip;
        GameObject pausePanel;
        GameObject notePanel;
        Text noteText, noteFooter;
        Text pauseTitle, pauseBody, pauseFooter;
        float pulseUntil;
        Transform listener;
        string promptCache;
        int recorderKey = -1;
        float recorderIdleUntil;
        float titleFrom, titleUntil;
        float hintUntil;
        float introUntil;
        float fadeTarget;
        float fadeSpeed = 1f;

        void Awake()
        {
            font = Resources.Load<Font>("Fonts/NanumMyeongjo-Regular");
            handwriting = Resources.Load<Font>("Fonts/NanumPenScript-Regular");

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

            var dot = MakeImage(root, "Dot", new Color(1f, 1f, 1f, 0.45f));
            dot.rectTransform.sizeDelta = new Vector2(4f, 4f);

            objective = MakeText(root, new Vector2(0f, 1f), new Vector2(48f, -40f), 24, TextAnchor.UpperLeft, IdleColor);
            recorderText = MakeText(root, new Vector2(0f, 0f), new Vector2(48f, 40f), 22, TextAnchor.LowerLeft, IdleColor);
            prompt = MakeText(root, new Vector2(0.5f, 0.5f), new Vector2(0f, -70f), 22, TextAnchor.MiddleCenter, new Color(0.85f, 0.84f, 0.8f, 0.8f));
            hint = MakeText(root, new Vector2(0.5f, 0f), new Vector2(0f, 96f), 24, TextAnchor.LowerCenter, new Color(0.8f, 0.78f, 0.74f));

            captionTexts = new Text[CaptionSlots];
            for (int i = 0; i < CaptionSlots; i++)
                captionTexts[i] = MakeText(root, new Vector2(0.5f, 0f), new Vector2(0f, 200f + i * 32f), 21, TextAnchor.LowerCenter, TapeCaptionColor);

            // 옷장 틈으로 내다보는 느낌의 가로 판자
            slats = new GameObject("Slats", typeof(RectTransform));
            slats.transform.SetParent(root, false);
            Stretch((RectTransform)slats.transform);
            for (int i = 0; i < 9; i++)
            {
                var bar = MakeImage(slats.transform, "Slat", new Color(0.01f, 0.01f, 0.01f, 0.96f));
                var rt = bar.rectTransform;
                rt.anchorMin = new Vector2(0f, i / 9f);
                rt.anchorMax = new Vector2(1f, i / 9f + 0.075f);
                rt.sizeDelta = Vector2.zero;
            }
            slats.SetActive(false);
            slats.transform.SetSiblingIndex(1); // 글자들보다 아래에 그린다

            staminaBar = MakeBar(root, new Vector2(48f, 86f), new Color(0.85f, 0.85f, 0.8f, 0.8f), out staminaFill);
            breathBar = MakeBar(root, new Vector2(0f, 0f), new Color(0.6f, 0.8f, 1f, 0.9f), out breathFill);
            var breathRect = (RectTransform)breathBar.transform;
            breathRect.anchorMin = breathRect.anchorMax = breathRect.pivot = new Vector2(0.5f, 0f);
            breathRect.anchoredPosition = new Vector2(0f, 228f);
            breathFillImage = breathFill.GetComponent<Image>();

            debugText = MakeText(root, new Vector2(1f, 1f), new Vector2(-40f, -40f), 20, TextAnchor.UpperRight, new Color(0.4f, 1f, 0.5f));

            // 튜토리얼: 상자 없이 화면 아래 글자만
            var tutBg = MakeImage(root, "Tutorial", Color.clear);
            var tutRect = tutBg.rectTransform;
            tutRect.anchorMin = tutRect.anchorMax = tutRect.pivot = new Vector2(0.5f, 0f);
            tutRect.anchoredPosition = new Vector2(0f, 50f);
            tutRect.sizeDelta = new Vector2(1240f, 140f);
            tutorialPanel = tutBg.gameObject;
            tutorialText = MakeText(tutorialPanel.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, 8f), 27, TextAnchor.MiddleCenter, Color.white);
            tutorialSkip = MakeText(tutorialPanel.transform, new Vector2(0.5f, 0f), new Vector2(0f, -8f), 17, TextAnchor.LowerCenter, new Color(0.5f, 0.5f, 0.5f));
            tutorialPanel.SetActive(false);

            // 일시정지: 조작법 전체 화면
            var pauseBg = MakeImage(root, "Pause", new Color(0f, 0f, 0f, 0.97f));
            Stretch(pauseBg.rectTransform);
            pausePanel = pauseBg.gameObject;
            pauseTitle = MakeText(pausePanel.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, 360f), 56, TextAnchor.MiddleCenter, new Color(0.9f, 0.86f, 0.8f));
            pauseBody = MakeText(pausePanel.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, 270f), 28, TextAnchor.UpperLeft, IdleColor);
            var bodyRect = pauseBody.rectTransform;
            bodyRect.pivot = new Vector2(0.5f, 1f);
            bodyRect.sizeDelta = new Vector2(1100f, 620f);
            pauseBody.horizontalOverflow = HorizontalWrapMode.Wrap;
            pauseFooter = MakeText(pausePanel.transform, new Vector2(0.5f, 0f), new Vector2(0f, 70f), 28, TextAnchor.LowerCenter, PlayColor);
            pausePanel.SetActive(false);

            // 쪽지: 누런 종이
            var noteBg = MakeImage(root, "Note", new Color(0.78f, 0.73f, 0.6f));
            noteBg.rectTransform.sizeDelta = new Vector2(860f, 620f);
            notePanel = noteBg.gameObject;
            noteText = MakeText(notePanel.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, 10f), 37, TextAnchor.MiddleLeft, new Color(0.12f, 0.12f, 0.22f));
            noteText.font = handwriting;
            noteText.lineSpacing = 0.95f;
            noteBg.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -1.6f);
            noteText.rectTransform.sizeDelta = new Vector2(740f, 520f);
            noteText.horizontalOverflow = HorizontalWrapMode.Wrap;
            noteText.GetComponent<Shadow>().enabled = false;
            noteFooter = MakeText(notePanel.transform, new Vector2(0.5f, 0f), new Vector2(0f, -44f), 24, TextAnchor.LowerCenter, IdleColor);
            notePanel.SetActive(false);

            flash = MakeImage(root, "Flash", new Color(0f, 0f, 0f, 0f));
            Stretch(flash.rectTransform);

            fade = MakeImage(root, "Fade", new Color(0f, 0f, 0f, 0f));
            Stretch(fade.rectTransform);

            bigTitle = MakeText(root, new Vector2(0.5f, 0.5f), new Vector2(0f, 60f), 64, TextAnchor.MiddleCenter, new Color(0.9f, 0.86f, 0.8f));
            bigSub = MakeText(root, new Vector2(0.5f, 0.5f), new Vector2(0f, -40f), 28, TextAnchor.MiddleCenter, IdleColor);
            // 기준점을 위쪽에 두어 여러 줄이어도 제목 아래로만 늘어나게 한다
            var subRect = bigSub.rectTransform;
            subRect.pivot = new Vector2(0.5f, 1f);
            bigSub.alignment = TextAnchor.UpperCenter;
            bigTitle.rectTransform.sizeDelta = new Vector2(1600f, 90f);
            bigTitle.gameObject.SetActive(false);
            bigSub.gameObject.SetActive(false);
        }

        void OnEnable() => CaptionBus.Shown += OnCaption;
        void OnDisable() => CaptionBus.Shown -= OnCaption;

        void Start()
        {
            var cam = Camera.main;
            if (cam) listener = cam.transform;
        }

        void Update()
        {
            float now = Time.time;
            if (hint.text.Length > 0 && now > hintUntil) hint.text = string.Empty;

            if (introUntil > 0f && now > introUntil)
            {
                introUntil = 0f;
                bigTitle.gameObject.SetActive(false);
                bigSub.gameObject.SetActive(false);
                fadeTarget = 0f;
                fadeSpeed = 1f / 2.5f;
            }

            var c = fade.color;
            if (!Mathf.Approximately(c.a, fadeTarget))
            {
                c.a = Mathf.MoveTowards(c.a, fadeTarget, Time.deltaTime * fadeSpeed);
                fade.color = c;
            }

            if (flash.color.a > 0f)
            {
                var f = flash.color;
                f.a = Mathf.MoveTowards(f.a, 0f, Time.deltaTime * 2.5f);
                flash.color = f;
            }

            if (tutorialPanel.activeSelf)
                tutorialText.color = Color.Lerp(Color.white, new Color(0.5f, 1f, 0.55f), Mathf.Clamp01((pulseUntil - now) / 0.6f));

            UpdateCaptionFade(now);
            UpdateTitle(now);
            if (recorderText.text.Length > 0 && recorderIdleUntil > 0f)
            {
                var r = recorderText.color;
                r.a = Mathf.Clamp01(recorderIdleUntil - now);
                recorderText.color = r;
            }
        }

        // ---------- 공개 API ----------

        public void SetObjective(string text) => objective.text = text;

        /// <summary>챕터: [Tab]으로 들어 올리는 종이 지도를 만든다.</summary>
        public FieldMap CreateMap(Transform viewer, Chapter.FloorPlan plan)
        {
            var map = gameObject.AddComponent<FieldMap>();
            map.Init(objective.transform.parent, handwriting, viewer, plan, captionTexts[0].transform.GetSiblingIndex()); // 소리 자막은 지도 위에, 나머지 글은 아래에
            return map;
        }

        public void ShowObjective(bool show)
        {
            if (objective.enabled != show) objective.enabled = show;
        }

        /// <summary>플레이를 멈추지 않고 제목만 천천히 떠올랐다 사라진다.</summary>
        public void ShowTitleCard(string title, float seconds)
        {
            ShowBigText(title, string.Empty);
            titleFrom = Time.time;
            titleUntil = Time.time + seconds;
            UpdateTitle(Time.time);
        }

        void UpdateTitle(float now)
        {
            if (titleUntil <= 0f) return;
            var c = bigTitle.color;
            c.a = Mathf.Min(Mathf.Clamp01((now - titleFrom) / 1.2f), Mathf.Clamp01((titleUntil - now) / 1.2f));
            if (now >= titleUntil)
            {
                titleUntil = 0f;
                c.a = 1f;
                bigTitle.gameObject.SetActive(false);
                bigSub.gameObject.SetActive(false);
            }
            bigTitle.color = c;
        }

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

        public void Flash(float alpha)
        {
            var f = flash.color;
            f.a = Mathf.Max(f.a, alpha);
            flash.color = f;
        }

        public void SetStamina(float value)
        {
            bool show = value < 0.99f;
            if (staminaBar.activeSelf != show) staminaBar.SetActive(show);
            if (show) staminaFill.anchorMax = new Vector2(value, 1f);
        }

        public void SetHiding(bool hidden, float breath01, bool holding)
        {
            if (slats.activeSelf != hidden) slats.SetActive(hidden);
            if (breathBar.activeSelf != hidden) breathBar.SetActive(hidden);
            if (!hidden) return;
            breathFill.anchorMax = new Vector2(breath01, 1f);
            breathFillImage.color = holding ? new Color(0.6f, 0.8f, 1f, 0.95f) : new Color(0.6f, 0.8f, 1f, 0.45f);
        }

        /// <summary>text가 null이면 튜토리얼 상자를 숨긴다.</summary>
        public void SetTutorial(string text, string skip)
        {
            bool show = text != null;
            if (tutorialPanel.activeSelf != show) tutorialPanel.SetActive(show);
            if (!show) return;
            tutorialText.text = text;
            tutorialSkip.text = skip ?? string.Empty;
        }

        /// <summary>단계를 해냈을 때 글자를 잠깐 초록색으로.</summary>
        public void PulseTutorial() => pulseUntil = Time.time + 0.6f;

        /// <summary>text가 null이면 쪽지를 닫는다.</summary>
        public void ShowNote(string text, string footer)
        {
            notePanel.SetActive(text != null);
            notePanel.transform.SetAsLastSibling();
            noteText.text = text ?? string.Empty;
            noteFooter.text = footer ?? string.Empty;
        }

        /// <summary>title이 null이면 일시정지 화면을 숨긴다.</summary>
        public void ShowPause(string title, string body, string footer)
        {
            bool show = title != null;
            pausePanel.SetActive(show);
            if (!show) return;
            pauseTitle.text = title;
            pauseBody.text = body;
            pauseFooter.text = footer;
            pausePanel.transform.SetAsLastSibling();
        }

        /// <summary>null이면 숨긴다.</summary>
        public void SetDebugText(string text) => debugText.text = text ?? string.Empty;

        public void ShowIntro(string title, string sub, float seconds)
        {
            fade.color = Color.black;
            fadeTarget = 1f;
            ShowBigText(title, sub);
            introUntil = Time.time + seconds;
        }

        public void SetBlack(bool on, float seconds)
        {
            fadeTarget = on ? 1f : 0f;
            fadeSpeed = 1f / Mathf.Max(0.05f, seconds);
        }

        public void ShowEnd(string title, string sub, float fadeSeconds)
        {
            SetPrompt(null);
            SetTutorial(null, null);
            hint.text = string.Empty;
            recorderText.text = string.Empty;
            introUntil = 0f;
            titleUntil = 0f;
            bigTitle.color = new Color(0.9f, 0.86f, 0.8f);
            fadeTarget = 0.94f;
            fadeSpeed = 1f / Mathf.Max(0.05f, fadeSeconds);
            ShowBigText(title, sub);
        }

        public void UpdateRecorder(TapeRecorder rec)
        {
            // 0.1초 단위 또는 언어가 바뀔 때만 문자열을 새로 만든다
            if (!rec.Owned)
            {
                if (recorderText.text.Length > 0) recorderText.text = string.Empty;
                recorderKey = -1;
                return;
            }
            int tenths = Mathf.FloorToInt(rec.Elapsed * 10f);
            int key = ((Loc.Version * 4 + (int)rec.CurrentMode) * 1000 + tenths) * 1000 + Mathf.FloorToInt(rec.TapeLength * 10f);
            if (key == recorderKey) return;
            recorderKey = key;
            recorderIdleUntil = rec.CurrentMode == TapeRecorder.Mode.Recording || rec.CurrentMode == TapeRecorder.Mode.Playing ? 0f : Time.time + RecorderIdleSeconds;

            switch (rec.CurrentMode)
            {
                case TapeRecorder.Mode.Recording:
                    recorderText.color = RecordColor;
                    recorderText.text = string.Format(Loc.T("rec.recording"), rec.Elapsed, rec.MaxRecordSeconds);
                    break;
                case TapeRecorder.Mode.Playing:
                    recorderText.color = PlayColor;
                    recorderText.text = string.Format(Loc.T("rec.playing"), rec.Elapsed, rec.TapeLength);
                    break;
                default:
                    recorderText.color = IdleColor;
                    recorderText.text = rec.HasTape ? string.Format(Loc.T("rec.idle"), rec.TapeLength) : Loc.T("rec.empty");
                    break;
            }
        }

        // ---------- 자막 ----------

        void OnCaption(string key, Vector3 position, CaptionStyle style)
        {
            if (style == CaptionStyle.Live && MutedCaptions.Contains(key)) return;
            float now = Time.time;
            int slot = -1;
            for (int i = 0; i < CaptionSlots; i++)
                if (captions[i].Until > now && captions[i].Key == key && captions[i].Style == style) { slot = i; break; }

            if (slot < 0)
            {
                float oldest = float.MaxValue;
                for (int i = 0; i < CaptionSlots; i++)
                {
                    if (captions[i].Until <= now) { slot = i; break; }
                    if (captions[i].Until < oldest) { oldest = captions[i].Until; slot = i; }
                }
            }

            captions[slot] = new Caption { Key = key, Style = style, Until = now + CaptionSeconds };
            var t = captionTexts[slot];
            string body = Loc.T(key).Trim('[', ']');
            if (style == CaptionStyle.Tape) body = Loc.T("cap.tape") + " · " + body;
            t.text = WithArrow(body, position);
            t.color = style == CaptionStyle.Tape ? TapeCaptionColor : LiveCaptionColor;
        }

        void UpdateCaptionFade(float now)
        {
            for (int i = 0; i < CaptionSlots; i++)
            {
                var t = captionTexts[i];
                if (t.text.Length == 0) continue;
                float left = captions[i].Until - now;
                if (left <= 0f) { t.text = string.Empty; continue; }
                var c = t.color;
                c.a = Mathf.Clamp01(left / 0.6f);
                t.color = c;
            }
        }

        // 소리가 난 방향을 화살표로 붙인다 (내 시선 기준)
        string WithArrow(string body, Vector3 position)
        {
            if (!listener) return body;
            Vector3 d = position - listener.position;
            d.y = 0f;
            if (d.sqrMagnitude < 0.8f) return body;
            Vector3 forward = listener.forward;
            forward.y = 0f;
            float angle = Vector3.SignedAngle(forward, d, Vector3.up);
            float abs = Mathf.Abs(angle);
            if (abs < 35f) return "▲ " + body;
            if (abs > 145f) return "▼ " + body;
            return angle > 0f ? body + " ▶" : "◀ " + body;
        }

        // ---------- 만들기 ----------

        void ShowBigText(string title, string sub)
        {
            bigTitle.text = title;
            bigSub.text = sub;
            bigTitle.gameObject.SetActive(true);
            bigSub.gameObject.SetActive(true);
            bigTitle.transform.SetAsLastSibling();
            bigSub.transform.SetAsLastSibling();
        }

        Text MakeText(Transform parent, Vector2 anchor, Vector2 position, int size, TextAnchor align, Color color)
        {
            var go = new GameObject("Text", typeof(RectTransform), typeof(Text), typeof(Shadow));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
            rt.anchoredPosition = position;
            rt.sizeDelta = new Vector2(1600f, 200f);
            var t = go.GetComponent<Text>();
            t.font = font;
            t.fontSize = size;
            t.alignment = align;
            t.color = color;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.lineSpacing = 1.15f;
            t.text = string.Empty;
            go.GetComponent<Shadow>().effectColor = new Color(0f, 0f, 0f, 0.85f);
            return t;
        }

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.sizeDelta = Vector2.zero;
        }

        static GameObject MakeBar(Transform parent, Vector2 position, Color fillColor, out RectTransform fill)
        {
            var bg = MakeImage(parent, "Bar", new Color(0f, 0f, 0f, 0.5f));
            var rt = bg.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = Vector2.zero;
            rt.anchoredPosition = position;
            rt.sizeDelta = new Vector2(260f, 8f);
            var f = MakeImage(bg.transform, "Fill", fillColor);
            fill = f.rectTransform;
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = Vector2.one;
            fill.sizeDelta = Vector2.zero;
            bg.gameObject.SetActive(false);
            return bg.gameObject;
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
