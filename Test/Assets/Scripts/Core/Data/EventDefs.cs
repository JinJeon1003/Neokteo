namespace Neokteo.Core
{
    /// <summary>이벤트 선택지가 일으키는 효과 한 가지</summary>
    public enum EffectType
    {
        Dongti,       // Amount: +면 증가, -면 감소
        Sanity,       // Amount: +면 회복, -면 피해
        GainCard,     // Arg: 카드 id
        OpenReward,   // 카드 보상 3장 중 선택 화면을 연다. Amount: 최소 등급 (0 일반, 1 고급 이상, 2 희귀)
        SetFlag,      // Arg: 플래그 이름 (복선·분기 기록용)
        Gold,         // Amount: +면 얻고, -면 잃음
        GainRelic,    // Arg: 유물 id
        RemoveCard,   // 덱에서 카드 1장 고르기 → 없앰
        UpgradeCard,  // 덱에서 카드 1장 고르기 → 강화
        MaxSanity,    // Amount: 최대 정신력 ± (+면 같은 만큼 회복)
        StartCombat,  // Arg: "normal" 또는 "elite" — 이벤트 뒤 바로 전투. Amount가 1이면 이긴 뒤 유물 보상
        DuplicateCard,// 덱에서 카드 1장 고르기 → 복제
        RevealNext,   // 점괘: 지도에서 앞으로 몇 층(Rules.MapRevealFloors)에 어떤 넋이 있는지 보여 줌
        TransformCard,// 덱에서 카드 1장 고르기 → 같은 등급의 다른 보상 카드로 바뀜
        PickFamilyCard,// Arg: 계열 이름 (비우면 덱에 가장 많은 계열) — 그 계열 카드 중 하나를 고르는 보상 화면
        PickCommonCard // 공용 카드 중 하나를 고르는 보상 화면 (공용 카드가 없으면 보통 보상)
    }

    public sealed class EffectDef
    {
        public EffectType Type;
        public int Amount;
        public string Arg;
        public int Chance;       // 1~99면 그 확률(%)로만 적용. 0이면 항상 적용
        public bool OnFail;      // true면 바로 앞 확률 효과가 실패했을 때만 적용 (성공/실패 갈림)
    }

    public sealed class EventOptionDef
    {
        public string Text;          // 버튼에 보이는 글
        public string ResultText;    // 고른 뒤 로그에 나오는 글 (비워도 됨)
        public string RequireFlag;   // 이 플래그가 있어야 보임 (비우면 항상)
        public string HideIfFlag;    // 이 플래그가 있으면 숨김 (비우면 무시)
        public int GoldCost;         // 고르면 치르는 엽전 (모자라면 못 고름)
        public bool Safe;            // 푸른 불이 안전하다고 알려 주는 선택지 (1막)
        public EffectDef[] Effects;
    }

    public sealed class EventDef
    {
        public string Id;
        public string Title;
        public string Description;
        public string RequireFlag;   // 이 플래그가 있어야 이벤트가 등장 (복선 회수용, 비우면 항상)
        public EventOptionDef[] Options;
    }
}
