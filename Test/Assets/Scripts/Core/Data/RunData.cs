using System.Collections.Generic;

namespace Neokteo.Core
{
    /// <summary>한 막(1막 서낭당 길 등)의 콘텐츠</summary>
    public sealed class ActDef
    {
        public string Name;
        public List<EnemyDef> NormalEnemies = new List<EnemyDef>();
        public List<EnemyGroupDef> Groups = new List<EnemyGroupDef>();   // 일반 전투 칸에 함께 나오는 넋 묶음 (없으면 하나씩만)
        public List<EnemyDef> Elites = new List<EnemyDef>();
        public List<EnemyDef> Bosses = new List<EnemyDef>();   // 후보 목록 (1명이면 고정)
        public int StoryBossIndex = -1;                         // 첫 클리어 런에서 고정으로 나오는 스토리 보스 (-1이면 없음)
        public List<EventDef> Events = new List<EventDef>();

        // 이 막만의 지도 모양 (0이면 RuleSet 값을 쓴다)
        public int MapFloors;
        public int MapLanes;
        public int MapPaths;
        public int GroupPercent;   // 넋 묶음 확률(%)
    }

    /// <summary>
    /// 한 번의 런에 쓰는 콘텐츠 묶음. 에셋(GameDatabase)이든 코드 데이터든 이걸로 RunController에 넘긴다.
    /// Acts를 채우면 막 단위로 진행하고, 비워 두면 아래 낱개 목록으로 1막짜리 런을 만든다.
    /// </summary>
    public sealed class RunData
    {
        // 이번 런이 쓰는 목록 (ForCharacter가 공용 + 고른 캐릭터의 것으로 채운다. 캐릭터가 없는 데이터는 그대로 쓴다)
        public List<CardDef> StarterDeck = new List<CardDef>();
        public List<CardDef> RewardPool = new List<CardDef>();      // 전투 보상·상점 카드 후보 (고른 캐릭터의 카드)

        // 캐릭터 (비어 있으면 기본 주인공 달래로 위 목록을 그대로 쓴다)
        public List<CharacterDef> Characters = new List<CharacterDef>();
        public CharacterDef Character;                              // 이번 런의 주인공 (ForCharacter가 정한다)
        public List<CardDef> CommonStarterDeck = new List<CardDef>();   // 어느 캐릭터든 시작 덱에 넣는 공용 카드
        public List<CardDef> CommonRewardPool = new List<CardDef>();    // 어느 캐릭터든 상점의 공용 칸과 이벤트에서만 얻는 공용 카드 (전투 보상에는 안 나온다)

        public List<CardDef> ExtraCards = new List<CardDef>();      // 보상에는 안 나오지만 이벤트로 얻는 카드 (저주 등)
        public List<RelicDef> Relics = new List<RelicDef>();
        public List<ActDef> Acts = new List<ActDef>();
        public RuleSet Rules = new RuleSet();                       // 밸런스 수치 (비우면 기본값)

        // ---- 막 없이 1막짜리로 쓸 때 (샘플 데이터) ----
        public List<EnemyDef> NormalEnemies = new List<EnemyDef>();
        public List<EnemyDef> Elites = new List<EnemyDef>();
        public EnemyDef Boss;
        public List<EventDef> Events = new List<EventDef>();

        /// <summary>이번 런의 주인공 (정하지 않았으면 기본 주인공)</summary>
        public CharacterDef CharacterOrDefault => Character ?? CharacterDef.Default();

        /// <summary>
        /// id의 캐릭터로 런을 시작할 데이터를 만든다 (시작 덱은 공용 + 그 캐릭터의 것, 보상은 그 캐릭터의 카드만, 다른 캐릭터의 시작 유물은 보상에서 뺀다).
        /// id가 비었거나 없으면 첫 캐릭터. 캐릭터 목록이 비어 있으면 그대로 돌려준다.
        /// </summary>
        public RunData ForCharacter(string id)
        {
            if (Characters.Count == 0) return this;
            var c = Characters.Find(x => x.Id == id) ?? Characters[0];

            var others = new HashSet<string>();   // 다른 캐릭터의 시작 유물 (id로 비교: 에셋마다 Def가 따로 만들어진다)
            foreach (var o in Characters)
                if (o != c) foreach (var r in o.StartRelics) others.Add(r.Id);
            foreach (var r in c.StartRelics) others.Remove(r.Id);

            var copy = (RunData)MemberwiseClone();
            copy.Character = c;
            copy.StarterDeck = new List<CardDef>(CommonStarterDeck);
            copy.StarterDeck.AddRange(c.StarterDeck);
            copy.RewardPool = new List<CardDef>(c.CardPool.Count > 0 ? c.CardPool : CommonRewardPool);   // 자기 카드가 없으면 공용으로 대신한다
            copy.Relics = Relics.FindAll(r => !others.Contains(r.Id));
            foreach (var r in c.StartRelics) if (!copy.Relics.Exists(x => x.Id == r.Id)) copy.Relics.Add(r);
            return copy;
        }

        /// <summary>실제로 진행할 막 목록</summary>
        public List<ActDef> ResolveActs()
        {
            if (Acts.Count > 0) return Acts;
            var single = new ActDef
            {
                Name = "1막",
                NormalEnemies = NormalEnemies,
                Elites = Elites,
                Events = Events,
            };
            if (Boss != null) single.Bosses.Add(Boss);
            return new List<ActDef> { single };
        }
    }
}
