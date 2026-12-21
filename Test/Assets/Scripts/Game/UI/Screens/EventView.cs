using UnityEngine;
using UnityEngine.UI;

namespace Neokteo.Game.UI
{
    /// <summary>이벤트 화면</summary>
    public sealed class EventView : MonoBehaviour
    {
        public RectTransform panel;
        public Text title, desc;
        public RectTransform options;        // 선택지가 아래부터 쌓이는 칸
        public UiButton option;              // 틀 (꺼 둔 것을 복제한다)
        [Tooltip("선택지를 뺀 판 높이")] public float baseHeight = 380f;
        public float maxHeight = 900f;

        /// <summary>선택지 수에 맞춰 판 높이와 설명 칸을 정한다.</summary>
        public void Fit(int optionCount)
        {
            float gap = options.GetComponent<VerticalLayoutGroup>().spacing;
            float h = optionCount * ((RectTransform)option.transform).sizeDelta.y + Mathf.Max(0, optionCount - 1) * gap;
            panel.sizeDelta = new Vector2(panel.sizeDelta.x, Mathf.Min(maxHeight, baseHeight + h));
            var d = desc.rectTransform;
            d.offsetMin = new Vector2(d.offsetMin.x, h + 60f);
        }
    }
}
