using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace Neokteo.Game.UI
{
    /// <summary>
    /// 전투 화면에서 넋 하나의 자리: 이름·모습·한 막대·격앙·예고·꼬리표·소환수.
    /// 넋이 하나면 EnemySlot, 여럿이면 좁게 배치한 EnemySlotCompact(변형 프리팹)를 넋 수만큼 세운다.
    /// </summary>
    public sealed class EnemySlotView : MonoBehaviour
    {
        public Text enemyName;
        public RectTransform enemy;          // 모습이 들어갈 칸 (돌진·흔들림이 움직인다)
        public EmotionBadgeView emotion;
        public GaugeView han;
        public UiChip chip;                  // 꼬리표 틀
        public Text stack;
        public UiChip minion;                // 소환수 틀

        [Header("격앙")]
        public RectTransform agitation;
        public Text agitationLabel, agitationNumber;
        public Image agitationPip;           // 눈금 틀

        [Header("예고")]
        public Image intent;
        public Text intentTitle;

        [Header("대상 고르기 (넋이 여럿일 때)")]
        public Image hit;                    // 누르는 칸 (자리 전체)
        public GameObject targetMark;        // 고른 넋 표시
        [Tooltip("이 넋의 호소를 막는 공양 버튼. 비우면 화면의 공양 버튼을 쓴다")] [FormerlySerializedAs("payBlock")] public UiButton appease;

        /// <summary>자리에 세운 모습 (RunView가 만든다)</summary>
        public EnemyFigure Figure { get; set; }
    }
}
