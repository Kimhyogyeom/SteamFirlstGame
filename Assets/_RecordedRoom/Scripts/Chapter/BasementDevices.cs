using System;
using System.Collections.Generic;
using RecordedRoom.Audio;
using RecordedRoom.Player;
using UnityEngine;

namespace RecordedRoom.Chapter
{
    /// <summary>벽의 밸브. 네 번 돌려야 열리고, 돌릴 때마다 끼익 소리가 나서 뭉이가 듣는다.</summary>
    public class Valve : MonoBehaviour, IInteractable
    {
        [SerializeField] int turnsNeeded = 4;
        [SerializeField] float turnSeconds = 0.8f;
        [SerializeField] float noiseRadius = 11f;

        Transform wheel;
        Light glow;
        float angle, target;
        int turns;

        public bool Open => turns >= turnsNeeded;
        public event Action<Valve> Opened;

        public void Init(Transform wheelRoot, Light marker)
        {
            wheel = wheelRoot;
            glow = marker;
        }

        public string Prompt => Open || Turning ? null : "[E]";
        bool Turning => target - angle > 8f;

        public void Interact()
        {
            if (Open || Turning) return;
            turns++;
            target += 110f;
            Sfx.PlayAt("closet", transform.position, 1f, 22f);
            NoiseBus.Emit(transform.position, noiseRadius);
            CaptionBus.Show("cap.valve", transform.position, CaptionStyle.Live);
            if (!Open) return;
            glow.color = new Color(0.3f, 1f, 0.45f);
            Sfx.PlayAt("power_on", transform.position, 0.8f);
            Opened?.Invoke(this);
        }

        /// <summary>체크포인트: 소리 없이 열린 상태로.</summary>
        public void Restore()
        {
            turns = turnsNeeded;
            glow.color = new Color(0.3f, 1f, 0.45f);
        }

        void Update()
        {
            if (angle >= target) return;
            angle = Mathf.MoveTowards(angle, target, 110f / turnSeconds * Time.deltaTime);
            wheel.localRotation = Quaternion.Euler(0f, 0f, -angle);
        }
    }

    /// <summary>만지면 한 소절을 부르는 오리 인형. 녹음해서 셔터 앞에서 들려준다.</summary>
    public class SongToy : MonoBehaviour, IInteractable
    {
        public static readonly Color[] Colors = { new Color(1f, 0.16f, 0.12f), new Color(0.2f, 0.45f, 1f), new Color(1f, 0.82f, 0.15f) };
        static readonly EchoSound[] Sounds = { EchoSound.NoteRed, EchoSound.NoteBlue, EchoSound.NoteYellow };

        [SerializeField] float noiseRadius = 8f;

        Transform duck;
        Light glow;
        AudioSource source;
        Quaternion rest;
        float singUntil, baseGlow;

        public int Note { get; private set; }
        public static int NoteOf(EchoSound s) => Array.IndexOf(Sounds, s);

        public void Init(int note, Transform body, Light light)
        {
            Note = note;
            duck = body;
            glow = light;
            rest = duck.rotation;
            baseGlow = glow.intensity;
            source = Sfx.Source3D(gameObject, 18f);
        }

        bool Singing => Time.time < singUntil;
        public string Prompt => Singing ? null : "[E]";

        public void Interact()
        {
            if (Singing) return;
            var clip = ProcAudio.ForEcho(Sounds[Note]);
            singUntil = Time.time + clip.length;
            source.PlayOneShot(clip);
            EchoBus.Emit(Sounds[Note], transform.position, 1f);
            NoiseBus.Emit(transform.position, noiseRadius);
            CaptionBus.Show(CaptionBus.KeyFor(Sounds[Note]), transform.position, CaptionStyle.Live);
        }

        void Update()
        {
            glow.intensity = Singing ? baseGlow * (2f + Mathf.Sin(Time.time * 18f)) : baseGlow;
            duck.rotation = Singing ? rest * Quaternion.Euler(0f, Mathf.Sin(Time.time * 14f) * 14f, 0f) : rest;
        }
    }

    /// <summary>
    /// 노래 자물쇠. 왼쪽부터 색 등 순서대로 노래를 들려주면 열린다. 한 테이프에 다 담아도, 하나씩 들려줘도 된다.
    /// 전기가 들어오기 전에는 열린 밸브 수만큼 흰 등이 켜진다.
    /// </summary>
    public class SongLock : MonoBehaviour, IInteractable
    {
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        [SerializeField] float listenRange = 4.5f;

        readonly int[] order = { 0, 1, 2 };
        Renderer[] lamps;
        Light glow;
        Transform player;
        MaterialPropertyBlock block;
        int valvesOpen;
        float denyUntil;

        public bool Powered { get; private set; }
        public int Progress { get; private set; }
        public IReadOnlyList<int> Order => order;
        public event Action Solved;

        public void Init(Renderer[] lampRenderers, Light light)
        {
            lamps = lampRenderers;
            glow = light;
            for (int i = order.Length - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                (order[i], order[j]) = (order[j], order[i]);
            }
        }

        void Start()
        {
            block = new MaterialPropertyBlock();
            player = FindFirstObjectByType<FirstPersonController>().transform;
        }

        void OnEnable() => TapeRecorder.PlayedBack += OnPlayedBack;
        void OnDisable() => TapeRecorder.PlayedBack -= OnPlayedBack;

        public string Prompt => Progress >= order.Length ? null : Loc.T(Powered ? "voicelock.ready" : "voicelock.nopower");

        public void Interact()
        {
            Sfx.PlayAt(Powered ? "lock_deny" : "switch", transform.position, 0.6f);
            if (Powered) denyUntil = Time.time + 0.5f;
        }

        public void ShowValves(int count) => valvesOpen = count;
        public void PowerUp() => Powered = true;

        void OnPlayedBack(EchoSound sound, Vector3 original)
        {
            int note = SongToy.NoteOf(sound);
            if (note < 0 || !Powered || Progress >= order.Length) return;
            if ((player.position - transform.position).sqrMagnitude > listenRange * listenRange) return;
            if (note == order[Progress])
            {
                Progress++;
                Sfx.PlayAt("switch", transform.position);
                if (Progress < order.Length) return;
                Sfx.PlayAt("lock_open", transform.position);
                Solved?.Invoke();
                return;
            }
            Progress = note == order[0] ? 1 : 0;
            denyUntil = Time.time + 1f;
            Sfx.PlayAt("lock_deny", transform.position, 1f);
            NoiseBus.Emit(transform.position, 12f);
            CaptionBus.Show("cap.lockWrong", transform.position, CaptionStyle.Live);
        }

        void Update()
        {
            bool blink = Mathf.Repeat(Time.time, 1f) < 0.55f;
            for (int i = 0; i < lamps.Length; i++)
            {
                Color c;
                if (!Powered) c = i < valvesOpen ? new Color(0.8f, 0.9f, 1f) : Color.black;
                else if (Time.time < denyUntil) c = Mathf.Repeat(Time.time, 0.2f) < 0.1f ? Color.white : Color.black;
                else if (i < Progress) c = SongToy.Colors[order[i]] * 2.2f;
                else c = SongToy.Colors[order[i]] * (i == Progress && blink ? 1.4f : 0.28f);
                block.SetColor(BaseColorId, c);
                block.SetColor(EmissionId, c);
                lamps[i].SetPropertyBlock(block);
            }
            glow.enabled = Powered || valvesOpen > 0;
            if (Powered && Progress < order.Length) glow.color = SongToy.Colors[order[Progress]];
        }
    }

    /// <summary>승강기를 부르는 단추와, 멈춘 모터를 되살리는 레버.</summary>
    public class LiftPanel : MonoBehaviour, IInteractable
    {
        public enum Role { Call, Motor }

        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        Renderer lamp;
        MaterialPropertyBlock block;

        public Role Kind { get; private set; }
        public bool Ready { get; set; }
        public event Action Used;

        public void Init(Role role, Renderer indicator)
        {
            Kind = role;
            lamp = indicator;
            block = new MaterialPropertyBlock();
        }

        public string Prompt => Ready ? "[E]" : null;

        public void Interact()
        {
            if (!Ready) return;
            Ready = false;
            Sfx.PlayAt("switch", transform.position);
            Used?.Invoke();
        }

        void Update() => Paint(lamp, block, Ready ? (Mathf.Repeat(Time.time, 0.8f) < 0.45f ? new Color(1f, 0.5f, 0.1f) * 2f : new Color(0.25f, 0.1f, 0f)) : new Color(0.05f, 0.05f, 0.05f));

        public static void Paint(Renderer r, MaterialPropertyBlock b, Color c)
        {
            b.SetColor(BaseColorId, c);
            b.SetColor(EmissionId, c);
            r.SetPropertyBlock(b);
        }
    }
}
