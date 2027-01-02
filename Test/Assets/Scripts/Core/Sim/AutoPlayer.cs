using System;
using System.Collections.Generic;
using System.Linq;

namespace Neokteo.Core
{
    /// <summary>
    /// 밸런스 시뮬레이션용 자동 플레이 봇. RunController 입력 메서드만 써서 런을 끝까지 진행한다.
    /// 사람보다 단순한 규칙으로 고르므로 결과는 절대값보다 넋끼리·카드끼리 상대 비교로 본다.
    /// 랜덤을 쓰지 않으므로 같은 시드면 같은 결과가 나온다.
    /// </summary>
    public sealed class AutoPlayer
    {
        const int MaxSteps = 20000;          // 런 하나에서 입력을 넣는 최대 횟수 (무한 반복 방지)
        const int MaxCombatTurns = 60;       // 전투가 이보다 길면 막힌 것으로 보고 런을 멈춘다

        readonly RunController run;

        /// <summary>런이 비정상으로 멈췄을 때 이유 (정상이면 null)</summary>
        public string Aborted { get; private set; }

        /// <summary>노드에 들어가기 직전마다 불린다 (통계용)</summary>
        public Action<MapNode> OnEnterNode;
        /// <summary>
        /// 노리는 계열 (빌드별 시뮬레이션용). 정하면 그 계열 카드의 가치에 FamilyBonus를 더해 빌드를 모은다.
        /// null이면 계열을 따로 노리지 않는다.
        /// </summary>
        public string TargetFamily;
        const float FamilyBonus = 3f;

        /// <summary>보상 카드를 고를 때 (후보들, 고른 카드 또는 null)</summary>
        public Action<IReadOnlyList<CardDef>, CardDef> OnReward;
        /// <summary>상점에서 산 카드</summary>
        public Action<CardDef> OnBuyCard;

        public AutoPlayer(RunController run)
        {
            this.run = run;
        }

        /// <summary>런이 끝날 때까지 진행한다.</summary>
        public void PlayToEnd()
        {
            for (int step = 0; step < MaxSteps; step++)
            {
                switch (run.Phase)
                {
                    case RunPhase.Victory:
                    case RunPhase.Defeat:
                        return;
                    case RunPhase.Map: ChooseNode(); break;
                    case RunPhase.Combat:
                        if (run.Combat != null && run.Combat.Turn > MaxCombatTurns)
                        {
                            Aborted = $"전투가 {MaxCombatTurns}턴을 넘김 ({string.Join(" + ", run.Combat.Enemies.Select(e => e.Def.Name))})";
                            return;
                        }
                        CombatTurn();
                        break;
                    case RunPhase.Reward: ChooseReward(); break;
                    case RunPhase.Rest: ChooseRest(); break;
                    case RunPhase.Event: ChooseEvent(); break;
                    case RunPhase.Shop: Shop(); break;
                    case RunPhase.CardPick: PickCard(); break;
                    case RunPhase.RelicPick: ChooseRelic(); break;
                }
            }
            Aborted = "입력 횟수 한도를 넘김";
        }

        // ---------------------------------------------------------------- 카드 가치

        /// <summary>전투 밖에서 보는 카드의 대략적인 가치 (보상·상점·강화·제거 판단용)</summary>
        public static float StaticValue(CardDef c)
        {
            if (c == null) return 0f;
            if (c.Type == CardType.Curse || c.Unplayable) return -10f;
            float v = -c.SanityCost * 1.2f;
            foreach (var e in c.Abilities) v += StaticAbilityValue(c, e);
            return v / (c.Cost + 1f) + (c.Exhaust ? -0.5f : 0f);
        }

        /// <summary>효과 하나의 대략적인 가치 (전투 밖. 조건·비례는 평균적으로 본다)</summary>
        static float StaticAbilityValue(CardDef c, Ability e)
        {
            float k = e.Condition == AbilityCondition.None ? 1f : 0.4f;
            float per = e.Per == AbilityScale.None ? 1f : 2f;
            switch (e.Kind)
            {
                case AbilityKind.Attack: return e.Amount * per * (e.IsPlain && c.MatchEmotion.HasValue ? 1.15f : 1f) * k;
                case AbilityKind.Gain:
                    switch (e.Stat)
                    {
                        case AbilityStat.Ward: return e.Amount * per * 0.8f * k;
                        case AbilityStat.Draw: return e.Amount * per * 3f * k;
                        case AbilityStat.Power: return e.Amount * per * 4f * k;
                        case AbilityStat.ReduceStacks: return e.Amount * per * 2f * k;
                        case AbilityStat.Debt: return -e.Amount * per * 4f * k;
                        case AbilityStat.Resonance: return e.Amount * 1.5f * k;
                        default: return -e.Amount * 2f * k;
                    }
                case AbilityKind.MultiHit: return c.AttackAmount * (e.Amount - 1) * k;   // 한 번 더 때리는 만큼
                case AbilityKind.StaggerEnemy: return 8f * k;
                case AbilityKind.SpendResonance: return -3f * k;
                case AbilityKind.Status: return StatusValue(e.Status) * k;
                default: return 1f * k;
            }
        }

        /// <summary>버프·디버프 모듈 하나의 대략적인 가치 (나에게 나쁘면 음수). 한 턴에 공격 카드 두 장쯤 내고 한 번쯤 맞는다고 본다.</summary>
        static float StatusValue(StatusModule m)
        {
            if (m.Talisman) return 0.8f * Math.Abs(m.Amount) * StatusTurns(m);   // 부적은 모두 나에게 좋다
            int total = m.Amount * StatusTurns(m);
            bool player = m.Target == StatusTarget.Player;
            switch (m.Kind)
            {
                case StatusKind.DrawDown: return -3f * total;
                case StatusKind.TurnWard: return (player ? 0.8f : -0.8f) * total;
                case StatusKind.TurnDamage: return (player ? -1.2f : 1f) * total;
                case StatusKind.DamageDealt: return (player ? 2f : -0.8f) * total;
                default: return (player ? -0.8f : 2f) * total;
            }
        }

        /// <summary>값을 매길 때 보는 턴 수 (전투 내내는 4턴으로 친다)</summary>
        static int StatusTurns(StatusModule m) => m.Turns > 0 ? Math.Min(m.Turns, 4) : 4;

        // ---------------------------------------------------------------- 덱으로 본 카드 가치

        /// <summary>
        /// 덱 구성에서 기대하는 전투 중 상태. 비례(공명당·격앙당·부적당)와 조건(맞춤·폭주·탈진) 효과는
        /// 덱에 받쳐 줄 카드가 있어야 값이 나므로, 보상·상점·덱 고르기는 이 값으로 판단한다.
        /// </summary>
        sealed class DeckProfile
        {
            public float Resonance;        // 전투 중 기대 공명
            public float Talismans;        // 기대 부적 수
            public float Agitation;        // 기대 격앙
            public float EnragedChance;    // 폭주 조건이 켜질 확률
            public float StaggeredChance;  // 탈진 조건이 켜질 확률
            public int Payoffs;            // 폭주·탈진·격앙에서 이득을 보는 카드 수
            public int ResonancePayoffs;   // 공명에 비례하는 카드 수
            public int Blockers;           // 폭주한 호소를 막아 낼 만한 큰 방어 카드 수
            public float ExtraTargets;     // 이번 막 전투에서 평균적으로 함께 나오는 넋 수 (전체 카드용. 늘 하나씩이면 0)
            public readonly Dictionary<Emotion, int> EmotionCards = new Dictionary<Emotion, int>();
        }

        DeckProfile Profile()
        {
            var r = run.Rules;
            var p = new DeckProfile();
            int matchCards = 0, resonanceGain = 0, talismanCards = 0, enragers = 0, staggerers = 0, blockers = 0;
            foreach (var c in run.Deck)
            {
                if (c.Type == CardType.Curse) continue;
                if (BigWard(c)) blockers++;
                if (c.MatchEmotion.HasValue)
                {
                    matchCards++;
                    p.EmotionCards.TryGetValue(c.MatchEmotion.Value, out int n);
                    p.EmotionCards[c.MatchEmotion.Value] = n + 1;
                }
                bool payoff = false, resPayoff = false;
                foreach (var e in c.Abilities)
                {
                    if (e.Kind == AbilityKind.Gain && e.Stat == AbilityStat.Resonance && e.Amount > 0) resonanceGain += e.Amount;
                    if (e.PlacesTalisman) talismanCards++;
                    if (e.Kind == AbilityKind.ForceEnrage) enragers++;
                    if (e.Kind == AbilityKind.StaggerEnemy) staggerers++;
                    if (e.Condition == AbilityCondition.Enraged || e.Condition == AbilityCondition.Staggered || e.Per == AbilityScale.Agitation) payoff = true;
                    if (e.Per == AbilityScale.Resonance) resPayoff = true;
                }
                if (payoff) p.Payoffs++;
                if (resPayoff) p.ResonancePayoffs++;
            }
            // 아직 계열 카드가 없어도 0으로 보지 않는다 (첫 장을 집어야 빌드가 시작된다)
            p.Resonance = Math.Max(1f, Math.Min(r.ResonanceMax, 1f + 0.5f * matchCards + 0.7f * resonanceGain));
            p.Talismans = Math.Min(r.TalismanMax, 0.6f + 0.4f * talismanCards);
            p.Agitation = enragers > 0 ? r.EnrageAt * 0.8f : 1.5f;
            p.EnragedChance = Math.Min(0.8f, 0.2f + 0.2f * enragers);
            p.StaggeredChance = Math.Min(0.7f, 0.1f + 0.15f * enragers + 0.2f * staggerers + 0.05f * blockers);
            p.Blockers = blockers;
            var fights = run.Map.SelectMany(row => row).Where(n => n.Enemy != null).ToList();
            p.ExtraTargets = fights.Count == 0 ? 0f : (float)fights.Average(n => n.Enemies.Count - 1);
            return p;
        }

        /// <summary>폭주 조건까지 쳐서 방어 7 이상을 주는 카드 (폭주한 호소를 막는 데 쓴다)</summary>
        static bool BigWard(CardDef c)
        {
            int ward = 0;
            foreach (var e in c.Abilities)
                if (e.Kind == AbilityKind.Gain && e.Stat == AbilityStat.Ward && e.Per == AbilityScale.None
                    && (e.Condition == AbilityCondition.None || e.Condition == AbilityCondition.Enraged))
                    ward += e.Amount;
            return ward >= 7;
        }

        /// <summary>지금 덱에 넣었을 때의 대략적인 가치 (보상·상점·강화·제거 판단용)</summary>
        float ValueInDeck(CardDef c, DeckProfile p)
        {
            if (c == null) return 0f;
            if (c.Type == CardType.Curse || c.Unplayable) return -10f;
            float v = -c.SanityCost * 1.2f;
            foreach (var e in c.Abilities) v += AbilityValueInDeck(c, e, p);
            float bonus = TargetFamily != null && c.Family == TargetFamily ? FamilyBonus : 0f;
            return v / (c.Cost + 1f) + (c.Exhaust ? -0.5f : 0f) + bonus;
        }

        static float AbilityValueInDeck(CardDef c, Ability e, DeckProfile p)
        {
            float k;
            switch (e.Condition)
            {
                case AbilityCondition.Matched: k = 0.6f; break;
                case AbilityCondition.Missed: k = 0.3f; break;
                case AbilityCondition.Enraged: k = p.EnragedChance; break;
                case AbilityCondition.Staggered: k = p.StaggeredChance; break;
                default: k = 1f; break;
            }
            float per;
            switch (e.Per)
            {
                case AbilityScale.Resonance: per = p.Resonance; break;
                case AbilityScale.Agitation: per = p.Agitation; break;
                case AbilityScale.Talismans: per = p.Talismans; break;
                default: per = 1f; break;
            }
            switch (e.Kind)
            {
                case AbilityKind.Attack: return e.Amount * per * (e.IsPlain && c.MatchEmotion.HasValue ? 1.15f : 1f) * k;
                case AbilityKind.Gain:
                    switch (e.Stat)
                    {
                        case AbilityStat.Ward: return e.Amount * per * 0.8f * k;
                        case AbilityStat.Draw: return e.Amount * per * 3f * k;
                        case AbilityStat.Power: return e.Amount * per * 4f * k;
                        case AbilityStat.ReduceStacks: return e.Amount * per * 2f * k;
                        case AbilityStat.Debt: return -e.Amount * per * 4f * k;
                        case AbilityStat.Resonance: return e.Amount * (p.ResonancePayoffs > 0 ? 2f : 0.7f) * k;
                        default:   // 격앙: 받쳐 줄 카드가 있으면 이득, 없으면 위험
                            return (e.Amount > 0 && p.Payoffs > 0 ? 1.5f : -2f) * Math.Abs(e.Amount) * k;
                    }
                case AbilityKind.ForceEnrage: return Math.Min(10f, p.Payoffs * 2.5f + p.Blockers * 1.5f - 4f) * k;
                case AbilityKind.SetEmotion:
                    p.EmotionCards.TryGetValue(e.Emotion, out int same);
                    return Math.Min(8f, 1.2f * same) * k;
                case AbilityKind.MultiHit: return c.AttackAmount * (e.Amount - 1) * k;   // 한 번 더 때리는 만큼
                case AbilityKind.StaggerEnemy: return 8f * k;
                case AbilityKind.SpendResonance: return -(p.ResonancePayoffs > 1 ? p.Resonance : 0f) * k;   // 이 카드 말고도 공명을 쓰는 카드가 있으면 아깝다
                case AbilityKind.Status: return StatusValue(e.Status) * k;
                case AbilityKind.HitAll: return c.AttackAmount * p.ExtraTargets * k;   // 함께 맞는 넋만큼 더 푼다
                default: return 1f * k;
            }
        }

        float RatioSanity => run.MaxSanity > 0 ? (float)run.Sanity / run.MaxSanity : 0f;

        // ---------------------------------------------------------------- 전투

        void CombatTurn()
        {
            var cb = run.Combat;
            if (cb == null || cb.Phase != CombatPhase.PlayerTurn) return;

            // 한 턴에 낼 수 있는 만큼 낸다
            for (int guard = 0; guard < 40 && cb.Phase == CombatPhase.PlayerTurn; guard++)
            {
                // 카드와 남은 넋의 짝을 모두 견줘 가장 좋은 것을 낸다 (점수가 같으면 왼쪽 넋)
                int best = -1;
                EnemyUnit bestEnemy = null;
                float bestScore = 0.5f;
                for (int i = 0; i < cb.Deck.Hand.Count; i++)
                {
                    if (!cb.CanPlay(i)) continue;
                    foreach (var enemy in cb.Enemies)
                    {
                        if (enemy.Down) continue;
                        float s = PlayScore(cb, cb.Deck.Hand[i], enemy);
                        if (s > bestScore) { bestScore = s; best = i; bestEnemy = enemy; }
                    }
                }
                if (best < 0) break;
                run.PlayCard(best, bestEnemy);
            }
            if (cb.Phase != CombatPhase.PlayerTurn) return;

            AppeaseAll(run, cb);
            run.EndTurn();
        }

        /// <summary>공양: 막을 수 있는 호소가 아프면 정신력을 치르고 막는다. 가장 이득인 넋부터 본다.</summary>
        static void AppeaseAll(RunController run, CombatEngine cb)
        {
            for (int guard = 0; guard < CombatEngine.MaxEnemies; guard++)
            {
                int incoming = cb.IncomingSanityLoss();
                EnemyUnit best = null;
                int bestGain = 0;
                foreach (var enemy in cb.Enemies)
                {
                    if (!cb.CanAppease(enemy)) continue;
                    int cost = cb.AppeaseCost(enemy);
                    int saved = incoming - cb.IncomingSanityLoss(enemy);
                    if (incoming < cb.Player.Sanity && (saved <= cost + 3 || saved * 4 < cb.Player.Sanity)) continue;
                    if (saved - cost > bestGain) { bestGain = saved - cost; best = enemy; }
                }
                if (best == null) return;
                run.Appease(best);
            }
        }

        /// <summary>왼쪽 넋들의 호소까지 견디고 이 넋의 호소(attack)를 다 막는 데 필요한 방어</summary>
        static int WardToBlock(CombatEngine cb, EnemyUnit enemy, int attack)
        {
            foreach (var other in cb.Enemies)
                if (other.Index < enemy.Index && !other.Down && other.StaggeredTurnsLeft == 0) attack += cb.EnemyAttackDamage(other);
            return attack;
        }

        /// <summary>지금 이 카드를 이 넋에게 내면 얼마나 좋은가 (0.5 이하면 내지 않는다)</summary>
        float PlayScore(CombatEngine cb, CardDef c, EnemyUnit enemy)
        {
            if (c.Unplayable) return -99f;
            int targetHan = enemy.Han + enemy.Ward;
            int incoming = cb.IncomingSanityLoss();
            bool several = cb.EnemiesLeft > 1;

            var play = cb.PreviewPlay(c, enemy);   // 조건·비례·피해는 엔진이 실제로 낼 때와 같은 규칙으로 센다
            int Sum(AbilityStat stat) => play.Sum(stat);

            float penalty = 0f;
            float extra = StateAbilityScore(cb, play, incoming);
            if (play.Missed && c.Abilities.Length > 0)
            {
                // 어긋나면 격앙: 폭주 직전이면 크게 꺼린다
                bool enrages = cb.Rules.EnrageAt > 0 && enemy.Agitation + 1 >= cb.Rules.EnrageAt;
                penalty += enrages ? 12f : 3f + cb.Rules.AgitationAttackBonus * 2f;
            }

            float dmg = cb.CardDamage(play, enemy);
            float hanValue = Math.Min(dmg, Math.Max(0, targetHan));
            bool lethal = Downs(enemy, dmg);
            int downs = lethal ? 1 : 0;
            if (several)
            {
                if (lethal) hanValue += DownValue(cb, enemy, incoming);
                else if (dmg > 0) hanValue += 2f * dmg / targetHan;   // 거의 보낸 넋을 먼저 마무리한다

                foreach (var other in cb.Enemies)   // 전체 카드에 함께 맞는 넋
                {
                    if (other == enemy || !play.Hits(other)) continue;
                    float hit = cb.CardDamage(play, other);
                    hanValue += Math.Min(hit, other.Han + other.Ward);
                    if (Downs(other, hit)) { downs++; hanValue += DownValue(cb, other, incoming); }
                }
            }
            if (downs == cb.EnemiesLeft) hanValue += 30f;   // 마무리

            int ward = Sum(AbilityStat.Ward);
            float wardValue = Math.Min(ward, Math.Max(0, incoming)) * (incoming >= cb.Player.Sanity ? 2.5f : 1.1f);
            // 폭주한 호소를 이 방어로 다 막게 되면 넋이 탈진한다
            if (ward > 0)
                foreach (var foe in cb.Enemies)
                {
                    if (foe.Down || !foe.Enraged || foe.StaggeredTurnsLeft > 0 || !foe.CurrentIntent.IsAttack) continue;
                    int need = WardToBlock(cb, foe, cb.EnemyAttackDamage(foe));
                    if (cb.Player.Ward < need && cb.Player.Ward + ward >= need) wardValue += 12f;
                }

            bool otherPlayable = cb.Deck.Hand.Any(h => h != c && !h.Unplayable && h.Cost > 0);
            float powerValue = Sum(AbilityStat.Power) * (otherPlayable ? 3f : 0.5f);
            float drawValue = Sum(AbilityStat.Draw) * 2.5f;
            float stackValue = enemy.Def.Stack != null ? Math.Min(Sum(AbilityStat.ReduceStacks), enemy.Stacks) * 3f : 0f;

            int debt = Sum(AbilityStat.Debt);
            float debtCost = debt * (1.5f + run.Dongti.Value / 20f);
            if (debt > 0)
            {
                // 동티가 차면 전투 뒤 정신력을 잃는다: 넘기게 되면 그 손실을 비용으로, 쓰러질 수 있으면 사실상 금지
                int after = run.Dongti.Value + debt * cb.Rules.DongtiPerDebt;
                if (after >= run.Dongti.Max)
                {
                    int loss = cb.Rules.DongtiTriggerSanityLoss;
                    debtCost += cb.Player.Sanity - c.SanityCost <= loss ? 100f : loss * 1.5f;
                }
            }
            float sanityCost = c.SanityCost * (RatioSanity < 0.4f ? 2.5f : 1.2f);

            float score = hanValue + wardValue + powerValue + drawValue + stackValue + extra - debtCost - sanityCost - penalty;
            if (score <= 0f) return score;
            if (c.Exhaust && !lethal) score *= FinisherReadiness(cb, c, enemy);
            return score / (c.Cost + 1f) * 2f;   // 비용 대비
        }

        /// <summary>이 한 피해로 넋을 보내는가 (소환수가 있으면 소환수가 대신 받는다)</summary>
        static bool Downs(EnemyUnit enemy, float damage) => damage > 0 && enemy.Minions.Count == 0 && damage >= enemy.Han + enemy.Ward;

        /// <summary>넋이 여럿일 때 하나를 보내는 가치: 이번 차례에 덜 잃는 정신력 + 앞으로 덜 맞는 몫</summary>
        static float DownValue(CombatEngine cb, EnemyUnit enemy, int incoming)
        {
            int saved = incoming - cb.IncomingSanityLoss(enemy);
            return 8f + saved * (incoming >= cb.Player.Sanity ? 2.5f : 1.1f);
        }

        /// <summary>
        /// 소멸하는 비례 카드(마무리 카드)는 공명·격앙·부적이 덱에서 기대하는 만큼 쌓일 때까지 아껴 둔다.
        /// 지금 값 / 기대 값의 제곱 (1이 넘으면 1). 비례 효과가 없으면 1.
        /// </summary>
        float FinisherReadiness(CombatEngine cb, CardDef c, EnemyUnit enemy)
        {
            DeckProfile p = null;
            float ready = 1f;
            foreach (var e in c.Abilities)
            {
                if (e.Per == AbilityScale.None) continue;
                if (p == null) p = Profile();
                float now, expected;
                switch (e.Per)
                {
                    case AbilityScale.Resonance: now = cb.Player.Resonance; expected = p.Resonance; break;
                    case AbilityScale.Agitation: now = enemy.Agitation; expected = p.Agitation; break;
                    default: now = cb.Player.Talismans.Count; expected = p.Talismans; break;
                }
                if (expected <= 0f) continue;
                float r = Math.Min(1f, now / expected);
                ready = Math.Min(ready, r * r);
            }
            return ready;
        }

        /// <summary>폭주한 넋 앞에서 카드 한 장이 주는 방어 (폭주 조건 포함, 부적 비례는 지금 부적 수)</summary>
        static int WardIfEnraged(CombatEngine cb, CardDef c)
        {
            int ward = 0;
            foreach (var e in c.Abilities)
            {
                if (e.Kind != AbilityKind.Gain || e.Stat != AbilityStat.Ward) continue;
                if (e.Condition != AbilityCondition.None && e.Condition != AbilityCondition.Enraged) continue;
                if (e.Per == AbilityScale.None) ward += e.Amount;
                else if (e.Per == AbilityScale.Talismans) ward += e.Amount * cb.Player.Talismans.Count;
            }
            return ward;
        }

        /// <summary>이 카드를 낸 뒤 남은 신력으로 손패에서 더 쌓을 수 있는 방어까지 합친 값 (방어 큰 카드부터)</summary>
        static int PotentialWard(CombatEngine cb, CardDef played)
        {
            int ward = cb.Player.Ward + WardIfEnraged(cb, played);
            int power = cb.Player.Power - played.Cost;
            bool skipped = false;
            foreach (var h in cb.Deck.Hand.OrderByDescending(h => WardIfEnraged(cb, h)))
            {
                if (!skipped && h == played) { skipped = true; continue; }
                if (h.Unplayable || h.Cost > power || h.SanityCost >= cb.Player.Sanity) continue;
                int w = WardIfEnraged(cb, h);
                if (w <= 0) break;
                ward += w;
                power -= h.Cost;
            }
            return ward;
        }

        /// <summary>지금 이 버프·디버프를 붙이는 값: 손패에 이어서 낼 공격이 있는지, 이번 호소가 줄어드는지, 넋의 한이 얼마나 남았는지 본다.</summary>
        static float StatusPlayValue(CombatEngine cb, CardDef c, EnemyUnit enemy, StatusModule m, int incoming)
        {
            if (m.Talisman)   // 자리가 차 있으면 오래된 부적을 밀어낸다
                return Math.Abs(m.Amount) * (StatusTurns(m) + (m.Kind == StatusKind.DamageTaken ? ExtraHits(cb) : 0)) * 0.9f - (cb.Player.Talismans.Count >= cb.Rules.TalismanMax ? 3f : 0f);

            int later = StatusTurns(m) - 1;
            int power = cb.Player.Power - c.Cost, attacks = 0;   // 이 카드 뒤에 이번 턴에 더 낼 수 있는 공격 카드
            foreach (var h in cb.Deck.Hand.OrderBy(h => h.Cost))
            {
                if (h == c || h.Unplayable || h.AttackAmount <= 0 || h.Cost > power) continue;
                power -= h.Cost;
                attacks += h.HitCount;   // 연타는 한 대마다 붙는다
            }

            if (m.Kind == StatusKind.DamageDealt && m.Target == StatusTarget.Player) return m.Amount * (attacks + 2f * later);
            if (m.Target == StatusTarget.Player) return StatusValue(m) - (m.Kind == StatusKind.DamageTaken ? 0.8f * m.Amount * ExtraHits(cb) : 0f);
            switch (m.Kind)
            {
                case StatusKind.DamageTaken: return Math.Min(enemy.Han, m.Amount * (attacks + 2f * later));
                case StatusKind.TurnDamage: return Math.Min(enemy.Han, m.Amount * StatusTurns(m));
                case StatusKind.DamageDealt:
                {
                    if (m.Amount > 0 || incoming <= 0) return -0.8f * m.Amount * later;
                    bool attacking = cb.EnemyAttackDamage(enemy) > 0 && enemy.StaggeredTurnsLeft == 0;
                    float now = attacking ? Math.Min(-m.Amount * enemy.CurrentIntent.HitCount, incoming) * (incoming >= cb.Player.Sanity ? 2.5f : 1.1f) : 0f;
                    return now - 0.8f * m.Amount * later;
                }
                default: return StatusValue(m);
            }
        }

        /// <summary>이번 차례에 넋들이 연타로 더 때리는 횟수 (한 번씩 때리는 것은 빼고). 받는피해를 줄이는 버프가 그만큼 더 일한다.</summary>
        static int ExtraHits(CombatEngine cb)
        {
            int extra = 0;
            foreach (var foe in cb.Enemies)
                if (!foe.Down && foe.StaggeredTurnsLeft == 0) extra += foe.CurrentIntent.HitCount - 1;
            return extra;
        }

        /// <summary>공명·격앙·폭주·감정·탈진·부적·버프/디버프 효과의 대략적인 점수</summary>
        float StateAbilityScore(CombatEngine cb, CombatEngine.CardPlayState play, int incoming)
        {
            var c = play.Card;
            var enemy = play.Enemy;
            float s = 0f;
            foreach (var e in c.Abilities)
            {
                if (!play.ConditionMet(e)) continue;
                switch (e.Kind)
                {
                    case AbilityKind.Gain:
                        if (e.Stat == AbilityStat.Resonance) s += e.Amount * 2f;
                        else if (e.Stat == AbilityStat.Agitation) s -= e.Amount * 3f;
                        break;
                    case AbilityKind.ForceEnrage:
                    {
                        if (enemy.Enraged) break;
                        // 폭주한 호소를 손패의 방어로 다 막을 수 있으면 탈진을 노린다. 아니면 위험하다.
                        if (!enemy.CurrentIntent.IsAttack || enemy.StaggeredTurnsLeft > 0) { s -= 4f; break; }   // 이번 차례 호소가 없다: 폭주가 다음 호소까지 남는다
                        int attack = WardToBlock(cb, enemy, cb.EnemyAttackDamageIfEnraged(enemy));
                        int ward = PotentialWard(cb, c);
                        s += ward >= attack ? 12f : -6f - (attack - ward) * 0.5f;
                        break;
                    }
                    case AbilityKind.SetEmotion:
                        if (e.Emotion != enemy.Emotion)
                            s += 2.5f * cb.Deck.Hand.Count(h => h != c && h.MatchEmotion == e.Emotion);
                        break;
                    case AbilityKind.StaggerEnemy:
                        s += enemy.StaggeredTurnsLeft > 0 ? 0f : Math.Max(4f, (incoming - cb.IncomingSanityLoss(enemy)) * 1.2f);
                        break;
                    case AbilityKind.SpendResonance:
                        s -= cb.Player.Resonance * 2f;   // 공명 +1을 2점으로 보는 것과 같은 값
                        break;
                    case AbilityKind.Status:
                        s += StatusPlayValue(cb, c, enemy, e.Status, incoming);
                        break;
                }
            }
            return s;
        }

        // ---------------------------------------------------------------- 지도

        void ChooseNode()
        {
            var choices = run.Choices;
            if (choices.Count == 0) { Aborted = "갈 수 있는 칸이 없음"; return; }

            int best = 0;
            float bestScore = float.MinValue;
            for (int i = 0; i < choices.Count; i++)
            {
                float s = NodeScore(choices[i]);
                if (s > bestScore) { bestScore = s; best = i; }
            }
            OnEnterNode?.Invoke(choices[best]);
            run.ChooseNode(best);
        }

        float NodeScore(MapNode n)
        {
            float hp = RatioSanity;
            float s;
            switch (n.Type)
            {
                case NodeType.Rest: s = hp < 0.5f ? 10f : run.Dongti.Value >= 50 ? 6f : 2f; break;
                case NodeType.Elite: s = hp > 0.75f ? 6f : hp > 0.55f ? 2f : -6f; break;
                case NodeType.Shop: s = run.Gold >= 90 ? 5f : 0.5f; break;
                case NodeType.Event: s = 3f; break;
                case NodeType.Battle: s = hp > 0.4f ? 4f : 1f; break;
                default: s = 0f; break;
            }
            // 덱에 많은 감정과 맞는 넋이면 조금 더 좋게 (지도에 감정 색이 보인다)
            if (n.Enemy != null && (n.Type == NodeType.Battle || n.Type == NodeType.Elite) && n.Enemies.All(e => e.StartEmotion == MainDeckEmotion())) s += 1f;
            // 다음 층에 쉼터가 이어지면 조금 더 좋게
            if (n.Next != null && n.Next.Any(x => x.Type == NodeType.Rest) && hp < 0.6f) s += 1.5f;
            return s;
        }

        /// <summary>덱에서 가장 많은 감정 (감정 카드가 없으면 null)</summary>
        Emotion? MainDeckEmotion()
        {
            var counts = new int[3];
            foreach (var c in run.Deck)
                if (c.MatchEmotion.HasValue) counts[(int)c.MatchEmotion.Value]++;
            int best = -1;
            for (int i = 0; i < counts.Length; i++)
                if (counts[i] > 0 && (best < 0 || counts[i] > counts[best])) best = i;
            return best < 0 ? (Emotion?)null : (Emotion)best;
        }

        // ---------------------------------------------------------------- 보상·쉼터·상점

        void ChooseReward()
        {
            var list = run.RewardChoices;
            var p = Profile();
            int best = -1;
            float bestValue = DeckAverage(p) * 0.9f;
            for (int i = 0; i < list.Count; i++)
            {
                float v = ValueInDeck(list[i], p);
                if (v > bestValue) { bestValue = v; best = i; }
            }
            OnReward?.Invoke(list.ToList(), best >= 0 ? list[best] : null);
            if (best >= 0) run.PickReward(best); else run.SkipReward();
        }

        /// <summary>보스 유물 고르기: 효과 종류의 대략적인 순위로 고른다 (대가가 있는 무거운 짐은 맨 뒤).</summary>
        void ChooseRelic()
        {
            var list = run.RelicChoices;
            int best = 0;
            for (int i = 1; i < list.Count; i++)
                if (RelicRank(list[i]) > RelicRank(list[best])) best = i;
            run.PickRelic(best);
        }

        static int RelicRank(RelicDef r)
        {
            if (r.Sum(AbilityTrigger.FightStart, AbilityStat.Agitation) > 0) return 0;
            return r.Abilities.Length == 0 ? 0 : r.Abilities.Max(AbilityRank);
        }

        static int AbilityRank(Ability a)
        {
            if (a.Kind == AbilityKind.Modify)
                switch (a.Modifier)
                {
                    case ModifierKind.MaxSanity: return 9;
                    case ModifierKind.LowSanityHan: return 5;
                    case ModifierKind.MissGuard: return 4;
                    case ModifierKind.DebtDongti: return 3;
                    case ModifierKind.AppeaseCost: return 2;
                    default: return 1;   // 엽전
                }
            if (a.Trigger == AbilityTrigger.EmotionMatched) return 7;
            if (a.Trigger == AbilityTrigger.FightStart) return a.Stat == AbilityStat.Ward ? 8 : 6;
            return 0;
        }

        float DeckAverage(DeckProfile p)
        {
            var playable = run.Deck.Where(c => c.Type != CardType.Curse).ToList();
            return playable.Count == 0 ? 0f : playable.Average(c => ValueInDeck(c, p));
        }

        void ChooseRest()
        {
            if (run.Dongti.Value >= 80 && RatioSanity >= 0.4f) run.RestChoose(1);
            else if (RatioSanity < 0.6f) run.RestChoose(0);
            else if (run.Dongti.Value >= 50) run.RestChoose(1);
            else if (run.Deck.Any(c => c.Upgraded != null)) run.RestChoose(2);
            else run.RestChoose(0);
        }

        void Shop()
        {
            var items = run.ShopItems;
            if (run.Dongti.Value >= 60 && run.PurifyAvailable && run.Gold >= run.PurifyPrice) run.BuyPurify();

            if (run.Deck.Any(c => c.Type == CardType.Curse) && run.Gold >= run.RemovePrice && run.BuyRemove())
                return;   // 카드 고르기 → 다시 상점으로 돌아온다

            for (int i = 0; i < items.Count; i++)
                if (!items[i].Sold && items[i].Relic != null && run.Gold >= items[i].Price) run.BuyItem(i);

            var p = Profile();
            float avg = DeckAverage(p);
            int bestCard = -1;
            float bestValue = avg * 1.2f;
            for (int i = 0; i < items.Count; i++)
            {
                var it = items[i];
                if (it.Sold || it.Card == null || run.Gold < it.Price) continue;
                float v = ValueInDeck(it.Card, p);
                if (v > bestValue) { bestValue = v; bestCard = i; }
            }
            if (bestCard >= 0)
            {
                var card = items[bestCard].Card;
                if (run.BuyItem(bestCard)) OnBuyCard?.Invoke(card);
            }
            run.LeaveShop();
        }

        void PickCard()
        {
            var deck = run.Deck;
            var p = Profile();
            int best = -1;
            float bestScore = float.MinValue;
            for (int i = 0; i < deck.Count; i++)
            {
                if (!run.IsPickable(deck[i])) continue;
                float v = ValueInDeck(deck[i], p);
                float s;
                switch (run.PickMode)
                {
                    case PickMode.Remove: s = -v; break;
                    case PickMode.Upgrade: s = ValueInDeck(deck[i].Upgraded, p) - v; break;
                    case PickMode.Transform: s = -v; break;   // 가장 약한 카드를 바꾼다
                    default: s = v; break;
                }
                if (s > bestScore) { bestScore = s; best = i; }
            }
            if (best >= 0) run.PickDeckCard(best);
            else if (run.PickCancelable) run.CancelPick();
            else Aborted = "고를 카드가 없음";
        }

        // ---------------------------------------------------------------- 이벤트

        void ChooseEvent()
        {
            var options = run.EventOptions;
            int best = -1;
            float bestScore = float.MinValue;
            for (int i = 0; i < options.Count; i++)
            {
                if (!run.CanChooseEventOption(i)) continue;
                float s = OptionScore(options[i]);
                if (s > bestScore) { bestScore = s; best = i; }
            }
            if (best < 0) { Aborted = "고를 수 있는 이벤트 선택지가 없음"; return; }
            run.EventChoose(best);
        }

        float OptionScore(EventOptionDef o)
        {
            float hpWeight = RatioSanity < 0.4f ? 2.5f : 1f;
            float s = o.Safe ? 4f : 0f;
            s -= o.GoldCost * 0.15f;
            if (o.Effects == null) return s;
            foreach (var e in o.Effects)
            {
                float v;
                switch (e.Type)
                {
                    case EffectType.Sanity: v = e.Amount * hpWeight; break;
                    case EffectType.MaxSanity: v = e.Amount * 1.5f; break;
                    case EffectType.Dongti: v = -e.Amount * (run.Dongti.Value >= 50 ? 0.8f : 0.4f); break;
                    case EffectType.Gold: v = e.Amount * 0.15f; break;
                    case EffectType.GainCard:
                        var card = run.CheatCards.FirstOrDefault(c => c.Id == e.Arg);
                        v = card != null && card.Type == CardType.Curse ? -12f : 5f; break;
                    case EffectType.GainRelic: v = 15f; break;
                    case EffectType.RemoveCard:
                    case EffectType.UpgradeCard:
                    case EffectType.DuplicateCard:
                    case EffectType.OpenReward: v = 6f; break;
                    case EffectType.StartCombat: v = (RatioSanity > 0.6f ? 0f : -10f) + (e.Amount == 1 ? 10f : 0f) - 4f; break;
                    default: v = 0.5f; break;
                }
                if (e.Chance > 0 && !e.OnFail) v *= e.Chance / 100f;
                else if (e.OnFail) v *= 0.5f;
                s += v;
            }
            return s;
        }
    }
}
