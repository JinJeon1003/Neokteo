using System;
using System.Linq;

namespace Neokteo.Core
{
    // 카드 효과로 생기는 상태: 공명, 격앙과 폭주, 탈진, 버프·디버프, 지속 부적
    public sealed partial class CombatEngine
    {
        /// <summary>카드 효과 중 상태를 바꾸는 것 (공명·격앙·폭주·감정·탈진·부적·버프/디버프)을 적힌 순서대로 적용한다</summary>
        void ApplyStateAbilities(CardDef card, CardPlayState play)
        {
            foreach (var a in card.Abilities)
                if (play.ConditionMet(a)) ExecuteAbility(a, Player, play.Enemy, card.Name);
        }

        /// <summary>
        /// 상태를 바꾸는 효과 하나를 일으킨다. 달래의 카드와 넋의 카드가 함께 쓴다.
        /// 공격과 카드의 방어·신력·뽑기·빚·쌓임 풀기는 순서와 계산이 따로 있어 여기서 맡지 않는다.
        /// </summary>
        /// <param name="user">효과를 쓴 쪽</param>
        /// <param name="enemy">효과를 받는 넋 (달래의 카드: 고른 넋, 넋의 카드: 그 넋 자신)</param>
        /// <param name="cardName">지속 부적의 이름이 될 카드 이름</param>
        /// <returns>여기서 맡는 효과인가 (맡지만 바뀔 것이 없어도 true)</returns>
        bool ExecuteAbility(Ability a, CombatUnit user, EnemyUnit enemy, string cardName = null)
        {
            bool enemyAlive = enemy.Han > 0;
            switch (a.Kind)
            {
                case AbilityKind.Gain when a.Stat == AbilityStat.Resonance:
                    ChangeResonance(a.Amount);
                    return true;
                case AbilityKind.Gain when a.Stat == AbilityStat.Agitation:
                    if (enemyAlive) ChangeAgitation(enemy, a.Amount);
                    return true;
                case AbilityKind.ForceEnrage:
                    if (enemyAlive && Rules.EnrageAt > 0 && !enemy.Enraged) ChangeAgitation(enemy, Rules.EnrageAt - enemy.Agitation);
                    return true;
                case AbilityKind.SetEmotion:
                    if (enemyAlive) ChangeEmotion(enemy, a.Emotion, user == Player ? "넋의 마음을 돌렸다." : "넋의 마음이 변했다.");
                    return true;
                case AbilityKind.StaggerEnemy:
                    if (enemyAlive) Stagger(enemy);
                    return true;
                case AbilityKind.SpendResonance:
                    ChangeResonance(-Player.Resonance);
                    return true;
                case AbilityKind.Status:
                    if (a.Status.Target == StatusTarget.Player || enemyAlive) ApplyStatus(a.Status, user, enemy, cardName);
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>넋의 감정을 바꾼다. 이미 그 감정이면 아무 일도 없다.</summary>
        void ChangeEmotion(EnemyUnit enemy, Emotion emotion, string message)
        {
            if (enemy.Emotion == emotion) return;
            enemy.Emotion = emotion;
            Say(enemy, message);
            OnEvent?.Invoke(new CombatEvent { Type = CombatEventType.EnemyEmotionShifted, Emotion = enemy.Emotion, EnemyIndex = enemy.Index });
        }

        // ================================================================ 공명·격앙·폭주·탈진

        /// <summary>공명을 바꾼다 (0 ~ ResonanceMax). 실제로 바뀌었을 때만 알린다.</summary>
        void ChangeResonance(int delta)
        {
            int before = Player.Resonance;
            Player.Resonance = Math.Max(0, Math.Min(Rules.ResonanceMax, Player.Resonance + delta));
            if (Player.Resonance == before) return;
            Say($"공명 {(Player.Resonance > before ? "+" : "")}{Player.Resonance - before} ({Player.Resonance})");
            Emit(CombatEventType.ResonanceChanged, amount: Player.Resonance - before, remaining: Player.Resonance);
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

        // ================================================================ 버프·디버프

        /// <summary>
        /// 버프·디버프 모듈을 붙인다. 넋이 대상이면 enemy에게 (카드: 고른 넋, 넋의 행동: 그 넋 자신). 지속 부적이면 자리에 놓는다.
        /// 넋이 붙이면 fresh를 켠다: 유지형이 써 보기도 전에 그 차례 끝에 줄어드는 것을 막는다.
        /// </summary>
        void ApplyStatus(StatusModule m, CombatUnit user, EnemyUnit enemy, string cardName = null)
        {
            if (m.Amount == 0) return;
            if (m.Talisman)
            {
                PlaceTalisman(cardName ?? "", m);
                return;
            }
            bool toPlayer = m.Target == StatusTarget.Player;
            CombatUnit unit = toPlayer ? (CombatUnit)Player : enemy;
            unit.statuses.Add(new StatusEffect(m.Kind, m.Amount, m.Turns) { fresh = user != Player });
            string text = $"{unit.Name}: {StatusModuleText.Describe(m.Kind, m.Amount, m.Turns)}";
            if (toPlayer) Say(text); else Say(enemy, text);
            OnEvent?.Invoke(new CombatEvent
            {
                Type = CombatEventType.StatusApplied, Status = m.Kind, Amount = m.Amount, Remaining = m.Turns,
                EnemyIndex = toPlayer ? -1 : enemy.Index,
            });
        }

        /// <summary>발동형: 이 종류가 한 번 발동했다. 남은 턴을 1씩 줄인다 (부적은 하나씩 발동하므로 TriggerTalismans가 줄인다).</summary>
        void SpendStatus(CombatUnit unit, StatusKind kind)
        {
            for (int i = unit.statuses.Count - 1; i >= 0; i--)
                if (unit.statuses[i].Kind == kind && !unit.statuses[i].IsTalisman) CountDown(unit, unit.statuses[i]);
        }

        /// <summary>유지형(주는피해·받는피해, 호소를 줄이는 부적): 넋들의 차례가 다 끝났다. 이번 차례에 막 붙은 것은 다음부터 줄인다.</summary>
        void TickStatuses(CombatUnit unit)
        {
            for (int i = unit.statuses.Count - 1; i >= 0; i--)
            {
                var s = unit.statuses[i];
                if (s.Kind != StatusKind.DamageDealt && s.Kind != StatusKind.DamageTaken) continue;
                if (s.fresh) s.fresh = false;
                else CountDown(unit, s);
            }
        }

        /// <summary>남은 턴을 1 줄이고, 다했으면 뗀다 (전투 내내 가는 것은 그대로). 버프·디버프·부적의 턴은 모두 여기서만 줄어든다.</summary>
        void CountDown(CombatUnit unit, StatusEffect s)
        {
            if (s.TurnsLeft <= 0) return;
            s.TurnsLeft--;
            if (s.TurnsLeft > 0) return;
            if (s.IsTalisman) RemoveTalisman(s, "부적의 힘이 다했다.");
            else unit.statuses.Remove(s);
        }

        /// <summary>내 턴 시작의 턴방어 (부적의 방어는 TriggerTalismans)</summary>
        void TriggerPlayerTurnWard()
        {
            int ward = Player.StatusSum(StatusKind.TurnWard, talismans: false);
            if (ward <= 0) return;
            SpendStatus(Player, StatusKind.TurnWard);
            Player.Ward += ward;
            Say($"턴방어: 방어 +{ward}");
            Emit(CombatEventType.WardGained, amount: ward);
        }

        /// <summary>내 차례 끝의 턴피해. 방어로 막을 수 없다. 쓰러졌는지는 CheckDefeat로 확인한다.</summary>
        void TriggerPlayerTurnDamage()
        {
            int damage = Player.StatusSum(StatusKind.TurnDamage);
            if (damage <= 0) return;
            SpendStatus(Player, StatusKind.TurnDamage);
            var hit = Player.TakeDamage(damage, ignoreWard: true);
            Say($"턴피해: 정신력 -{damage}");
            Emit(CombatEventType.PlayerHit, amount: damage, remaining: Player.Sanity, max: Player.MaxSanity, source: HitSource.Status, before: hit.Before);
        }

        /// <summary>넋의 차례 끝의 턴피해. 넋의 방어·소환수·약점·탈진과 상관없이 한을 그대로 깎는다. 여기서 넋이 떠나거나 단계가 바뀔 수 있다.</summary>
        void TriggerEnemyTurnDamage(EnemyUnit enemy)
        {
            int damage = enemy.StatusSum(StatusKind.TurnDamage);
            if (damage <= 0) return;
            SpendStatus(enemy, StatusKind.TurnDamage);
            var hit = enemy.TakeDamage(damage, ignoreWard: true);
            Say(enemy, $"턴피해: 한 -{damage}");
            Emit(CombatEventType.EnemyDamaged, amount: damage, remaining: enemy.Han, max: enemy.MaxHp, source: HitSource.Status, before: hit.Before, enemy: enemy);
            AfterHanDamage(enemy);
        }

        // ================================================================ 지속 부적 (자리를 차지하는 버프)

        /// <summary>지속 부적을 놓는다. 자리(TalismanMax)가 차 있으면 턴 수가 있는 부적부터, 없으면 가장 오래된 부적이 사라진다.</summary>
        void PlaceTalisman(string name, StatusModule m)
        {
            if (Rules.TalismanMax <= 0) return;
            for (var placed = Player.Talismans; placed.Count >= Rules.TalismanMax; placed = Player.Talismans)
                RemoveTalisman(placed.FirstOrDefault(t => t.TurnsLeft > 0) ?? placed[0], "부적이 바래 사라진다.");

            Player.statuses.Add(new StatusEffect(m.Kind, m.Amount, m.Turns, name));
            int count = Player.Talismans.Count;
            Say($"[{name}] 부적을 붙였다.");
            Emit(CombatEventType.TalismanPlaced, index: count - 1, remaining: count, text: name, amount: Math.Abs(m.Amount));
        }

        void RemoveTalisman(StatusEffect t, string reason)
        {
            int index = TalismanIndex(t);
            Player.statuses.Remove(t);
            Say($"[{t.TalismanName}] {reason}");
            Emit(CombatEventType.TalismanExpired, index: index, remaining: Player.Talismans.Count, text: t.TalismanName);
        }

        /// <summary>놓인 부적 가운데 몇 번째 자리인가</summary>
        int TalismanIndex(StatusEffect t) => Player.statuses.TakeWhile(s => s != t).Count(s => s.IsTalisman);

        /// <summary>부적 하나가 일했음을 알린다</summary>
        void TalismanTriggered(StatusEffect t) =>
            Emit(CombatEventType.TalismanTriggered, index: TalismanIndex(t), amount: Math.Abs(t.Amount), text: t.TalismanName);

        /// <summary>
        /// 내 턴 시작에 발동형 부적이 놓인 순서대로 하나씩 발동한다 (방어, 가장 왼쪽 넋의 한 풀기).
        /// 턴 수가 있으면 발동할 때마다 줄어서, 적힌 턴 수만큼 발동하고 사라진다. 마지막 넋을 보내면 거기서 멈춘다.
        /// </summary>
        void TriggerTalismans()
        {
            foreach (var t in Player.Talismans)
            {
                if (t.Kind == StatusKind.TurnWard)
                {
                    TalismanTriggered(t);
                    Player.Ward += t.Amount;
                    Say($"[{t.TalismanName}] 방어 +{t.Amount}");
                    Emit(CombatEventType.WardGained, amount: t.Amount);
                }
                else if (t.Kind == StatusKind.TurnHan && Phase == CombatPhase.PlayerTurn)
                {
                    TalismanTriggered(t);
                    Say($"[{t.TalismanName}]");
                    var enemy = Target;
                    DealHanDamage(enemy, t.Amount);
                    AfterHanDamage(enemy);
                }
                else continue;

                if (Phase == CombatPhase.PlayerTurn) CountDown(Player, t);
            }
        }
    }
}
