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
            s.RotAmp = rotAmp;
            s.RotSpeed = rotSpeed;
            s.Phase = phase;
            if (Application.isPlaying) s.Update();
            return s;
        }

        /// <summary>붙을 때(프리팹이면 생성될 때)의 자리를 기준으로 흔든다. 첫 프레임부터 제 박자에 있게 바로 한 번 움직인다.</summary>
        void Awake()
        {
            rt = (RectTransform)transform;
            basePos = rt.anchoredPosition;
            baseRot = rt.localEulerAngles.z;
            Update();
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
}
