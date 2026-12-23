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
            return c.Cost <= Power && c.SanityCost < Sanity;
        }

        /// <summary>손패의 카드를 고른 넋에게 낸다. 대상을 비우면 가장 왼쪽 넋(Target). 낼 수 없거나 떠난 넋이면 false.</summary>
        public bool PlayCard(int handIndex, EnemyUnit enemy = null)
        {
            enemy = enemy ?? Target;
            if (!CanPlay(handIndex) || !CanTarget(enemy)) return false;

            var card = PayCost(handIndex, enemy);
            var ctx = new PlayContext(this, enemy);
            JudgeEmotion(card, ctx);

            DealCardDamage(card, ctx);
            GainFromCard(card, ctx);
            ApplyStateEffects(card, ctx);
            if (card.ReduceStacks > 0) ReduceEnemyStacks(enemy, card.ReduceStacks);
            if (card.Debt > 0) TakeDebt(card.Debt);

            // 절반 대사, 다음 단계, 승리 (모두 맞은 뒤에 왼쪽부터 본다)
            foreach (var hit in ctx.Hit) AfterHanDamage(hit);
            return true;
        }

        // ================================================================ 카드 한 장의 단계

        /// <summary>
        /// 카드 한 장을 내는 동안의 판단 근거. 효과의 비례·조건은 카드를 낸 순간의 상태로 본다
        /// (이 카드로 오른 공명은 다음 카드부터 반영된다).
        /// </summary>
        sealed class PlayContext
        {
            /// <summary>카드가 향하는 넋</summary>
            public readonly EnemyUnit Enemy;
            /// <summary>이 카드의 한 피해를 받는 넋 (왼쪽부터). 보통은 Enemy 하나, 전체 카드면 남은 넋 모두</summary>
            public readonly List<EnemyUnit> Hit = new List<EnemyUnit>();
            readonly int resonance, agitation, talismans;
            readonly bool enraged, staggered;

            /// <summary>감정이 맞았나 / 어긋났나 (JudgeEmotion이 정한다. 감정이 없는 카드는 둘 다 false)</summary>
            public bool Matched, Missed;

            /// <summary>카드를 낸 순간의 공명·격앙·부적 수와 폭주·탈진 여부를 찍어 둔다. 감정 판정(JudgeEmotion)보다 먼저 만들어야 한다.</summary>
            public PlayContext(CombatEngine c, EnemyUnit enemy)
            {
                Enemy = enemy;
                resonance = c.Resonance;
                agitation = enemy.Agitation;
                talismans = c.talismans.Count;
                enraged = enemy.Enraged;
                staggered = enemy.StaggeredTurnsLeft > 0;
            }

            /// <summary>효과의 조건이 맞는가</summary>
            public bool Active(CardEffect e)
            {
                switch (e.Condition)
                {
                    case EffectCondition.Matched: return Matched;
                    case EffectCondition.Missed: return Missed;
                    case EffectCondition.Enraged: return enraged;
                    case EffectCondition.Staggered: return staggered;
                    default: return true;
                }
            }

            /// <summary>"공명 1당" 같은 비례를 반영한 양</summary>
            int Scaled(CardEffect e)
            {
                switch (e.Per)
                {
                    case EffectScale.Resonance: return e.Amount * resonance;
                    case EffectScale.Agitation: return e.Amount * agitation;
                    case EffectScale.Talismans: return e.Amount * talismans;
                    default: return e.Amount;
                }
            }

            /// <summary>카드 효과가 더해 주는 수치의 합 (조건이 맞는 것만)</summary>
            public int Sum(CardDef card, EffectStat stat)
            {
                int sum = 0;
                foreach (var e in card.Effects)
                    if (e.Kind == CardEffectKind.Gain && e.Stat == stat && Active(e)) sum += Scaled(e);
                return sum;
            }
        }

        /// <summary>카드를 손패에서 빼고 신력·정신력을 치른다</summary>
        CardDef PayCost(int handIndex, EnemyUnit enemy)
        {
            var card = Deck.Hand[handIndex];
            Deck.Play(handIndex, card.Exhaust);

            Power -= card.Cost;
            Sanity -= card.SanityCost;
            Say($"[{card.Name}]");
            OnEvent?.Invoke(new CombatEvent { Type = CombatEventType.CardPlayed, Card = card, HandIndex = handIndex, EnemyIndex = enemy.Index });
            if (card.SanityCost > 0)
                Emit(CombatEventType.SanityPaid, amount: card.SanityCost, remaining: Sanity, max: MaxSanity);
            return card;
        }

        /// <summary>감정 상성: 맞으면 공명 +1, 어긋나면 공명이 줄고 넋이 격앙된다</summary>
        void JudgeEmotion(CardDef card, PlayContext ctx)
        {
            if (!card.MatchEmotion.HasValue) return;
            var enemy = ctx.Enemy;

            if (card.MatchEmotion.Value == enemy.Emotion)
            {
                ctx.Matched = true;
                Say("감정이 맞았다. 마음이 닿는다.");
                Emit(CombatEventType.EmotionMatched, enemy: enemy);
                int matchWard = RelicSum(RelicEffectType.MatchWard);
                if (matchWard > 0)
                {
                    Ward += matchWard;
                    RelicTriggered(RelicEffectType.MatchWard, $"방어 +{matchWard}");
                    Emit(CombatEventType.WardGained, amount: matchWard);
                }
                ChangeResonance(1);
            }
            else if (missGuardsLeft > 0)
            {
                ctx.Missed = true;
                ChangeResonance(-Rules.ResonanceMissLoss);
                missGuardsLeft--;
                Say("감정이 어긋났다.");
                RelicTriggered(RelicEffectType.MissGuard, "넋이 격앙되지 않는다.");
            }
            else
            {
                ctx.Missed = true;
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

        /// <summary>한 피해 = (카드 + 효과) × 감정 배율 + 위기 유물. 전체 카드면 고른 넋으로 정한 이 값을 모든 넋이 받는다.</summary>
        void DealCardDamage(CardDef card, PlayContext ctx)
        {
            int damage = card.HanDamage + ctx.Sum(card, EffectStat.Han);
            if (ctx.Matched) damage = (int)Math.Ceiling(damage * Rules.MatchMultiplier);

            int lowBonus = RelicSum(RelicEffectType.LowSanityDamage);
            if (damage > 0 && lowBonus > 0 && LowSanity)
            {
                damage += lowBonus;
                RelicTriggered(RelicEffectType.LowSanityDamage, $"위기의 힘: 한 피해 +{lowBonus}");
            }

            bool all = Array.Exists(card.Effects, e => e.Kind == CardEffectKind.HitAll && ctx.Active(e));
            foreach (var enemy in enemies)
                if (enemy == ctx.Enemy || (all && !enemy.Down)) ctx.Hit.Add(enemy);

            if (damage <= 0) return;
            foreach (var enemy in ctx.Hit) DealHanDamage(enemy, damage);
        }

        /// <summary>방어·신력·뽑기</summary>
        void GainFromCard(CardDef card, PlayContext ctx)
        {
            int ward = card.Ward + ctx.Sum(card, EffectStat.Ward);
            if (ward > 0)
            {
                Ward += ward;
                Emit(CombatEventType.WardGained, amount: ward);
            }

            int power = card.GainPower + ctx.Sum(card, EffectStat.Power);
            if (power > 0)
            {
                Power += power;
                Emit(CombatEventType.PowerGained, amount: power);
            }

            int draw = card.Draw + ctx.Sum(card, EffectStat.Draw);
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

            if (enemy.ExposedTurnsLeft > 0 && s != null && s.ExposedPercent > 0)
            {
                damage = damage * s.ExposedPercent / 100;
                Say(enemy, "약점을 찔렀다!");
            }
            if (enemy.StaggeredTurnsLeft > 0 && Rules.StaggerDamageMultiplier != 1.0)
            {
                damage = (int)Math.Ceiling(damage * Rules.StaggerDamageMultiplier);
                Say(enemy, "탈진한 넋에게 깊이 닿는다!");
            }

            int absorbed = Math.Min(enemy.Ward, damage);
            enemy.Ward -= absorbed;
            int through = damage - absorbed;
            int hanBefore = enemy.Han;
            enemy.Han = Math.Max(0, enemy.Han - through);
            Say(enemy, absorbed > 0 ? $"한 -{through} (넋의 방어 {absorbed})" : $"한 -{through}");
            Emit(CombatEventType.EnemyDamaged, amount: through, absorbed: absorbed, remaining: enemy.Han, max: enemy.Def.MaxHan, before: hanBefore, enemy: enemy);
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
