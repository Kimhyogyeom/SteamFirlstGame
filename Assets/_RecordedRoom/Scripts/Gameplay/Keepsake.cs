using RecordedRoom.Audio;
using UnityEngine;

namespace RecordedRoom.Gameplay
{
    /// <summary>수습해야 하는 유품. 주울 때 작은 소리가 난다.</summary>
    public class Keepsake : MonoBehaviour, IInteractable
    {
        [SerializeField] string displayName = "유품";
        [SerializeField] float pickupNoiseRadius = 3f;

        string prompt;

        public string DisplayName => displayName;
        public string Prompt => prompt;

        void Awake()
        {
            prompt = $"[E] {displayName} 수습하기";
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
