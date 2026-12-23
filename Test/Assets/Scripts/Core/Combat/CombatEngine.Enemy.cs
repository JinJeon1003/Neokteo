using System;

namespace Neokteo.Core
{
    // 넋의 행동: 예고(의도), 호소 피해와 내가 맞는 처리, 공양으로 막기
    public sealed partial class CombatEngine
    {
        // ================================================================ 예고된 행동

        /// <summary>예고된 호소의 피해 (격앙·쌓임·폭주 반영, 방어 전). 호소가 아니면 0.</summary>
        public int WailDamage(EnemyUnit enemy) =>
            enemy.CurrentIntent.Type == IntentType.Wail ? WailDamage(enemy, enemy.Stacks) : 0;

        /// <summary>
        /// 쌓임이 stacks라고 치고 계산한 호소 피해 (IncomingSanityLoss가 앞으로 늘어날 쌓임을 넣어 본다).
        /// (기본 + 격앙 + 쌓임) × 폭주 배율 - 부적의 호소 감소. 0보다 작아지지 않는다.
        /// </summary>
        int WailDamage(EnemyUnit enemy, int stacks)
        {
            int stackBonus = enemy.Def.Stack != null ? stacks * enemy.Def.Stack.DamagePerStack : 0;
            int damage = enemy.CurrentIntent.Value + enemy.Agitation * Rules.AgitationAttackBonus + stackBonus;
            if (enemy.Enraged) damage = (int)Math.Ceiling(damage * Rules.EnrageMultiplier);
            return Math.Max(0, damage - TalismanSum(TalismanKind.WailReduce));
        }

        /// <summary>
        /// 지금 턴을 끝내면 넋의 차례에 잃을 정신력 (방어 반영). 상태는 바꾸지 않는다.
        /// 도중에 쓰러지더라도 끝까지 더한다 (다 막으려면 얼마가 필요한지 보여 주려고).
        /// EndTurn의 순서(왼쪽 넋부터 호소 → 소환수 → 쌓임 폭발)를 그대로 따라 계산한다.
        /// </summary>
        /// <param name="without">이 넋은 없다고 치고 계산한다 (이 넋을 보내거나 막으면 얼마나 줄어드는지 볼 때)</param>
        public int IncomingSanityLoss(EnemyUnit without = null)
        {
            if (Phase != CombatPhase.PlayerTurn) return 0;
            int ward = Ward, loss = 0;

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
                if (enemy.CurrentIntent.Type == IntentType.Wail && !enemy.intentAppeased && enemy.StaggeredTurnsLeft == 0)
                {
                    int through = Hit(WailDamage(enemy, stacks));
                    if (through > 0 && st != null) stacks += st.GainOnDamage;
                }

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
        /// 예고한 행동을 한다: 호소(정신력 피해), 매달림(다음 턴 손패 감소), 감정 변화.
        /// 폭주한 호소는 공양으로 막혀도 격앙이 0으로 돌아가고, 방어로 다 막아 내면 넋이 탈진한다.
        /// </summary>
        void ExecuteIntent(EnemyUnit enemy)
        {
            var intent = enemy.CurrentIntent;
            switch (intent.Type)
            {
                case IntentType.Wail:
                {
                    bool enraged = enemy.Enraged;
                    if (enemy.intentAppeased)
                    {
                        Say(enemy, "공양을 받은 넋이 호소를 거둔다.");   // 공양 때 IntentAppeased를 이미 냈다
                        if (enraged) Calm(enemy);
                        break;
                    }
                    int damage = WailDamage(enemy, enemy.Stacks);
                    int reduce = TalismanSum(TalismanKind.WailReduce);
                    if (reduce > 0)
                    {
                        for (int i = 0; i < talismans.Count; i++)
                            if (talismans[i].Kind == TalismanKind.WailReduce)
                                Emit(CombatEventType.TalismanTriggered, index: i, amount: talismans[i].Amount, text: talismans[i].Name);
                        Say($"부적이 호소를 누그러뜨린다. (-{reduce})");
                    }
                    int through = HitPlayer(damage, enraged ? "폭주한 넋의 호소" : "넋의 호소", HitSource.Enemy, enemy);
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
                    break;
                }
                case IntentType.Cling:
                {
                    drawPenalty += intent.Value;
                    Say(enemy, "넋이 매달린다. 다음 턴 손패가 줄어든다.");
                    Emit(CombatEventType.EnemyClung, amount: intent.Value, enemy: enemy);
                    break;
                }
                case IntentType.Shift:
                {
                    if (intent.NewEmotion.HasValue) enemy.Emotion = intent.NewEmotion.Value;
                    Say(enemy, "넋의 마음이 변했다.");
                    OnEvent?.Invoke(new CombatEvent { Type = CombatEventType.EnemyEmotionShifted, Emotion = enemy.Emotion, EnemyIndex = enemy.Index });
                    break;
                }
            }
        }

        /// <summary>넋(소환수·쌓임 포함)이 정신력 피해를 준다 (방어 적용). 쓰러졌는지는 CheckDefeat로 확인한다.</summary>
        /// <returns>방어를 뚫고 들어간 피해</returns>
        int HitPlayer(int damage, string label, HitSource source, EnemyUnit enemy)
        {
            int absorbed = Math.Min(Ward, damage);
            Ward -= absorbed;
            int through = damage - absorbed;
            int sanityBefore = Sanity;
            Sanity = Math.Max(0, Sanity - through);
            Say(enemy, $"{label} {damage} (방어 {absorbed}) → 정신력 -{through}");
            Emit(CombatEventType.PlayerHit, amount: damage, absorbed: absorbed, remaining: Sanity, max: MaxSanity, source: source, before: sanityBefore, enemy: enemy);
            return through;
        }

        /// <summary>정신력이 바닥났으면 패배로 끝낸다. 끝났으면 true.</summary>
        bool CheckDefeat()
        {
            if (Sanity > 0 || Phase == CombatPhase.Defeat) return Phase == CombatPhase.Defeat;
            Phase = CombatPhase.Defeat;
            Say("정신력이 바닥났다. 퇴각한다.");
            Emit(CombatEventType.PlayerDefeated);
            return true;
        }

        // ================================================================ 공양

        /// <summary>예고된 강한 호소를 막는 공양 비용 (유물 반영)</summary>
        public int AppeaseCost(EnemyUnit enemy) => Math.Max(0, enemy.CurrentIntent.AppeaseCost - RelicSum(RelicEffectType.AppeaseDiscount));

        /// <summary>정신력을 치르고 이 넋의 이번 강한 호소를 막을 수 있는가 (공양)</summary>
        public bool CanAppease(EnemyUnit enemy)
        {
            if (Phase != CombatPhase.PlayerTurn || !CanTarget(enemy) || enemy.intentAppeased || enemy.StaggeredTurnsLeft > 0) return false;
            var intent = enemy.CurrentIntent;
            return intent.Type == IntentType.Wail && intent.AppeaseCost > 0 && Sanity > AppeaseCost(enemy);
        }

        /// <summary>공양: 고른 넋의 이번 호소만 막는다. 대상을 비우면 가장 왼쪽 넋(Target).</summary>
        public bool Appease(EnemyUnit enemy = null)
        {
            enemy = enemy ?? Target;
            if (!CanAppease(enemy)) return false;
            int cost = AppeaseCost(enemy);
            Sanity -= cost;
            enemy.intentAppeased = true;
            if (cost < enemy.CurrentIntent.AppeaseCost)
                RelicTriggered(RelicEffectType.AppeaseDiscount, $"공양 비용 -{enemy.CurrentIntent.AppeaseCost - cost}");
            Say(enemy, $"공양: 정신력 -{cost}. 강한 호소를 막는다.");
            if (cost > 0) Emit(CombatEventType.SanityPaid, amount: cost, remaining: Sanity, max: MaxSanity);
            Emit(CombatEventType.IntentAppeased, enemy: enemy);
            return true;
        }
    }
}
