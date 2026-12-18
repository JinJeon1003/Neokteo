using System;
using UnityEngine;

namespace Neokteo.Game
{
    /// <summary>
    /// 소리 파일이 없을 때 쓰는 임시 효과음. 북·방울·목탁 느낌을 코드로 합성한다 (임시 그래픽과 같은 역할).
    /// 무늬가 매번 같도록 잡음도 고정 시드로 만든다.
    /// </summary>
    public static class SynthSounds
    {
        const int Rate = 44100;
        const float TwoPi = Mathf.PI * 2f;

        public static AudioClip Make(SoundId id)
        {
            switch (id)
            {
                case SoundId.Click: return Clip("click", 0.07f, 1, Click);
                case SoundId.NodeChoose: return Clip("node", 0.4f, 2, WoodBlock);
                case SoundId.CardPlay: return Clip("card", 0.2f, 3, PaperSwish);
                case SoundId.HanHit: return Clip("hanHit", 0.45f, 4, Drum);
                case SoundId.MatchHit: return Clip("matchHit", 0.9f, 5, DrumAndBell);
                case SoundId.PlayerHit: return Clip("playerHit", 0.45f, 6, Thud);
                case SoundId.Ward: return Clip("ward", 0.55f, 7, Shimmer);
                case SoundId.Enraged: return Clip("enraged", 0.9f, 8, Growl);
                case SoundId.Relic: return Clip("relic", 0.8f, 9, Chime);
                case SoundId.Coin: return Clip("coin", 0.4f, 10, Coin);
                case SoundId.Victory: return Clip("victory", 1.7f, 11, Release);
                case SoundId.Defeat: return Clip("defeat", 2.2f, 12, Gong);
                default: return null;
            }
        }

        // ---------------------------------------------------------------- 만들기

        /// <summary>합성 상태 (잡음·필터). 한 소리를 만드는 동안만 쓴다.</summary>
        sealed class Synth
        {
            readonly System.Random rng;
            public float Lp1, Lp2;   // 필터 상태
            public float Phase;      // 음높이가 바뀌는 소리의 위상
            public Synth(int seed) { rng = new System.Random(seed); }
            public float Noise() => (float)rng.NextDouble() * 2f - 1f;
        }

        static AudioClip Clip(string name, float seconds, int seed, Func<Synth, float, float> sample)
        {
            int n = Mathf.CeilToInt(seconds * Rate);
            var data = new float[n];
            var s = new Synth(seed);
            float peak = 0f;
            for (int i = 0; i < n; i++)
            {
                data[i] = sample(s, i / (float)Rate);
                peak = Mathf.Max(peak, Mathf.Abs(data[i]));
            }
            // 끝을 살짝 줄여 딸깍 소리를 막고, 크기를 맞춘다
            float norm = peak > 0.85f ? 0.85f / peak : 1f;
            int tail = Mathf.Min(n, Rate / 100);
            for (int i = 0; i < n; i++)
            {
                float g = norm;
                if (i > n - tail) g *= (n - i) / (float)tail;
                data[i] *= g;
            }
            var clip = AudioClip.Create("synth_" + name, n, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static float Env(float t, float attack, float decay)
        {
            if (t < 0f) return 0f;
            return t < attack ? t / attack : Mathf.Exp(-(t - attack) / decay);
        }

        static float Sin(float f, float t) => Mathf.Sin(TwoPi * f * t);

        /// <summary>방울·종: 비정수배 배음이 함께 울리다 높은 것부터 사라진다</summary>
        static float Bell(float t, float start, float f, float decay, float amp)
        {
            float u = t - start;
            if (u < 0f) return 0f;
            float a = Mathf.Min(1f, u / 0.002f);
            return amp * a * (Sin(f, u) * Mathf.Exp(-u / decay)
                              + 0.5f * Sin(f * 2.76f, u) * Mathf.Exp(-u / (decay * 0.45f))
                              + 0.25f * Sin(f * 5.4f, u) * Mathf.Exp(-u / (decay * 0.22f)));
        }

        /// <summary>한 극 저역 필터 (k가 작을수록 어둡다)</summary>
        static float Low(ref float state, float x, float k)
        {
            state += k * (x - state);
            return state;
        }

        // ---------------------------------------------------------------- 소리들

        static float Click(Synth s, float t)
        {
            return 0.5f * Sin(1250f, t) * Env(t, 0.001f, 0.012f) + 0.25f * Sin(2600f, t) * Env(t, 0.0005f, 0.006f);
        }

        static float WoodBlock(Synth s, float t)   // 목탁
        {
            float body = Sin(520f, t) * Env(t, 0.002f, 0.07f) + 0.4f * Sin(1380f, t) * Env(t, 0.001f, 0.025f);
            float knock = s.Noise() * Env(t, 0.0005f, 0.003f) * 0.5f;
            return 0.7f * body + knock;
        }

        static float PaperSwish(Synth s, float t)   // 종이(부적)가 휙
        {
            float n = s.Noise();
            float k = Mathf.Lerp(0.08f, 0.35f, Mathf.Clamp01(t / 0.12f));   // 점점 밝아진다
            float lp = Low(ref s.Lp1, n, k);
            float band = lp - Low(ref s.Lp2, lp, 0.03f);
            return band * Env(t, 0.05f, 0.045f) * 1.6f;
        }

        static float Drum(Synth s, float t)   // 북: 음높이가 툭 떨어지는 낮은 울림
        {
            float f = 58f + 75f * Mathf.Exp(-t / 0.035f);
            s.Phase += TwoPi * f / Rate;
            float body = Mathf.Sin(s.Phase) * Env(t, 0.002f, 0.13f);
            float skin = Low(ref s.Lp1, s.Noise(), 0.25f) * Env(t, 0.0005f, 0.015f) * 0.8f;
            return body + skin;
        }

        static float DrumAndBell(Synth s, float t)   // 마음이 닿았다: 북 + 방울
        {
            return Drum(s, t) * 0.8f + Bell(t, 0.01f, 1046f, 0.45f, 0.35f) + Bell(t, 0.07f, 1568f, 0.35f, 0.2f);
        }

        static float Thud(Synth s, float t)   // 달래가 맞음: 둔하고 거친 소리
        {
            float f = 42f + 45f * Mathf.Exp(-t / 0.05f);
            s.Phase += TwoPi * f / Rate;
            float body = (float)Math.Tanh(3f * Mathf.Sin(s.Phase)) * Env(t, 0.002f, 0.12f) * 0.7f;
            float crack = Low(ref s.Lp1, s.Noise(), 0.12f) * Env(t, 0.001f, 0.06f) * 1.4f;
            return body + crack;
        }

        static float Shimmer(Synth s, float t)   // 방어: 맑게 감싸는 소리
        {
            float trem = 1f + 0.25f * Sin(17f, t);
            float tone = Sin(660f, t) + 0.6f * Sin(991f, t) + 0.35f * Sin(1322f, t);
            return 0.3f * tone * trem * Env(t, 0.035f, 0.17f);
        }

        static float Growl(Synth s, float t)   // 폭주: 낮게 으르렁거리며 차오른다
        {
            float saw1 = 2f * ((55f * t) % 1f) - 1f;
            float saw2 = 2f * ((58.3f * t) % 1f) - 1f;
            float raw = (saw1 + saw2) * 0.5f + s.Noise() * 0.15f;
            float lp = Low(ref s.Lp1, raw, 0.05f + 0.08f * Mathf.Clamp01(t / 0.4f));
            float amp = t < 0.3f ? t / 0.3f : Mathf.Exp(-(t - 0.3f) / 0.28f);
            return (float)Math.Tanh(lp * 3f) * amp * 0.8f;
        }

        static float Chime(Synth s, float t)   // 유물: 두 음 방울
        {
            return Bell(t, 0f, 1568f, 0.3f, 0.35f) + Bell(t, 0.09f, 2093f, 0.32f, 0.3f);
        }

        static float Coin(Synth s, float t)   // 엽전: 쇠붙이가 짤랑
        {
            float a = Sin(2637f, t) * Env(t, 0.001f, 0.06f) + 0.5f * Sin(3955f, t) * Env(t, 0.001f, 0.04f);
            float u = t - 0.075f;
            float b = Sin(3520f, u) * Env(u, 0.001f, 0.1f) + 0.5f * Sin(5280f, u) * Env(u, 0.001f, 0.06f);
            return 0.35f * a + 0.35f * b;
        }

        static float Release(Synth s, float t)   // 한이 풀렸다: 오음 방울이 차례로 올라간다
        {
            float[] notes = { 523f, 587f, 659f, 784f, 1046f };
            float v = 0f;
            for (int i = 0; i < notes.Length; i++) v += Bell(t, i * 0.11f, notes[i], 0.55f, 0.22f);
            float pad = (Sin(261.6f, t) + 0.5f * Sin(392f, t)) * Env(t, 0.3f, 0.6f) * 0.12f;
            return v + pad;
        }

        static float Gong(Synth s, float t)   // 정신을 잃었다: 낮게 울리는 징
        {
            float v = Sin(98f, t) + 0.8f * Sin(98.7f, t) + 0.5f * Sin(145f, t) * Mathf.Exp(-t / 0.6f) + 0.3f * Sin(206f, t) * Mathf.Exp(-t / 0.35f);
            float hit = Low(ref s.Lp1, s.Noise(), 0.05f) * Env(t, 0.002f, 0.08f);
            return (v * 0.35f * Env(t, 0.01f, 0.8f)) + hit;
        }
    }
}
