using UnityEngine;

namespace RecordedRoom.World
{
    /// <summary>몇 번째 밤인지 저장한다. 성공하면 다음 밤, 실패하면 같은 밤을 새 집으로 다시.</summary>
    public static class NightProgress
    {
        const string Key = "night";
        public const int MaxNight = 5;

        public static int Current => Mathf.Clamp(PlayerPrefs.GetInt(Key, 1), 1, MaxNight);

        public static void Advance() => PlayerPrefs.SetInt(Key, Mathf.Min(Current + 1, MaxNight));

        public static void Reset() => PlayerPrefs.SetInt(Key, 1);

        /// <summary>밤이 지날수록 방이 늘어난다.</summary>
        public static int RoomCount(int night) => Mathf.Min(4 + (night - 1) * 2, 10);

        public static int KeepsakeCount(int night) => Mathf.Min(2 + night, 5);

#if UNITY_EDITOR
        [UnityEditor.MenuItem("RecordedRoom/Reset Night Progress")]
        static void ResetMenu()
        {
            Reset();
            Debug.Log($"{GameDirector.LogTag} 첫째 밤부터 다시 시작");
        }

        [UnityEditor.MenuItem("RecordedRoom/Skip To Next Night")]
        static void AdvanceMenu()
        {
            Advance();
            Debug.Log($"{GameDirector.LogTag} 다음 플레이는 {Current}번째 밤");
        }
#endif
    }
}
