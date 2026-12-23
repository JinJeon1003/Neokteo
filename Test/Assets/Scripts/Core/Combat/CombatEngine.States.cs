using System;

namespace Neokteo.Core
{
    // 카드 효과로 생기는 상태: 공명, 격앙과 폭주, 탈진, 지속 부적
    public sealed partial class CombatEngine
    {
        /// <summary>카드 효과 중 수치가 아닌 것 (공명·격앙·폭주·감정·탈진·부적)을 적용한다</summary>
        void ApplyStateEffects(CardDef card, PlayContext ctx)
        {
            var enemy = ctx.Enemy;
            foreach (var e in card.Effects)
            {
                if (!ctx.Active(e)) continue;
                bool enemyAlive = enemy.Han > 0;
                switch (e.Kind)
                {
                    case CardEffectKind.Gain:
                        if (e.Stat == EffectStat.Resonance) ChangeResonance(e.Amount);
                        else if (e.Stat == EffectStat.Agitation && enemyAlive) ChangeAgitation(enemy, e.Amount);
                        break;
                    case CardEffectKind.ForceEnrage:
                        if (enemyAlive && Rules.EnrageAt > 0 && !enemy.Enraged) ChangeAgitation(enemy, Rules.EnrageAt - enemy.Agitation);
                        break;
                    case CardEffectKind.SetEmotion:
                        if (!enemyAlive || enemy.Emotion == e.Emotion) break;
                        enemy.Emotion = e.Emotion;
                        Say(enemy, "넋의 마음을 돌렸다.");
                        OnEvent?.Invoke(new CombatEvent { Type = CombatEventType.EnemyEmotionShifted, Emotion = enemy.Emotion, EnemyIndex = enemy.Index });
                        break;
                    case CardEffectKind.StaggerEnemy:
                        if (enemyAlive) Stagger(enemy);
                        break;
                    case CardEffectKind.Talisman:
                        PlaceTalisman(card.Name, e);
                        break;
                }
            }
        }

        // ================================================================ 공명·격앙·폭주·탈진

        /// <summary>공명을 바꾼다 (0 ~ ResonanceMax). 실제로 바뀌었을 때만 알린다.</summary>
        void ChangeResonance(int delta)
        {
            int before = Resonance;
            Resonance = Math.Max(0, Math.Min(Rules.ResonanceMax, Resonance + delta));
            if (Resonance == before) return;
            Say($"공명 {(Resonance > before ? "+" : "")}{Resonance - before} ({Resonance})");
            Emit(CombatEventType.ResonanceChanged, amount: Resonance - before, remaining: Resonance);
        }

        /// <summary>카드 효과로 격앙을 바꾼다. 폭주 문턱을 넘으면 폭주한다.</summary>
        void ChangeAgitation(EnemyUnit enemy, int delta)
        {
            int before = enemy.Agitation;
            enemy.Agitation = Math.Max(0, enemy.Agitation + delta);
            if (enemy.Agitation == before) return;
            Say(enemy, $"넋의 격앙 {(enemy.Agitation > before ? "+" : "")}{enemy.Agitation - before} ({enemy.Agitation})");
            Emit(CombatEventType.AgitationChanged, amount: enemy.Agitation - before, remaining: enemy.Agitation, enemy: enemy);
            int at = Rules.EnrageAt;
            if (at > 0 && before < at && enemy.Agitation >= at)
            {
                Say(enemy, "넋이 폭주한다! 다음 호소가 거세진다.");
                Emit(CombatEventType.EnemyEnraged, remaining: enemy.Agitation, enemy: enemy);
            }
        }

        /// <summary>폭주한 호소를 쏟은 뒤 격앙이 가라앉는다.</summary>
        void Calm(EnemyUnit enemy)
        {
            enemy.Agitation = 0;
            Say(enemy, "넋의 격앙이 가라앉는다.");
            Emit(CombatEventType.EnemyCalmed, enemy: enemy);
        }

        /// <summary>넋을 탈진시킨다 (이미 탈진 중이면 남은 턴을 늘리지 않고 다시 채운다)</summary>
        void Stagger(EnemyUnit enemy)
        {
            if (Rules.StaggerTurns <= 0) return;
            enemy.StaggeredTurnsLeft = Math.Max(enemy.StaggeredTurnsLeft, Rules.StaggerTurns);
            Say(enemy, $"넋이 탈진했다! ({enemy.StaggeredTurnsLeft}턴 동안 행동하지 못하고, 한이 더 크게 풀린다)");
            Emit(CombatEventType.EnemyStaggered, remaining: enemy.StaggeredTurnsLeft, enemy: enemy);
        }

        // ================================================================ 지속 부적

        /// <summary>지속 부적을 놓는다. 자리(TalismanMax)가 차 있으면 가장 오래된 부적이 사라진다.</summary>
        void PlaceTalisman(string name, CardEffect e)
        {
            if (Rules.TalismanMax <= 0) return;
            while (talismans.Count >= Rules.TalismanMax)
            {
                var old = talismans[0];
                talismans.RemoveAt(0);
                Say($"[{old.Name}] 부적이 바래 사라진다.");
                Emit(CombatEventType.TalismanExpired, index: 0, remaining: talismans.Count, text: old.Name);
            }
            talismans.Add(new ActiveTalisman { Name = name, Kind = e.Talisman, Amount = e.Amount, TurnsLeft = e.Turns });
            Say($"[{name}] 부적을 붙였다.");
            Emit(CombatEventType.TalismanPlaced, index: talismans.Count - 1, remaining: talismans.Count, text: name, amount: e.Amount);
        }

        /// <summary>내 턴 시작에 지속 부적이 발동한다 (방어, 가장 왼쪽 넋의 한 풀기)</summary>
        void TriggerTalismans()
        {
            for (int i = 0; i < talismans.Count; i++)
            {
                var t = talismans[i];
                if (t.Kind == TalismanKind.TurnWard)
                {
                    Emit(CombatEventType.TalismanTriggered, index: i, amount: t.Amount, text: t.Name);
                    Ward += t.Amount;
                    Say($"[{t.Name}] 방어 +{t.Amount}");
                    Emit(CombatEventType.WardGained, amount: t.Amount);
                }
                else if (t.Kind == TalismanKind.TurnHan && Phase == CombatPhase.PlayerTurn)
                {
                    Emit(CombatEventType.TalismanTriggered, index: i, amount: t.Amount, text: t.Name);
                    Say($"[{t.Name}]");
                    var enemy = Target;
                    DealHanDamage(enemy, t.Amount);
                    AfterHanDamage(enemy);
                }
            }
        }

        /// <summary>넋의 차례가 끝날 때 턴 수가 있는 부적의 남은 턴을 줄인다</summary>
        void TickTalismans()
        {
            for (int i = talismans.Count - 1; i >= 0; i--)
            {
                var t = talismans[i];
                if (t.TurnsLeft <= 0) continue;
                t.TurnsLeft--;
                if (t.TurnsLeft > 0) continue;
                talismans.RemoveAt(i);
                Say($"[{t.Name}] 부적의 힘이 다했다.");
                Emit(CombatEventType.TalismanExpired, index: i, remaining: talismans.Count, text: t.Name);
            }
        }

        /// <summary>놓인 부적 중 이 종류의 양을 모두 더한다. 없으면 0.</summary>
        int TalismanSum(TalismanKind kind)
        {
            int sum = 0;
            foreach (var t in talismans) if (t.Kind == kind) sum += t.Amount;
            return sum;
        }
    }
}
