using System.Collections.Generic;
using UnityEngine;

namespace RecordedRoom.Audio
{
    /// <summary>
    /// 실제 효과음 창고. Audio/Resources/Sfx/이름/ 안의 소리 중 하나를 돌려준다 (직전 것과 겹치지 않게).
    /// 소리는 Tools/build_sfx.py 로 만든다.
    /// </summary>
    public static class Sfx
    {
        class Bank
        {
            public AudioClip[] Clips;
            public int Last = -1;
        }

        static readonly Dictionary<string, Bank> Banks = new Dictionary<string, Bank>();

        /// <summary>없으면 null.</summary>
        public static AudioClip Get(string name)
        {
            if (!Banks.TryGetValue(name, out var bank) || (bank.Clips.Length > 0 && !bank.Clips[0]))
            {
                bank = new Bank { Clips = Resources.LoadAll<AudioClip>("Sfx/" + name) };
                Banks[name] = bank;
            }
            int n = bank.Clips.Length;
            if (n == 0) return null;
            bank.Last = n == 1 ? 0 : (Mathf.Max(bank.Last, 0) + Random.Range(1, n)) % n;
            return bank.Clips[bank.Last];
        }

        /// <summary>한 자리에서 한 번 울리는 3D 소리.</summary>
        public static void PlayAt(string name, Vector3 position, float volume = 1f, float maxDistance = 20f)
        {
            var clip = Get(name);
            if (!clip) return;
            var go = new GameObject("Sfx_" + name);
            go.transform.position = position;
            var src = Source3D(go, maxDistance);
            src.clip = clip;
            src.volume = volume;
            src.Play();
            Object.Destroy(go, clip.length + 0.2f);
        }

        public static AudioSource Source3D(GameObject go, float maxDistance, float minDistance = 1f)
        {
            var src = go.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.spatialBlend = 1f;
            src.rolloffMode = AudioRolloffMode.Linear;
            src.minDistance = minDistance;
            src.maxDistance = maxDistance;
            src.dopplerLevel = 0f;
            return src;
        }
    }
}
