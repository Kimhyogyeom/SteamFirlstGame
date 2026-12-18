using UnityEngine;

namespace RecordedRoom.Gameplay
{
    /// <summary>현관. 유품을 모두 수습해야 나갈 수 있다.</summary>
    public class ExitDoor : MonoBehaviour, IInteractable
    {
        const string ReadyPrompt = "[E] 집을 나간다";
        const string LockedPrompt = "아직 정리가 끝나지 않았다";

        static bool Ready => GameDirector.Instance && GameDirector.Instance.AllCollected;

        public string Prompt => Ready ? ReadyPrompt : LockedPrompt;

        public void Interact()
        {
            if (Ready) GameDirector.Instance.Win();
        }
    }
}
