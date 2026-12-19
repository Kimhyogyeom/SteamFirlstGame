using System;
using UnityEngine;

namespace RecordedRoom
{
    /// <summary>녹음기에 담길 수 있는 소리 종류.</summary>
    public enum EchoSound
    {
        Footstep,
        HeavyStep,
        PlayerStep,
        Breath,
        Whisper,
        Knock,
        Rustle,
        Voice,
        NoteRed,
        NoteBlue,
        NoteYellow
    }

    public enum CaptionStyle { Tape, Live }

    /// <summary>"그것"이 듣는 소리. 반경 안에 있으면 그 위치로 다가온다.</summary>
    public static class NoiseBus
    {
        public static event Action<Vector3, float> Emitted;

        public static void Emit(Vector3 position, float radius) => Emitted?.Invoke(position, radius);
    }

    /// <summary>녹음기에 녹음되는 소리. 실시간으로는 거의 들리지 않는 기척도 여기로 흐른다.</summary>
    public static class EchoBus
    {
        public static event Action<EchoSound, Vector3, float> Emitted;

        public static void Emit(EchoSound sound, Vector3 position, float volume) => Emitted?.Invoke(sound, position, volume);
    }

    /// <summary>소리 자막. 소리를 못 듣는 환경에서도 방향과 종류를 알 수 있게 한다.</summary>
    public static class CaptionBus
    {
        public static event Action<string, Vector3, CaptionStyle> Shown;

        public static void Show(string key, Vector3 position, CaptionStyle style) => Shown?.Invoke(key, position, style);

        public static string KeyFor(EchoSound sound)
        {
            switch (sound)
            {
                case EchoSound.Footstep: return "cap.footstep";
                case EchoSound.HeavyStep: return "cap.heavystep";
                case EchoSound.PlayerStep: return "cap.playerstep";
                case EchoSound.Breath: return "cap.breath";
                case EchoSound.Whisper: return "cap.whisper";
                case EchoSound.Knock: return "cap.knock";
                case EchoSound.Voice: return "cap.voice";
                case EchoSound.NoteRed: return "cap.noteRed";
                case EchoSound.NoteBlue: return "cap.noteBlue";
                case EchoSound.NoteYellow: return "cap.noteYellow";
                default: return "cap.rustle";
            }
        }
    }

    public interface IInteractable
    {
        string Prompt { get; }
        void Interact();
    }
}
