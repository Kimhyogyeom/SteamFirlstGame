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
        Rustle
    }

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

    public interface IInteractable
    {
        string Prompt { get; }
        void Interact();
    }
}
