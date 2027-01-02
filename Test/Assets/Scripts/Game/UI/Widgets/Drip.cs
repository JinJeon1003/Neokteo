using UnityEngine;
using UnityEngine.UI;

namespace Neokteo.Game.UI
{
    /// <summary>물방울·눈물처럼 아래로 떨어지며 사라지기를 되풀이한다.</summary>
    public sealed class Drip : MonoBehaviour
    {
        public float Distance = 40f, Period = 1.4f, Phase;

        RectTransform rt;
        Image img;
        Vector2 basePos;
        float baseAlpha;

        public static Drip Add(Image target, float distance, float period, float phase)
        {
            var d = target.gameObject.AddComponent<Drip>();
            d.Distance = distance;
            d.Period = period;
            d.Phase = phase;
            if (Application.isPlaying) d.Update();
            return d;
        }

        void Awake()
        {
            rt = (RectTransform)transform;
            img = GetComponent<Image>();
            basePos = rt.anchoredPosition;
            baseAlpha = img.color.a;
            Update();
        }

        void Update()
        {
            float k = Mathf.Repeat((Time.unscaledTime + Phase) / Period, 1f);
            rt.anchoredPosition = basePos - new Vector2(0f, Distance * k * k);
            var c = img.color;
            c.a = baseAlpha * Mathf.Sin(k * Mathf.PI);
            img.color = c;
        }
    }
}
