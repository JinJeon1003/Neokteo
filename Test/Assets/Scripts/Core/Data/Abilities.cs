namespace Neokteo.Core
{
    /// <summary>효과가 언제 일어나는가. 카드의 효과는 늘 Play이고, 나머지는 유물이 쓴다.</summary>
    public enum AbilityTrigger
    {
        Play,            // 카드를 냈을 때
        FightStart,      // 전투가 시작될 때
        TurnStart,       // 내 턴이 시작될 때마다
        EmotionMatched,  // 감정을 맞출 때마다
        Always,          // 갖고 있는 동안 늘 (Modify)
    }

    /// <summary>효과의 종류. 게임 규칙의 효과는 Ability, 화면 연출은 Fx라고 부른다</summary>
    public enum AbilityKind
    {
        Attack,        // 공격. 맞는 쪽은 카드를 쓴 쪽으로 정해진다: 달래의 카드는 넋의 한을 풀고(한 피해), 넋의 카드는 정신력을 깎는다(호소).
                       // 한 카드의 Attack은 모두 더해 한 번 때린다 (MultiHit이 있으면 그 힘으로 여러 번). 감정 배율·격앙·폭주·버프는 엔진이 더한다 (HanFor, EnemyAttackDamage)
        Gain,          // Stat을 Amount만큼 (Per가 있으면 그 값 1당 Amount)
        ForceEnrage,   // 넋을 바로 폭주시킨다
        SetEmotion,    // 넋의 감정을 Emotion으로 바꾼다
        StaggerEnemy,  // 넋을 탈진시킨다
        HitAll,        // 이 카드의 공격을 남은 넋 모두에게 준다
        MultiHit,      // 연타: 이 카드의 공격을 Amount번 때린다. 여럿이면 가장 큰 것 하나만 쓴다
        Status,        // 버프·디버프를 붙이거나 지속 부적을 놓는다 (Status)
        Modify,        // 계산값을 Amount만큼 바꾼다 (Modifier). 일어나는 일이 아니라 계산할 때 읽는다
        SpendResonance, // 공명을 모두 쓴다 (0으로). 비례 효과는 쓰기 전의 공명으로 계산한다
    }

    /// <summary>Gain이 늘리는 값 (공격은 Attack)</summary>
    public enum AbilityStat
    {
        Ward,          // 이번 턴 방어
        Draw,          // 카드 뽑기
        Power,         // 신력
        Resonance,     // 공명 (줄일 수도 있다)
        Agitation,     // 넋의 격앙 (줄일 수도 있다)
        Debt,          // 빚
        ReduceStacks,  // 넋의 쌓임(길 잃음·곡 소리 등) 풀기
    }

    /// <summary>Modify가 바꾸는 계산값</summary>
    public enum ModifierKind
    {
        MaxSanity,     // 최대 정신력 (얻는 즉시 같은 만큼 회복)
        GoldPercent,   // 전투 골드 보상 (%)
        DebtDongti,    // 빚 1당 오르는 동티 (줄이려면 음수)
        AppeaseCost,   // 공양 비용 (줄이려면 음수)
        MissGuard,     // 전투마다 감정이 어긋나도 격앙이 오르지 않는 횟수
        LowSanityHan,  // 정신력이 위기일 때 카드의 한 피해
    }

    /// <summary>"○○당" 비례 기준 (카드를 낸 순간의 값)</summary>
    public enum AbilityScale { None, Resonance, Agitation, Talismans }

    /// <summary>효과가 일어나는 조건</summary>
    public enum AbilityCondition
    {
        None,
        Matched,    // 이 카드의 감정이 맞았을 때
        Missed,     // 이 카드의 감정이 어긋났을 때
        Enraged,    // 카드를 낸 순간 넋이 폭주 중일 때
        Staggered,  // 카드를 낸 순간 넋이 탈진 중일 때
    }

    /// <summary>효과 하나 = 언제 + 종류 + 값 + 조건·비례. 달래의 카드·넋의 카드·유물이 함께 쓴다. 시트의 수치 칸(한피해·방어 등)과 효과 글(AbilityText)이 모두 이것이 된다</summary>
    public sealed class Ability
    {
        public AbilityTrigger Trigger;
        public AbilityKind Kind;
        public AbilityCondition Condition;
        public AbilityStat Stat;
        public AbilityScale Per;
        public ModifierKind Modifier;   // 바꿀 계산값 (Kind가 Modify일 때만)
        public int Amount;
        public Emotion Emotion;
        public StatusModule Status;   // 붙일 버프·디버프·부적 (Kind가 Status일 때만)

        /// <summary>조건도 비례도 없는 공격이나 값 더하기인가 (한6, 방어5처럼 카드의 기본 수치)</summary>
        public bool IsPlain => (Kind == AbilityKind.Attack || Kind == AbilityKind.Gain) && Condition == AbilityCondition.None && Per == AbilityScale.None;

        /// <summary>값만 더하는 효과를 만든다</summary>
        public static Ability Gain(AbilityStat stat, int amount, AbilityTrigger trigger = AbilityTrigger.Play) =>
            new Ability { Trigger = trigger, Kind = AbilityKind.Gain, Stat = stat, Amount = amount };

        /// <summary>공격을 만든다 (달래의 카드면 한 피해, 넋의 카드면 호소)</summary>
        public static Ability Attack(int amount) => new Ability { Kind = AbilityKind.Attack, Amount = amount };

        /// <summary>연타를 만든다: 같은 카드의 공격을 times번 때린다</summary>
        public static Ability MultiHit(int times) => new Ability { Kind = AbilityKind.MultiHit, Amount = times };

        /// <summary>넋의 감정을 바꾸는 효과를 만든다</summary>
        public static Ability ToEmotion(Emotion emotion) => new Ability { Kind = AbilityKind.SetEmotion, Emotion = emotion };

        /// <summary>버프·디버프를 붙이는 효과를 만든다</summary>
        public static Ability Attach(StatusModule status) => new Ability { Kind = AbilityKind.Status, Status = status };

        /// <summary>지속 부적을 놓는 효과인가</summary>
        public bool PlacesTalisman => Kind == AbilityKind.Status && Status.Talisman;

        internal Ability Clone() => (Ability)MemberwiseClone();

        /// <summary>계산값을 바꾸는 효과를 만든다 (늘 적용)</summary>
        public static Ability Modify(ModifierKind modifier, int amount) =>
            new Ability { Trigger = AbilityTrigger.Always, Kind = AbilityKind.Modify, Modifier = modifier, Amount = amount };
    }
}
