using UnityEngine;
using UnityEngine.UI;

namespace Neokteo.Game.UI
{
    /// <summary>시작 화면</summary>
    public sealed class TitleView : MonoBehaviour
    {
        public Atmosphere atmosphere;
        public Image fire;                   // 일렁이는 푸른 불
        public UiButton continueButton, startButton, quitButton;
        public Text notice, stats;

        [Header("막 바로 가기 (테스트)")]
        public GameObject actSelect;
        public UiButton actButton;           // 틀 (꺼 둔 것을 복제한다)
    }
}
