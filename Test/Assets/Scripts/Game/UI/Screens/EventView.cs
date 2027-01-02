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
        [Tooltip("설명 칸의 최소 높이")] public float minDescHeight = 72f;
        [Tooltip("설명과 첫 선택지 사이")] public float descGap = 40f;
        public float maxHeight = 900f;

        /// <summary>설명 글 길이와 선택지 수에 맞춰 판 높이와 설명 칸을 정한다. 설명을 넣은 뒤에 부른다.</summary>
        public void Fit(int optionCount)
        {
            float gap = options.GetComponent<VerticalLayoutGroup>().spacing;
            float h = optionCount * ((RectTransform)option.transform).sizeDelta.y + Mathf.Max(0, optionCount - 1) * gap;

            var d = desc.rectTransform;
            float top = -d.offsetMax.y;                                  // 판 위 끝 ~ 설명
            float below = options.anchoredPosition.y + h + descGap;      // 설명 ~ 판 아래 끝
            float text = Mathf.Max(minDescHeight, Mathf.Ceil(desc.preferredHeight));
            panel.sizeDelta = new Vector2(panel.sizeDelta.x, Mathf.Min(maxHeight, top + text + below));
            d.offsetMin = new Vector2(d.offsetMin.x, below);
        }
    }
}
