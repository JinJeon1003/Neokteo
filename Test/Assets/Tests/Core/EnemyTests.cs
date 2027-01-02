using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Neokteo.Core.Tests
{
    /// <summary>넋 여럿, 행동 순서, 기믹(쌓임·소환·단계 전환)</summary>
    public class EnemyTests
    {
        static Fight Two(int leftHan = 5) => new Fight(new[] { Fight.Enemy(han: leftHan), Fight.Enemy("W9") });

        [Test]
        public void 모두_떠나야_승리하고_떠난_넋은_행동하지_않는다()
        {
            var f = Two().Play("한5");
            Assert.IsTrue(f.Foe.Down);
            Assert.AreEqual(CombatPhase.PlayerTurn, f.Engine.Phase);
            Assert.AreSame(f.Engine.Enemies[1], f.Engine.Target, "대상을 비우면 남은 넋 중 가장 왼쪽");
            Assert.IsFalse(f.TryPlay(Fight.Card("한1"), 0), "떠난 넋은 고를 수 없다");
            Assert.AreEqual(41, f.EndTurn().Me.Sanity);
            Assert.AreEqual(CombatPhase.Victory, f.Play("한100", target: 1).Engine.Phase);
        }

        [Test]
        public void 방어_하나로_왼쪽_넋부터_막는다()
        {
            var f = Two(100).Play("방어8").EndTurn();
            Assert.AreEqual(50 - (6 + 9 - 8), f.Me.Sanity);
            var hits = f.Events.Where(e => e.Type == CombatEventType.PlayerHit).ToList();
            CollectionAssert.AreEqual(new[] { 0, 1 }, hits.Select(e => e.EnemyIndex));
            CollectionAssert.AreEqual(new[] { 6, 2 }, hits.Select(e => e.Absorbed));
        }

        [Test]
        public void 정신력이_바닥나면_패배한다() =>
            Assert.AreEqual(CombatPhase.Defeat, new Fight(sanity: 6).EndTurn().Engine.Phase);

        [Test]
        public void 순서대로_쓰는_넋은_패턴을_되풀이한다()
        {
            var f = new Fight("W1 W2 W3");
            foreach (int expected in new[] { 1, 2, 3, 1, 2, 3 })
            {
                Assert.AreEqual(expected, f.Foe.CurrentIntent.AttackAmount);
                f.EndTurn();
            }
        }

        [Test]
        public void 섞는_넋은_첫_카드만_고정하고_한_바퀴에_한_번씩_쓴다()
        {
            for (int seed = 0; seed < 50; seed++)
            {
                var def = Fight.Enemy("W1 W2 W3 W4");
                def.Shuffle = true;
                var f = new Fight(new[] { def }, sanity: 999, seed: seed);
                var used = new List<int>();
                for (int i = 0; i < 12; i++) { used.Add(f.Foe.CurrentIntent.AttackAmount); f.EndTurn(); }

                Assert.AreEqual(1, used[0], $"시드 {seed}");
                for (int round = 0; round < 3; round++)
                    CollectionAssert.AreEquivalent(new[] { 1, 2, 3, 4 }, used.Skip(round * 4).Take(4), $"시드 {seed}");
                for (int i = 1; i < used.Count; i++) Assert.AreNotEqual(used[i - 1], used[i], $"시드 {seed}: 같은 카드가 잇달아 나왔다");
            }
        }

        [Test]
        public void 넋이_이미_그_감정이면_감정을_바꿔도_알리지_않는다()
        {
            var f = new Fight("SL").EndTurn();
            Assert.AreEqual(Emotion.Longing, f.Foe.Emotion);
            Assert.AreEqual(0, f.Count(CombatEventType.EnemyEmotionShifted));
        }

        [Test]
        public void 감정은_카드로도_넋의_행동으로도_바뀌고_한_번씩_알린다()
        {
            var f = new Fight("SL").Play("감정=두려움");
            Assert.AreEqual(Emotion.Fear, f.Foe.Emotion);
            Assert.AreEqual(1, f.Count(CombatEventType.EnemyEmotionShifted));
            f.EndTurn();
            Assert.AreEqual(Emotion.Longing, f.Foe.Emotion);
            Assert.AreEqual(2, f.Count(CombatEventType.EnemyEmotionShifted));
        }

        [Test]
        public void 쌓임은_한계에_닿으면_터지고_0으로_돌아간다()
        {
            var def = Fight.Enemy("SL");
            def.Stack = new StackTraitDef { Name = "쌓임", GainPerTurn = 1, Threshold = 2, BurstDamage = 10 };
            var f = new Fight(new[] { def }).EndTurn();
            Assert.AreEqual(1, f.Foe.Stacks);
            f.EndTurn();
            Assert.AreEqual(0, f.Foe.Stacks);
            Assert.AreEqual(40, f.Me.Sanity);
        }

        [Test]
        public void 쌓임_풀기는_쌓인_만큼만_줄인다()
        {
            var def = Fight.Enemy("SL");
            def.Stack = new StackTraitDef { Name = "쌓임", GainPerTurn = 3 };
            var f = new Fight(new[] { def }).EndTurn();
            Assert.AreEqual(1, f.Play("쌓임풀기2").Foe.Stacks);
            Assert.AreEqual(0, f.Play("쌓임풀기5").Foe.Stacks);
        }

        [Test]
        public void 소환수가_피해를_대신_받고_모두_사라지면_약점이_드러난다()
        {
            var def = Fight.Enemy();
            def.Summon = new SummonTraitDef { MinionName = "소환수", MinionHan = 5, MinionDamage = 2, InitialMinions = 2, MaxMinions = 2, ExposedTurns = 1, ExposedPercent = 200 };
            var f = new Fight(new[] { def }).Play("한6");
            Assert.AreEqual(1, f.Foe.Minions.Count);
            Assert.AreEqual(100, f.Foe.Han, "남은 피해가 본체로 넘어가지 않는다");
            Assert.AreEqual(50 - 6 - 2, f.EndTurn().Me.Sanity);
            f.Play("한6").Play("한6");
            Assert.AreEqual(88, f.Foe.Han);
        }

        [Test]
        public void 다음_단계가_있으면_상태를_털고_이어진다()
        {
            var def = Fight.Enemy(han: 10);
            def.NextPhase = Fight.Enemy("W3", 30, Emotion.Resentment, "둘째 모습");
            var f = new Fight(new[] { def }).Play("격앙+2").Play("넋[턴피해4]").Play("부적[방어1]").Play("한99");
            Assert.AreEqual("둘째 모습", f.Foe.Name);
            Assert.AreEqual(30, f.Foe.Han, "넘친 피해는 이어지지 않는다");
            Assert.AreEqual(Emotion.Resentment, f.Foe.Emotion);
            Assert.AreEqual(0, f.Foe.Agitation);
            Assert.AreEqual(0, f.Foe.Statuses.Count);
            Assert.AreEqual(1, f.Me.Talismans.Count, "내 부적은 남는다");
            Assert.AreEqual(CombatPhase.Victory, f.Play("한30").Engine.Phase);
        }

        [Test]
        public void 턴마다_신력_유물은_매_턴_더해진다()
        {
            var f = new Fight(relic: Fight.Relic(RelicPreset.TurnPowerBurden, 1));
            Assert.AreEqual(4, f.Me.Power);
            Assert.AreEqual(4, f.EndTurn().Me.Power);
        }

        [Test]
        public void 넋마다_왼쪽부터_행동을_시작한다고_알리고_탈진한_넋은_쉰다고_알린다()
        {
            var f = new Fight(new[] { Fight.Enemy("W3", name: "하나"), Fight.Enemy("BD2/2", name: "둘"), Fight.Enemy("W4", name: "셋") });
            f.Play("탈진시키기", target: 1).EndTurn();

            var turns = f.Events.FindAll(e => e.Type == CombatEventType.EnemyActing || e.Type == CombatEventType.EnemyIdle);
            CollectionAssert.AreEqual(new[] { 0, 1, 2 }, turns.ConvertAll(e => e.EnemyIndex));
            Assert.AreEqual(CombatEventType.EnemyIdle, turns[1].Type);

            int third = f.Events.IndexOf(turns[2]);
            Assert.Less(f.Events.FindIndex(e => e.Type == CombatEventType.PlayerHit && e.EnemyIndex == 0), third, "앞 넋의 일은 다음 넋의 차례 전에 끝난다");
            Assert.Greater(f.Events.FindIndex(e => e.Type == CombatEventType.PlayerHit && e.EnemyIndex == 2), third);
        }
    }
}
