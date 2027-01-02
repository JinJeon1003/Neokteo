using System;

namespace Neokteo.Core
{
    // 넋의 행동: 예고(의도), 호소 피해와 내가 맞는 처리, 공양으로 막기
    public sealed partial class CombatEngine
    {
        // ================================================================ 예고된 행동

        /// <summary>예고된 호소의 피해 (격앙·쌓임·폭주 반영, 방어 전. 연타면 모두 더한 값). 호소가 아니면 0.</summary>
        public int EnemyAttackDamage(EnemyUnit enemy) =>
            enemy.CurrentIntent.IsAttack ? EnemyAttackDamage(enemy, enemy.Stacks, enemy.Agitation) : 0;

        /// <summary>지금 이 넋을 폭주시키면 될 호소 피해 (이미 폭주했으면 그대로). 호소가 아니면 0.</summary>
        internal int EnemyAttackDamageIfEnraged(EnemyUnit enemy) =>
            enemy.CurrentIntent.IsAttack ? EnemyAttackDamage(enemy, enemy.Stacks, Math.Max(enemy.Agitation, Rules.EnrageAt)) : 0;

        /// <summary>호소 한 번의 피해를 모두 더한 값 (연타면 여러 대)</summary>
        int EnemyAttackDamage(EnemyUnit enemy, int stacks, int agitation)
        {
            int sum = 0;
            for (int hit = 0; hit < enemy.CurrentIntent.HitCount; hit++) sum += EnemyHitDamage(enemy, hit, stacks, agitation);
            return sum;
        }

        /// <summary>
        /// 쌓임과 격앙이 이만큼이라고 치고 계산한 호소 한 대의 피해 (IncomingSanityLoss가 앞으로 늘어날 쌓임을 넣어 본다).
        /// (기본 + 격앙 + 쌓임) × 폭주 배율 + 넋의 주는피해 + 내 받는피해 (호소를 줄이는 부적도 여기 든다). 0보다 작아지지 않는다.
        /// 연타에서 격앙·쌓임은 첫 대에만 붙고, 폭주 배율과 버프·디버프는 한 대마다 붙는다.
        /// </summary>
        /// <param name="hit">몇 번째 대인가 (0부터)</param>
        /// <param name="extraTaken">앞선 넋이 이번 차례에 새로 붙일 받는피해 (IncomingSanityLoss가 넣어 본다)</param>
        int EnemyHitDamage(EnemyUnit enemy, int hit, int stacks, int agitation, int extraTaken = 0)
        {
            int stackBonus = enemy.Def.Stack != null ? stacks * enemy.Def.Stack.DamagePerStack : 0;
            int damage = enemy.CurrentIntent.AttackAmount;
            if (hit == 0) damage += agitation * Rules.AgitationAttackBonus + stackBonus;
            if (Rules.EnrageAt > 0 && agitation >= Rules.EnrageAt) damage = (int)Math.Ceiling(damage * Rules.EnrageMultiplier);
            damage += enemy.StatusSum(StatusKind.DamageDealt) + Player.StatusSum(StatusKind.DamageTaken) + extraTaken;
            return Math.Max(0, damage);
        }

        /// <summary>
        /// 지금 턴을 끝내면 넋의 차례에 잃을 정신력 (방어 반영). 상태는 바꾸지 않는다.
        /// 도중에 쓰러지더라도 끝까지 더한다 (다 막으려면 얼마가 필요한지 보여 주려고).
        /// EndTurn의 순서(내 턴피해 → 왼쪽 넋부터 호소 → 디버프 → 소환수 → 쌓임 폭발)를 그대로 따라 계산한다.
        /// </summary>
        /// <param name="without">이 넋은 없다고 치고 계산한다 (이 넋을 보내거나 막으면 얼마나 줄어드는지 볼 때)</param>
        public int IncomingSanityLoss(EnemyUnit without = null)
        {
            if (Phase != CombatPhase.PlayerTurn) return 0;
            int ward = Player.Ward;
            int loss = Player.StatusSum(StatusKind.TurnDamage);   // 방어로 못 막는다
            int extraTaken = 0;

            // HitPlayer를 흉내 낸다: 남은 방어로 막고, 뚫린 만큼 잃을 정신력에 더한다
            int Hit(int damage)
            {
                int absorbed = Math.Min(ward, damage);
                ward -= absorbed;
                loss += damage - absorbed;
                return damage - absorbed;
            }

            foreach (var enemy in enemies)
            {
                if (enemy.Down || enemy == without) continue;
                int stacks = enemy.Stacks;
                var st = enemy.Def.Stack;
                if (enemy.CurrentIntent.IsAttack && !enemy.intentAppeased && enemy.StaggeredTurnsLeft == 0)
                {
                    int through = 0;
                    for (int hit = 0; hit < enemy.CurrentIntent.HitCount; hit++)
                        through += Hit(EnemyHitDamage(enemy, hit, stacks, enemy.Agitation, extraTaken));
                    if (through > 0 && st != null) stacks += st.GainOnDamage;
                }
                if (!enemy.intentAppeased && enemy.StaggeredTurnsLeft == 0)
                    foreach (var m in enemy.CurrentIntent.Statuses)
                        if (m.Target == StatusTarget.Player && m.Kind == StatusKind.DamageTaken) extraTaken += m.Amount;

                var s = enemy.Def.Summon;
                if (s != null && enemy.minions.Count > 0 && s.MinionDamage > 0) Hit(s.MinionDamage * enemy.minions.Count);

                if (st != null)
                {
                    stacks += st.GainPerTurn;
                    if (st.Threshold > 0 && stacks >= st.Threshold) Hit(st.BurstDamage);
                }
            }
            return loss;
        }

        // ================================================================ 행동하기

        /// <summary>
        /// 예고한 카드를 쓴다: 효과를 적힌 순서대로 일으킨다. 공양으로 막혔거나 호소에 내가 쓰러지면 뒤의 효과는 일어나지 않는다.
        /// </summary>
        void ExecuteIntent(EnemyUnit enemy)
        {
            var card = enemy.CurrentIntent;
            if (card.Abilities.Length == 0) Say(enemy, "넋이 가만히 머문다.");
            if (!string.IsNullOrEmpty(card.Name)) Say(enemy, $"[{card.Name}]");
            else if (card.IsCling) Say(enemy, "넋이 매달린다.");
            foreach (var a in card.Abilities)
            {
                switch (a.Kind)
                {
                    case AbilityKind.Attack:
                        ExecuteEnemyAttack(enemy);
                        if (enemy.intentAppeased || Phase != CombatPhase.PlayerTurn) return;
                        break;
                    case AbilityKind.MultiHit: break;   // 호소가 읽어서 쓴다 (HitCount)
                    default:
                        if (!ExecuteAbility(a, enemy, enemy))
                            CoreLog.Warn($"[전투] 넋 '{enemy.Def.Name}'의 카드에 넋이 쓸 수 없는 효과 {a.Kind}가 있어 건너뛴다.");
                        break;
                }
            }
        }

        /// <summary>
        /// 호소: 정신력 피해를 준다. 폭주한 호소는 공양으로 막혀도 격앙이 0으로 돌아가고, 방어로 다 막아 내면 넋이 탈진한다.
        /// 연타면 한 대씩 때린다. 탈진과 쌓임은 연타를 통틀어 한 번만 본다.
        /// </summary>
        void ExecuteEnemyAttack(EnemyUnit enemy)
        {
            bool enraged = enemy.Enraged;
            if (enemy.intentAppeased)
            {
                Say(enemy, "공양을 받은 넋이 호소를 거둔다.");   // 공양 때 IntentAppeased를 이미 냈다
                if (enraged) Calm(enemy);
                return;
            }
            int reduce = 0;
            foreach (var t in Player.Talismans)
            {
                if (t.Kind != StatusKind.DamageTaken) continue;
                reduce -= t.Amount;
                TalismanTriggered(t);
            }
            if (reduce > 0) Say($"부적이 호소를 누그러뜨린다. (-{reduce})");
            int through = 0;
            for (int hit = 0; hit < enemy.CurrentIntent.HitCount && Player.Sanity > 0; hit++)
                through += HitPlayer(EnemyHitDamage(enemy, hit, enemy.Stacks, enemy.Agitation), enraged ? "폭주한 넋의 호소" : "넋의 호소", HitSource.Enemy, enemy);
            if (enraged) Calm(enemy);
            // 폭주한 호소를 방어로 다 막아 내면 넋이 지쳐 쓰러진다
            if (enraged && through == 0 && Phase == CombatPhase.PlayerTurn) Stagger(enemy);
            if (through > 0 && enemy.Def.Stack != null && enemy.Def.Stack.GainOnDamage > 0)
            {
                enemy.Stacks += enemy.Def.Stack.GainOnDamage;
                Say(enemy, $"{enemy.Def.Stack.Name}이(가) 쌓인다. ({enemy.Stacks})");
                Emit(CombatEventType.StacksChanged, amount: enemy.Def.Stack.GainOnDamage, remaining: enemy.Stacks, enemy: enemy);
            }
            CheckDefeat();
        }

        /// <summary>넋(소환수·쌓임 포함)이 정신력 피해를 준다 (방어 적용). 쓰러졌는지는 CheckDefeat로 확인한다.</summary>
        /// <returns>방어를 뚫고 들어간 피해</returns>
        int HitPlayer(int damage, string label, HitSource source, EnemyUnit enemy)
        {
            var hit = Player.TakeDamage(damage);
            Say(enemy, $"{label} {damage} (방어 {hit.Absorbed}) → 정신력 -{hit.Through}");
            Emit(CombatEventType.PlayerHit, amount: damage, absorbed: hit.Absorbed, remaining: Player.Sanity, max: Player.MaxSanity, source: source, before: hit.Before, enemy: enemy);
            return hit.Through;
        }

        /// <summary>정신력이 바닥났으면 패배로 끝낸다. 끝났으면 true.</summary>
        bool CheckDefeat()
        {
            if (Player.Sanity > 0 || Phase == CombatPhase.Defeat) return Phase == CombatPhase.Defeat;
            Phase = CombatPhase.Defeat;
            Say("정신력이 바닥났다. 퇴각한다.");
            Emit(CombatEventType.PlayerDefeated);
            return true;
        }

        // ================================================================ 공양

        /// <summary>예고된 강한 호소를 막는 공양 비용 (유물 반영)</summary>
        public int AppeaseCost(EnemyUnit enemy) => Math.Max(0, enemy.CurrentIntent.AppeaseCost + RelicSum(r => r.Sum(ModifierKind.AppeaseCost)));

        /// <summary>정신력을 치르고 이 넋의 이번 강한 호소를 막을 수 있는가 (공양)</summary>
        public bool CanAppease(EnemyUnit enemy)
        {
            if (Phase != CombatPhase.PlayerTurn || !CanTarget(enemy) || enemy.intentAppeased || enemy.StaggeredTurnsLeft > 0) return false;
            var intent = enemy.CurrentIntent;
            return intent.IsAttack && intent.AppeaseCost > 0 && Player.Sanity > AppeaseCost(enemy);
        }

        /// <summary>공양: 고른 넋의 이번 호소만 막는다. 대상을 비우면 가장 왼쪽 넋(Target).</summary>
        public bool Appease(EnemyUnit enemy = null)
        {
            enemy = enemy ?? Target;
            if (!CanAppease(enemy)) return false;
            int cost = AppeaseCost(enemy);
            Player.Sanity -= cost;
            enemy.intentAppeased = true;
            if (cost < enemy.CurrentIntent.AppeaseCost)
                RelicTriggered(r => r.Sum(ModifierKind.AppeaseCost), $"공양 비용 -{enemy.CurrentIntent.AppeaseCost - cost}");
            Say(enemy, $"공양: 정신력 -{cost}. 강한 호소를 막는다.");
            if (cost > 0) Emit(CombatEventType.SanityPaid, amount: cost, remaining: Player.Sanity, max: Player.MaxSanity);
            Emit(CombatEventType.IntentAppeased, enemy: enemy);
            return true;
        }
    }
}
