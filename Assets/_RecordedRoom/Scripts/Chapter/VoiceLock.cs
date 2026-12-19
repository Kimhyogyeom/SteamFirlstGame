using System.Collections;
using System.Collections.Generic;
using RecordedRoom.Audio;
using RecordedRoom.Player;
using UnityEngine;

namespace RecordedRoom.Chapter
{
    /// <summary>조정실 음성 잠금. 전기가 들어온 뒤, 문 앞에서 암호가 담긴 테이프를 재생하면 열린다.</summary>
    public class VoiceLock : MonoBehaviour, IInteractable
    {
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        [SerializeField] GameObject door;
        [SerializeField] Renderer led;
        [SerializeField] float listenRange = 3.5f;

        Transform player;
        MaterialPropertyBlock block;

        public bool Powered { get; private set; }
        public bool Unlocked { get; private set; }

        public void Init(GameObject doorBlock, Renderer ledRenderer)
        {
            door = doorBlock;
            led = ledRenderer;
        }

        void Awake() => block = new MaterialPropertyBlock();

        void Start()
        {
            var fp = FindFirstObjectByType<FirstPersonController>();
            if (fp) player = fp.transform;
            SetLed(new Color(0.15f, 0.02f, 0.02f));
        }

        void OnEnable() => TapeRecorder.PlayedBack += OnPlayedBack;
        void OnDisable() => TapeRecorder.PlayedBack -= OnPlayedBack;

        public string Prompt => Unlocked ? null : Loc.T(Powered ? "voicelock.ready" : "voicelock.nopower");

        public void Interact()
        {
            if (Unlocked) return;
            Sfx.PlayAt(Powered ? "lock_deny" : "switch", transform.position, 0.7f);
            CaptionBus.Show(Powered ? "cap.lockBeep" : "cap.lockDead", transform.position, CaptionStyle.Live);
        }

        public void SetPowered()
        {
            Powered = true;
            if (!Unlocked) SetLed(new Color(1f, 0.15f, 0.1f));
        }

        void OnPlayedBack(EchoSound sound, Vector3 originalPosition)
        {
            if (!Powered || Unlocked || sound != EchoSound.Voice || !player) return;
            if ((player.position - transform.position).sqrMagnitude > listenRange * listenRange) return;
            Unlock(false);
        }

        public void Unlock(bool silent)
        {
            if (Unlocked) return;
            Unlocked = true;
            if (door) door.SetActive(false);
            SetLed(new Color(0.2f, 1f, 0.3f));
            if (silent) return;
            Sfx.PlayAt("lock_open", transform.position);
            CaptionBus.Show("cap.unlocked", transform.position, CaptionStyle.Live);
            if (ChapterObjectives.Instance) ChapterObjectives.Instance.OnDoorUnlocked();
        }

        void SetLed(Color c)
        {
            if (!led) return;
            block.SetColor(BaseColorId, c);
            block.SetColor(EmissionId, c * 2f);
            led.SetPropertyBlock(block);
        }
    }
}
