using RecordedRoom.Audio;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RecordedRoom.Player
{
    /// <summary>손전등 켜고 끄기(F).</summary>
    [RequireComponent(typeof(FirstPersonController))]
    public class Flashlight : MonoBehaviour
    {
        [SerializeField] Light beam;

        FirstPersonController controller;
        AudioSource clickSource;

        void Awake()
        {
            controller = GetComponent<FirstPersonController>();
            clickSource = gameObject.AddComponent<AudioSource>();
            clickSource.playOnAwake = false;
            clickSource.spatialBlend = 0f;
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (!controller.InputEnabled || kb == null || !kb.fKey.wasPressedThisFrame) return;
            beam.enabled = !beam.enabled;
            clickSource.PlayOneShot(ProcAudio.Click, 0.5f);
        }
    }
}
