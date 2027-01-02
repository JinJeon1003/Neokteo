using UnityEngine;
using UnityEngine.UI;

namespace Neokteo.Game.UI
{
    /// <summary>유물 설명 판 (아이콘·이름·설명). 유물 고르기와 상점이 쓴다.</summary>
    public sealed class RelicItemView : MonoBehaviour
    {
        public Image back;
        public CanvasGroup group;
        public RelicView icon;
        public Text nameText, desc;
    }
}
