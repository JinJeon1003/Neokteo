using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Neokteo.Core.Tests
{
    /// <summary>
    /// 시험용 전투. 카드와 넋을 시트와 같은 글(AbilityText·PatternText)로 그 자리에서 만들어 쓴다.
    /// 규칙 수치도 여기서 고정해서, 밸런스(시트·Rules 에셋·기본값)를 바꿔도 테스트가 깨지지 않는다.
    /// 기본값: 정신력 50, 한 100인 그리움 넋이 턴마다 호소 6. 손패는 비어 있고 카드 비용은 0이다.
    /// </summary>
    sealed class Fight
    {
        public readonly CombatEngine Engine;
        public readonly List<CombatEvent> Events = new List<CombatEvent>();

        public PlayerUnit Me => Engine.Player;
        public EnemyUnit Foe => Engine.Enemies[0];

        public static RuleSet TestRules() => new RuleSet
        {
            HandSize = 5, MaxHandSize = 10, PowerPerTurn = 3,
            MatchMultiplier = 1.5, AgitationAttackBonus = 2, EnrageAt = 3, EnrageMultiplier = 2.0,
            LowSanityPercent = 30, ResonanceMax = 10, ResonanceMissLoss = 1,
            StaggerTurns = 1, StaggerDamageMultiplier = 2.0, TalismanMax = 3,
        };

        public Fight(string pattern = "W6", int deckSize = 0, int sanity = 50, RelicDef relic = null)
            : this(new[] { Enemy(pattern) }, deckSize, sanity, relic) { }

        public Fight(EnemyDef[] enemies, int deckSize = 0, int sanity = 50, RelicDef relic = null, int maxSanity = 50, int seed = 1)
        {
            var deck = Enumerable.Range(0, deckSize).Select(i => Card("방어1")).ToList();
            Engine = new CombatEngine(deck, enemies, sanity, Math.Max(maxSanity, sanity), new Random(seed), 0, TestRules());
            if (relic != null) Engine.Relics = new[] { relic };
            Engine.OnEvent += Events.Add;
            Engine.Begin();
        }

        public static EnemyDef Enemy(string pattern = "W6", int han = 100, Emotion emotion = Emotion.Longing, string name = "시험 넋") =>
            new EnemyDef { Id = name, Name = name, MaxHan = han, StartEmotion = emotion, Pattern = PatternText.Parse(pattern) };

        public static CardDef Card(string abilities, Emotion? emotion = null, int cost = 0, bool exhaust = false) =>
            new CardDef { Id = abilities, Name = abilities, Abilities = AbilityText.Parse(abilities), MatchEmotion = emotion, Cost = cost, Exhaust = exhaust };

        public static RelicDef Relic(RelicPreset preset, int amount) =>
            new RelicDef { Id = preset.ToString(), Name = preset.ToString(), Abilities = RelicPresets.Build(preset, amount, TestRules()) };

        /// <summary>카드를 손에 넣고 바로 낸다. 못 내면 테스트가 실패한다.</summary>
        public Fight Play(string abilities, Emotion? emotion = null, int target = 0)
        {
            Assert.IsTrue(TryPlay(Card(abilities, emotion), target), $"[{abilities}] 카드를 내지 못했다");
            return this;
        }

        public bool TryPlay(CardDef card, int target = 0)
        {
            Assert.IsTrue(Engine.CheatAddToHand(card), "손패에 카드를 넣지 못했다");
            return Engine.PlayCard(Engine.Deck.Hand.Count - 1, Engine.Enemies[target]);
        }

        public Fight EndTurn(int times = 1)
        {
            for (int i = 0; i < times; i++) Engine.EndTurn();
            return this;
        }

        public int Count(CombatEventType type) => Events.Count(e => e.Type == type);
    }
}
