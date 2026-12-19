using RecordedRoom.Player;
using UnityEngine;

namespace RecordedRoom.Gameplay
{
    /// <summary>
    /// 숨을 수 있는 가구(옷장 등). 오브젝트의 forward가 문이 열리는 바깥 방향이다.
    /// 들어가고 나올 때 작은 소리가 난다.
    /// </summary>
    public class HidingSpot : MonoBehaviour, IInteractable
    {
        [Tooltip("Loc 번역 키 (예: hide.wardrobe)")]
        [SerializeField] string nameKey = "hide.wardrobe";
        [Tooltip("가구 중심에서 바깥으로 나오는 거리 (m)")]
        [SerializeField] float exitDistance = 0.85f;
        [SerializeField] float doorNoiseRadius = 1.6f;

        FirstPersonController player;
        string prompt;
        int promptVersion = -1;

        public Vector3 InsidePosition
        {
            get
            {
                Vector3 p = transform.position;
                p.y = 0.02f;
                return p;
            }
        }

        public Vector3 ExitPosition => InsidePosition + transform.forward * exitDistance;
        public float FacingYaw => transform.eulerAngles.y;

        public string Prompt
        {
            get
            {
                if (promptVersion != Loc.Version)
                {
                    promptVersion = Loc.Version;
                    prompt = string.Format(Loc.T("hide.prompt"), Loc.T(nameKey));
                }
                return prompt;
            }
        }

        /// <summary>코드로 만들 때 이름 키를 정한다.</summary>
        public void Init(string key)
        {
            nameKey = key;
            promptVersion = -1;
        }

        public void Interact()
        {
            if (!player) player = FindFirstObjectByType<FirstPersonController>();
            if (!player || player.IsHidden) return;
            MakeDoorSound();
            player.EnterHiding(this);
        }

        public void OnExited() => MakeDoorSound();

        void MakeDoorSound()
        {
            Audio.Sfx.PlayAt("closet", transform.position + Vector3.up, 0.8f);
            NoiseBus.Emit(transform.position, doorNoiseRadius);
            EchoBus.Emit(EchoSound.Rustle, transform.position, 0.7f);
        }
    }
}
