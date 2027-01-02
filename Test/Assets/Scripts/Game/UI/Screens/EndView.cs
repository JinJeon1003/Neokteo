using UnityEngine;
using UnityEngine.UI;

namespace Neokteo.Game.UI
{
    /// <summary>런이 끝난 화면 (승리·패배)</summary>
    public sealed class EndView : MonoBehaviour
    {
        public Text title, summary;
        public UiButton again, toTitle;
    }
}
