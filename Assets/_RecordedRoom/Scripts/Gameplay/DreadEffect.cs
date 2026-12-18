using UnityEngine;
using UnityEngine.Rendering;

namespace RecordedRoom.Gameplay
{
    /// <summary>"그것"이 가까울수록 화면이 일그러지는 후처리. 소리 없이도 위험을 느끼게 한다.</summary>
    [RequireComponent(typeof(Volume))]
    public class DreadEffect : MonoBehaviour
    {
        [SerializeField] float riseSpeed = 1.5f;
        [SerializeField] float fallSpeed = 0.6f;

        Volume volume;
        float target;

        public float Current => volume.weight;

        void Awake()
        {
            volume = GetComponent<Volume>();
            volume.weight = 0f;
        }

        public void SetTarget(float value) => target = Mathf.Clamp01(value);

        void Update()
        {
            float speed = target > volume.weight ? riseSpeed : fallSpeed;
            volume.weight = Mathf.MoveTowards(volume.weight, target, Time.deltaTime * speed);
        }
    }
}
