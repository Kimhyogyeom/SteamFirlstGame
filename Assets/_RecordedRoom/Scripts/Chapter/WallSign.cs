using UnityEngine;
using UnityEngine.UI;

namespace RecordedRoom.Chapter
{
    /// <summary>스스로 희미하게 빛나는 간판 글자. 언어를 바꾸면 같이 바뀐다.</summary>
    public class WallSign : MonoBehaviour
    {
        const float PixelsPerMeter = 400f;

        static Font font;

        string key;
        Text label;

        /// <param name="facing">글자가 바라보는 방향 (읽는 사람 쪽)</param>
        public static WallSign Create(Transform parent, string key, Vector3 position, Vector3 facing, Vector2 size, float letterHeight, Color color)
        {
            if (!font) font = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "Arial" }, 64);
            var go = new GameObject("Sign_" + key, typeof(Canvas), typeof(Text));
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(position, Quaternion.LookRotation(-facing));
            go.transform.localScale = Vector3.one / PixelsPerMeter;
            go.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            ((RectTransform)go.transform).sizeDelta = size * PixelsPerMeter;

            var sign = go.AddComponent<WallSign>();
            sign.key = key;
            sign.label = go.GetComponent<Text>();
            sign.label.font = font;
            sign.label.fontSize = Mathf.RoundToInt(letterHeight * PixelsPerMeter);
            sign.label.fontStyle = FontStyle.Bold;
            sign.label.alignment = TextAnchor.MiddleCenter;
            sign.label.horizontalOverflow = HorizontalWrapMode.Overflow;
            sign.label.verticalOverflow = VerticalWrapMode.Overflow;
            sign.label.raycastTarget = false;
            sign.label.color = color;
            sign.Refresh();
            return sign;
        }

        void OnEnable() => Loc.Changed += Refresh;
        void OnDisable() => Loc.Changed -= Refresh;

        void Refresh()
        {
            if (label) label.text = Loc.T(key);
        }
    }
}
