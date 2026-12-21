using UnityEngine;
using UnityEngine.UI;

namespace Neokteo.Game.UI
{
    /// <summary>테스트용 치트 창 (카드·유물 얻기, 여러 넋 전투)</summary>
    public sealed class CheatView : MonoBehaviour
    {
        public UiButton cardTab, relicTab;
        public GameObject cardScroll, relicScroll;
        public RectTransform cardGrid, relicGrid;
        public CheatRelicView relicItem;     // 틀 (꺼 둔 것을 복제한다)
        public UiButton toDeck, toHand;      // 카드 탭: 덱에 넣을지, 지금 손패에 넣을지
        public UiButton fightTwo, fightThree;   // 지금 전투를 넋 2명·3명과 다시 시작 (전투 중에만)
        public Text note;
        public UiButton close;
    }
}
