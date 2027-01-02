using UnityEngine;

namespace Neokteo.Game.UI
{
    /// <summary>
    /// 목표 위치·각도·크기로 부드럽게 따라가는 움직임 (지수 감쇠).
    /// 목표만 바꾸면 되므로 호버처럼 자주 바뀌는 상태에 쓴다. 시간 정지(timeScale)와 무관하게 움직인다.
    /// </summary>
    public sealed class UiMotion : MonoBehaviour
    {
        public Vector2 Pos;
        public float Rot;
        public float Scale = 1f;
        public float Sharpness = 14f;   // 클수록 빨리 붙는다
        public float Delay;             // 처음 움직이기 전 기다리는 시간 (카드 돌리기 순서용)
        public bool ScaleOnly;          // 크기만 움직인다 (위치는 다른 배치가 정할 때)

        RectTransform rt;

        /// <summary>지금 모습 그대로를 목표로 붙인다.</summary>
        public static UiMotion Attach(RectTransform target)
        {
            var m = target.GetComponent<UiMotion>();
            if (m == null) m = target.gameObject.AddComponent<UiMotion>();
            m.rt = target;
            m.Pos = target.anchoredPosition;
            m.Rot = target.localEulerAngles.z;
            m.Scale = target.localScale.x;
            return m;
        }

        /// <summary>목표를 정한다. snap이면 곧바로 그 모습이 된다.</summary>
        public void To(Vector2 pos, float rot, float scale, bool snap = false)
        {
            Pos = pos;
            Rot = rot;
            Scale = scale;
            if (snap) Apply(1f);
        }

        void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            if (Delay > 0f)
            {
                Delay -= dt;
                return;
            }
            Apply(1f - Mathf.Exp(-Sharpness * dt));
        }

        void Apply(float k)
        {
            if (rt == null) rt = (RectTransform)transform;
            if (!ScaleOnly)
            {
                rt.anchoredPosition = Vector2.Lerp(rt.anchoredPosition, Pos, k);
                float z = Mathf.LerpAngle(rt.localEulerAngles.z, Rot, k);
                rt.localRotation = Quaternion.Euler(0f, 0f, z);
            }
            float s = Mathf.Lerp(rt.localScale.x, Scale, k);
            rt.localScale = new Vector3(s, s, 1f);
        }
    }
}
