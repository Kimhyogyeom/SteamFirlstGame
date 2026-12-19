using UnityEngine;

namespace RecordedRoom.Audio
{
    /// <summary>텅 빈 건물 어딘가에서 이따금 나는 소리. 조용한 구간에도 긴장이 끊기지 않게 한다.</summary>
    public class DistantNoises : MonoBehaviour
    {
        [SerializeField] Vector2 interval = new Vector2(14f, 34f);
        [SerializeField] Vector2 distance = new Vector2(8f, 14f);
        [SerializeField] float volume = 0.55f;

        Transform listener;
        float next;

        void Start()
        {
            listener = Camera.main.transform;
            next = Time.time + interval.y;
        }

        void Update()
        {
            if (Time.time < next) return;
            next = Time.time + Random.Range(interval.x, interval.y);
            Vector2 dir = Random.insideUnitCircle.normalized * Random.Range(distance.x, distance.y);
            Sfx.PlayAt("distant", listener.position + new Vector3(dir.x, Random.Range(-0.5f, 2f), dir.y), volume * Random.Range(0.6f, 1f), 22f);
        }
    }
}
