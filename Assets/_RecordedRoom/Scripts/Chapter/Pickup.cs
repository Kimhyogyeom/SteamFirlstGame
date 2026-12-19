using System.Collections;
using System.Collections.Generic;
using RecordedRoom.Audio;
using RecordedRoom.Player;
using UnityEngine;

namespace RecordedRoom.Chapter
{
    /// <summary>주워서 진행시키는 물건 (녹음기, 퓨즈, 마스터 테이프).</summary>
    public class Pickup : MonoBehaviour, IInteractable
    {
        [SerializeField] string id;
        [SerializeField] string nameKey;

        string prompt;
        int promptVersion = -1;

        public string Id => id;

        public void Init(string itemId, string key)
        {
            id = itemId;
            nameKey = key;
            promptVersion = -1;
        }

        public string Prompt
        {
            get
            {
                if (promptVersion != Loc.Version)
                {
                    promptVersion = Loc.Version;
                    prompt = string.Format(Loc.T("pickup.prompt"), Loc.T(nameKey));
                }
                return prompt;
            }
        }

        public void Interact()
        {
            AudioSource.PlayClipAtPoint(ProcAudio.Rustle, transform.position, 0.8f);
            NoiseBus.Emit(transform.position, 2.5f);
            EchoBus.Emit(EchoSound.Rustle, transform.position, 0.8f);
            if (ChapterObjectives.Instance) ChapterObjectives.Instance.OnPickup(id, transform.position);
            Destroy(gameObject);
        }
    }
}
