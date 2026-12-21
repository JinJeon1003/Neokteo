using UnityEngine;
using UnityEngine.UI;

namespace Neokteo.Game.UI
{
    /// <summary>장꾼(상점) 화면</summary>
    public sealed class ShopView : MonoBehaviour
    {
        public ShopSlotView slot;            // 틀 (꺼 둔 것을 복제한다)
        public UiButton remove, purify, leave;
    }
}
