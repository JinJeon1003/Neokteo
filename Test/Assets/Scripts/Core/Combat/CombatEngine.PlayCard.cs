using System;
using System.Collections.Generic;

namespace Neokteo.Core
{
    // 카드 사용: 비용 → 감정 판정 → 한 피해 → 방어·신력·뽑기 → 상태 효과 → 쌓임·빚 → 승패
    public sealed partial class CombatEngine
    {
        /// <summary>
        /// 손패의 이 카드를 지금 낼 수 있는가: 내 턴이고, 낼 수 있는 종류이고, 신력이 충분하고, 대가를 치러도 정신력이 1 이상 남는다.
        /// 대상은 보지 않는다 (PlayCard가 CanTarget으로 확인한다).
        /// </summary>
        public bool CanPlay(int handIndex)
        {
            if (Phase != CombatPhase.PlayerTurn) return false;
            if (handIndex < 0 || handIndex >= Deck.Hand.Count) return false;
            var c = Deck.Hand[handIndex];
            if (c.Unplayable) return false;
            return c.Cost <= Player.Power && c.SanityCost < Player.Sanity;
        }

        /// <summary>손패의 카드를 고른 넋에게 낸다. 대상을 비우면 가장 왼쪽 넋(Target). 낼 수 없거나 떠난 넋이면 false.</summary>
        public bool PlayCard(int handIndex, EnemyUnit enemy = null)
        {
            enemy = enemy ?? Target;
            if (!CanPlay(handIndex) || !CanTarget(enemy)) return false;

            var card = PayCost(handIndex, enemy);
            var play = new CardPlayState(this, card, enemy, paid: true);
            JudgeEmotion(play);

            DealCardDamage(play);
            GainFromCard(play);
            ApplyStateAbilities(card, play);
            int reduce = play.Sum(AbilityStat.ReduceStacks);
            if (reduce > 0) ReduceEnemyStacks(enemy, reduce);
            int debt = play.Sum(AbilityStat.Debt);
            if (debt > 0) TakeDebt(debt);

            // 절반 대사, 다음 단계, 승리 (모두 맞은 뒤에 왼쪽부터 본다)
            foreach (var hit in play.HitEnemies) AfterHanDamage(hit);
            return true;
        }

        // ================================================================ 카드 한 장의 단계

        /// <summary>
        /// 카드 한 장을 내는 동안의 판단 근거. 효과의 비례·조건은 카드를 낸 순간의 상태로 본다
        /// (이 카드로 오른 공명은 다음 카드부터 반영된다). 만들기만 해서는 전투가 바뀌지 않아 미리 계산할 때도 쓴다.
        /// </summary>
        internal sealed class CardPlayState
        {
            public readonly CardDef Card;
            /// <summary>카드가 향하는 넋</summary>
            public readonly EnemyUnit Enemy;
            /// <summary>이 카드의 한 피해를 받는 넋 (왼쪽부터). 보통은 Enemy 하나, 전체 카드면 남은 넋 모두</summary>
            public readonly List<EnemyUnit> HitEnemies = new List<EnemyUnit>();
            readonly int resonanceAtPlay, agitationAtPlay, talismansAtPlay;
            readonly bool enragedAtPlay, staggeredAtPlay;

            /// <summary>감정이 맞았나 / 어긋났나 (감정이 없는 카드는 둘 다 false)</summary>
            public readonly bool Matched, Missed;
            /// <summary>전체 카드인가 (남은 넋이 모두 맞는다)</summary>
            public readonly bool HitsAll;
            /// <summary>공격을 몇 번 때리는가 (연타가 없으면 1)</summary>
            public readonly int HitCount;
            /// <summary>위기 유물이 더하는 한 피해 (정신력이 위기가 아니면 0)</summary>
            public readonly int LowSanityBonus;

            /// <summary>카드를 낸 순간의 공명·격앙·부적 수와 폭주·탈진 여부를 찍어 둔다. 상태를 바꾸는 단계(JudgeEmotion부터)보다 먼저 만들어야 한다.</summary>
            /// <param name="paid">대가(정신력)를 이미 치렀는가. 미리 계산할 때는 false로 두면 치른 뒤의 정신력으로 위기를 본다</param>
            public CardPlayState(CombatEngine c, CardDef card, EnemyUnit enemy, bool paid)
            {
                Card = card;
                Enemy = enemy;
                Matched = card.MatchEmotion.HasValue && card.MatchEmotion.Value == enemy.Emotion;
                Missed = card.MatchEmotion.HasValue && !Matched;
                resonanceAtPlay = c.Player.Resonance;
                agitationAtPlay = enemy.Agitation;
                talismansAtPlay = c.Player.Talismans.Count;
                enragedAtPlay = enemy.Enraged;
                staggeredAtPlay = enemy.StaggeredTurnsLeft > 0;
                HitsAll = Array.Exists(card.Abilities, e => e.Kind == AbilityKind.HitAll && ConditionMet(e));
                HitCount = card.HitCountIf(ConditionMet);
                if (c.Player.LowSanityAt(c.Player.Sanity - (paid ? 0 : card.SanityCost)))
                    LowSanityBonus = c.RelicSum(r => r.Sum(ModifierKind.LowSanityHan));
            }

            /// <summary>이 넋이 카드의 한 피해를 받는가</summary>
            public bool Hits(EnemyUnit e) => e == Enemy || (HitsAll && !e.Down);

            /// <summary>효과의 조건이 맞는가</summary>
            public bool ConditionMet(Ability e)
            {
                switch (e.Condition)
                {
                    case AbilityCondition.Matched: return Matched;
                    case AbilityCondition.Missed: return Missed;
                    case AbilityCondition.Enraged: return enragedAtPlay;
                    case AbilityCondition.Staggered: return staggeredAtPlay;
                    default: return true;
                }
            }

            /// <summary>"공명 1당" 같은 비례를 반영한 양</summary>
            int ScaledAmount(Ability e)
            {
                switch (e.Per)
                {
                    case AbilityScale.Resonance: return e.Amount * resonanceAtPlay;
                    case AbilityScale.Agitation: return e.Amount * agitationAtPlay;
                    case AbilityScale.Talismans: return e.Amount * talismansAtPlay;
                    default: return e.Amount;
                }
            }

            /// <summary>이 카드의 공격력 합 (조건이 맞는 것만, 비례 반영. 감정 배율·버프는 HanFor가 더한다)</summary>
            public int AttackSum() => Sum(e => e.Kind == AbilityKind.Attack);

            /// <summary>이 카드가 주는 수치의 합 (조건이 맞는 것만, 비례 반영)</summary>
            public int Sum(AbilityStat stat) => Sum(e => e.Kind == AbilityKind.Gain && e.Stat == stat);

            int Sum(Predicate<Ability> which)
            {
                int sum = 0;
                foreach (var e in Card.Abilities)
                    if (which(e) && ConditionMet(e)) sum += ScaledAmount(e);
                return sum;
            }
        }

        /// <summary>카드를 손패에서 빼고 신력·정신력을 치른다</summary>
        CardDef PayCost(int handIndex, EnemyUnit enemy)
        {
            var card = Deck.Hand[handIndex];
            Deck.Play(handIndex, card.Exhaust);

            Player.Power -= card.Cost;
            Player.Sanity -= card.SanityCost;
            Say($"[{card.Name}]");
            OnEvent?.Invoke(new CombatEvent { Type = CombatEventType.CardPlayed, Card = card, HandIndex = handIndex, EnemyIndex = enemy.Index });
            if (card.SanityCost > 0)
                Emit(CombatEventType.SanityPaid, amount: card.SanityCost, remaining: Player.Sanity, max: Player.MaxSanity);
            return card;
        }

        /// <summary>감정 상성: 맞으면 공명 +1, 어긋나면 공명이 줄고 넋이 격앙된다</summary>
        void JudgeEmotion(CardPlayState play)
        {
            if (!play.Matched && !play.Missed) return;
            var enemy = play.Enemy;

            if (play.Matched)
            {
                Say("감정이 맞았다. 마음이 닿는다.");
                Emit(CombatEventType.EmotionMatched, enemy: enemy);
                int matchWard = RelicSum(r => r.Sum(AbilityTrigger.EmotionMatched, AbilityStat.Ward));
                if (matchWard > 0)
                {
                    Player.Ward += matchWard;
                    RelicTriggered(r => r.Sum(AbilityTrigger.EmotionMatched, AbilityStat.Ward), $"방어 +{matchWard}");
                    Emit(CombatEventType.WardGained, amount: matchWard);
                }
                ChangeResonance(1);
            }
            else if (Player.missGuardsLeft > 0)
            {
                ChangeResonance(-Rules.ResonanceMissLoss);
                Player.missGuardsLeft--;
                Say("감정이 어긋났다.");
                RelicTriggered(r => r.Sum(ModifierKind.MissGuard), "넋이 격앙되지 않는다.");
            }
            else
            {
                ChangeResonance(-Rules.ResonanceMissLoss);
                enemy.Agitation++;
                Say(enemy, "감정이 어긋났다. 넋이 격앙된다.");
                Emit(CombatEventType.EmotionMissed, remaining: enemy.Agitation, enemy: enemy);
                if (Rules.EnrageAt > 0 && enemy.Agitation == Rules.EnrageAt)
                {
                    Say(enemy, "넋이 폭주한다! 다음 호소가 거세진다.");
                    Emit(CombatEventType.EnemyEnraged, remaining: enemy.Agitation, enemy: enemy);
                }
            }
        }

        /// <summary>카드의 한 피해를 맞는 넋마다 준다. 한 대가 얼마인지는 HanFor가 정한다. 연타면 이미 한이 다 풀린 넋은 더 맞지 않는다.</summary>
        void DealCardDamage(CardPlayState play)
        {
            foreach (var enemy in enemies)
                if (play.Hits(enemy)) play.HitEnemies.Add(enemy);

            if (play.AttackSum() <= 0) return;
            if (play.LowSanityBonus > 0)
                RelicTriggered(r => r.Sum(ModifierKind.LowSanityHan), $"위기의 힘: 한 피해 +{play.LowSanityBonus}");
            for (int hit = 0; hit < play.HitCount; hit++)
                foreach (var enemy in play.HitEnemies)
                    if (enemy.Han > 0) DealHanDamage(enemy, HanFor(play, enemy, enemy.minions.Count > 0));
        }

        /// <summary>
        /// 한 대의 한 피해 = 카드의 공격(Attack) 합 × 감정 배율 + 위기 유물 + 내 주는피해 + 이 넋의 받는피해 (소환수가 대신 받을 때는 빼고).
        /// 전체 카드의 감정 배율은 고른 넋으로 정한다. 한 피해가 없는 카드에는 아무것도 붙지 않는다. 약점·탈진은 Amplified가 곱한다.
        /// 연타면 이 값으로 여러 번 때린다 (버프가 한 대마다 붙는다).
        /// </summary>
        /// <param name="shielded">소환수가 대신 받는가</param>
        int HanFor(CardPlayState play, EnemyUnit enemy, bool shielded)
        {
            int damage = play.AttackSum();
            if (damage <= 0) return 0;
            if (play.Matched) damage = (int)Math.Ceiling(damage * Rules.MatchMultiplier);
            damage += play.LowSanityBonus + Player.StatusSum(StatusKind.DamageDealt);
            if (!shielded) damage += enemy.StatusSum(StatusKind.DamageTaken);
            return Math.Max(0, damage);
        }

        /// <summary>
        /// 지금 이 카드를 이 넋에게 내면 줄 한 피해 (넋의 방어로 막기 전, 소환수가 받을 값도 친다. 연타면 모두 더한 값이고, 도중에 한이 다 풀리는 것은 보지 않는다). 상태는 바꾸지 않는다.
        /// 실제로 낼 때와 같은 계산(HanFor·Amplified)을 쓴다. 신력이 모자라 못 내는 카드도 계산한다.
        /// </summary>
        public int CardDamage(CardDef card, EnemyUnit enemy) => CardDamage(PreviewPlay(card, enemy), enemy);

        /// <summary>지금 이 카드를 이 넋에게 내면 몇 번 때리는가 (연타의 조건까지 본다)</summary>
        public int CardHitCount(CardDef card, EnemyUnit enemy) => PreviewPlay(card, enemy).HitCount;

        /// <summary>미리 만든 판단 근거로 계산한 한 피해. 이 카드에 맞지 않는 넋이면 0 (전체 카드는 넋마다 물어본다).</summary>
        internal int CardDamage(CardPlayState play, EnemyUnit enemy)
        {
            if (!play.Hits(enemy)) return 0;
            // DealHanDamage를 흉내 낸다: 연타는 소환수를 앞에서부터 하나씩 지우고, 다 지우면 약점이 드러난 본체를 때린다
            int sum = 0, minion = 0, minionHan = enemy.minions.Count > 0 ? enemy.minions[0] : 0;
            bool exposed = enemy.ExposedTurnsLeft > 0;
            for (int hit = 0; hit < play.HitCount; hit++)
            {
                bool shielded = minion < enemy.minions.Count;
                int damage = HanFor(play, enemy, shielded);
                sum += shielded ? damage : Amplified(enemy, damage, exposed);
                if (!shielded) continue;
                minionHan -= damage;
                if (minionHan > 0) continue;
                minion++;
                if (minion < enemy.minions.Count) minionHan = enemy.minions[minion];
                else if (enemy.Def.Summon.ExposedTurns > 0) exposed = true;
            }
            return sum;
        }

        /// <summary>지금 이 카드를 이 넋에게 낸다고 치고 만든 판단 근거 (봇이 방어·뽑기 등도 엔진과 같은 규칙으로 센다)</summary>
        internal CardPlayState PreviewPlay(CardDef card, EnemyUnit enemy) => new CardPlayState(this, card, enemy, paid: false);

        /// <summary>방어·신력·뽑기</summary>
        void GainFromCard(CardPlayState play)
        {
            int ward = play.Sum(AbilityStat.Ward);
            if (ward > 0)
            {
                Player.Ward += ward;
                Emit(CombatEventType.WardGained, amount: ward);
            }

            int power = play.Sum(AbilityStat.Power);
            if (power > 0)
            {
                Player.Power += power;
                Emit(CombatEventType.PowerGained, amount: power);
            }

            int draw = play.Sum(AbilityStat.Draw);
            if (draw > 0)
            {
                int drawn = Deck.Draw(draw, Rules.MaxHandSize);
                if (drawn > 0) Emit(CombatEventType.CardsDrawn, amount: drawn);
                if (drawn < draw && Deck.Hand.Count >= Rules.MaxHandSize) HandFull();
            }
        }

        /// <summary>약속 카드의 빚. 동티는 OnDebtGained를 받은 RunController가 올린다</summary>
        void TakeDebt(int debt)
        {
            DebtGained += debt;
            Say($"빚 +{debt}");
            Emit(CombatEventType.DebtGained, amount: debt);
            OnDebtGained?.Invoke(debt);
        }

        // ================================================================ 한 피해

        /// <summary>카드로 준 한 피해를 처리한다. 소환수가 있으면 소환수가 먼저 받는다.</summary>
        void DealHanDamage(EnemyUnit enemy, int damage)
        {
            var s = enemy.Def.Summon;
            if (enemy.minions.Count > 0 && s != null)
            {
                int minionBefore = enemy.minions[0];
                enemy.minions[0] -= damage;
                Emit(CombatEventType.MinionDamaged, amount: damage, remaining: Math.Max(0, enemy.minions[0]), max: s.MinionHan, index: 0, before: minionBefore, enemy: enemy);
                if (enemy.minions[0] <= 0)
                {
                    enemy.minions.RemoveAt(0);
                    Say(enemy, $"{s.MinionName} 하나를 달랬다. (남은 {enemy.minions.Count}기)");
                    if (enemy.minions.Count == 0 && s.ExposedTurns > 0)
                    {
                        enemy.ExposedTurnsLeft = s.ExposedTurns;
                        Say(enemy, $"{s.MinionName}이(가) 모두 사라졌다. 약점이 드러났다!");
                    }
                }
                else
                {
                    Say(enemy, $"{s.MinionName}에게 {damage} (남은 한 {enemy.minions[0]})");
                }
                return;
            }

            bool exposed = enemy.ExposedTurnsLeft > 0;
            if (WeaknessOpen(enemy, exposed)) Say(enemy, "약점을 찔렀다!");
            if (StaggerDeepens(enemy)) Say(enemy, "탈진한 넋에게 깊이 닿는다!");
            damage = Amplified(enemy, damage, exposed);

            var hit = enemy.TakeDamage(damage);
            Say(enemy, hit.Absorbed > 0 ? $"한 -{hit.Through} (넋의 방어 {hit.Absorbed})" : $"한 -{hit.Through}");
            Emit(CombatEventType.EnemyDamaged, amount: hit.Through, absorbed: hit.Absorbed, remaining: enemy.Han, max: enemy.MaxHp, before: hit.Before, enemy: enemy);
        }

        static bool WeaknessOpen(EnemyUnit enemy, bool exposed) => exposed && enemy.Def.Summon != null && enemy.Def.Summon.ExposedPercent > 0;
        bool StaggerDeepens(EnemyUnit enemy) => enemy.StaggeredTurnsLeft > 0 && Rules.StaggerDamageMultiplier != 1.0;

        /// <summary>약점 노출과 탈진으로 커진 한 피해 (넋의 방어 전). 소환수가 대신 받을 때는 부르지 않는다.</summary>
        /// <param name="exposed">약점이 드러나 있는가</param>
        int Amplified(EnemyUnit enemy, int damage, bool exposed)
        {
            if (WeaknessOpen(enemy, exposed)) damage = damage * enemy.Def.Summon.ExposedPercent / 100;
            if (StaggerDeepens(enemy)) damage = (int)Math.Ceiling(damage * Rules.StaggerDamageMultiplier);
            return damage;
        }

        /// <summary>한이 깎인 뒤: 절반 아래로 처음 내려가면 절반 대사, 다 풀렸으면 다음 단계·승리</summary>
        void AfterHanDamage(EnemyUnit enemy)
        {
            if (enemy.Han > 0 && !enemy.halfSaid && enemy.Han * 2 <= enemy.Def.MaxHan)
            {
                enemy.halfSaid = true;
                SayLines(enemy, PickLines(enemy, enemy.Def.HalfLines, enemy.Def.AltHalfLines));
            }

            if (enemy.Han <= 0) ResolveEnemyDown(enemy);
        }
    }
}
