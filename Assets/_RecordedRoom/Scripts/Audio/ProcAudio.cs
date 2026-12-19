using UnityEngine;

namespace RecordedRoom.Audio
{
    /// <summary>
    /// 효과음 이름표. 실제 녹음(Sfx)이 있으면 그것을 쓰고, 없을 때만 코드로 만든 소리로 대신한다.
    /// </summary>
    public static class ProcAudio
    {
        const int Rate = 44100;

        static AudioClip footstep, heavyStep, playerStep, breath, whisper, knock, rustle, hiss, heartbeat, sting, click, roomTone, screech, chase, pant, jingle;

        public static AudioClip Footstep { get { var real = Sfx.Get("monster_step"); if (real) return real; if (!footstep) footstep = MakeStep("Footstep", 11, 900f, 70f, 0.7f); return footstep; } }
        public static AudioClip HeavyStep { get { var real = Sfx.Get("monster_run"); if (real) return real; if (!heavyStep) heavyStep = MakeStep("HeavyStep", 12, 500f, 52f, 1f); return heavyStep; } }
        public static AudioClip PlayerStep { get { var real = Sfx.Get("step_hard"); if (real) return real; if (!playerStep) playerStep = MakeStep("PlayerStep", 13, 1400f, 90f, 0.6f); return playerStep; } }
        static AudioClip[] playerSteps;
        static int lastPlayerStep = -1;

        /// <summary>가까이서 이어지는 숨소리 (반복 재생용).</summary>
        public static AudioClip BreathLoop { get { var real = Sfx.Get("monster_breath_loop"); return real ? real : Breath; } }

        /// <summary>조금씩 다른 발소리 중 하나. 같은 소리가 연달아 나오지 않는다.</summary>
        public static AudioClip NextPlayerStep(string surface)
        {
            var real = Sfx.Get(surface);
            if (real) return real;
            if (playerSteps == null || !playerSteps[0])
            {
                playerSteps = new AudioClip[5];
                for (int i = 0; i < playerSteps.Length; i++)
                    playerSteps[i] = MakeStep("PlayerStep" + i, 200 + i, 1100f + i * 130f, 78f + i * 5f, 0.6f);
            }
            lastPlayerStep = (Mathf.Max(lastPlayerStep, 0) + Random.Range(1, playerSteps.Length)) % playerSteps.Length;
            return playerSteps[lastPlayerStep];
        }

        public static AudioClip Breath { get { var real = Sfx.Get("monster_breath"); if (real) return real; if (!breath) breath = MakeBreath(); return breath; } }
        public static AudioClip Whisper { get { var real = Sfx.Get("humming"); if (real) return real; if (!whisper) whisper = MakeWhisper(); return whisper; } }
        public static AudioClip Knock { get { var real = Sfx.Get("knock"); if (real) return real; if (!knock) knock = MakeKnock(); return knock; } }
        public static AudioClip Rustle { get { var real = Sfx.Get("cloth"); if (real) return real; if (!rustle) rustle = MakeRustle(); return rustle; } }
        public static AudioClip Hiss { get { var real = Sfx.Get("tape_hiss"); if (real) return real; if (!hiss) hiss = MakeHiss(); return hiss; } }
        public static AudioClip Heartbeat { get { var real = Sfx.Get("heartbeat"); if (real) return real; if (!heartbeat) heartbeat = MakeHeartbeat(); return heartbeat; } }
        public static AudioClip Sting { get { var real = Sfx.Get("sting"); if (real) return real; if (!sting) sting = MakeSting(); return sting; } }
        public static AudioClip Click { get { var real = Sfx.Get("switch"); if (real) return real; if (!click) click = MakeClick(); return click; } }
        public static AudioClip RoomTone { get { var real = Sfx.Get("room_tone"); if (real) return real; if (!roomTone) roomTone = MakeRoomTone(); return roomTone; } }
        public static AudioClip Screech { get { var real = Sfx.Get("screech"); if (real) return real; if (!screech) screech = MakeScreech(); return screech; } }
        public static AudioClip ChaseLoop { get { var real = Sfx.Get("chase"); if (real) return real; if (!chase) chase = MakeChaseLoop(); return chase; } }
        public static AudioClip Pant { get { var real = Sfx.Get("pant"); if (real) return real; if (!pant) pant = MakePant(); return pant; } }
        public static AudioClip Jingle { get { var real = Sfx.Get("jingle"); if (real) return real; if (!jingle) jingle = MakeJingle(); return jingle; } }

        public static AudioClip ForEcho(EchoSound sound)
        {
            switch (sound)
            {
                case EchoSound.Footstep: return Footstep;
                case EchoSound.HeavyStep: return HeavyStep;
                case EchoSound.PlayerStep: return PlayerStep;
                case EchoSound.Breath: return Breath;
                case EchoSound.Whisper: return Whisper;
                case EchoSound.Knock: return Knock;
                case EchoSound.Voice: return Jingle;
                case EchoSound.NoteRed: return noteRed ? noteRed : noteRed = MakeTune("NoteRed", new[] { 392f, 329.63f, 261.63f });
                case EchoSound.NoteBlue: return noteBlue ? noteBlue : noteBlue = MakeTune("NoteBlue", new[] { 659.25f, 783.99f, 659.25f });
                case EchoSound.NoteYellow: return noteYellow ? noteYellow : noteYellow = MakeTune("NoteYellow", new[] { 880f, 1046.5f, 1318.5f });
                default: return Rustle;
            }
        }

        static AudioClip MakeStep(string name, int seed, float cutoff, float thumpHz, float peak)
        {
            int n = Samples(0.25f);
            var noise = LowPass(Noise(n, seed), cutoff);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate;
                float env = Mathf.Min(1f, t / 0.004f) * Mathf.Exp(-t * 28f);
                float thump = Mathf.Sin(2f * Mathf.PI * thumpHz * t) * Mathf.Exp(-t * 35f);
                d[i] = noise[i] * env * 3f + thump * 0.8f;
            }
            Normalize(d, peak);
            return Make(name, d);
        }

        static AudioClip MakeBreath()
        {
            const float inhale = 0.9f, gap = 0.1f, exhale = 1.1f;
            int n = Samples(inhale + gap + exhale + 0.1f);
            var d = BandPass(Noise(n, 21), 250f, 1800f);
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate;
                float env = 0f;
                if (t < inhale) env = Mathf.Sin(Mathf.PI * t / inhale) * 0.6f;
                else if (t > inhale + gap && t < inhale + gap + exhale) env = Mathf.Sin(Mathf.PI * (t - inhale - gap) / exhale);
                d[i] *= env;
            }
            Normalize(d, 0.8f);
            return Make("Breath", d);
        }

        static AudioClip MakeWhisper()
        {
            const float dur = 1.6f;
            int n = Samples(dur);
            var d = BandPass(Noise(n, 31), 1200f, 4500f);
            var r = new System.Random(32);
            float phase = 0f, rate = 4f;
            int nextChange = 0;
            for (int i = 0; i < n; i++)
            {
                // 음절처럼 들리도록 진폭 리듬을 불규칙하게 바꾼다
                if (i >= nextChange)
                {
                    rate = 3.5f + (float)r.NextDouble() * 4f;
                    nextChange = i + Samples(0.12f + (float)r.NextDouble() * 0.2f);
                }
                phase += rate / Rate;
                float t = (float)i / Rate;
                float syllable = Mathf.Pow(Mathf.Abs(Mathf.Sin(Mathf.PI * phase)), 2f);
                d[i] *= syllable * Mathf.Sin(Mathf.PI * t / dur);
            }
            Normalize(d, 0.7f);
            return Make("Whisper", d);
        }

        static AudioClip MakeKnock()
        {
            int n = Samples(0.9f);
            var d = new float[n];
            var noise = Noise(n, 41);
            float[] starts = { 0f, 0.22f, 0.44f };
            int len = Samples(0.15f);
            foreach (float s in starts)
            {
                int o = Samples(s);
                for (int j = 0; j < len && o + j < n; j++)
                {
                    float t = (float)j / Rate;
                    d[o + j] += Mathf.Sin(2f * Mathf.PI * 140f * t) * Mathf.Exp(-t * 40f) + noise[j] * Mathf.Exp(-t * 90f) * 0.5f;
                }
            }
            Normalize(d, 0.9f);
            return Make("Knock", d);
        }

        static AudioClip MakeRustle()
        {
            const float dur = 0.5f;
            int n = Samples(dur);
            var d = HighPass(Noise(n, 51), 2000f);
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate;
                d[i] *= Mathf.Sin(Mathf.PI * t / dur) * (0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * 13f * t));
            }
            Normalize(d, 0.6f);
            return Make("Rustle", d);
        }

        static AudioClip MakeHiss()
        {
            int n = Samples(2.2f);
            var d = HighPass(Noise(n, 61), 3000f);
            var r = new System.Random(62);
            for (int i = 0; i < n; i++)
            {
                d[i] *= 0.35f;
                // 테이프 잡음의 '틱' 소리
                if (r.NextDouble() < 0.0003)
                {
                    float sign = r.NextDouble() < 0.5 ? -1f : 1f;
                    for (int k = 0; k < 40 && i + k < n; k++) d[i + k] += sign * 0.6f * Mathf.Exp(-k * 0.15f);
                }
            }
            return Make("Hiss", MakeLoop(d, Samples(0.2f)));
        }

        static AudioClip MakeHeartbeat()
        {
            int n = Samples(0.9f);
            var d = new float[n];
            AddThump(d, 0f, 1f);
            AddThump(d, 0.27f, 0.7f);
            Normalize(d, 0.9f);
            return Make("Heartbeat", d);
        }

        static void AddThump(float[] d, float start, float amp)
        {
            int o = Samples(start);
            for (int j = 0; o + j < d.Length; j++)
            {
                float t = (float)j / Rate;
                d[o + j] += Mathf.Sin(2f * Mathf.PI * 48f * t) * Mathf.Exp(-t * 16f) * amp;
            }
        }

        static AudioClip MakeSting()
        {
            int n = Samples(2.5f);
            var noise = BandPass(Noise(n, 71), 300f, 3000f);
            float[] freqs = { 196f, 207.65f, 277.18f, 415.3f };
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate;
                float env = Mathf.Min(1f, t / 0.01f) * Mathf.Exp(-t * 1.2f);
                float bend = 1f - 0.08f * t;
                float v = 0f;
                foreach (float f in freqs) v += Mathf.Sin(2f * Mathf.PI * f * bend * t);
                d[i] = (v * 0.25f + noise[i] * 2f) * env;
            }
            Normalize(d, 0.95f);
            return Make("Sting", d);
        }

        static AudioClip MakeClick()
        {
            int n = Samples(0.06f);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate;
                d[i] = Mathf.Sign(Mathf.Sin(2f * Mathf.PI * 1800f * t)) * Mathf.Exp(-t * 80f) * 0.4f;
            }
            return Make("Click", d);
        }

        static AudioClip MakeRoomTone()
        {
            int n = Samples(6f);
            var d = LowPass(Noise(n, 81), 90f);
            Normalize(d, 0.5f);
            for (int i = 0; i < n; i++) d[i] += Mathf.Sin(2f * Mathf.PI * 50f * i / Rate) * 0.04f;
            return Make("RoomTone", MakeLoop(d, Samples(0.5f)));
        }

        // 쇳소리 섞인 비명: 톱니파 여러 개가 흔들리며 내려가고, 찢어지는 잡음이 덮는다
        static AudioClip MakeScreech()
        {
            const float dur = 1.5f;
            int n = Samples(dur);
            var noise = BandPass(Noise(n, 101), 1500f, 6000f);
            float[] baseHz = { 620f, 655f, 910f };
            var phase = new float[baseHz.Length];
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate;
                float env = Mathf.Min(1f, t / 0.03f) * Mathf.Exp(-t * 1.6f);
                float wobble = 1f + Mathf.Sin(2f * Mathf.PI * 7f * t) * 0.06f - t * 0.25f;
                float v = 0f;
                for (int k = 0; k < baseHz.Length; k++)
                {
                    phase[k] += baseHz[k] * wobble / Rate;
                    v += (phase[k] % 1f) * 2f - 1f;
                }
                float x = (v * 0.3f + noise[i] * 3f) * env * 2.5f;
                d[i] = (float)System.Math.Tanh(x);
            }
            Normalize(d, 0.95f);
            return Make("Screech", d);
        }

        // 추격 음악: 낮은 심장 같은 박동 + 불협화음 현의 떨림
        static AudioClip MakeChaseLoop()
        {
            int n = Samples(4.2f);
            var rumble = LowPass(Noise(n, 111), 70f);
            Normalize(rumble, 0.5f);
            float[] strings = { 233.08f, 246.94f, 349.23f, 369.99f };
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate;
                float beat = t % 0.6f;
                float pulse = Mathf.Sin(2f * Mathf.PI * 48f * beat) * Mathf.Exp(-beat * 9f);
                float trem = 0.55f + 0.45f * Mathf.Sin(2f * Mathf.PI * 9f * t);
                float s = 0f;
                foreach (float f in strings) s += Mathf.Sin(2f * Mathf.PI * f * t + Mathf.Sin(2f * Mathf.PI * 5f * t) * 0.6f);
                d[i] = pulse * 0.8f + s * 0.09f * trem + rumble[i];
            }
            Normalize(d, 0.85f);
            return Make("ChaseLoop", MakeLoop(d, Samples(0.6f)));
        }

        // 숨이 찰 때 헐떡임 (짧은 들숨·날숨 반복)
        static AudioClip MakePant()
        {
            const float dur = 1.6f;
            int n = Samples(dur);
            var d = BandPass(Noise(n, 121), 400f, 2600f);
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate;
                float cycle = t % 0.4f;
                float env = Mathf.Sin(Mathf.PI * Mathf.Clamp01(cycle / 0.3f)) * (cycle < 0.3f ? 1f : 0f);
                d[i] *= env * (Mathf.Floor(t / 0.4f) % 2 == 0 ? 0.7f : 1f);
            }
            Normalize(d, 0.7f);
            return Make("Pant", d);
        }

        // 어린이 프로그램 주제가 한 소절: 살짝 음이 어긋난 오르골 소리
        static AudioClip noteRed, noteBlue, noteYellow;

        static AudioClip MakeJingle() => MakeTune("Jingle", new[] { 523.25f, 659.25f, 783.99f, 659.25f, 698.46f, 587.33f, 523.25f });

        // 태엽 장난감 같은 종소리 가락
        static AudioClip MakeTune(string name, float[] notes)
        {
            const float noteLen = 0.32f;
            int n = Samples(notes.Length * noteLen + 0.6f);
            var d = new float[n];
            for (int k = 0; k < notes.Length; k++)
            {
                int o = Samples(k * noteLen);
                float f = notes[k] * (1f + (k % 2 == 0 ? -0.012f : 0.009f));
                for (int j = 0; o + j < n && j < Samples(0.9f); j++)
                {
                    float t = (float)j / Rate;
                    float env = Mathf.Exp(-t * 4.5f) * Mathf.Min(1f, t / 0.004f);
                    d[o + j] += (Mathf.Sin(2f * Mathf.PI * f * t) + 0.35f * Mathf.Sin(2f * Mathf.PI * f * 2.01f * t)) * env;
                }
            }
            Normalize(d, 0.75f);
            return Make(name, d);
        }

        static int Samples(float seconds) => (int)(Rate * seconds);

        static float[] Noise(int n, int seed)
        {
            var r = new System.Random(seed);
            var d = new float[n];
            for (int i = 0; i < n; i++) d[i] = (float)(r.NextDouble() * 2.0 - 1.0);
            return d;
        }

        static float[] LowPass(float[] x, float hz)
        {
            float a = 1f - Mathf.Exp(-2f * Mathf.PI * hz / Rate);
            var y = new float[x.Length];
            float s = 0f;
            for (int i = 0; i < x.Length; i++) { s += a * (x[i] - s); y[i] = s; }
            return y;
        }

        static float[] HighPass(float[] x, float hz)
        {
            var low = LowPass(x, hz);
            for (int i = 0; i < x.Length; i++) low[i] = x[i] - low[i];
            return low;
        }

        static float[] BandPass(float[] x, float lowHz, float highHz)
        {
            var hi = LowPass(x, highHz);
            var lo = LowPass(x, lowHz);
            for (int i = 0; i < x.Length; i++) hi[i] -= lo[i];
            return hi;
        }

        // 끝부분을 앞부분에 겹쳐 이음매 없이 반복되게 만든다
        static float[] MakeLoop(float[] x, int fade)
        {
            int n = x.Length - fade;
            var y = new float[n];
            for (int i = 0; i < n; i++) y[i] = x[i];
            for (int i = 0; i < fade; i++)
            {
                float a = (float)i / fade;
                y[i] = x[i] * a + x[n + i] * (1f - a);
            }
            return y;
        }

        static void Normalize(float[] d, float peak)
        {
            float max = 0.0001f;
            for (int i = 0; i < d.Length; i++) max = Mathf.Max(max, Mathf.Abs(d[i]));
            float k = peak / max;
            for (int i = 0; i < d.Length; i++) d[i] *= k;
        }

        static AudioClip Make(string name, float[] d)
        {
            var clip = AudioClip.Create(name, d.Length, 1, Rate, false);
            clip.SetData(d, 0);
            return clip;
        }
    }
}
