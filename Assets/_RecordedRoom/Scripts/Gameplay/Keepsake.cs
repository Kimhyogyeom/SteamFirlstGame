using RecordedRoom.Audio;
using UnityEngine;

namespace RecordedRoom.Gameplay
{
    /// <summary>수습해야 하는 유품. 주울 때 작은 소리가 난다.</summary>
    public class Keepsake : MonoBehaviour, IInteractable
    {
        [Tooltip("Loc 번역 키 (예: item.watch)")]
        [SerializeField] string nameKey = "item.photoalbum";
        [SerializeField] float pickupNoiseRadius = 3f;

        string prompt;
        int promptVersion = -1;

        public string DisplayName => Loc.T(nameKey);

        public string Prompt
        {
            get
            {
                if (promptVersion != Loc.Version)
                {
                    promptVersion = Loc.Version;
                    prompt = string.Format(Loc.T("keepsake.prompt"), DisplayName);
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
            Vector3 p = transform.position;
            AudioSource.PlayClipAtPoint(ProcAudio.Rustle, p, 0.8f);
            NoiseBus.Emit(p, pickupNoiseRadius);
            EchoBus.Emit(EchoSound.Rustle, p, 0.8f);
            if (GameDirector.Instance) GameDirector.Instance.CollectKeepsake(this);
            gameObject.SetActive(false);
        }
    }
}
