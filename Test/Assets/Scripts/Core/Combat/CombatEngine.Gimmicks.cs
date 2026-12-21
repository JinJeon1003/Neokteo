using System;

namespace Neokteo.Core
{
    // 넋의 기믹: 쌓임, 소환수와 약점 노출, 단계 전환(NextPhase)
    public sealed partial class CombatEngine
    {
        void SetupTraits(EnemyUnit enemy)
        {
            if (enemy.Def.Pattern == null || enemy.Def.Pattern.Length == 0)
                CoreLog.Warn($"[전투] 넋 '{enemy.Def.Name}'({enemy.Def.Id})의 패턴이 비어 있다. 아무 행동도 하지 않는다. enemies.csv 패턴 칸을 확인할 것.");
            enemy.Stacks = 0;
            enemy.Ward = 0;
            enemy.ExposedTurnsLeft = 0;
            enemy.ExhaustedTurnsLeft = 0;
            enemy.intentBlocked = false;
            enemy.minions.Clear();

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
            enemy.intentIndex = 0;
            enemy.halfSaid = false;
            Emit(CombatEventType.EnemyPhaseChanged, remaining: enemy.Han, max: enemy.Def.MaxHan, text: enemy.Def.Name, enemy: enemy);
            SetupTraits(enemy);
            Say($"— {enemy.Def.Name} —");
            if (enemy.Agitation > 0) Calm(enemy);   // 앞 단계에서 쌓인 격앙은 새 모습으로 이어지지 않는다
            SayLines(enemy, PickLines(enemy, enemy.Def.IntroLines, enemy.Def.AltIntroLines));
        }

        // ================================================================ 소환수

        void MinionsAct(EnemyUnit enemy)
        {
            var s = enemy.Def.Summon;
            if (s == null || enemy.minions.Count == 0 || s.MinionDamage <= 0) return;
            HitPlayer(s.MinionDamage * enemy.minions.Count, $"{s.MinionName} {enemy.minions.Count}기의 공격", HitSource.Minion, enemy);
            CheckDefeat();
        }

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
