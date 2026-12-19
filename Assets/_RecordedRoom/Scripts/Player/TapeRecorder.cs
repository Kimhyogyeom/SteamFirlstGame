using System;
using System.Collections.Generic;
using RecordedRoom.Audio;
using RecordedRoom.Gameplay;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RecordedRoom.Player
{
    /// <summary>
    /// 핵심 장치. 녹음(R)하는 동안 주변 기척을 위치와 함께 기록하고,
    /// 재생(Q)하면 그 소리를 원래 있던 자리에서 다시 들려준다. 재생 소리는 "그것"도 듣는다.
    /// </summary>
    [RequireComponent(typeof(FirstPersonController), typeof(EchoVisualizer))]
    public class TapeRecorder : MonoBehaviour
    {
        public enum Mode { Idle, Recording, Playing }

        public struct TapeEvent
        {
            public EchoSound Sound;
            public Vector3 Position;
            public float Time;
            public float Volume;
        }

        [SerializeField] float maxRecordSeconds = 30f;
        [Tooltip("이 거리 안의 소리만 녹음된다 (m)")]
        [SerializeField] float micRange = 14f;
        [Tooltip("사람 목소리(암호)는 이 거리 안에서만 또렷하게 녹음된다")]
        [SerializeField] float voiceMicRange = 6f;
        [Tooltip("재생 중 그것이 듣는 반경 (m)")]
        [SerializeField] float playbackNoiseRadius = 5f;
        [SerializeField] float playbackNoiseInterval = 1f;
        [SerializeField] int voiceCount = 16;
        [SerializeField] float hissVolume = 0.16f;
        [SerializeField] float tapeCutoffHz = 3200f;

        readonly List<TapeEvent> tape = new List<TapeEvent>(256);
        FirstPersonController controller;
        EchoVisualizer visualizer;
        AudioSource[] voices;
        AudioSource hiss;
        AudioSource ui;
        Transform voiceRoot;
        Mode mode;
        float modeStart;
        float tapeLength;
        int playIndex;
        int nextVoice;
        float noiseTimer;

        public Mode CurrentMode => mode;
        public float Elapsed => mode == Mode.Idle ? 0f : Time.time - modeStart;
        public float TapeLength => tapeLength;
        public float MaxRecordSeconds => maxRecordSeconds;
        public bool HasTape => tapeLength > 0.01f;

        /// <summary>챕터에서 녹음기를 줍기 전에는 false.</summary>
        public bool Owned { get; set; } = true;

        /// <summary>테이프의 소리 하나가 재생될 때 (소리 종류, 원래 위치).</summary>
        public static event Action<EchoSound, Vector3> PlayedBack;

        /// <summary>암호 같은 사람 목소리가 녹음됐을 때.</summary>
        public static event Action VoiceCaptured;

        public void CopyTape(List<TapeEvent> into)
        {
            into.Clear();
            into.AddRange(tape);
        }

        /// <summary>내가 하지 않은 녹음을 넣어 둔다.</summary>
        public void Plant(List<TapeEvent> events, float seconds)
        {
            StopAll();
            tape.Clear();
            tape.AddRange(events);
            tapeLength = Mathf.Min(seconds, maxRecordSeconds);
        }

        void Awake()
        {
            controller = GetComponent<FirstPersonController>();
            visualizer = GetComponent<EchoVisualizer>();

            // 재생 소리는 녹음된 월드 위치에서 나야 하므로 플레이어를 따라다니지 않는 별도 오브젝트에 둔다
            voiceRoot = new GameObject("TapeVoices").transform;
            voices = new AudioSource[voiceCount];
            for (int i = 0; i < voiceCount; i++)
            {
                var go = new GameObject("Voice");
                go.transform.SetParent(voiceRoot, false);
                var src = go.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.spatialBlend = 1f;
                src.rolloffMode = AudioRolloffMode.Linear;
                src.minDistance = 0.8f;
                src.maxDistance = 16f;
                src.dopplerLevel = 0f;
                go.AddComponent<AudioLowPassFilter>().cutoffFrequency = tapeCutoffHz;
                go.AddComponent<AudioDistortionFilter>().distortionLevel = 0.35f;
                voices[i] = src;
            }

            hiss = gameObject.AddComponent<AudioSource>();
            hiss.clip = ProcAudio.Hiss;
            hiss.loop = true;
            hiss.playOnAwake = false;
            hiss.spatialBlend = 0f;
            hiss.volume = hissVolume;

            ui = gameObject.AddComponent<AudioSource>();
            ui.playOnAwake = false;
            ui.spatialBlend = 0f;
        }

        void OnEnable() => EchoBus.Emitted += OnEcho;
        void OnDisable() => EchoBus.Emitted -= OnEcho;

        void OnDestroy()
        {
            if (voiceRoot) Destroy(voiceRoot.gameObject);
        }

        void Update()
        {
            if (!Owned) return;
            var kb = Keyboard.current;
            if (kb != null && controller.InputEnabled)
            {
                if (kb.rKey.wasPressedThisFrame)
                {
                    if (mode == Mode.Recording) StopRecording();
                    else StartRecording();
                }
                else if (kb.qKey.wasPressedThisFrame)
                {
                    if (mode == Mode.Playing) StopPlayback();
                    else StartPlayback();
                }
            }

            if (mode == Mode.Recording && Elapsed >= maxRecordSeconds) StopRecording();
            else if (mode == Mode.Playing) TickPlayback();
        }

        public void StopAll()
        {
            StopRecording();
            StopPlayback();
        }

        static AudioClip Button(string name)
        {
            var clip = Sfx.Get(name);
            return clip ? clip : ProcAudio.Click;
        }

        void StartRecording()
        {
            StopPlayback();
            tape.Clear();
            tapeLength = 0f;
            mode = Mode.Recording;
            modeStart = Time.time;
            ui.PlayOneShot(Button("rec_on"), 0.7f);
        }

        void StopRecording()
        {
            if (mode != Mode.Recording) return;
            tapeLength = Elapsed;
            mode = Mode.Idle;
            ui.PlayOneShot(Button("rec_off"), 0.7f);
        }

        void StartPlayback()
        {
            if (mode == Mode.Recording) StopRecording();
            if (!HasTape) return;
            mode = Mode.Playing;
            modeStart = Time.time;
            playIndex = 0;
            noiseTimer = 0f;
            visualizer.ResetTrail();
            hiss.Play();
            ui.PlayOneShot(Button("rec_on"), 0.7f);
        }

        void StopPlayback()
        {
            if (mode != Mode.Playing) return;
            mode = Mode.Idle;
            hiss.Stop();
            foreach (var v in voices) v.Stop();
            ui.PlayOneShot(Button("rec_off"), 0.7f);
        }

        void TickPlayback()
        {
            float t = Elapsed;
            while (playIndex < tape.Count && tape[playIndex].Time <= t) PlayVoice(tape[playIndex++]);

            noiseTimer -= Time.deltaTime;
            if (noiseTimer <= 0f)
            {
                noiseTimer = playbackNoiseInterval;
                NoiseBus.Emit(transform.position, playbackNoiseRadius);
            }

            if (t >= tapeLength) StopPlayback();
        }

        void PlayVoice(TapeEvent e)
        {
            var v = voices[nextVoice];
            nextVoice = (nextVoice + 1) % voices.Length;
            v.transform.position = e.Position;
            v.clip = ProcAudio.ForEcho(e.Sound);
            v.volume = e.Volume;
            v.pitch = UnityEngine.Random.Range(0.94f, 1f);
            v.Play();

            visualizer.Show(e.Sound, e.Position);
            PlayedBack?.Invoke(e.Sound, e.Position);
            // 내 발소리 자막은 너무 잦아서 생략 (화면 파동으로만 표시)
            if (e.Sound != EchoSound.PlayerStep) CaptionBus.Show(CaptionBus.KeyFor(e.Sound), e.Position, CaptionStyle.Tape);
        }

        void OnEcho(EchoSound sound, Vector3 position, float volume)
        {
            if (mode != Mode.Recording) return;
            float d2 = (position - transform.position).sqrMagnitude;
            if (d2 > micRange * micRange) return;
            if (sound == EchoSound.Voice)
            {
                if (d2 > voiceMicRange * voiceMicRange) return;
                VoiceCaptured?.Invoke();
            }
            tape.Add(new TapeEvent { Sound = sound, Position = position, Time = Time.time - modeStart, Volume = volume });
        }
    }
}
