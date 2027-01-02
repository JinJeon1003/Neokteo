using UnityEngine;

namespace Neokteo.Game.UI
{
    /// <summary>
    /// 화면이 쓰는 프리팹·도형 모음. Resources/UiLibrary.asset 하나만 둔다.
    /// 프리팹은 여기에 직접 연결하므로 파일 이름이나 폴더를 바꿔도 깨지지 않는다.
    /// </summary>
    [CreateAssetMenu(menuName = "Neokteo/UI Library", fileName = "UiLibrary")]
    public sealed class UiLibrarySO : ScriptableObject
    {
        [Header("인물")]
        [Tooltip("캐릭터 에셋에 프리팹이 없을 때 쓰는 주인공")] public DallaeFigure dallaeFigure;
        public EnemyFigure enemyFigure;
        [Tooltip("EnemyDataSO의 lookPrefab이 비었을 때 쓰는 넋불")] public EnemyLookView defaultEnemyLook;

        [Header("뼈대 (한 번만 만든다)")]
        public RunFrame frame;

        [Header("화면 (다시 그릴 때마다 새로 만든다)")]
        public TopBarView topBar;
        public TitleView title;
        public CharacterSelectView characterSelect;
        public MapView map;
        public CombatView combat;
        [Tooltip("넋이 하나일 때의 자리")] public EnemySlotView enemySlot;
        [Tooltip("넋이 둘·셋일 때의 좁은 자리 (enemySlot의 변형)")] public EnemySlotView enemySlotCompact;
        public RewardView reward;
        public RelicPickView relicPick;
        public RestView rest;
        public EventView eventScreen;
        public ShopView shop;
        public CardPickView cardPick;
        public DeckView deck;
        public EndView end;
        public CheatView cheat;

        [Header("공용 조각")]
        public CardView card;
        public RelicView relic;

        [Header("연출에 쓰는 도형 (흰색이라 Image.color로 칠해 쓴다)")]
        [Tooltip("모서리가 둥근 판 (9-slice)")] public Sprite rounded;
        public Sprite circle;
        [Tooltip("가운데가 밝고 가장자리로 사라지는 원 (빛 번짐·안개)")] public Sprite soft;

        static UiLibrarySO instance;

        public static UiLibrarySO Instance
        {
            get
            {
                if (instance == null) instance = Resources.Load<UiLibrarySO>("UiLibrary");
                if (instance == null) Debug.LogError("[UI] Assets/Resources/UiLibrary.asset이 없다. 화면 프리팹을 찾을 수 없다.");
                return instance;
            }
        }
    }
}
