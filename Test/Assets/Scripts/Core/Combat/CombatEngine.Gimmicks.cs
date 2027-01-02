using System;

namespace Neokteo.Core
{
    // 넋의 기믹: 쌓임, 소환수와 약점 노출, 단계 전환(NextPhase)
    public sealed partial class CombatEngine
    {
        /// <summary>
        /// 넋의 기믹 상태(쌓임·방어·약점·탈진·공양·소환수·버프/디버프)를 Def에 맞게 처음으로 되돌린다. 전투 시작과 단계 전환 때 부른다.
        /// 한·감정·격앙은 건드리지 않는다.
        /// </summary>
        void SetupTraits(EnemyUnit enemy)
        {
            if (enemy.Def.Pattern == null || enemy.Def.Pattern.Length == 0)
                CoreLog.Warn($"[전투] 넋 '{enemy.Def.Name}'({enemy.Def.Id})의 패턴이 비어 있다. 아무 행동도 하지 않는다. enemies.csv 패턴 칸을 확인할 것.");
            enemy.Stacks = 0;
            enemy.Ward = 0;
            enemy.ExposedTurnsLeft = 0;
            enemy.StaggeredTurnsLeft = 0;
            enemy.intentAppeased = false;
            enemy.minions.Clear();
            enemy.ClearStatuses();

            var s = enemy.Def.Summon;
            if (s != null && s.InitialMinions > 0)
            {
                for (int i = 0; i < s.InitialMinions; i++) enemy.minions.Add(s.MinionHan);
                Say(enemy, $"{s.MinionName} {s.InitialMinions}기가 앞을 막아선다.");
            }
        }

        /// <summary>한이 다 풀렸을 때: 다음 단계가 있으면 이어 가고, 없으면 떠난다. 모두 떠나면 승리.</summary>
        void ResolveEnemyDown(EnemyUnit enemy)
        {
            Say(enemy, "한이 풀렸다.");
            SayLines(enemy, enemy.Def.OutroLines);

            if (enemy.Def.NextPhase == null)
            {
                enemy.Down = true;
                int left = EnemiesLeft;
                if (left == 0) Phase = CombatPhase.Victory;
                Emit(CombatEventType.EnemyDefeated, remaining: left, enemy: enemy);
                return;
            }

            enemy.Def = enemy.Def.NextPhase;
            enemy.Han = enemy.Def.MaxHan;
            enemy.Emotion = enemy.Def.StartEmotion;
            enemy.StartPattern(rng);
            enemy.halfSaid = false;
            Emit(CombatEventType.EnemyPhaseChanged, remaining: enemy.Han, max: enemy.Def.MaxHan, text: enemy.Def.Name, enemy: enemy);
            SetupTraits(enemy);
            Say($"— {enemy.Def.Name} —");
            if (enemy.Agitation > 0) Calm(enemy);   // 앞 단계에서 쌓인 격앙은 새 모습으로 이어지지 않는다
            SayLines(enemy, PickLines(enemy, enemy.Def.IntroLines, enemy.Def.AltIntroLines));
        }

        // ================================================================ 소환수

        /// <summary>남은 소환수가 한꺼번에 공격한다. 본체가 탈진했거나 공양으로 막혔어도 공격한다.</summary>
        void MinionsAct(EnemyUnit enemy)
        {
            var s = enemy.Def.Summon;
            if (s == null || enemy.minions.Count == 0 || s.MinionDamage <= 0) return;
            HitPlayer(s.MinionDamage * enemy.minions.Count, $"{s.MinionName} {enemy.minions.Count}기의 공격", HitSource.Minion, enemy);
            CheckDefeat();
        }

        /// <summary>SummonEvery턴마다 소환수를 부른다 (MaxMinions까지). 새로 나타나면 드러난 약점이 다시 가려진다.</summary>
        void TickSummon(EnemyUnit enemy)
        {
            var s = enemy.Def.Summon;
            if (s == null || s.SummonEvery <= 0 || Turn % s.SummonEvery != 0) return;

            int count = Math.Min(s.MaxMinions - enemy.minions.Count, s.SummonCount);
            if (count <= 0) return;
            for (int i = 0; i < count; i++) enemy.minions.Add(s.MinionHan);
            enemy.ExposedTurnsLeft = 0;
            Say(enemy, $"{s.MinionName} {count}기가 나타난다.");
            Emit(CombatEventType.MinionsSummoned, amount: count, remaining: enemy.minions.Count, enemy: enemy);
        }

        // ================================================================ 쌓임

        /// <summary>넋의 차례마다 쌓임을 늘리고, 한계(Threshold)에 닿으면 터뜨려 피해를 준 뒤 0으로 되돌린다.</summary>
        void TickStacks(EnemyUnit enemy)
        {
            var st = enemy.Def.Stack;
            if (st == null) return;

            if (st.GainPerTurn > 0)
            {
                enemy.Stacks += st.GainPerTurn;
                Say(enemy, $"{st.Name}이(가) 쌓인다. ({enemy.Stacks})");
                Emit(CombatEventType.StacksChanged, amount: st.GainPerTurn, remaining: enemy.Stacks, enemy: enemy);
            }

            if (st.Threshold > 0 && enemy.Stacks >= st.Threshold)
            {
                int burst = enemy.Stacks;
                enemy.Stacks = 0;
                Say(enemy, $"{st.Name}이(가) 터진다!");
                Emit(CombatEventType.StacksChanged, amount: -burst, remaining: 0, enemy: enemy);
                HitPlayer(st.BurstDamage, $"{st.Name} 폭발", HitSource.Stack, enemy);
                CheckDefeat();
            }
        }

        /// <summary>카드로 넋의 쌓임을 덜어 낸다 (0까지). 쌓임이 없는 넋이면 아무 일도 없다.</summary>
        void ReduceEnemyStacks(EnemyUnit enemy, int amount)
        {
            var st = enemy.Def.Stack;
            if (st == null || enemy.Stacks <= 0)
            {
                Say(enemy, "풀어 줄 것이 없다.");
                return;
            }
            int reduced = Math.Min(enemy.Stacks, amount);
            enemy.Stacks -= reduced;
            Say(enemy, $"{st.Name} -{reduced} ({enemy.Stacks})");
            Emit(CombatEventType.StacksChanged, amount: -reduced, remaining: enemy.Stacks, enemy: enemy);
        }
    }
}
