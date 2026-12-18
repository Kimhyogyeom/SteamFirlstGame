using UnityEngine;

namespace RecordedRoom.Gameplay
{
    /// <summary>낡은 형광등처럼 불규칙하게 깜빡인다.</summary>
    [RequireComponent(typeof(Light))]
    public class FlickerLight : MonoBehaviour
    {
        [SerializeField] float flickerSpeed = 7f;
        [Range(0f, 1f)] [SerializeField] float flickerDepth = 0.35f;
        [SerializeField] Vector2 dropoutInterval = new Vector2(4f, 12f);
        [SerializeField] float dropoutDuration = 0.15f;

        Light lamp;
        float baseIntensity;
        float seed;
        float nextDropout;
        float dropoutEnd;

        void Awake()
        {
            lamp = GetComponent<Light>();
            baseIntensity = lamp.intensity;
            seed = Random.value * 100f;
            nextDropout = Time.time + Random.Range(dropoutInterval.x, dropoutInterval.y);
        }

        /// <summary>코드로 만들 때 깜빡임 정도를 정한다.</summary>
        public void Configure(float depth, Vector2 interval)
        {
            flickerDepth = depth;
            dropoutInterval = interval;
            nextDropout = Time.time + Random.Range(interval.x, interval.y);
        }

        /// <summary>잠깐 불을 끈다 (놀래키는 연출용).</summary>
        public void ForceDropout(float seconds) => dropoutEnd = Mathf.Max(dropoutEnd, Time.time + seconds);

        void Update()
        {
            float now = Time.time;
            float intensity = baseIntensity * Mathf.Lerp(1f - flickerDepth, 1f, Mathf.PerlinNoise(seed, now * flickerSpeed));
            if (now >= nextDropout)
            {
                dropoutEnd = now + dropoutDuration;
                nextDropout = now + Random.Range(dropoutInterval.x, dropoutInterval.y);
            }
            if (now < dropoutEnd) intensity *= 0.1f;
            lamp.intensity = intensity;
        }
    }
}
