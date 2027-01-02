using System.Linq;
using NUnit.Framework;

namespace Neokteo.Core.Tests
{
    /// <summary>지속 부적: 적힌 턴 수만큼 일하고, 자리가 차면 턴제부터 사라진다</summary>
    public class TalismanTests
    {
        [Test]
        public void 한_부적은_적힌_턴_수만큼_발동하고_사라진다()
        {
            var f = new Fight().Play("부적[한2,3턴]");
            Assert.AreEqual(100, f.Foe.Han, "붙인 턴에는 발동하지 않는다");
            Assert.AreEqual(98, f.EndTurn().Foe.Han);
            Assert.AreEqual(96, f.EndTurn().Foe.Han);
            Assert.AreEqual(94, f.EndTurn().Foe.Han);
            Assert.AreEqual(0, f.Me.Talismans.Count);
            Assert.AreEqual(94, f.EndTurn().Foe.Han);
        }

        [Test]
        public void 호소를_줄이는_부적은_적힌_턴_수만큼_호소를_줄인다()
        {
            var f = new Fight().Play("부적[호소-4,2턴]");
            Assert.AreEqual(48, f.EndTurn().Me.Sanity);
            Assert.AreEqual(46, f.EndTurn().Me.Sanity);
            Assert.AreEqual(40, f.EndTurn().Me.Sanity);
        }

        [Test]
        public void 턴_수가_없으면_전투_내내_발동한다()
        {
            var f = new Fight("SL").Play("부적[방어3]");
            for (int i = 0; i < 5; i++) Assert.AreEqual(3, f.EndTurn().Me.Ward, $"{i + 2}턴");
        }

        [Test]
        public void 자리가_차면_턴제_부적부터_사라진다()
        {
            var f = new Fight().Play("부적[방어1]").Play("부적[방어2]").Play("부적[한9,3턴]").Play("부적[방어4]");
            CollectionAssert.AreEqual(new[] { 1, 2, 4 }, f.Me.Talismans.Select(t => t.Amount));
        }

        [Test]
        public void 턴제가_없으면_가장_오래된_부적이_사라진다()
        {
            var f = new Fight().Play("부적[방어1]").Play("부적[방어2]").Play("부적[방어3]").Play("부적[방어4]");
            CollectionAssert.AreEqual(new[] { 2, 3, 4 }, f.Me.Talismans.Select(t => t.Amount));
        }

        [Test]
        public void 함께_끝나는_부적도_모두_발동하고_남은_부적은_그대로다()
        {
            var f = new Fight("SL").Play("부적[한2,1턴]").Play("부적[한3,1턴]").Play("부적[방어4]").EndTurn();
            Assert.AreEqual(95, f.Foe.Han);
            Assert.AreEqual(4, f.Me.Ward);
            Assert.AreEqual(1, f.Me.Talismans.Count);
        }

        [Test]
        public void 호소를_줄이는_부적은_받는피해_버프와_함께_더해지고_따로_센다()
        {
            var f = new Fight("W9").Play("부적[호소-2,1턴]").Play("나[받는피해-3,2턴]");
            Assert.AreEqual(-5, f.Me.StatusSum(StatusKind.DamageTaken));
            Assert.AreEqual(-3, f.Me.StatusSum(StatusKind.DamageTaken, talismans: false));
            Assert.AreEqual(46, f.EndTurn().Me.Sanity);
            Assert.AreEqual(0, f.Me.Talismans.Count);
            Assert.AreEqual(40, f.EndTurn().Me.Sanity);
        }

        [Test]
        public void 버프는_부적_자리를_차지하지_않는다()
        {
            var f = new Fight().Play("부적[방어1]").Play("부적[방어2]").Play("나[턴방어5]").Play("나[턴방어6]").Play("부적[방어3]");
            Assert.AreEqual(3, f.Me.Talismans.Count);
            Assert.AreEqual(17, f.EndTurn().Me.Ward);
        }

        [Test]
        public void 부적이_마지막_넋을_보내면_승리한다() =>
            Assert.AreEqual(CombatPhase.Victory, new Fight(new[] { Fight.Enemy(han: 5) }).Play("부적[한5]").EndTurn().Engine.Phase);
    }
}
