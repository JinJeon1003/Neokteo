namespace Neokteo.Core
{
    /// <summary>달래의 카드(CardDef)와 넋의 카드(EnemyCardDef)가 함께 갖는 것</summary>
    public abstract class CardBase
    {
        public string Id;
        public string Name;
        public Ability[] Abilities = new Ability[0];   // 카드를 내면 일어나는 일 전부
        public string Description;       // 비우면 효과로 설명을 자동으로 만든다

        /// <summary>공격하는 카드인가 (조건·비례가 붙은 공격도 친다)</summary>
        public bool IsAttack => System.Array.Exists(Abilities, a => a.Kind == AbilityKind.Attack);

        /// <summary>조건 없이 공격을 몇 번 때리는가 (연타가 없으면 1)</summary>
        public int HitCount => HitCountIf(a => a.Condition == AbilityCondition.None);

        /// <summary>조건에 맞는 연타 가운데 가장 큰 횟수 (없으면 1)</summary>
        internal int HitCountIf(System.Predicate<Ability> met)
        {
            int hits = 1;
            foreach (var a in Abilities) if (a.Kind == AbilityKind.MultiHit && met(a)) hits = System.Math.Max(hits, a.Amount);
            return hits;
        }

        /// <summary>카드에 적힌 기본 공격력: 조건·비례 없는 공격의 합 (배율·버프 같은 보정 전. 연타면 한 대의 값). 없으면 0.</summary>
        public int AttackAmount
        {
            get
            {
                int sum = 0;
                foreach (var a in Abilities) if (a.Kind == AbilityKind.Attack && a.IsPlain) sum += a.Amount;
                return sum;
            }
        }
    }

    /// <summary>주인공이 쓰는 카드 (Unity 의존 없음)</summary>
    public sealed class CardDef : CardBase
    {
        public CardType Type;
        public CardGrade Grade;          // 등급 (보상 비중·상점 값)
        public int Cost;                 // 신력 비용
        public Emotion? MatchEmotion;    // 지정하면 감정 상성 적용 (맞으면 보너스, 틀리면 격앙)
        public int SanityCost;           // 정신력 소모 (대가)
        public bool Exhaust;             // 사용 후 소멸
        public bool Unplayable;          // true면 낼 수 없음 (저주 카드)
        public CardDef Upgraded;         // 강화하면 이 카드로 바뀜 (없으면 강화 불가)
        public string Family;            // 계열 (공명·쏟아내기·부적 진 등). 보상에 같은 계열이 조금 더 잘 나온다

        /// <summary>조건·비례 없이 카드가 기본으로 주는 양 (방어5면 5). 없으면 0. 공격은 AttackAmount.</summary>
        public int Base(AbilityStat stat)
        {
            int sum = 0;
            foreach (var a in Abilities) if (a.Kind == AbilityKind.Gain && a.IsPlain && a.Stat == stat) sum += a.Amount;
            return sum;
        }
    }
}
