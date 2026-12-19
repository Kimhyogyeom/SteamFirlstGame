using UnityEngine;

namespace RecordedRoom.Gameplay
{
    /// <summary>현관. 유품을 모두 수습해야 나갈 수 있다.</summary>
    public class ExitDoor : MonoBehaviour, IInteractable
    {
        static bool Ready => GameDirector.Instance && GameDirector.Instance.AllCollected;

        public string Prompt => Loc.T(Ready ? "exit.ready" : "exit.locked");

        public void Interact()
        {
            if (!Ready) return;
            var chapter = Chapter.ChapterObjectives.Instance;
            if (chapter) chapter.ReachExit();
            else GameDirector.Instance.Win();
        }
    }
}
