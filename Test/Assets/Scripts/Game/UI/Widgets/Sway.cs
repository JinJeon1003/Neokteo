using UnityEngine;
using UnityEngine.UI;

namespace Neokteo.Game.UI
{
    /// <summary>
    /// 부위 하나를 제자리에서 흔든다 (기울기·크기·위아래). 임시 인물 그림의 팔·날개·머리카락 등에 붙인다.
    /// 실제 시간으로 계산하므로 화면을 다시 그려도 박자가 이어진다.
    /// </summary>
    public sealed class Sway : MonoBehaviour
    {
        public float RotAmp, RotSpeed = 1f;        // 기울기 (도)
        public float ScaleAmp, ScaleSpeed = 1f;    // 크기 (비율)
        public Vector2 ScaleAxis = Vector2.one;    // 크기가 변하는 축 (예: (0,1)이면 세로로만)
        public float BobAmp, BobSpeed = 1f;        // 위아래 (픽셀)
        public float Phase;

        RectTransform rt;
        Vector2 basePos;
        float baseRot;

        public static Sway Add(RectTransform target, float rotAmp, float rotSpeed, float phase = 0f)
        {
            var s = target.gameObject.AddComponent<Sway>();
            s.rt = target;
            s.basePos = target.anchoredPosition;
            s.baseRot = target.localEulerAngles.z;
            s.RotAmp = rotAmp;
            s.RotSpeed = rotSpeed;
            s.Phase = phase;
            s.Update();
            return s;
        }

        void Update()
        {
            float t = Time.unscaledTime + Phase;
            rt.localRotation = Quaternion.Euler(0f, 0f, baseRot + RotAmp * Mathf.Sin(t * RotSpeed));
            float s = ScaleAmp * Mathf.Sin(t * ScaleSpeed);
            rt.localScale = new Vector3(1f + s * ScaleAxis.x, 1f + s * ScaleAxis.y, 1f);
            rt.anchoredPosition = basePos + new Vector2(0f, BobAmp * Mathf.Sin(t * BobSpeed));
        }
    }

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
            d.rt = target.rectTransform;
            d.img = target;
            d.basePos = d.rt.anchoredPosition;
            d.baseAlpha = target.color.a;
            d.Distance = distance;
            d.Period = period;
            d.Phase = phase;
            d.Update();
            return d;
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
