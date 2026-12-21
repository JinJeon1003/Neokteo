using UnityEngine;
using UnityEngine.UI;

namespace Neokteo.Game.UI
{
    /// <summary>런 화면의 뼈대 프리팹 (Canvas). 한 번만 만들고, 화면 프리팹은 screen·overlay·titleLayer 밑에 붙는다.</summary>
    public sealed class RunFrame : MonoBehaviour
    {
        public Atmosphere atmosphere;        // 막마다 색이 바뀌는 하늘·안개·불티
        public RectTransform screen;         // 지금 단계의 화면
        public CanvasGroup screenGroup;      // 화면 전환 페이드용
        public RectTransform top;            // 위 상태 줄
        public RectTransform overlay;        // 덱 보기·치트 창
        public DangerVignette danger;
        public RectTransform titleLayer;     // 시작 화면 (켜져 있으면 런 화면 전체를 덮는다)
        public SoundPanelView sound;
        public RectTransform fx;             // 숫자·파동 같은 연출

        [Header("툴팁")]
        public RectTransform tooltip;
        public Text tooltipText;

        [Header("테스트용 (기록·치트)")]
        public UiButton logButton;
        public UiButton cheatButton;
        public GameObject logPopup;
        public Text logText;
    }
}
