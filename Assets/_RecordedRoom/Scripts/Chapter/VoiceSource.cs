using System.Collections;
using System.Collections.Generic;
using RecordedRoom.Audio;
using RecordedRoom.Player;
using UnityEngine;

namespace RecordedRoom.Chapter
{
    /// <summary>
    /// 음향실 스피커. 같은 안내 방송(암호)을 계속 반복한다. 가까이서 녹음해야 또렷하게 담긴다.
    /// </summary>
    public class VoiceSource : MonoBehaviour
    {
        [SerializeField] float interval = 10f;
        [SerializeField] float captionRange = 9f;

        AudioSource source;
        Transform listener;
        float timer = 1.5f;

        void Awake()
        {
            source = gameObject.AddComponent<AudioSource>();
            source.clip = ProcAudio.Jingle;
            source.spatialBlend = 1f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.maxDistance = 14f;
            source.playOnAwake = false;
            gameObject.AddComponent<AudioLowPassFilter>();
            gameObject.AddComponent<Occlusion>();
        }

        void Start()
        {
            var cam = Camera.main;
            if (cam) listener = cam.transform;
        }

        void Update()
        {
            timer -= Time.deltaTime;
            if (timer > 0f) return;
            timer = interval;
            source.Play();
            EchoBus.Emit(EchoSound.Voice, transform.position, 1f);
            if (listener && (listener.position - transform.position).sqrMagnitude < captionRange * captionRange)
                CaptionBus.Show("cap.voice", transform.position, CaptionStyle.Live);
        }
    }
}
