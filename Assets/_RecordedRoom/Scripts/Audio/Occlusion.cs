using UnityEngine;

namespace RecordedRoom.Audio
{
    /// <summary>벽 너머에서 나는 소리를 먹먹하게 만든다. 소리만 듣고도 같은 방인지 알 수 있다.</summary>
    [RequireComponent(typeof(AudioLowPassFilter))]
    public class Occlusion : MonoBehaviour
    {
        [SerializeField] float openHz = 20000f;
        [SerializeField] float blockedHz = 750f;
        [SerializeField] float checkInterval = 0.12f;
        [SerializeField] float height = 1.2f;

        AudioLowPassFilter filter;
        Transform listener;
        float nextCheck;
        float target;

        void Awake()
        {
            filter = GetComponent<AudioLowPassFilter>();
            target = blockedHz;
            filter.cutoffFrequency = blockedHz;
        }

        void Update()
        {
            if (!listener)
            {
                var cam = Camera.main;
                if (!cam) return;
                listener = cam.transform;
            }
            if (Time.time >= nextCheck)
            {
                nextCheck = Time.time + checkInterval;
                bool blocked = Physics.Linecast(transform.position + Vector3.up * height, listener.position, ~0, QueryTriggerInteraction.Ignore);
                target = blocked ? blockedHz : openHz;
            }
            filter.cutoffFrequency = Mathf.Lerp(filter.cutoffFrequency, target, 1f - Mathf.Exp(-9f * Time.deltaTime));
        }
    }
}
