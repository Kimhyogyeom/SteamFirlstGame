using UnityEngine;

namespace RecordedRoom.Chapter
{
    /// <summary>읽을 수 있는 쪽지. 읽는 동안 시간이 멈춘다.</summary>
    public class Note : MonoBehaviour, IInteractable
    {
        string key;

        public void Init(string textKey) => key = textKey;

        public string Prompt => Loc.T("note.prompt");

        public void Interact()
        {
            Audio.Sfx.PlayAt("paper", transform.position, 0.8f);
            if (GameDirector.Instance) GameDirector.Instance.ReadNote(Loc.T(key));
        }
    }
}
