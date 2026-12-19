using RecordedRoom.Audio;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RecordedRoom.Player
{
    /// <summary>손전등 켜고 끄기(F). 시선보다 살짝 늦게 따라오고, 그것이 가까우면 깜빡인다.</summary>
    [RequireComponent(typeof(FirstPersonController))]
    public class Flashlight : MonoBehaviour
    {
        [SerializeField] Light beam;
        [Tooltip("클수록 시선을 빨리 따라온다")]
        [SerializeField] float followSharpness = 10f;

        [Tooltip("이 거리의 벽을 비출 때가 기준 밝기. 가까우면 어둡게, 멀면 밝게 맞춰 하얗게 타거나 안 보이지 않게 한다 (m)")]
        [SerializeField] float referenceDistance = 2.6f;
        [SerializeField] Vector2 exposureLimits = new Vector2(0.22f, 5f);

        FirstPersonController controller;
        AudioSource clickSource;
        Transform beamTransform;
        float baseIntensity;
        float interference;
        float cutUntil;
        float exposure = 1f;

        void Awake()
        {
            controller = GetComponent<FirstPersonController>();
            clickSource = gameObject.AddComponent<AudioSource>();
            clickSource.playOnAwake = false;
            clickSource.spatialBlend = 0f;
            beamTransform = beam.transform;
            baseIntensity = beam.intensity;
        }

        public bool IsOn => beam.enabled;

        /// <summary>0~1. 높을수록 자주 깜빡인다.</summary>
        public void SetInterference(float value) => interference = Mathf.Clamp01(value);

        /// <summary>잠깐 꺼져 버린다 (놀래키는 연출).</summary>
        public void Cut(float seconds) => cutUntil = Mathf.Max(cutUntil, Time.time + seconds);

        void Update()
        {
            var kb = Keyboard.current;
            if (!controller.InputEnabled || kb == null || !kb.fKey.wasPressedThisFrame) return;
            beam.enabled = !beam.enabled;
            clickSource.PlayOneShot(ProcAudio.Click, 0.5f);
        }

        void LateUpdate()
        {
            float k = 1f - Mathf.Exp(-followSharpness * Time.deltaTime);
            beamTransform.rotation = Quaternion.Slerp(beamTransform.rotation, beamTransform.parent.rotation, k);

            if (!beam.enabled) return;
            float distance = Physics.Raycast(beamTransform.position, beamTransform.forward, out RaycastHit hit, beam.range, ~0, QueryTriggerInteraction.Ignore) ? hit.distance : beam.range;
            float ratio = distance / referenceDistance;
            exposure = Mathf.Lerp(exposure, Mathf.Clamp(ratio * ratio, exposureLimits.x, exposureLimits.y), 1f - Mathf.Exp(-5f * Time.deltaTime));
            float intensity = baseIntensity * exposure;
            if (interference > 0.05f && Mathf.PerlinNoise(Time.time * 25f, 0.3f) < interference * 0.6f)
                intensity *= Random.Range(0.05f, 0.5f);
            if (Time.time < cutUntil) intensity = 0f;
            beam.intensity = intensity;
        }
    }
}
