using UnityEngine;
using UnityEngine.UI;

namespace Neokteo.Game.UI
{
    /// <summary>갈림길 지도 화면. 칸과 길은 시드로 정해져 코드가 틀을 복제해 놓는다.</summary>
    public sealed class MapView : MonoBehaviour
    {
        public Text title;

        [Header("지도 판")]
        public ScrollRect scroll;
        public RectTransform content;
        public RectTransform paperShadow, paper, rodLeft, rodRight;   // 폭은 가로 칸 수에 맞춘다
        public RectTransform origin;         // 칸을 놓는 기준점 (판 아래 가운데)

        [Header("틀 (꺼 둔 것을 복제한다)")]
        public MapNodeView node;
        public MapNodeView bossNode;
        public Image dash;                   // 길을 이루는 먹 점

        [Header("서 있는 곳")]
        public RectTransform here;
        public Image hereFire;
        public Text startLabel;

        /// <summary>한지 판과 두루마리 막대를 폭에 맞춘다.</summary>
        public void SetPaperWidth(float w)
        {
            paperShadow.sizeDelta = new Vector2(w + 40f, 0f);
            paper.sizeDelta = new Vector2(w, 0f);
            rodLeft.anchoredPosition = new Vector2(-(w / 2f + 4f), 0f);
            rodRight.anchoredPosition = new Vector2(w / 2f + 4f, 0f);
        }
    }
}
