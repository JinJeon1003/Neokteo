namespace Neokteo.Core
{
    /// <summary>카드 정의 데이터 (Unity 의존 없음)</summary>
    public sealed class CardDef
    {
        public string Id;
        public string Name;
        public CardType Type;
        public CardGrade Grade;          // 등급 (보상 비중·상점 값)
        public int Cost;                 // 신력 비용
        public int HanDamage;            // 한 게이지 감소량
        public Emotion? MatchEmotion;    // 지정하면 감정 상성 적용 (맞으면 보너스, 틀리면 격앙)
        public int Ward;                 // 이번 턴 정신력 방어
        public int GainPower;            // 신력 회복
        public int Draw;                 // 추가로 뽑는 카드 수
        public int Debt;                 // 빚 증가량 (약속 카드)
        public int SanityCost;           // 정신력 소모 (대가)
        public bool Exhaust;             // 사용 후 소멸
        public bool Unplayable;          // true면 낼 수 없음 (저주 카드)
        public int ReduceStacks;         // 넋의 쌓임(길 잃음·곡 소리 등)을 이만큼 풀어 줌
        public CardDef Upgraded;         // 강화하면 이 카드로 바뀜 (없으면 강화 불가)
        public CardEffect[] Effects = new CardEffect[0];   // 효과 글(CardEffectText)로 덧붙인 효과
        public string Family;            // 계열 (공명·쏟아내기·부적 진 등). 보상에 같은 계열이 조금 더 잘 나온다
        public string Description;       // 비우면 칸·효과로 설명을 자동으로 만든다
    }
}
