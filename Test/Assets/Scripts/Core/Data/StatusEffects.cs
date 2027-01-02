namespace Neokteo.Core
{
    /// <summary>
    /// 버프·디버프의 종류. 효과는 CombatEngine이 제때 읽어 적용한다.
    /// 발동형은 발동할 때마다, 유지형은 넋들의 차례가 다 끝날 때마다 1턴 줄어든다.
    /// </summary>
    public enum StatusKind
    {
        DrawDown,      // 손패감소 (발동형, 주인공만): 다음에 뽑는 손패 -Amount (매달림)
        TurnWard,      // 턴방어 (발동형): 주인공은 턴 시작에, 넋은 행동 뒤에 방어 +Amount
        TurnDamage,    // 턴피해 (발동형): 자기 차례 끝에 정신력/한 -Amount. 방어와 소환수를 무시한다
        DamageDealt,   // 주는피해 (유지형): 카드의 한 피해 / 넋의 호소에 +Amount (음수면 줄어든다)
        DamageTaken,   // 받는피해 (유지형): 카드 / 호소로 받는 피해에 +Amount (음수면 줄어든다)
        TurnHan,       // 턴마다 한 풀기 (발동형, 지속 부적만): 내 턴 시작에 가장 왼쪽 넋에게 한 피해 Amount
    }

    /// <summary>
    /// 몸에 붙은 버프·디버프 하나. 값만 갖고 동작은 없다. 같은 종류가 또 붙어도 합치지 않고 따로 센다 (남은 턴이 서로 다르므로).
    /// 지속 부적도 이것이다: 카드 이름(TalismanName)을 갖고, 자리(TalismanMax)를 차지하고, 발동과 사라짐을 하나씩 알린다.
    /// </summary>
    public sealed class StatusEffect
    {
        public StatusKind Kind { get; }
        public int Amount { get; }
        /// <summary>남은 턴. 0이면 전투 내내</summary>
        public int TurnsLeft { get; internal set; }
        /// <summary>지속 부적이면 놓은 카드의 이름, 보통 버프·디버프면 null</summary>
        public string TalismanName { get; }
        public bool IsTalisman => TalismanName != null;

        internal bool fresh;   // 넋의 차례에 막 붙었다: 이번 차례가 끝날 때는 줄이지 않는다 (유지형 전용)

        internal StatusEffect(StatusKind kind, int amount, int turns, string talismanName = null)
        {
            Kind = kind;
            Amount = amount;
            TurnsLeft = turns;
            TalismanName = talismanName;
        }
    }

    /// <summary>버프·디버프를 누구에게 붙이는가</summary>
    public enum StatusTarget
    {
        Player,   // 나 (주인공)
        Enemy,    // 넋 (카드: 고른 넋, 넋의 행동: 자기 자신)
    }

    /// <summary>
    /// "누구에게 무엇을 얼마나 몇 턴" 붙이는 효과 모듈. 달래의 카드와 넋의 카드가 효과(Ability.Status)로 함께 쓴다.
    /// 글로 적는 법은 StatusModuleText.
    /// </summary>
    public sealed class StatusModule
    {
        public StatusTarget Target;
        public StatusKind Kind;
        public int Amount;
        public int Turns;   // 0이면 전투 내내
        public bool Talisman;   // 지속 부적으로 놓는다 (주인공만. 자리 TalismanMax를 차지한다)
    }
}
