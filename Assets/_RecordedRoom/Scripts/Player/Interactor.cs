using UnityEngine;
using UnityEngine.InputSystem;

namespace RecordedRoom.Player
{
    /// <summary>바라보는 물체와 상호작용(E).</summary>
    [RequireComponent(typeof(FirstPersonController))]
    public class Interactor : MonoBehaviour
    {
        [SerializeField] Transform viewCamera;
        [SerializeField] float range = 2.2f;

        FirstPersonController controller;
        Collider body;
        Collider lastCollider;
        IInteractable current;

        public string CurrentPrompt => current != null && controller.InputEnabled ? current.Prompt : null;

        void Awake()
        {
            controller = GetComponent<FirstPersonController>();
            body = GetComponent<CharacterController>();
        }

        // 발밑을 내려다보면 시선이 내 몸에 먼저 닿는다. 그때는 몸을 지나 다시 본다
        bool Look(out RaycastHit hit)
        {
            Vector3 eye = viewCamera.position, forward = viewCamera.forward;
            if (!Physics.Raycast(eye, forward, out hit, range, ~0, QueryTriggerInteraction.Ignore)) return false;
            if (hit.collider != body) return true;
            float passed = hit.distance + 0.01f;
            return Physics.Raycast(eye + forward * passed, forward, out hit, range - passed, ~0, QueryTriggerInteraction.Ignore);
        }

        void Update()
        {
            if (!controller.InputEnabled || controller.IsHidden)
            {
                current = null;
                lastCollider = null;
                return;
            }

            if (Look(out RaycastHit hit))
            {
                // 같은 물체를 계속 보고 있으면 컴포넌트를 다시 찾지 않는다
                if (hit.collider != lastCollider)
                {
                    lastCollider = hit.collider;
                    current = hit.collider.TryGetComponent(out IInteractable found) ? found : null;
                }
            }
            else
            {
                lastCollider = null;
                current = null;
            }

            var kb = Keyboard.current;
            if (current != null && kb != null && kb.eKey.wasPressedThisFrame)
            {
                current.Interact();
                lastCollider = null;
                current = null;
            }
        }
    }
}
