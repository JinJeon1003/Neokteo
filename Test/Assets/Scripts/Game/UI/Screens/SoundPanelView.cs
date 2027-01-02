using UnityEngine;
using UnityEngine.UI;

namespace Neokteo.Game.UI
{
    /// <summary>오른쪽 위 "소리" 버튼과 조절 창</summary>
    public sealed class SoundPanelView : MonoBehaviour
    {
        public UiButton toggle;
        public GameObject panel;
        public Slider master, music, effects;
        public UiButton mute;
    }
}
