using UnityEngine;
using UnityEngine.UI;

namespace Neokteo.Game.UI
{
    /// <summary>
    /// 정신력이 낮을 때 화면 가장자리가 붉게 맥박 친다 (심장 박동처럼 두 번씩).
    /// 낮을수록 진하고 빠르다. 값이 바뀌면 부드럽게 따라가므로 다시 그려도 끊기지 않는다.
    /// </summary>
    public sealed class DangerVignette : MonoBehaviour
    {
        const float MaxAlpha = 0.8f;
        const float SlowPeriod = 2.4f;   // 위기 기준 근처의 맥박 간격 (초)
        const float FastPeriod = 1.3f;   // 거의 바닥났을 때의 맥박 간격 (초)

        [SerializeField] Image img;   // 네 변 쪽으로 진해지는 테두리 그림
        float target, level, phase;

        /// <summary>지금 정신력으로 진하기를 정한다.</summary>
        /// <param name="lowPercent">위기 기준 (RuleSet.LowSanityPercent). 이 % 이하이면 켜진다</param>
        public void SetSanity(int sanity, int max, int lowPercent)
        {
            float r = max > 0 ? (float)sanity / max : 1f;
            float start = lowPercent / 100f;
            target = start > 0f && r <= start ? 0.45f + 0.55f * (1f - r / start) : 0f;
        }

        /// <summary>끈다 (시작 화면·런 끝).</summary>
        public void Clear()
        {
            target = 0f;
        }

        void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            level = Mathf.Lerp(level, target, 1f - Mathf.Exp(-4f * dt));
            if (level < 0.005f)
            {
                img.enabled = false;
                return;
            }

            // 느린 맥박: 정신력이 낮을수록 간격이 줄어든다 (위기 기준에서 SlowPeriod초 → 0에 가까우면 FastPeriod초)
            float period = Mathf.Lerp(SlowPeriod, FastPeriod, (level - 0.45f) / 0.55f);
            phase += dt / period;   // 간격이 바뀌어도 박자가 튀지 않게 위상을 쌓는다
            phase -= Mathf.Floor(phase);
            float t = phase * period;
            float beat = Mathf.Max(Pulse(t), 0.6f * Pulse(t - 0.35f));   // 두근-두근, 그 사이는 완전히 사라진다

            img.enabled = beat > 0.002f;
            img.color = Pal.A(Pal.Danger, MaxAlpha * level * beat);
        }

        /// <summary>박동 하나: 0.1초에 부드럽게 차오르고 0.5초쯤에 걸쳐 사그라든다 (0~1)</summary>
        static float Pulse(float t)
        {
            if (t <= 0f) return 0f;
            if (t < 0.1f) return Mathf.SmoothStep(0f, 1f, t / 0.1f);
            return Mathf.Exp(-(t - 0.1f) * 6f);
        }
    }
}
