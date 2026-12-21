using UnityEngine;
using UnityEngine.UI;

namespace Neokteo.Game.UI
{
    /// <summary>캐릭터 고르기의 패 한 장</summary>
    public sealed class CharacterCardView : MonoBehaviour
    {
        public Image back;
        public Button button;
        public GameObject glow;              // 고른 패 뒤의 푸른 빛
        public RectTransform figure;         // 모습이 들어갈 칸
        public Text nameText, info, stats;
    }
}
