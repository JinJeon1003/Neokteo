using UnityEngine;
using UnityEngine.UI;

namespace Neokteo.Game.UI
{
    /// <summary>상점 진열 한 칸 (카드 또는 유물 + 값 버튼)</summary>
    public sealed class ShopSlotView : MonoBehaviour
    {
        public RectTransform cardHolder;     // 카드가 들어갈 칸
        public RelicItemView relic;          // 유물일 때 켠다
        public UiButton buy;
    }
}
