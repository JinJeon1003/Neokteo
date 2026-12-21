using System;
using UnityEngine;
using UnityEngine.UI;

namespace Neokteo.Game.UI
{
    /// <summary>가로 게이지 프리팹: 같은 그림을 어둡게 깐 위에 비율만큼 채운다.</summary>
    public sealed class GaugeView : MonoBehaviour
    {
        [Serializable]
        public struct Skin { public string name; public Sprite sprite; }

        // 그림에서 채움이 시작·끝나는 곳 (폭에 대한 비율). 왼쪽 연꽃 장식은 늘 보이게 한다.
        [SerializeField] float fillStart = 0.25f;
        [SerializeField] float fillEnd = 0.985f;
        [SerializeField] Image back;
        [SerializeField] Image fill;
        [SerializeField] Text label;
        [Tooltip("색 이름: Red 정신력 · Teal 한 · Purple 동티 · Blue")] [SerializeField] Skin[] skins;

        public void SetSkin(string skin)
        {
            foreach (var s in skins)
                if (s.name == skin) { back.sprite = fill.sprite = s.sprite; return; }
            Debug.LogWarning($"[UI] 게이지 색 '{skin}'이 없다.");
        }

        public void Set(float ratio, string text)
        {
            fill.fillAmount = At(ratio);
            label.text = text;
        }

        /// <summary>비율 값의 가로 위치(0~1). 채움 구간 안으로 옮긴다 (눈금 표시용).</summary>
        public float At(float ratio) { return Mathf.Lerp(fillStart, fillEnd, Mathf.Clamp01(ratio)); }
    }
}
