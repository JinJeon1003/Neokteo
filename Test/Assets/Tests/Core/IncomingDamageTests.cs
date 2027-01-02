using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Neokteo.Core.Tests
{
    /// <summary>
    /// 화면과 봇이 쓰는 예상 손실(IncomingSanityLoss)이 실제 턴 진행과 언제나 같은지 무작위 전투로 확인한다.
    /// 규칙을 EndTurn에만 넣고 예상 계산에 빠뜨리면 여기서 걸린다. 카드의 예상 한 피해(CardDamage)도 같은 전투에서 함께 본다.
    /// </summary>
    public class IncomingDamageTests
    {
        static readonly string[] Cards =
        {
            "한6", "한9", "한5 전체", "방어8", "방어15", "격앙+1", "격앙-1", "폭주시키기", "탈진시키기", "공명+2", "공명당방어2",
            "공명당한2", "격앙당한3 전체", "부적당한2", "탈진:한5", "폭주:한6", "나[주는피해+3,2턴]", "나[주는피해-9,1턴]", "넋[받는피해+4,2턴]",
            "부적[방어3]", "부적[호소-3,2턴]", "부적[한4,2턴]", "나[턴방어4,2턴]", "나[턴피해3,2턴]", "나[받는피해+2,2턴]", "나[받는피해-2,2턴]",
            "넋[주는피해-3,2턴]", "넋[주는피해+2,1턴]", "넋[턴피해5,2턴]", "쌓임풀기2",
            "한3 연타3", "한4 연타2 전체", "한3 맞춤:연타3", "격앙당한2 연타2",
        };

        static readonly string[] Patterns =
        {
            "W6", "W5 W9 C1", "SF W8 SL W7", "W7+XT3/2 W5", "XT2/1 W6", "BD3/2 W6", "H18/6 W4", "W4+XP2/2 BW4/2",
            "W4x3 W5", "W3x4+XT2/2 W4x2", "H5x3/6 W4",
        };

        static EnemyDef RandomEnemy(Random r)
        {
            var def = Fight.Enemy(Patterns[r.Next(Patterns.Length)], r.Next(15, 60), (Emotion)r.Next(3));
            def.Shuffle = r.Next(3) == 0;
            if (r.Next(3) == 0) def.WardPerTurn = 3;
            if (r.Next(3) == 0)
                def.Stack = new StackTraitDef { Name = "쌓임", GainPerTurn = r.Next(2), GainOnDamage = r.Next(2), DamagePerStack = r.Next(3), Threshold = r.Next(2) * 4, BurstDamage = 9 };
            if (r.Next(3) == 0)
                def.Summon = new SummonTraitDef { MinionName = "소환수", MinionHan = 6, MinionDamage = 2, InitialMinions = r.Next(3), SummonEvery = 2, SummonCount = 1, MaxMinions = 2, ExposedTurns = 1, ExposedPercent = 200 };
            return def;
        }

        [Test]
        public void 예상_손실과_예상_한_피해는_실제와_같다()
        {
            int turns = 0;
            for (int seed = 0; seed < 400; seed++)
            {
                var r = new Random(seed);
                var enemies = Enumerable.Range(0, r.Next(1, 4)).Select(i => RandomEnemy(r)).ToArray();
                var f = new Fight(enemies, sanity: 9999, maxSanity: 9999, seed: seed);
                var story = new List<string>();

                for (int turn = 0; turn < 12 && f.Engine.Phase == CombatPhase.PlayerTurn; turn++)
                {
                    for (int n = r.Next(5); n > 0 && f.Engine.Phase == CombatPhase.PlayerTurn; n--)
                    {
                        string text = Cards[r.Next(Cards.Length)];
                        var emotion = r.Next(2) == 0 ? (Emotion?)(Emotion)r.Next(3) : null;
                        int target = f.Engine.Enemies.First(e => !e.Down).Index;
                        story.Add(text);
                        var card = Fight.Card(text, emotion);
                        var expectedHan = f.Engine.CardDamage(card, f.Engine.Enemies[target]);
                        int from = f.Events.Count;
                        f.Play(text, emotion, target);
                        var hits = f.Events.Skip(from).Where(e => (e.Type == CombatEventType.EnemyDamaged || e.Type == CombatEventType.MinionDamaged) && e.EnemyIndex == target).ToList();
                        int dealt = hits.Sum(e => e.Amount + e.Absorbed);
                        string where = $"시드 {seed}, {turn + 1}턴 [{text}]: {string.Join(" ", story)}";
                        bool cutShort = hits.Count > 0 && hits.Last().Type == CombatEventType.EnemyDamaged && hits.Last().Remaining == 0;
                        if (cutShort && dealt < expectedHan) Assert.IsTrue(text.Contains("연타"), where);   // 연타 도중에 한이 다 풀리면 남은 대는 때리지 않는다
                        else Assert.AreEqual(expectedHan, dealt, where);
                    }
                    if (f.Engine.Phase != CombatPhase.PlayerTurn) break;
                    if (r.Next(2) == 0 && f.Engine.Appease()) story.Add("공양");

                    int expected = f.Engine.IncomingSanityLoss();
                    int before = f.Me.Sanity;
                    f.EndTurn();
                    story.Add("| 턴 끝 |");
                    turns++;
                    Assert.AreEqual(expected, before - f.Me.Sanity, $"시드 {seed}, {turn + 1}턴: {string.Join(" ", story)}");
                }
            }
            Assert.Greater(turns, 1000, "전투가 너무 빨리 끝나 확인한 턴이 적다");
        }

        [Test]
        public void 같은_시드면_전투가_똑같이_흘러간다()
        {
            string Run()
            {
                var def = Fight.Enemy("W3 W4 W5 C1");
                def.Shuffle = true;
                var f = new Fight(new[] { def }, deckSize: 12, seed: 77).EndTurn(8);
                return string.Join("\n", f.Events.Select(e => e.ToString()));
            }
            Assert.AreEqual(Run(), Run());
        }
    }
}
