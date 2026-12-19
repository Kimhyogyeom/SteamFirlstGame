using RecordedRoom.Player;
using UnityEngine;

namespace RecordedRoom.Gameplay
{
    /// <summary>그것의 모습. 평소엔 보이지 않고, 쫓아올 때와 놀래키는 순간에만 드러난다.</summary>
    public class PresenceBody : MonoBehaviour
    {
        [SerializeField] Transform leftArm;
        [SerializeField] Transform rightArm;
        [SerializeField] Transform head;
        [Tooltip("없으면 다리는 움직이지 않는다")]
        [SerializeField] Transform leftLeg;
        [SerializeField] Transform rightLeg;
        [SerializeField] Vector2 twitchInterval = new Vector2(0.3f, 2.2f);

        Renderer[] renderers;
        Quaternion headBase;
        float twitchTimer;
        bool visible = true;

        public bool IsVisible => visible;
        /// <summary>자리와 방향은 부모를 옮긴다 (자기 회전은 몸짓에 쓴다).</summary>
        public Transform Mover => transform.parent;

        void Awake()
        {
            renderers = GetComponentsInChildren<Renderer>(true);
            headBase = head.localRotation;
            SetVisible(false);
        }

        public void SetVisible(bool value)
        {
            if (value == visible) return;
            visible = value;
            foreach (var r in renderers) r.enabled = value;
            if (value) Flashlight.Subjects.Add(head); else Flashlight.Subjects.Remove(head);
        }

        void OnDestroy() => Flashlight.Subjects.Remove(head);

        /// <summary>speed01: 0 서 있음 ~ 1 전력으로 달림.</summary>
        public void Animate(float speed01)
        {
            if (!visible) return;
            float t = Time.time;
            float sway = Mathf.Sin(t * (3f + speed01 * 7f)) * (6f + speed01 * 40f);
            leftArm.localRotation = Quaternion.Euler(sway, 0f, 6f);
            rightArm.localRotation = Quaternion.Euler(-sway, 0f, -6f);
            // 인형탈 특유의 뒤뚱거림
            float waddle = Mathf.Sin(t * (3f + speed01 * 7f)) * speed01;
            transform.localRotation = Quaternion.Euler(speed01 * 16f, 0f, waddle * 7f);
            if (leftLeg && rightLeg)
            {
                leftLeg.localRotation = Quaternion.Euler(-waddle * 48f, 0f, 0f);
                rightLeg.localRotation = Quaternion.Euler(waddle * 48f, 0f, 0f);
            }

            // 고개를 불규칙하게 꺾는다
            twitchTimer -= Time.deltaTime;
            if (twitchTimer <= 0f)
            {
                twitchTimer = Random.Range(twitchInterval.x, twitchInterval.y);
                head.localRotation = headBase * Quaternion.Euler(Random.Range(-25f, 25f), Random.Range(-40f, 40f), Random.Range(-35f, 35f));
            }
        }
    }
}
