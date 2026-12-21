using UnityEngine;
using UnityEngine.UI;

namespace Neokteo.Game.UI
{
    /// <summary>덱에서 카드 고르기 화면 (제거·강화·복제·변환)</summary>
    public sealed class CardPickView : MonoBehaviour
    {
        public Text title;
        public GameObject upgradeHint;
        public RectTransform grid;
        public UiButton cancel;
    }
}
