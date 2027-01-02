using System.Collections.Generic;

namespace Neokteo.Core
{
    /// <summary>
    /// 전투에 나온 주인공의 상태. 규칙은 CombatEngine이 갖고, 여기 값도 CombatEngine만 바꾼다.
    /// 덱·턴·빚은 전투의 것이라 CombatEngine에 있다.
    /// </summary>
    public sealed class PlayerUnit : CombatUnit
    {
        readonly RuleSet rules;

        public override string Name { get; }
        public override int MaxHp { get; }
        /// <summary>정신력 = 주인공의 체력 (Hp)</summary>
        public int Sanity { get => Hp; internal set => Hp = value; }
        public int MaxSanity => MaxHp;
        public int Power { get; internal set; }
        /// <summary>공명: 감정이 맞으면 +1, 어긋나면 -ResonanceMissLoss. 전투마다 0에서 시작.</summary>
        public int Resonance { get; internal set; }
        /// <summary>놓인 지속 부적 (오래된 것부터)</summary>
        public IReadOnlyList<StatusEffect> Talismans => statuses.FindAll(s => s.IsTalisman);

        internal int missGuardsLeft;   // MissGuard: 이번 전투에서 격앙을 막아 줄 남은 횟수

        /// <summary>전투 시작 때 엔진이 만든다.</summary>
        internal PlayerUnit(string name, int sanity, int maxSanity, RuleSet rules)
        {
            Name = name;
            MaxHp = maxSanity;
            Sanity = sanity;
            this.rules = rules;
        }

        /// <summary>정신력이 위기인가 (RuleSet.LowSanityPercent 이하)</summary>
        public bool LowSanity => LowSanityAt(Sanity);
        /// <summary>정신력이 이 값이라면 위기인가 (대가를 치른 뒤를 미리 볼 때)</summary>
        internal bool LowSanityAt(int sanity) => sanity * 100 <= MaxSanity * rules.LowSanityPercent;
    }
}
