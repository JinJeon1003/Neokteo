using NUnit.Framework;

namespace Neokteo.Core.Tests
{
    /// <summary>격앙 → 폭주 → 다 막으면 탈진, 공양, 폭주·탈진 조건</summary>
    public class EnrageTests
    {
        [Test]
        public void 격앙은_호소를_키우고_폭주는_배율을_곱한다()
        {
            var f = new Fight();
            Assert.AreEqual(6, f.Engine.EnemyAttackDamage(f.Foe));
            Assert.AreEqual(8, f.Play("격앙+1").Engine.EnemyAttackDamage(f.Foe));
            Assert.AreEqual((6 + 3 * 2) * 2, f.Play("폭주시키기").Engine.EnemyAttackDamage(f.Foe));
        }

        [Test]
        public void 폭주한_호소를_다_막으면_넋이_탈진해_한_턴_쉰다()
        {
            var f = new Fight().Play("폭주시키기").Play("방어24").EndTurn();
            Assert.AreEqual(50, f.Me.Sanity);
            Assert.AreEqual(1, f.Foe.StaggeredTurnsLeft);
            Assert.AreEqual(0, f.Foe.Agitation);

            Assert.AreEqual(88, f.Play("한6").Foe.Han, "탈진한 넋은 한 피해를 두 배로 받는다");
            f.EndTurn();
            Assert.AreEqual(50, f.Me.Sanity, "탈진한 턴에는 호소하지 않는다");
            Assert.AreEqual(0, f.Foe.StaggeredTurnsLeft);
            Assert.AreEqual(44, f.EndTurn().Me.Sanity);
        }

        [Test]
        public void 조금이라도_뚫리면_탈진하지_않는다()
        {
            var f = new Fight().Play("폭주시키기").Play("방어23").EndTurn();
            Assert.AreEqual(49, f.Me.Sanity);
            Assert.AreEqual(0, f.Foe.StaggeredTurnsLeft);
            Assert.AreEqual(0, f.Foe.Agitation);
        }

        [Test]
        public void 폭주하지_않은_호소는_다_막아도_탈진하지_않는다() =>
            Assert.AreEqual(0, new Fight().Play("방어50").EndTurn().Foe.StaggeredTurnsLeft);

        [Test]
        public void 호소하지_않는_턴에는_폭주가_남는다()
        {
            var f = new Fight("SF W6").Play("폭주시키기").EndTurn();
            Assert.AreEqual(Emotion.Fear, f.Foe.Emotion);
            Assert.IsTrue(f.Foe.Enraged);
        }

        [Test]
        public void 폭주와_탈진_조건은_카드를_낸_순간으로_본다()
        {
            Assert.AreEqual(0, new Fight().Play("폭주시키기 폭주:방어7").Me.Ward);
            Assert.AreEqual(7, new Fight().Play("폭주시키기").Play("폭주:방어7").Me.Ward);
            Assert.AreEqual(100, new Fight().Play("탈진시키기 탈진:한5").Foe.Han);
            Assert.AreEqual(90, new Fight().Play("탈진시키기").Play("탈진:한5").Foe.Han);
        }

        [Test]
        public void 맞춤과_어긋남_조건은_이_카드의_판정으로_본다()
        {
            Assert.AreEqual(4, new Fight().Play("맞춤:방어4 어긋남:방어9", Emotion.Longing).Me.Ward);
            Assert.AreEqual(9, new Fight().Play("맞춤:방어4 어긋남:방어9", Emotion.Fear).Me.Ward);
            Assert.AreEqual(0, new Fight().Play("맞춤:방어4 어긋남:방어9").Me.Ward);
        }

        [Test]
        public void 공양은_정신력을_치르고_호소를_막지만_탈진은_없다()
        {
            var f = new Fight("H18/6").Play("폭주시키기");
            Assert.IsTrue(f.Engine.Appease());
            Assert.IsFalse(f.Engine.Appease(), "두 번 막을 수는 없다");
            f.EndTurn();
            Assert.AreEqual(44, f.Me.Sanity);
            Assert.AreEqual(0, f.Foe.Agitation);
            Assert.AreEqual(0, f.Foe.StaggeredTurnsLeft);
            Assert.AreEqual(44 - 18, f.EndTurn().Me.Sanity, "공양은 한 번만 막는다");
        }

        [Test]
        public void 격앙막기_유물은_정해진_횟수만_막는다()
        {
            var f = new Fight(relic: Fight.Relic(RelicPreset.MissGuard, 1)).Play("한1", Emotion.Fear);
            Assert.AreEqual(0, f.Foe.Agitation);
            Assert.AreEqual(1, f.Play("한1", Emotion.Fear).Foe.Agitation);
        }
    }
}
