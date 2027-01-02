using System.Linq;
using NUnit.Framework;

namespace Neokteo.Core.Tests
{
    /// <summary>카드의 한 피해: 감정 배율, 공명·격앙 비례, 버프, 전체 카드, 유물</summary>
    public class DamageTests
    {
        [Test]
        public void 한_피해만큼_한이_풀린다() =>
            Assert.AreEqual(94, new Fight().Play("한6").Foe.Han);

        [Test]
        public void 감정이_맞으면_배율을_곱해_올리고_공명이_오른다()
        {
            var f = new Fight().Play("한7", Emotion.Longing);
            Assert.AreEqual(100 - 11, f.Foe.Han);   // 7 x 1.5 = 10.5 → 11
            Assert.AreEqual(1, f.Me.Resonance);
            Assert.AreEqual(0, f.Foe.Agitation);
        }

        [Test]
        public void 감정이_어긋나면_배율_없이_격앙이_오르고_공명이_준다()
        {
            var f = new Fight().Play("공명+3").Play("한7", Emotion.Fear);
            Assert.AreEqual(93, f.Foe.Han);
            Assert.AreEqual(1, f.Foe.Agitation);
            Assert.AreEqual(2, f.Me.Resonance);
        }

        [Test]
        public void 배율은_감정_버프_탈진_순서로_붙는다()
        {
            var f = new Fight().Play("나[주는피해+2]").Play("넋[받는피해+3]").Play("탈진시키기").Play("한7", Emotion.Longing);
            Assert.AreEqual(100 - (11 + 2 + 3) * 2, f.Foe.Han);
        }

        [Test]
        public void 한_피해가_없는_카드에는_주는피해가_붙지_않는다() =>
            Assert.AreEqual(100, new Fight().Play("나[주는피해+5]").Play("방어5").Foe.Han);

        [Test]
        public void 한_피해는_0_아래로_내려가지_않는다() =>
            Assert.AreEqual(100, new Fight().Play("나[주는피해-10]").Play("한6").Foe.Han);

        [Test]
        public void 내_방어와_넋의_방어는_같은_방식으로_막고_넘친_만큼만_깎인다()
        {
            var f = new Fight(new[] { Fight.Enemy("W6 SL") });
            f.Foe.Def.WardPerTurn = 4;
            f.Play("방어5").EndTurn();
            var mine = f.Events.Last(e => e.Type == CombatEventType.PlayerHit);
            Assert.AreEqual((5, 50, 49), (mine.Absorbed, mine.Before, mine.Remaining));

            f.Play("한6");
            var foes = f.Events.Last(e => e.Type == CombatEventType.EnemyDamaged);
            Assert.AreEqual((4, 100, 98), (foes.Absorbed, foes.Before, foes.Remaining));
            Assert.AreEqual(0, f.Foe.Ward);
        }

        [Test]
        public void 턴피해는_양쪽_모두_방어를_쓰지_않고_체력만_깎는다()
        {
            var f = new Fight("SL").Play("나[턴피해3]").Play("넋[턴피해4]").Play("방어5");
            f.Foe.Def.WardPerTurn = 7;
            f.EndTurn();
            Assert.AreEqual((47, 96), (f.Me.Hp, f.Foe.Hp));
            Assert.AreEqual(7, f.Foe.Ward);
            Assert.IsTrue(f.Events.Where(e => e.Source == HitSource.Status).All(e => e.Absorbed == 0));
        }

        [Test]
        public void 체력보다_큰_피해를_받아도_0에서_멈춘다()
        {
            var f = new Fight(new[] { Fight.Enemy("W99", han: 5) }).EndTurn();
            Assert.AreEqual(0, f.Me.Hp);
            Assert.AreEqual(0, new Fight(new[] { Fight.Enemy(han: 5) }).Play("한30").Foe.Hp);
        }

        [Test]
        public void 정신력과_한은_공통_체력과_같은_값이다()
        {
            var second = Fight.Enemy(han: 30);
            var first = Fight.Enemy(han: 5);
            first.NextPhase = second;
            var f = new Fight(new[] { first }, sanity: 40);
            Assert.AreEqual((40, 50), (f.Me.Hp, f.Me.MaxHp));
            Assert.AreEqual((5, 5), (f.Foe.Hp, f.Foe.MaxHp));
            f.Play("한5");   // 다음 단계로 넘어가면 최대 체력도 새 모습의 것이 된다
            Assert.AreEqual((30, 30), (f.Foe.Hp, f.Foe.MaxHp));
            Assert.AreEqual((f.Me.Sanity, f.Foe.Han), (f.Me.Hp, f.Foe.Hp));
        }

        [Test]
        public void 공명_비례는_이_카드로_오르기_전의_공명으로_센다()
        {
            var f = new Fight().Play("공명+3").Play("공명당한2", Emotion.Longing);
            Assert.AreEqual(100 - 9, f.Foe.Han);   // 3 x 2 x 1.5
            Assert.AreEqual(4, f.Me.Resonance);
        }

        [Test]
        public void 공명비우기는_피해를_준_뒤_공명을_모두_쓴다()
        {
            var f = new Fight().Play("공명+5").Play("공명당한6 공명비우기");
            Assert.AreEqual(70, f.Foe.Han);
            Assert.AreEqual(0, f.Me.Resonance);
        }

        [Test]
        public void 공명은_최대치를_넘지_않고_0_아래로_내려가지_않는다()
        {
            Assert.AreEqual(10, new Fight().Play("공명+99").Me.Resonance);
            Assert.AreEqual(0, new Fight().Play("공명-3").Me.Resonance);
        }

        [Test]
        public void 격앙과_부적_수에_비례한다()
        {
            Assert.AreEqual(90, new Fight().Play("격앙+2").Play("격앙당한5").Foe.Han);
            Assert.AreEqual(92, new Fight().Play("부적[방어1]").Play("부적[방어1]").Play("부적당한4").Foe.Han);
        }

        [Test]
        public void 넋의_방어가_피해를_먼저_막는다()
        {
            var def = Fight.Enemy();
            def.WardPerTurn = 4;
            var f = new Fight(new[] { def }).EndTurn(2);
            Assert.AreEqual(4, f.Foe.Ward, "방어는 턴마다 새로 쌓이고 이어지지 않는다");
            Assert.AreEqual(98, f.Play("한6").Foe.Han);
        }

        [Test]
        public void 전체_카드는_모두에게_같은_피해를_주고_감정은_고른_넋으로_판정한다()
        {
            var f = new Fight(new[] { Fight.Enemy(), Fight.Enemy(emotion: Emotion.Fear) }).Play("한6 전체", Emotion.Longing);
            Assert.AreEqual(91, f.Engine.Enemies[0].Han);
            Assert.AreEqual(91, f.Engine.Enemies[1].Han);
            Assert.AreEqual(0, f.Engine.Enemies[1].Agitation);
        }

        [Test]
        public void 위기_유물은_정신력이_낮을_때만_피해를_더한다()
        {
            var relic = Fight.Relic(RelicPreset.LowSanityDamage, 3);
            Assert.AreEqual(91, new Fight(sanity: 10, relic: relic).Play("한6").Foe.Han);
            Assert.AreEqual(94, new Fight(sanity: 50, relic: relic).Play("한6").Foe.Han);
        }

        [Test]
        public void 위기는_대가를_치른_뒤의_정신력으로_본다()
        {
            var f = new Fight(sanity: 17, relic: Fight.Relic(RelicPreset.LowSanityDamage, 3));   // 최대 50의 30%는 15
            var card = Fight.Card("한6");
            card.SanityCost = 2;
            Assert.AreEqual(9, f.Engine.CardDamage(card, f.Foe));
            f.TryPlay(card);
            Assert.AreEqual(91, f.Foe.Han);
        }

        [Test]
        public void 미리_계산해도_전투는_그대로다()
        {
            var f = new Fight().Play("공명+3");
            int events = f.Events.Count;
            Assert.AreEqual(9, f.Engine.CardDamage(Fight.Card("공명당한2", Emotion.Longing), f.Foe));
            Assert.AreEqual(0, f.Engine.CardDamage(Fight.Card("방어5"), f.Foe));
            Assert.AreEqual(3, f.Me.Resonance);
            Assert.AreEqual(100, f.Foe.Han);
            Assert.AreEqual(events, f.Events.Count);
        }

        [Test]
        public void 신력이_모자라면_내지_못한다()
        {
            var f = new Fight();
            Assert.IsTrue(f.TryPlay(Fight.Card("한1", cost: 2)));
            Assert.AreEqual(1, f.Me.Power);
            Assert.IsFalse(f.TryPlay(Fight.Card("한1", cost: 2)));
            Assert.AreEqual(99, f.Foe.Han);
        }

        [Test]
        public void 소멸_카드는_버림_더미로_가지_않는다()
        {
            var f = new Fight();
            f.TryPlay(Fight.Card("한1", exhaust: true));
            Assert.AreEqual(1, f.Engine.Deck.ExhaustCount);
            Assert.AreEqual(0, f.Engine.Deck.DiscardCount);
        }
    }
}
