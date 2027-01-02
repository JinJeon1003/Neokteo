using System.Linq;
using NUnit.Framework;

namespace Neokteo.Core.Tests
{
    /// <summary>연타: 버프와 감정 배율은 한 대마다, 감정 판정과 격앙·쌓임 보너스는 한 번만</summary>
    public class MultiHitTests
    {
        static int[] Hits(Fight f, CombatEventType type) => f.Events.Where(e => e.Type == type).Select(e => e.Amount).ToArray();

        // ---------------- 달래의 연타 ----------------

        [Test]
        public void 주는피해는_한_대마다_붙는다()
        {
            var f = new Fight().Play("나[주는피해+2]").Play("한3 연타4");
            CollectionAssert.AreEqual(new[] { 5, 5, 5, 5 }, Hits(f, CombatEventType.EnemyDamaged));
        }

        [Test]
        public void 감정_배율은_한_대마다_판정은_한_번()
        {
            var f = new Fight().Play("한3 연타3", Emotion.Longing);
            CollectionAssert.AreEqual(new[] { 5, 5, 5 }, Hits(f, CombatEventType.EnemyDamaged));   // 3 x 1.5 올림
            Assert.AreEqual(1, f.Me.Resonance);

            f = new Fight().Play("한3 연타3", Emotion.Fear);
            Assert.AreEqual(1, f.Foe.Agitation);
        }

        [Test]
        public void 조건이_맞는_연타_가운데_가장_큰_것만_쓴다()
        {
            Assert.AreEqual(100 - 3 * 2, new Fight().Play("한3 연타2 맞춤:연타3").Foe.Han);
            Assert.AreEqual(100 - 5 * 3, new Fight().Play("한3 연타2 맞춤:연타3", Emotion.Longing).Foe.Han);
        }

        [Test]
        public void 전체_연타는_모든_넋을_여러_번_때린다()
        {
            var f = new Fight(new[] { Fight.Enemy(), Fight.Enemy() }).Play("한3 연타2 전체");
            Assert.AreEqual(94, f.Engine.Enemies[0].Han);
            Assert.AreEqual(94, f.Engine.Enemies[1].Han);
        }

        [Test]
        public void 소환수를_다_지우면_남은_연타는_본체로_간다()
        {
            var def = Fight.Enemy();
            def.Summon = new SummonTraitDef { MinionName = "소환수", MinionHan = 3, InitialMinions = 2, MaxMinions = 2, ExposedTurns = 1, ExposedPercent = 200 };
            var f = new Fight(new[] { def });
            Assert.AreEqual(3 + 3 + 6 + 6, f.Engine.CardDamage(Fight.Card("한3 연타4"), f.Foe));   // 약점이 드러난 본체는 두 배
            Assert.AreEqual(100 - 12, f.Play("한3 연타4").Foe.Han);
        }

        [Test]
        public void 한이_다_풀리면_남은_연타는_멈춘다()
        {
            var f = new Fight(new[] { Fight.Enemy(han: 5) }).Play("한3 연타4");
            Assert.AreEqual(2, f.Count(CombatEventType.EnemyDamaged));
            Assert.AreEqual(CombatPhase.Victory, f.Engine.Phase);
        }

        // ---------------- 넋의 연타 ----------------

        [Test]
        public void 격앙은_첫_대에만_폭주는_한_대마다()
        {
            var f = new Fight("W4x3").Play("격앙+1").EndTurn();
            CollectionAssert.AreEqual(new[] { 6, 4, 4 }, Hits(f, CombatEventType.PlayerHit));

            f = new Fight("W4x3").Play("폭주시키기").EndTurn();
            CollectionAssert.AreEqual(new[] { (4 + 3 * 2) * 2, 8, 8 }, Hits(f, CombatEventType.PlayerHit));
        }

        [Test]
        public void 쌓임은_첫_대에만_붙고_맞아도_한_번만_쌓인다()
        {
            var def = Fight.Enemy("W4x3");
            def.Stack = new StackTraitDef { Name = "쌓임", GainOnDamage = 1, DamagePerStack = 5 };
            var f = new Fight(new[] { def }).EndTurn();
            Assert.AreEqual(1, f.Foe.Stacks);
            f.Events.Clear();
            CollectionAssert.AreEqual(new[] { 9, 4, 4 }, Hits(f.EndTurn(), CombatEventType.PlayerHit));
        }

        [Test]
        public void 호소를_줄이는_부적은_한_대마다_줄이고_한_번_발동한다()
        {
            var f = new Fight("W4x3").Play("부적[호소-3]").EndTurn();
            CollectionAssert.AreEqual(new[] { 1, 1, 1 }, Hits(f, CombatEventType.PlayerHit));
            Assert.AreEqual(1, f.Count(CombatEventType.TalismanTriggered));
        }

        [Test]
        public void 폭주한_연타를_모두_막아야_탈진한다()
        {
            Assert.AreEqual(0, new Fight("W4x3").Play("폭주시키기 방어35").EndTurn().Count(CombatEventType.EnemyStaggered));
            Assert.AreEqual(1, new Fight("W4x3").Play("폭주시키기 방어36").EndTurn().Count(CombatEventType.EnemyStaggered));
        }

        [Test]
        public void 쓰러지면_남은_호소는_멈춘다()
        {
            var f = new Fight("W4x5", sanity: 6).EndTurn();
            Assert.AreEqual(2, f.Count(CombatEventType.PlayerHit));
            Assert.AreEqual(CombatPhase.Defeat, f.Engine.Phase);
        }
    }
}
