using UnityEngine;
using UnityEngine.UI;

namespace Neokteo.Game.UI
{
    /// <summary>보스 유물 고르기 화면</summary>
    public sealed class RelicPickView : MonoBehaviour
    {
        public Text subtitle;
        public RelicItemView item;           // 틀 (꺼 둔 것을 복제한다)
        public UiButton skip;
    }
}
