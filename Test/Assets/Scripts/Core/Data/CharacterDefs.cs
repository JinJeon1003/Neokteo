using System.Collections.Generic;

namespace Neokteo.Core
{
    /// <summary>
    /// 플레이할 수 있는 주인공 하나 (달래 등). 시작 수치·시작 덱·카드 풀·시작 유물을 가진다.
    /// 공용 카드(어느 캐릭터에도 속하지 않는 카드)는 RunData의 공용 목록에 있고, 런을 시작할 때 이 캐릭터의 것과 합친다.
    /// </summary>
    public sealed class CharacterDef
    {
        public string Id;
        public string Name;
        public string Description;
        public int MaxSanity;            // 시작 정신력(최대). 0이면 Rules.StartSanity
        public int Gold = -1;            // 시작 엽전. 음수면 Rules.StartGold
        public List<CardDef> StarterDeck = new List<CardDef>();   // 이 캐릭터만의 시작 카드 (공용 시작 카드와 합친다)
        public List<CardDef> CardPool = new List<CardDef>();      // 이 캐릭터만의 보상·상점 카드 (공용 풀과 합친다)
        public List<RelicDef> StartRelics = new List<RelicDef>(); // 런 시작 때 가진 유물 (다른 캐릭터의 보상에는 나오지 않는다)

        public int StartSanity(RuleSet rules) => MaxSanity > 0 ? MaxSanity : rules.StartSanity;
        public int StartGold(RuleSet rules) => Gold >= 0 ? Gold : rules.StartGold;

        /// <summary>캐릭터 데이터가 없을 때 쓰는 기본 주인공</summary>
        public static CharacterDef Default() => new CharacterDef { Id = DefaultId, Name = "달래" };
        public const string DefaultId = "dallae";
    }

    /// <summary>이름 뒤 조사 (받침에 따라)</summary>
    public static class Josa
    {
        static bool HasFinal(string word)
        {
            if (string.IsNullOrEmpty(word)) return false;
            char c = word[word.Length - 1];
            return c >= '가' && c <= '힣' && (c - '가') % 28 != 0;
        }

        public static string EulReul(string word) => HasFinal(word) ? "을" : "를";
        public static string IGa(string word) => HasFinal(word) ? "이" : "가";
        public static string EunNeun(string word) => HasFinal(word) ? "은" : "는";
    }
}
