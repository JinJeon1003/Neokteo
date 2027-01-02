using NUnit.Framework;

namespace Neokteo.Core.Tests
{
    /// <summary>버프·디버프가 언제 일하고 언제 사라지는가</summary>
    public class StatusTests
    {
        [Test]
        public void 턴방어는_적힌_턴_수만큼_턴_시작에_방어를_준다()
        {
            var f = new Fight("SL").Play("나[턴방어4,2턴]");
            Assert.AreEqual(0, f.Me.Ward);
            Assert.AreEqual(4, f.EndTurn().Me.Ward);
            Assert.AreEqual(4, f.EndTurn().Me.Ward);
            Assert.AreEqual(0, f.EndTurn().Me.Ward);
        }

        [Test]
        public void 내_턴피해는_방어로_막지_못한다()
        {
            var f = new Fight("SL").Play("나[턴피해3,2턴]").Play("방어20");
            Assert.AreEqual(47, f.EndTurn().Me.Sanity);
            Assert.AreEqual(44, f.EndTurn().Me.Sanity);
            Assert.AreEqual(44, f.EndTurn().Me.Sanity);
        }

        [Test]
        public void 넋의_턴피해는_적힌_턴_수만큼_한을_푼다()
        {
            var f = new Fight().Play("넋[턴피해4,2턴]");
            Assert.AreEqual(96, f.EndTurn().Foe.Han);
            Assert.AreEqual(92, f.EndTurn().Foe.Han);
            Assert.AreEqual(92, f.EndTurn().Foe.Han);
        }

        [Test]
        public void 넋의_턴피해로도_승리한다() =>
            Assert.AreEqual(CombatPhase.Victory, new Fight(new[] { Fight.Enemy(han: 4) }).Play("넋[턴피해4]").EndTurn().Engine.Phase);

        [Test]
        public void 주는피해를_줄이면_이번_턴의_호소부터_줄어든다()
        {
            var f = new Fight().Play("넋[주는피해-2,1턴]");
            Assert.AreEqual(46, f.EndTurn().Me.Sanity);
            Assert.AreEqual(40, f.EndTurn().Me.Sanity);
        }

        [Test]
        public void 넋이_건_받는피해는_건_턴에_줄어들지_않는다()
        {
            var f = new Fight("XT2/1 W6").EndTurn();
            Assert.AreEqual(2, f.Me.StatusSum(StatusKind.DamageTaken));
            Assert.AreEqual(50 - 8, f.EndTurn().Me.Sanity);
            Assert.AreEqual(0, f.Me.StatusSum(StatusKind.DamageTaken));
        }

        [Test]
        public void 같은_받는피해도_내가_붙이면_그_턴_끝에_줄어든다()
        {
            var f = new Fight().Play("나[받는피해+2,1턴]");
            Assert.AreEqual(50 - 8, f.EndTurn().Me.Sanity);
            Assert.AreEqual(0, f.Me.StatusSum(StatusKind.DamageTaken));
        }

        [Test]
        public void 같은_종류도_따로_세어_더한다()
        {
            var f = new Fight().Play("나[주는피해+2,1턴]").Play("나[주는피해+3,2턴]");
            Assert.AreEqual(5, f.Me.StatusSum(StatusKind.DamageDealt));
            Assert.AreEqual(3, f.EndTurn().Me.StatusSum(StatusKind.DamageDealt));
        }

        [Test]
        public void 매달림은_다음_손패만_줄인다()
        {
            var f = new Fight("C1 SL", deckSize: 20);
            Assert.AreEqual(5, f.Engine.Deck.Hand.Count);
            Assert.AreEqual(4, f.EndTurn().Engine.Deck.Hand.Count);
            Assert.AreEqual(5, f.EndTurn().Engine.Deck.Hand.Count);
        }
    }
}
