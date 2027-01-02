using UnityEngine;
using UnityEngine.UI;

namespace Neokteo.Game.UI
{
    /// <summary>캐릭터 고르기 화면</summary>
    public sealed class CharacterSelectView : MonoBehaviour
    {
        public Atmosphere atmosphere;
        public CharacterCardView card;       // 틀 (꺼 둔 것을 복제한다)
        public UiButton startButton, backButton;
    }
}
