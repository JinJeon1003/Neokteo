using UnityEngine;
using UnityEngine.UI;

namespace Neokteo.Game.UI
{
    /// <summary>
    /// 넋의 일렁임: 뒤에서 숨쉬는 감정 색 기운, 둘레를 맴돌며 떠오르는 넋불, 천천히 떠오르내리는 몸.
    /// 피격·돌진 연출은 바깥 RectTransform(root)을 움직이므로, 여기서는 안쪽(body)과 장식만 움직인다.
    /// </summary>
    public sealed class SpiritShimmer : MonoBehaviour
    {
        [SerializeField] RectTransform body;
        [SerializeField] Image aura;
        [SerializeField] Image[] wisps;        // 둘레를 도는 넋불
        [SerializeField] float size = 200f;    // 넋 그림 칸 크기 (넋불이 도는 반지름의 기준)

        Image core;
        Color color;
        float offset;   // 넋마다 박자가 다르게. 시계는 화면을 다시 그려도 이어지도록 실제 시간에 더한다.

        /// <param name="coreImage">숨쉬듯 커졌다 작아질 빛 (없으면 null)</param>
        /// <param name="key">넋 id 등 고정된 값. 같은 넋은 다시 그려도 같은 박자로 이어진다.</param>
        public void Bind(Image coreImage, Color emotionColor, string key)
        {
            core = coreImage;
            color = emotionColor;
            offset = StableHash(key) % 1000 * 0.01f;
            Update();   // 첫 프레임부터 제자리에
        }

        static uint StableHash(string s)
        {
            uint h = 2166136261;   // FNV-1a (string.GetHashCode는 실행마다 달라질 수 있다)
            if (s != null)
                foreach (char ch in s) { h ^= ch; h *= 16777619; }
            return h;
        }

        void Update()
        {
            float time = Time.unscaledTime + offset;

            // 기운: 숨쉬듯 커졌다 작아지며 밝기가 흔들린다
            float breath = Mathf.Sin(time * 1.3f);
            aura.rectTransform.localScale = Vector3.one * (1f + 0.07f * breath);
            aura.color = Pal.A(color, 0.26f + 0.08f * breath + 0.03f * Mathf.Sin(time * 5.3f));

            // 몸: 천천히 떠오르내리고 살짝 기운다
            if (body != null)
            {
                body.anchoredPosition = new Vector2(0f, 6f * Mathf.Sin(time * 1.1f));
                body.localRotation = Quaternion.Euler(0f, 0f, 1.5f * Mathf.Sin(time * 0.7f));
            }
            if (core != null)
                core.rectTransform.localScale = Vector3.one * (1f + 0.06f * Mathf.Sin(time * 2.1f));

            // 넋불: 둘레를 돌며 위로 떠오르다 사라지고, 다시 아래에서 나타난다
            for (int i = 0; i < wisps.Length; i++)
            {
                float phase = i / (float)wisps.Length;
                float p = Mathf.Repeat(phase + time * 0.12f, 1f);
                float ang = (phase * 360f + time * 25f) * Mathf.Deg2Rad;
                float r = size * (0.48f + 0.08f * Mathf.Sin(time * 0.9f + i));
                float x = Mathf.Cos(ang) * r;
                float y = Mathf.Sin(ang) * r * 0.45f + (p - 0.5f) * size * 0.6f;
                wisps[i].rectTransform.anchoredPosition = new Vector2(x, y);
                float fade = Mathf.Sin(p * Mathf.PI);
                wisps[i].color = Pal.A(Color.Lerp(color, Color.white, 0.35f), 0.55f * fade);
            }
        }
    }
}
