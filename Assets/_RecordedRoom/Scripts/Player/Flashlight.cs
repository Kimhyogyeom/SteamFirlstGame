using System.Collections.Generic;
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

        [Tooltip("렌즈 무늬가 빛을 가리는 만큼 더 밝게")]
        [SerializeField] float brightness = 3f;
        [Tooltip("하얀 인형은 벽보다 밝게 타므로 이만큼 가까운 것으로 친다")]
        [SerializeField] float subjectScale = 0.75f;
        [SerializeField] float subjectMinExposure = 0.05f;

        /// <summary>충돌체가 없어도 빛에 하얗게 타지 않게 밝기를 맞출 대상 (뭉이 머리, 매달린 인형).</summary>
        public static readonly List<Transform> Subjects = new List<Transform>();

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
            beam.cookie = Resources.Load<Texture2D>("Decals/torch_cookie"); // 낡은 렌즈의 고르지 않은 고리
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
            float floor = exposureLimits.x;
            foreach (var s in Subjects)
            {
                if (!s) continue;
                Vector3 to = s.position - beamTransform.position;
                float apparent = to.magnitude * subjectScale;
                if (apparent >= distance || Vector3.Angle(beamTransform.forward, to) > beam.spotAngle * 0.5f) continue;
                distance = apparent;
                floor = subjectMinExposure;
            }
            float ratio = distance / referenceDistance;
            exposure = Mathf.Lerp(exposure, Mathf.Clamp(ratio * ratio, floor, exposureLimits.y), Time.time < cutUntil ? 1f : 1f - Mathf.Exp((floor < exposureLimits.x ? -18f : -5f) * Time.deltaTime));
            float intensity = baseIntensity * brightness * exposure;
            if (interference > 0.05f && Mathf.PerlinNoise(Time.time * 25f, 0.3f) < interference * 0.6f)
                intensity *= Random.Range(0.05f, 0.5f);
            if (Time.time < cutUntil) intensity = 0f;
            beam.intensity = intensity;
        }
    }
}
