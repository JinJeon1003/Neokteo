using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace Neokteo.Game.UI
{
    /// <summary>전투 화면 (무대·주인공·손패 자리. 넋은 EnemySlotView로 따로 세운다)</summary>
    public sealed class CombatView : MonoBehaviour
    {
        public Text turn;

        [Header("주인공")]
        public Text playerName;
        public RectTransform player;         // 모습이 들어갈 칸 (돌진·흔들림이 움직인다)
        public GameObject shield;            // 방어가 있을 때의 푸른 막
        public GaugeView sanity;
        public UiChip playerChip;            // 꼬리표 틀
        public UiChip talisman;              // 놓인 부적 틀
        public GameObject talismanSlot;      // 빈 부적 칸 틀

        [Header("넋")]
        [Tooltip("넋 수마다 설 자리들. [0]은 하나일 때, [1]은 둘, [2]는 셋. 자식 순서가 왼쪽부터다")]
        public RectTransform[] enemyRows;
        public Text lethalWarning;           // 이대로 턴을 끝내면 쓰러진다는 경고 (모든 넋의 피해를 합쳐서)

        [Header("넋이 여럿일 때 옮길 자리")]
        public RectTransform lethalGroupSpot;
        public RectTransform speechGroupSpot;

        [Header("대사")]
        public CanvasGroup speechGroup;      // 대사가 서서히 사라질 때 쓴다
        public UiChip speech;

        [Header("신력·더미")]
        public Text power, drawPile, discardPile;
        public UiButton endTurn;
        [FormerlySerializedAs("payBlock")] public UiButton appease;
        public RectTransform hand;           // 손패가 놓일 칸 (배치는 HandView)

        /// <summary>넋이 count명일 때 index번째 넋이 설 자리</summary>
        public RectTransform EnemySpot(int count, int index)
        {
            return (RectTransform)enemyRows[count - 1].GetChild(index);
        }
    }
}
