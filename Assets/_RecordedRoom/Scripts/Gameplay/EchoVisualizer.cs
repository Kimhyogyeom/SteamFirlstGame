using System.Collections.Generic;
using UnityEngine;

namespace RecordedRoom.Gameplay
{
    /// <summary>
    /// 테이프 소리를 눈으로도 보여준다. 소리를 못 듣는 환경(스피커 없음, 청각 장애)에서도
    /// 녹음기의 핵심 재미가 전달되게 하는 장치.
    /// </summary>
    public class EchoVisualizer : MonoBehaviour
    {
        [SerializeField] Material ghostMaterial;
        [SerializeField] Color ringColor = new Color(0.7f, 0.88f, 1f, 0.95f);
        [Tooltip("형체의 빛 (HDR)")]
        [SerializeField, ColorUsage(true, true)] Color figureColor = new Color(0.55f, 1.1f, 1.7f, 0.85f);
        [SerializeField, ColorUsage(true, true)] Color printColor = new Color(0.45f, 1f, 1.6f, 0.8f);
        [Tooltip("발자국이 남아 있는 시간 (초)")]
        [SerializeField] float printSeconds = 12f;
        [SerializeField] LayerMask floorMask = ~0;

        readonly List<EchoMarker> pool = new List<EchoMarker>(32);
        Transform root;
        Vector3 lastStep;
        bool hasLastStep;
        bool leftFoot;
        Material glow;
        Mesh figure;

        void Awake()
        {
            root = new GameObject("EchoMarkers").transform;
            glow = new Material(Resources.Load<Shader>("Echo/EchoGlow"));
        }

        void Start()
        {
            var body = FindFirstObjectByType<Presence>()?.GetComponentInChildren<PresenceBody>(true);
            if (body) figure = EchoShapes.Silhouette(body);
        }

        void OnDestroy()
        {
            if (root) Destroy(root.gameObject);
            Destroy(glow);
            if (figure) Destroy(figure);
        }

        /// <summary>새 재생을 시작할 때 발자국 방향 계산을 초기화.</summary>
        public void ResetTrail() => hasLastStep = false;

        public void Show(EchoSound sound, Vector3 position)
        {
            Vector3 floor = ToFloor(position);
            switch (sound)
            {
                case EchoSound.Footstep:
                case EchoSound.HeavyStep:
                    Vector3 dir = hasLastStep ? floor - lastStep : Vector3.forward;
                    lastStep = floor;
                    hasLastStep = true;
                    leftFoot = !leftFoot;
                    Get().PlayFootprint(floor, dir, leftFoot ? -0.1f : 0.1f, printColor, printSeconds);
                    // 한 걸음마다 그것이 서 있던 모습이 스친다
                    Get().PlayGhost(floor, dir, figureColor, 1.1f, 0.15f);
                    Get().PlayRing(floor, sound == EchoSound.HeavyStep ? 1.5f : 0.9f, ringColor, 2f);
                    break;
                case EchoSound.PlayerStep:
                    Get().PlayRing(floor, 0.45f, ringColor * new Color(1f, 1f, 1f, 0.35f), 0.8f);
                    break;
                case EchoSound.Breath:
                    Get().PlayGhost(floor, transform.position - floor, figureColor, 2.6f, 0.4f);
                    Get().PlayRing(floor, 0.8f, ringColor, 1.6f);
                    break;
                case EchoSound.Whisper:
                    Get().PlayGhost(floor, transform.position - floor, figureColor, 1.8f, 1f);
                    break;
                case EchoSound.Knock:
                    Get().PlayRing(floor, 2.2f, ringColor, 1.4f);
                    break;
                default:
                    Get().PlayRing(floor, 0.6f, ringColor, 1f);
                    break;
            }
        }

        Vector3 ToFloor(Vector3 p)
        {
            if (Physics.Raycast(p + Vector3.up * 0.3f, Vector3.down, out RaycastHit hit, 3f, floorMask, QueryTriggerInteraction.Ignore))
                return hit.point + Vector3.up * 0.01f;
            p.y = 0.01f;
            return p;
        }

        EchoMarker Get()
        {
            foreach (var m in pool)
                if (!m.gameObject.activeSelf) return m;
            var marker = EchoMarker.Create(ghostMaterial, glow, figure, root);
            pool.Add(marker);
            return marker;
        }
    }
}
