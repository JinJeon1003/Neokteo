using System;
using System.Collections.Generic;
using System.Linq;

namespace Neokteo.Core
{
    public enum RunPhase { Map, Combat, Reward, Rest, Event, Shop, CardPick, Victory, Defeat, RelicPick }

    /// <summary>덱에서 카드를 고르는 화면의 용도</summary>
    public enum PickMode { Remove, Upgrade, Duplicate, Transform }

    /// <summary>상점 진열 한 칸 (카드 또는 유물)</summary>
    public sealed class ShopItem
    {
        public CardDef Card;
        public RelicDef Relic;
        public int Price;
        public bool Sold;
    }

    /// <summary>
    /// 한 번의 런을 진행하는 순수 C# 컨트롤러.
    /// 맵 선택 → 전투/엘리트/이벤트/쉼터/상점 → 보상 → 다음 층, 마지막 층은 보스.
    /// 덱, 정신력, 동티 게이지, 골드, 유물은 전투 사이에 이어진다.
    ///
    /// 랜덤: 런 시드 하나에서 맵(막·층별), 보스(막별), 칸 안의 랜덤(막·층·칸별)을 따로 만든다.
    /// 그래서 저장은 "칸에 들어가는 순간"의 상태(Checkpoint)만 남기면 되고,
    /// 불러오면 같은 칸이 같은 결과로 다시 펼쳐진다 (불러오기로 결과를 바꿀 수 없음).
    /// </summary>
    public sealed partial class RunController
    {
        /// <summary>이 런의 밸런스 수치 (런을 시작할 때 복사한 값)</summary>
        public RuleSet Rules { get; }

        /// <summary>규칙 값이 잘못돼 고친 내용 (없으면 null). 화면에서 경고로 보여 준다.</summary>
        public string RulesFixed { get; }

        /// <summary>쉼터 선택지 글</summary>
        public string[] RestOptions => new[]
        {
            "숨 돌리기 (정신력 +" + Rules.RestHealPercent + "%)",
            "굿으로 정화 (동티 -" + Rules.PurifyAmount + ")",
            "단련 (카드 1장 강화)",
        };

        readonly int seed;
        Random rng;                     // 지금 칸에서 쓰는 랜덤 (칸에 들어갈 때 새로 만든다)
        readonly RunData data;
        readonly List<ActDef> acts;
        readonly bool firstClear;
        readonly List<CardDef> deck;
        readonly List<MapNode> choices = new List<MapNode>();
        readonly List<CardDef> rewardChoices = new List<CardDef>();
        readonly List<RelicDef> relicChoices = new List<RelicDef>();
        readonly Dictionary<string, CardDef> cardsById = new Dictionary<string, CardDef>();
        readonly HashSet<string> flags = new HashSet<string>();
        readonly HashSet<string> usedEvents = new HashSet<string>();
        readonly List<EventOptionDef> eventOptions = new List<EventOptionDef>();
        readonly List<RelicDef> relics = new List<RelicDef>();
        readonly List<ShopItem> shopItems = new List<ShopItem>();

        NodeType currentNode;
        IReadOnlyList<EnemyDef> currentEnemies = new EnemyDef[0];   // 지금(마지막) 전투의 넋 (왼쪽부터)
        int removeCount;
        bool shopPurifyBought;
        bool actClearedPending;
        bool relicAfterCombat;
        List<List<MapNode>> map;        // 이번 막의 지도 (층별 칸 목록, 시드로 정해진다)
        MapNode position;               // 지금 서 있는 칸 (null이면 막의 시작, 아직 첫 층 전)
        readonly List<int> path = new List<int>();   // 이번 막에서 지나온 칸 (층마다 MapNode.Index)
        int revealedFloor = -1;         // 점괘로 넋이 보이는 층 (이 층까지)
        RunSave checkpoint;             // 지금 층에 들어설 때의 상태 (저장용)
        int resumeNode = -1;            // 불러온 뒤 다시 들어갈 칸
        bool lastRollSucceeded = true;  // 확률 효과의 성공/실패 기억
        string pendingCombat;
        bool pendingCombatRelic;

        // 이벤트 효과 처리 중 임시 값
        bool pendingReward;
        int pendingRewardGrade;      // 이벤트 보상 열기의 최소 등급
        string pendingFamily;        // 이벤트 계열 카드 고르기 (null이면 없음, ""이면 덱의 주 계열)
        PickMode? pendingPick;

        // 카드 고르기 화면 상태
        int pickCost;
        Action pickDone;
        Action pickCancel;

        public IReadOnlyList<CardDef> Deck => deck;
        public IReadOnlyList<MapNode> Choices => choices;
        public IReadOnlyList<CardDef> RewardChoices => rewardChoices;
        /// <summary>막 보스를 이긴 뒤 고를 수 있는 유물 (RelicPick 단계)</summary>
        public IReadOnlyList<RelicDef> RelicChoices => relicChoices;
        public IReadOnlyList<RelicDef> Relics => relics;
        public IReadOnlyList<ShopItem> ShopItems => shopItems;
        public int ActIndex { get; private set; }
        /// <summary>이 런을 시작한 막 (0이 아니면 막 바로 가기로 시작한 테스트 런)</summary>
        public int StartAct { get; private set; }
        public ActDef CurrentAct => acts[ActIndex];
        public EnemyDef PlannedBoss { get; private set; }
        /// <summary>이번 막의 전체 지도 (층별, 아래층부터). 마지막 층은 보스 하나.</summary>
        public IReadOnlyList<IReadOnlyList<MapNode>> Map => map;
        /// <summary>이번 막의 지도 모양 (막에 따로 정한 층 수·가로 칸·길 수를 반영한 규칙)</summary>
        public RuleSet MapRules => mapRules ?? Rules;
        RuleSet mapRules;
        public MapNode Position => position;
        public IReadOnlyList<int> Path => path;

        /// <summary>이번 막에서 지나온 칸인지</summary>
        public bool IsVisited(MapNode n) => n.Floor < path.Count && path[n.Floor] == n.Index;

        /// <summary>지금 고를 수 있는 칸인지</summary>
        public bool IsChoice(MapNode n) => choices.Contains(n);

        /// <summary>그 칸에 어떤 넋이 있는지 보이는지 (지나온 층, 지금 고를 수 있는 칸, 점괘로 비춘 층, 보스)</summary>
        public bool IsRevealed(MapNode n) =>
            n.Type == NodeType.Boss || n.Floor < Floor || n.Floor <= revealedFloor || choices.Contains(n);
        public int Seed => seed;

        /// <summary>저장할 상태. 층에 들어설 때와 칸에 들어갈 때 바뀌고, 그때마다 CheckpointVersion이 오른다.</summary>
        public RunSave Checkpoint => checkpoint;
        public int CheckpointVersion { get; private set; }
        public EventDef CurrentEvent { get; private set; }
        public IReadOnlyList<EventOptionDef> EventOptions => eventOptions;   // 지금 보이는 선택지만
        public bool HasFlag(string flag) => flags.Contains(flag);

        public RunPhase Phase { get; private set; }
        public CharacterDef Character { get; }          // 이번 런의 주인공
        public int Floor { get; private set; }          // 0부터. 지금 고르는 층
        public int Sanity { get; private set; }
        public int MaxSanity { get; private set; }
        public int Gold { get; private set; }
        public int LastGold { get; private set; }       // 직전 전투에서 얻은 골드 (보상 화면 표시용)
        public DongtiGauge Dongti { get; }
        public CombatEngine Combat { get; private set; }

        public PickMode PickMode { get; private set; }
        public bool PickCancelable { get; private set; }

        public int RemovePrice => Rules.ShopRemoveBase + removeCount * Rules.ShopRemoveStep;
        public int PurifyPrice => Rules.ShopPurifyPrice;
        public bool PurifyAvailable => !shopPurifyBought;

        public event Action<string> OnLog;

        /// <summary>지금 전투의 이벤트 (전투가 바뀌어도 구독을 다시 할 필요 없다)</summary>
        public event Action<CombatEvent> OnCombatEvent;

        /// <summary>대사 (전투의 넋 대사, 이벤트 결과 글의 "화자: 대사")</summary>
        public event Action<DialogueLine> OnSpeech;

        /// <summary>
        /// 새 런. 같은 seed면 같은 맵·보스·결과가 나온다.
        /// startAct를 주면 그 막(0부터)에서 바로 시작한다 (테스트용, 덱·정신력·엽전은 처음 상태 그대로).
        /// </summary>
        public RunController(RunData data, int seed, bool firstClear = true, int startAct = 0)
            : this(data, seed, firstClear)
        {
            deck.AddRange(data.StarterDeck);
            MaxSanity = Character.StartSanity(Rules);
            Sanity = MaxSanity;
            Gold = Character.StartGold(Rules);
            foreach (var relic in Character.StartRelics)
                if (!OwnsRelic(relic.Id)) AddRelic(relic);   // 시작 보너스형(최대 정신력 등)도 여기서 적용된다
            Floor = 0;
            ActIndex = Math.Max(0, Math.Min(acts.Count - 1, startAct));
            StartAct = ActIndex;
            PlanBoss();
            BuildMap();
            EnterMap();
        }

        /// <summary>공통 준비 (새 런과 불러오기가 함께 쓴다)</summary>
        RunController(RunData data, int seed, bool firstClear)
        {
            this.seed = seed;
            this.data = data;
            this.firstClear = firstClear;
            Character = data.CharacterOrDefault;
            Rules = (data.Rules ?? new RuleSet()).Clone();   // 런 도중에 바뀌지 않게 복사해 둔다
            RulesFixed = Rules.Sanitize();
            acts = data.ResolveActs();
            deck = new List<CardDef>();
            foreach (var c in data.StarterDeck) Register(c);
            foreach (var c in data.RewardPool) Register(c);
            foreach (var c in data.ExtraCards) Register(c);
            Dongti = new DongtiGauge(Rules);
            rng = MakeRng(0, 0, 0);
        }

        // ---------------- 랜덤 ----------------

        /// <summary>런 시드와 용도 번호들로 랜덤을 만든다. 같은 입력이면 항상 같은 랜덤이 나온다.</summary>
        Random MakeRng(int kind, int a, int b) => SeedRandom(seed, kind, a, b);

        /// <summary>시드와 용도 번호들로 랜덤을 만든다 (런 밖의 도구도 게임과 같은 랜덤을 얻도록 공개).</summary>
        public static Random SeedRandom(int seed, int kind, int a, int b)
        {
            unchecked
            {
                uint h = 2166136261u;
                h = (h ^ (uint)seed) * 16777619u;
                h = (h ^ (uint)kind) * 16777619u;
                h = (h ^ (uint)a) * 16777619u;
                h = (h ^ (uint)b) * 16777619u;
                h ^= h >> 15; h *= 0x2c1b3c6du;
                h ^= h >> 12; h *= 0x297a2d39u;
                h ^= h >> 15;
                return new Random((int)(h & 0x7fffffff));
            }
        }

        const int RngMap = 1, RngBoss = 2, RngNode = 3;

        // ---------------- 저장 / 불러오기 ----------------

        /// <summary>층에 들어설 때: 맵을 만들고 이 상태를 저장 지점으로 남긴다.</summary>
        void EnterMap()
        {
            UpdateChoices();
            Phase = RunPhase.Map;
            checkpoint = BuildSnapshot();
            CheckpointVersion++;
        }

        RunSave BuildSnapshot()
        {
            return new RunSave
            {
                Version = RunSave.CurrentVersion,
                CharacterId = Character.Id,
                Seed = seed,
                FirstClear = firstClear,
                StartAct = StartAct,
                MapFloors = MapRules.MapFloors,
                MapLanes = MapRules.MapLanes,
                MapPaths = MapRules.MapPaths,
                MapWeights = MapRules.MapWeightKey,
                ActIndex = ActIndex,
                Floor = Floor,
                Sanity = Sanity,
                MaxSanity = MaxSanity,
                Gold = Gold,
                Dongti = Dongti.Value,
                RemoveCount = removeCount,
                Deck = deck.Select(c => c.Id).ToList(),
                Relics = relics.Select(r => r.Id).ToList(),
                Flags = flags.OrderBy(f => f, StringComparer.Ordinal).ToList(),
                UsedEvents = usedEvents.OrderBy(e => e, StringComparer.Ordinal).ToList(),
                Path = path.ToList(),
                RevealedFloor = revealedFloor,
                EnteredNode = -1,
            };
        }

        /// <summary>
        /// 저장한 상태로 런을 되살린다. 맵에서 고르는 화면으로 돌아오고, 저장 때 칸에 들어가 있었다면
        /// 구독을 마친 뒤 ResumePendingNode()를 불러 같은 칸에 다시 들어간다.
        /// 되살릴 수 없으면 null (이유는 warnings에 담긴다). 찾지 못한 카드·유물은 건너뛰고 warnings에 남긴다.
        /// </summary>
        public static RunController Restore(RunData data, RunSave save, List<string> warnings)
        {
            if (save == null)
            {
                warnings?.Add("저장 내용이 비어 있다.");
                return null;
            }
            if (save.Version != RunSave.CurrentVersion)
            {
                warnings?.Add($"저장 형식이 다르다 (저장 {save.Version}, 지금 {RunSave.CurrentVersion}).");
                return null;
            }

            string savedCharacter = string.IsNullOrEmpty(save.CharacterId) ? CharacterDef.DefaultId : save.CharacterId;
            if (data.CharacterOrDefault.Id != savedCharacter)
            {
                warnings?.Add($"저장된 캐릭터({savedCharacter})를 지금 데이터에서 찾지 못했다.");
                return null;
            }

            var run = new RunController(data, save.Seed, save.FirstClear);
            if (save.ActIndex < 0 || save.ActIndex >= run.acts.Count || save.Floor < 0 || save.Floor >= run.Rules.ForAct(run.acts[save.ActIndex]).MapFloors)
            {
                warnings?.Add($"저장된 위치가 지금 데이터와 맞지 않는다 ({save.ActIndex + 1}막 {save.Floor + 1}층).");
                return null;
            }

            // 지도 모양을 정하는 규칙이 바뀌었으면 지나온 길이 맞지 않는다 (0은 기록 전 저장: 기본값으로 본다)
            var r = run.Rules.ForAct(run.acts[save.ActIndex]);   // 저장한 막의 지도 모양
            var legacy = new RuleSet();   // 기록 전 저장은 그때의 기본값으로 만들어졌다
            if (Differs(save.MapFloors, r.MapFloors, legacy.MapFloors) || Differs(save.MapLanes, r.MapLanes, legacy.MapLanes) || Differs(save.MapPaths, r.MapPaths, legacy.MapPaths)
                || Differs(save.MapWeights, r.MapWeightKey, legacy.MapWeightKey))
            {
                warnings?.Add("지도 규칙(층 수·가로 칸·길 수·칸 종류 확률, 막별 지도 값)이 바뀌어 이 런은 이어할 수 없다.");
                return null;
            }

            run.ActIndex = save.ActIndex;
            run.StartAct = Math.Max(0, save.StartAct);
            run.Floor = save.Floor;
            run.MaxSanity = Math.Max(1, save.MaxSanity);
            run.Sanity = Math.Max(1, Math.Min(run.MaxSanity, save.Sanity));
            run.Gold = Math.Max(0, save.Gold);
            run.Dongti.Add(save.Dongti);
            run.removeCount = Math.Max(0, save.RemoveCount);
            run.revealedFloor = save.RevealedFloor;

            foreach (var id in save.Deck ?? new List<string>())
            {
                if (id != null && run.cardsById.TryGetValue(id, out var card)) run.deck.Add(card);
                else warnings?.Add($"카드를 찾지 못해 뺐다: {id}");
            }
            foreach (var id in save.Relics ?? new List<string>())
            {
                var relic = data.Relics.FirstOrDefault(r => r.Id == id);
                if (relic == null) warnings?.Add($"유물을 찾지 못해 뺐다: {id}");
                else if (!run.OwnsRelic(id)) run.relics.Add(relic);   // 최대 정신력은 이미 저장값에 반영돼 있다
            }
            foreach (var f in save.Flags ?? new List<string>()) run.flags.Add(f);
            foreach (var e in save.UsedEvents ?? new List<string>()) run.usedEvents.Add(e);

            run.PlanBoss();
            run.BuildMap();

            // 지나온 길을 따라 지도 위 위치를 되찾는다
            var savedPath = save.Path ?? new List<int>();
            if (savedPath.Count != save.Floor)
            {
                warnings?.Add($"지나온 길({savedPath.Count}칸)과 층({save.Floor + 1}층)이 맞지 않는다.");
                return null;
            }
            foreach (int index in savedPath)
            {
                run.UpdateChoices();
                var node = run.choices.FirstOrDefault(n => n.Index == index);
                if (node == null)
                {
                    warnings?.Add("지나온 길이 지금 지도와 맞지 않는다.");
                    return null;
                }
                run.position = node;
                run.path.Add(index);
            }
            run.UpdateChoices();
            run.Phase = RunPhase.Map;
            run.checkpoint = run.BuildSnapshot();
            run.CheckpointVersion = 1;

            if (save.EnteredNode >= 0)
            {
                if (save.EnteredNode < run.choices.Count) run.resumeNode = save.EnteredNode;
                else warnings?.Add("들어가 있던 칸을 찾지 못해 맵에서 다시 고른다.");
            }
            return run;
        }

        /// <summary>저장된 규칙 값이 지금과 다른지. saved가 0이면 기록 전 저장이라 legacy(그때의 기본값, 0이면 검사 안 함)와 비교한다.</summary>
        static bool Differs(int saved, int current, int legacy)
        {
            if (saved == 0) return legacy != 0 && legacy != current;
            return saved != current;
        }

        /// <summary>불러온 런이 칸 안에서 저장됐다면 그 칸에 다시 들어간다. (OnLog 구독 뒤에 부른다)</summary>
        public void ResumePendingNode()
        {
            if (Phase != RunPhase.Map || resumeNode < 0) return;
            int index = resumeNode;
            resumeNode = -1;
            ChooseNode(index);
        }

        // ---------------- 유물 ----------------

        int RelicSum(RelicEffectType type)
        {
            return relics.Where(r => r.Effect == type).Sum(r => r.Amount);
        }

        bool OwnsRelic(string id)
        {
            return relics.Any(r => r.Id == id);
        }

        void AddRelic(RelicDef relic)
        {
            relics.Add(relic);
            if (relic.Effect == RelicEffectType.MaxSanity)
            {
                MaxSanity += relic.Amount;
                Sanity += relic.Amount;
            }
            Say($"유물 획득: [{relic.Name}] — {relic.Description}");
        }

        void GrantRandomRelic()
        {
            var candidates = data.Relics.Where(r => !r.EventOnly && !OwnsRelic(r.Id)).ToList();
            if (candidates.Count == 0)
            {
                Say("얻을 수 있는 유물이 더 없다.");
                return;
            }
            AddRelic(candidates[rng.Next(candidates.Count)]);
        }

        // ---------------- 엽전 ----------------

        int AddGold(int baseAmount)
        {
            int amount = baseAmount * (100 + RelicSum(RelicEffectType.GoldPercent)) / 100;
            Gold += amount;
            return amount;
        }

        void Say(string message)
        {
            OnLog?.Invoke(message);
        }
    }
}
