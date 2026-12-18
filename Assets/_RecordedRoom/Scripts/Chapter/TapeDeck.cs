using System.Collections;
using System.Collections.Generic;
using RecordedRoom.Audio;
using RecordedRoom.Player;
using UnityEngine;

namespace RecordedRoom.Chapter
{
    /// <summary>
    /// 아무 스피커에나 내 테이프를 틀 수 있다. 큰 소리가 멀리 퍼져서 뭉이를 이곳으로 유인한다.
    /// </summary>
    public class TapeDeck : MonoBehaviour, IInteractable
    {
        [SerializeField] float lureRadius = 30f;
        [SerializeField] float minSeconds = 6f;

        readonly List<TapeRecorder.TapeEvent> tape = new List<TapeRecorder.TapeEvent>(128);
        TapeRecorder recorder;
        AudioSource source;
        bool playing;

        void Awake()
        {
            source = gameObject.AddComponent<AudioSource>();
            source.spatialBlend = 1f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.maxDistance = 25f;
            source.playOnAwake = false;
        }

        public string Prompt
        {
            get
            {
                if (!recorder) recorder = FindFirstObjectByType<TapeRecorder>();
                if (playing) return Loc.T("deck.playing");
                if (!recorder || !recorder.Owned) return null;
                return Loc.T(recorder.HasTape ? "deck.ready" : "deck.empty");
            }
        }

        public void Interact()
        {
            if (playing || !recorder || !recorder.Owned || !recorder.HasTape) return;
            StartCoroutine(Play());
        }

        IEnumerator Play()
        {
            playing = true;
            recorder.CopyTape(tape);
            float length = Mathf.Max(minSeconds, recorder.TapeLength);
            float start = Time.time, nextNoise = 0f;
            int index = 0;
            while (Time.time - start < length)
            {
                float t = Time.time - start;
                while (index < tape.Count && tape[index].Time <= t)
                    source.PlayOneShot(ProcAudio.ForEcho(tape[index++].Sound), 1f);
                if (t >= nextNoise)
                {
                    nextNoise = t + 1f;
                    NoiseBus.Emit(transform.position, lureRadius);
                    CaptionBus.Show("cap.speaker", transform.position, CaptionStyle.Live);
                    source.PlayOneShot(ProcAudio.Hiss, 0.4f);
                }
                yield return null;
            }
            playing = false;
        }
    }
}
