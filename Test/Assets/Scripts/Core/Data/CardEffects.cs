namespace Neokteo.Core
{
    /// <summary>카드 효과의 종류</summary>
    public enum CardEffectKind
    {
        Gain,          // Stat을 Amount만큼 (Per가 있으면 그 값 1당 Amount)
        ForceEnrage,   // 넋을 바로 폭주시킨다
        SetEmotion,    // 넋의 감정을 Emotion으로 바꾼다
        StaggerEnemy,  // 넋을 탈진시킨다
        Talisman,      // 지속 부적을 놓는다 (Talisman, Amount, Turns)
        HitAll,        // 이 카드의 한 피해를 남은 넋 모두에게 준다
    }

    /// <summary>효과가 늘리는 값</summary>
    public enum EffectStat { Han, Ward, Draw, Power, Resonance, Agitation }

    /// <summary>"○○당" 비례 기준 (카드를 낸 순간의 값)</summary>
    public enum EffectScale { None, Resonance, Agitation, Talismans }

    /// <summary>효과가 일어나는 조건</summary>
    public enum EffectCondition
    {
        None,
        Matched,    // 이 카드의 감정이 맞았을 때
        Missed,     // 이 카드의 감정이 어긋났을 때
        Enraged,    // 카드를 낸 순간 넋이 폭주 중일 때
        Staggered,  // 카드를 낸 순간 넋이 탈진 중일 때
    }

    /// <summary>지속 부적의 종류</summary>
    public enum TalismanKind
    {
        TurnWard,    // 내 턴 시작마다 방어 +Amount
        WailReduce,  // 넋의 호소 피해 -Amount
        TurnHan,     // 내 턴 시작마다 한 피해 Amount
    }

    /// <summary>카드 효과 하나 (CardEffectText로 글에서 만든다)</summary>
    public sealed class CardEffect
    {
        public CardEffectKind Kind;
        public EffectCondition Condition;
        public EffectStat Stat;
        public EffectScale Per;
        public int Amount;
        public Emotion Emotion;
        public TalismanKind Talisman;
        public int Turns;   // 지속 부적: 남는 턴 수 (0이면 전투 내내)
    }

    /// <summary>전투에 놓인 지속 부적</summary>
    public sealed class ActiveTalisman
    {
        public string Name;
        public TalismanKind Kind;
        public int Amount;
        public int TurnsLeft;   // 0이면 전투 내내
    }
}
