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
        Collider lastCollider;
        IInteractable current;

        public string CurrentPrompt => current != null && controller.InputEnabled ? current.Prompt : null;

        void Awake()
        {
            controller = GetComponent<FirstPersonController>();
        }

        void Update()
        {
            if (!controller.InputEnabled || controller.IsHidden)
            {
                current = null;
                lastCollider = null;
                return;
            }

            if (Physics.Raycast(viewCamera.position, viewCamera.forward, out RaycastHit hit, range, ~0, QueryTriggerInteraction.Ignore))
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
