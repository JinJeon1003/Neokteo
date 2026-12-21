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
    public sealed class RunController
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

        // ---------------- 막 ----------------

        /// <summary>이번 막의 보스를 정한다. 첫 클리어 런은 스토리 보스 고정, 이후는 후보 중 무작위.</summary>
        void PlanBoss()
        {
            var act = CurrentAct;
            PlannedBoss = PickBoss(act, ActIndex, seed, firstClear);
        }

        /// <summary>막의 보스: 첫 클리어 런은 스토리 보스 고정, 이후는 시드로 후보 중 하나. 보스가 없으면 null.</summary>
        public static EnemyDef PickBoss(ActDef act, int actIndex, int seed, bool firstClear)
        {
            if (act.Bosses.Count == 0) return null;
            if (firstClear && act.StoryBossIndex >= 0 && act.StoryBossIndex < act.Bosses.Count)
                return act.Bosses[act.StoryBossIndex];
            return act.Bosses[SeedRandom(seed, RngBoss, actIndex, 0).Next(act.Bosses.Count)];
        }

        void StartNextAct()
        {
            ActIndex++;
            Floor = 0;
            usedEvents.Clear();
            position = null;
            path.Clear();
            revealedFloor = -1;

            int heal = MaxSanity * Rules.ActClearHealPercent / 100;
            Sanity = Math.Min(MaxSanity, Sanity + heal);
            Say($"— {CurrentAct.Name} —  (정신력 +{heal})");

            PlanBoss();
            BuildMap();
            EnterMap();
        }

        /// <summary>카드와 그 강화형들을 id로 찾을 수 있게 등록한다.</summary>
        void Register(CardDef card)
        {
            int guard = 0;
            for (var c = card; c != null && guard < 5; c = c.Upgraded, guard++)
                cardsById[c.Id] = c;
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

        // ---------------- 테스트용 치트 ----------------

        /// <summary>[테스트] 얻을 수 있는 모든 카드 (강화된 카드 포함)</summary>
        public IEnumerable<CardDef> CheatCards => cardsById.Values;

        /// <summary>[테스트] 모든 유물 (이벤트 전용 포함)</summary>
        public IReadOnlyList<RelicDef> CheatRelics => data.Relics;

        public bool OwnsRelicId(string id) => OwnsRelic(id);

        /// <summary>
        /// [테스트] 카드를 덱에 넣는다. 저장 지점에도 넣어 이어하기 뒤에도 남는다.
        /// 전투 중이면 지금 전투의 덱에는 들어가지 않고 다음 전투부터 나온다.
        /// </summary>
        public bool CheatAddCard(string id)
        {
            if (id == null || !cardsById.TryGetValue(id, out var card)) return false;
            deck.Add(card);
            checkpoint?.Deck.Add(card.Id);
            CheckpointVersion++;
            Say($"[치트] 카드 추가: {card.Name}");
            return true;
        }

        /// <summary>[테스트] 전투 중 내 턴에 카드를 손패에 바로 넣는다. 이번 전투에만 있고 덱에는 남지 않는다.</summary>
        public bool CheatAddCardToHand(string id)
        {
            if (Phase != RunPhase.Combat || Combat == null) return false;
            if (id == null || !cardsById.TryGetValue(id, out var card)) return false;
            return Combat.CheatAddToHand(card);
        }

        /// <summary>
        /// [테스트] 지금 전투를 넋 count명과의 전투로 처음부터 다시 시작한다. 첫 넋은 지금 넋이고, 나머지는 이 막의 일반 넋에서 고른다.
        /// 보상은 지금 칸 그대로다. 저장에는 남지 않아 이어하기를 하면 원래 전투로 돌아간다.
        /// </summary>
        public bool CheatFightGroup(int count)
        {
            var pool = CurrentAct.NormalEnemies;
            if (Phase != RunPhase.Combat || Combat == null || pool.Count == 0) return false;
            var group = new EnemyDef[Math.Max(1, Math.Min(count, CombatEngine.MaxEnemies))];
            group[0] = currentEnemies[0];
            for (int i = 1; i < group.Length; i++) group[i] = pool[rng.Next(pool.Count)];
            Say($"[치트] 넋 {group.Length}명과 다시 마주한다.");
            StartCombat(group);
            return true;
        }

        /// <summary>[테스트] 유물을 얻는다. 저장 지점에도 넣는다. 전투 중이면 지금 전투에도 바로 적용한다.</summary>
        public bool CheatAddRelic(string id)
        {
            var relic = data.Relics.FirstOrDefault(r => r.Id == id);
            if (relic == null || OwnsRelic(id)) return false;
            AddRelic(relic);
            if (checkpoint != null)
            {
                checkpoint.Relics.Add(relic.Id);
                if (relic.Effect == RelicEffectType.MaxSanity)   // 불러올 때 최대 정신력은 저장값을 그대로 쓴다
                {
                    checkpoint.MaxSanity += relic.Amount;
                    checkpoint.Sanity += relic.Amount;
                }
            }
            CheckpointVersion++;
            if (Combat != null && Phase == RunPhase.Combat) Combat.Relics = relics.ToArray();
            Say($"[치트] 유물 추가: {relic.Name}");
            return true;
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

        int AddGold(int baseAmount)
        {
            int amount = baseAmount * (100 + RelicSum(RelicEffectType.GoldPercent)) / 100;
            Gold += amount;
            return amount;
        }

        // ---------------- 맵 ----------------

        /// <summary>이번 막의 지도를 만든다. 막마다 정해진 랜덤을 쓰므로 언제 만들어도 같다.</summary>
        void BuildMap()
        {
            map = BuildActMap(data, Rules, CurrentAct, ActIndex, seed, PlannedBoss, out mapRules);
        }

        /// <summary>
        /// 막의 지도를 게임과 똑같이 만든다 (지도 미리보기 같은 도구도 이것을 쓴다).
        /// rules는 런의 규칙(Sanitize 뒤), mapRules는 막별 지도 값을 덮은 규칙.
        /// </summary>
        public static List<List<MapNode>> BuildActMap(RunData data, RuleSet rules, ActDef act, int actIndex, int seed, EnemyDef boss, out RuleSet mapRules)
        {
            return BuildActMap(data, rules, act, actIndex, seed, boss, out mapRules, out _);
        }

        /// <summary>BuildActMap과 같고, 모양 후보를 고른 결과(shape)도 돌려준다 (지도 미리보기 창용).</summary>
        public static List<List<MapNode>> BuildActMap(RunData data, RuleSet rules, ActDef act, int actIndex, int seed, EnemyDef boss, out RuleSet mapRules, out MapGenerator.ShapeInfo shape)
        {
            mapRules = rules.ForAct(act);
            return MapGenerator.Generate(SeedRandom(seed, RngMap, actIndex, 0), act, boss, data.RewardPool.Count > 0, mapRules, out shape);
        }

        /// <summary>지금 고를 수 있는 칸: 막의 시작이면 첫 층 전부, 아니면 서 있는 칸에서 이어진 칸들</summary>
        void UpdateChoices()
        {
            choices.Clear();
            choices.AddRange(position == null ? map[0] : position.Next);
        }

        public void ChooseNode(int index)
        {
            if (Phase != RunPhase.Map) return;
            if (index < 0 || index >= choices.Count) return;

            var node = choices[index];
            currentNode = node.Type;

            // 저장 지점: 어느 칸에 들어갔는지 남긴다. 칸 안의 랜덤은 막·층·칸 번호로 정해진다.
            checkpoint.EnteredNode = index;
            CheckpointVersion++;
            rng = MakeRng(RngNode, ActIndex * 100 + Floor, index);
            position = node;
            path.Add(node.Index);

            switch (node.Type)
            {
                case NodeType.Battle:
                case NodeType.Elite:
                case NodeType.Boss:
                    if (node.Enemy == null)
                    {
                        CoreLog.Warn($"[지도] {ActIndex + 1}막 {Floor + 1}층 {node.Type} 칸에 넋이 없다 (막의 넋·보스 목록 확인). 칸을 건너뛴다.");
                        Say("[경고] 이 칸에 넋이 없어 건너뛴다.");
                        if (node.Type == NodeType.Boss)
                        {
                            // 보스 칸은 막의 끝이다: 층만 올리면 지도 밖으로 나가 멈추므로 막을 마친 것으로 친다
                            if (ActIndex >= acts.Count - 1) { Phase = RunPhase.Victory; break; }
                            actClearedPending = true;
                        }
                        EndNode();
                        break;
                    }
                    StartCombat(node.Enemies.ToArray());
                    break;
                case NodeType.Rest:
                    Say("굿판 쉼터에 닿았다.");
                    Phase = RunPhase.Rest;
                    break;
                case NodeType.Event:
                    BeginEvent();
                    break;
                case NodeType.Shop:
                    BeginShop();
                    break;
            }
        }

        void EndNode()
        {
            if (actClearedPending)
            {
                actClearedPending = false;
                StartNextAct();
                return;
            }
            Floor++;
            EnterMap();
        }

        // ---------------- 전투 ----------------

        void StartCombat(params EnemyDef[] enemies)
        {
            // 동티가 '예고' 단계 이상이면 넋이 처음부터 격앙된 채로 나온다.
            int startAgitation = Dongti.Value >= Dongti.AlertAt ? 1 : 0;
            // 무거운 짐: 신력을 더 받는 대신 넋이 격앙된 채로 나온다.
            if (RelicSum(RelicEffectType.TurnPowerBurden) > 0) startAgitation += Rules.BurdenStartAgitation;
            currentEnemies = enemies;

            int bonusWard = RelicSum(RelicEffectType.StartWard);
            int bonusPower = RelicSum(RelicEffectType.StartPower);
            // 이벤트로 준비해 둔 유리함 (한 번 쓰면 사라짐)
            if (flags.Remove("lit_shrine"))
            {
                bonusWard += Rules.LitShrineWard;
                Say($"밝힌 불이 지켜 준다. 방어 +{Rules.LitShrineWard}");
            }
            if (currentNode == NodeType.Boss && flags.Contains("last_table_prepared"))
            {
                bonusWard += Rules.LastTableWard;
                Say($"정성껏 차린 굿상이 힘이 된다. 방어 +{Rules.LastTableWard}");
            }

            Combat = new CombatEngine(deck, enemies, Sanity, MaxSanity, rng, startAgitation, Rules)
            {
                BonusStartWard = bonusWard,
                BonusStartPower = bonusPower,
                Relics = relics.ToArray(),
                HasFlag = flag => flags.Contains(flag),
                PlayerName = Character.Name,
            };
            Combat.OnLog += Say;
            Combat.OnEvent += e =>
            {
                OnCombatEvent?.Invoke(e);
                if (e.Type == CombatEventType.Speech && e.Line.HasSpeaker) OnSpeech?.Invoke(e.Line);
            };
            Combat.OnDebtGained += debt =>
            {
                int perDebt = Math.Max(0, Rules.DongtiPerDebt - RelicSum(RelicEffectType.DebtDongtiReduction));
                int amount = perDebt * debt;
                Dongti.Add(amount);
                Say($"[동티] +{amount} (빚)");
            };
            Phase = RunPhase.Combat;
            Combat.Begin();
        }

        /// <summary>전투 입력(카드 사용, 턴 종료) 뒤에 호출한다. 전투가 끝났으면 다음 단계로 넘긴다.</summary>
        public void Sync()
        {
            if (Phase != RunPhase.Combat || Combat == null) return;

            if (Combat.Phase == CombatPhase.Defeat)
            {
                Sanity = 0;
                Phase = RunPhase.Defeat;
                Say("런이 끝났다.");
                return;
            }

            if (Combat.Phase == CombatPhase.Victory)
            {
                Sanity = Combat.Sanity;
                Combat = null;
                // 마지막 보스를 이기면 시즌 완주: 동티가 차 있어도 발동하지 않는다
                bool finalBoss = currentNode == NodeType.Boss && ActIndex >= acts.Count - 1;
                if (!finalBoss && !SettleDongti()) return;

                foreach (var enemy in currentEnemies)
                    if (!string.IsNullOrEmpty(enemy.SetFlagOnVictory)) flags.Add(enemy.SetFlagOnVictory);

                if (currentNode == NodeType.Boss)
                {
                    if (finalBoss)
                    {
                        Phase = RunPhase.Victory;
                        Say($"{CurrentAct.Name}을(를) 마쳤다. 시즌을 완주했다!");
                        return;
                    }
                    // 막 보스: 유물 고르기 → 카드 보상을 받은 뒤 다음 막으로
                    Say($"{CurrentAct.Name}을(를) 마쳤다.");
                    actClearedPending = true;
                }

                GrantCombatRewards();
                MaybeBlueFire();
                if (currentNode == NodeType.Boss && BeginRelicPick()) return;
                BeginReward();
            }
        }

        // ---------------- 보스 유물 고르기 ----------------

        /// <summary>막 보스를 이긴 뒤 유물 후보를 뽑는다. 고를 것이 없으면 false.</summary>
        bool BeginRelicPick()
        {
            relicChoices.Clear();
            var pool = data.Relics.Where(r => !r.EventOnly && !OwnsRelic(r.Id)).ToList();
            for (int i = 0; i < Rules.BossRelicChoices && pool.Count > 0; i++)
            {
                int j = rng.Next(pool.Count);
                relicChoices.Add(pool[j]);
                pool.RemoveAt(j);
            }
            if (relicChoices.Count == 0) return false;
            Phase = RunPhase.RelicPick;
            return true;
        }

        public void PickRelic(int index)
        {
            if (Phase != RunPhase.RelicPick) return;
            if (index < 0 || index >= relicChoices.Count) return;
            AddRelic(relicChoices[index]);
            relicChoices.Clear();
            BeginReward();
        }

        public void SkipRelic()
        {
            if (Phase != RunPhase.RelicPick) return;
            Say("유물을 받지 않고 지나간다.");
            relicChoices.Clear();
            BeginReward();
        }

        void GrantCombatRewards()
        {
            bool elite = currentNode == NodeType.Elite;
            int baseGold = elite
                ? rng.Next(Rules.GoldEliteMin, Rules.GoldEliteMax + 1)
                : rng.Next(Rules.GoldNormalMin, Rules.GoldNormalMax + 1);
            if (position?.Group != null) baseGold += Rules.GoldGroupBonus;   // 넋 묶음 칸
            LastGold = AddGold(baseGold);
            Say($"엽전 +{LastGold}");
            if (elite || relicAfterCombat) GrantRandomRelic();
            relicAfterCombat = false;
        }

        /// <summary>엄마 혼의 숨은 도움: 전투 뒤 가끔 푸른 불이 정신력을 조금 회복시킨다.</summary>
        void MaybeBlueFire()
        {
            if (currentNode == NodeType.Boss) return;
            if (rng.Next(100) >= Rules.BlueFireChance) return;
            Sanity = Math.Min(MaxSanity, Sanity + Rules.BlueFireHeal);
            Say($"어디선가 푸른 불이 일렁인다. 누가 도와주나 봐요. (정신력 +{Rules.BlueFireHeal})");
        }

        /// <summary>동티가 100이면 발동: 정신력 피해를 입고 게이지가 되돌아간다. 쓰러지면 false.</summary>
        bool SettleDongti()
        {
            if (Dongti.Value < Dongti.Max) return true;

            Sanity = Math.Max(0, Sanity - Rules.DongtiTriggerSanityLoss);
            Dongti.Reduce(Dongti.Value - Rules.DongtiResetTo);
            Say($"[동티 발동] 정신력 -{Rules.DongtiTriggerSanityLoss}, 동티 {Rules.DongtiResetTo}로 되돌아간다.");

            if (Sanity <= 0)
            {
                Phase = RunPhase.Defeat;
                Say("런이 끝났다.");
                return false;
            }
            return true;
        }

        // ---------------- 보상 ----------------

        /// <summary>
        /// 카드 보상을 펼친다. 보스(1·2막)는 BossRewardMinGrade 이상, 엘리트는 엘리트 비중 + 고급 이상 보장,
        /// 그 밖(일반 전투·이벤트)은 보통 비중. minGrade를 주면 그 등급 이상만 (이벤트의 보상 열기).
        /// </summary>
        void BeginReward(int minGrade = 0)
        {
            rewardChoices.Clear();
            var pool = new List<CardDef>(data.RewardPool);
            bool elite = currentNode == NodeType.Elite;
            if (currentNode == NodeType.Boss) minGrade = Math.Max(minGrade, Rules.BossRewardMinGrade);
            int[] weights = elite ? EliteGradeWeights : RewardGradeWeights;
            int guaranteed = elite ? Rules.EliteGuaranteedUncommon : 0;

            for (int i = 0; i < Rules.RewardChoices && pool.Count > 0; i++)
            {
                int min = i < guaranteed ? Math.Max(minGrade, (int)CardGrade.Uncommon) : minGrade;
                int j = PickGradedIndex(pool, weights, min);
                rewardChoices.Add(pool[j]);
                pool.RemoveAt(j);
            }
            Phase = RunPhase.Reward;
        }

        /// <summary>계열 카드 고르기 (이벤트). family가 비면 덱에 가장 많은 계열. 계열 카드가 없으면 보통 보상.</summary>
        void BeginFamilyReward(string family)
        {
            if (string.IsNullOrEmpty(family)) family = MainFamily();
            var pool = family == null ? new List<CardDef>() : data.RewardPool.Where(c => c.Family == family).ToList();
            if (pool.Count == 0)
            {
                Say(family == null ? "덱에 계열 카드가 없다. 보통 보상을 고른다." : $"[{family}] 계열 카드가 없다. 보통 보상을 고른다.");
                BeginReward();
                return;
            }
            Say($"[{family}] 계열 카드 중에서 고른다.");
            rewardChoices.Clear();
            for (int i = 0; i < Rules.RewardChoices && pool.Count > 0; i++)
            {
                int j = PickGradedIndex(pool, RewardGradeWeights, 0);
                rewardChoices.Add(pool[j]);
                pool.RemoveAt(j);
            }
            Phase = RunPhase.Reward;
        }

        /// <summary>덱에 가장 많은 계열 (같으면 이름 순으로 앞). 없으면 null.</summary>
        string MainFamily()
        {
            return deck.Where(c => !string.IsNullOrEmpty(c.Family))
                       .GroupBy(c => c.Family)
                       .OrderByDescending(g => g.Count()).ThenBy(g => g.Key, StringComparer.Ordinal)
                       .Select(g => g.Key).FirstOrDefault();
        }

        int[] RewardGradeWeights => new[] { Rules.RewardGradeWeightCommon, Rules.RewardGradeWeightUncommon, Rules.RewardGradeWeightRare };
        int[] EliteGradeWeights => new[] { Rules.EliteGradeWeightCommon, Rules.EliteGradeWeightUncommon, Rules.EliteGradeWeightRare };

        /// <summary>
        /// 등급을 먼저 굴리고 그 등급 카드 중 하나를 고른다 (계열 가중치는 그 안에서). minGrade 이상만 보되,
        /// 그런 카드가 없으면 한 단계씩 내린다. 후보의 등급이 하나뿐이면 등급을 굴리지 않아 예전 결과를 지킨다.
        /// </summary>
        int PickGradedIndex(List<CardDef> pool, int[] weights, int minGrade)
        {
            var idx = new List<int>();
            for (int g = Math.Min(minGrade, (int)CardGrade.Rare); g >= 0 && idx.Count == 0; g--)
                for (int i = 0; i < pool.Count; i++)
                    if ((int)pool[i].Grade >= g) idx.Add(i);
            if (idx.Count == 0) return rng.Next(pool.Count);

            var present = idx.Select(i => (int)pool[i].Grade).Distinct().OrderBy(g => g).ToList();
            if (present.Count > 1)
            {
                int total = present.Sum(g => Math.Max(0, weights[g]));
                int chosen;
                if (total <= 0) chosen = present[rng.Next(present.Count)];
                else
                {
                    int roll = rng.Next(total);
                    chosen = present[present.Count - 1];
                    foreach (int g in present)
                    {
                        roll -= Math.Max(0, weights[g]);
                        if (roll < 0) { chosen = g; break; }
                    }
                }
                idx = idx.Where(i => (int)pool[i].Grade == chosen).ToList();
            }

            var sub = idx.Select(i => pool[i]).ToList();
            return idx[PickRewardIndex(sub)];
        }

        /// <summary>
        /// 보상 카드 하나를 고른다. 덱에 같은 계열 카드가 있으면 그 카드의 비중이 FamilyRewardBonusPercent만큼 크다.
        /// 비중이 모두 같으면 예전과 같은 방식(rng.Next(개수))으로 골라 같은 시드의 결과를 지킨다.
        /// </summary>
        int PickRewardIndex(List<CardDef> pool)
        {
            int bonus = Rules.FamilyRewardBonusPercent;
            var families = new HashSet<string>();
            if (bonus > 0)
                foreach (var c in deck)
                    if (!string.IsNullOrEmpty(c.Family)) families.Add(c.Family);

            bool Boosted(CardDef c) => !string.IsNullOrEmpty(c.Family) && families.Contains(c.Family);
            if (families.Count == 0 || !pool.Exists(Boosted)) return rng.Next(pool.Count);

            int total = 0;
            foreach (var c in pool) total += 100 + (Boosted(c) ? bonus : 0);
            int roll = rng.Next(total);
            for (int i = 0; i < pool.Count; i++)
            {
                roll -= 100 + (Boosted(pool[i]) ? bonus : 0);
                if (roll < 0) return i;
            }
            return pool.Count - 1;
        }

        public void PickReward(int index)
        {
            if (Phase != RunPhase.Reward) return;
            if (index < 0 || index >= rewardChoices.Count) return;

            var card = rewardChoices[index];
            deck.Add(card);
            Say($"덱에 [{card.Name}] 추가");
            LastGold = 0;
            EndNode();
        }

        public void SkipReward()
        {
            if (Phase != RunPhase.Reward) return;
            Say("카드를 받지 않고 지나간다.");
            LastGold = 0;
            EndNode();
        }

        // ---------------- 카드 고르기 (제거 / 강화) ----------------

        /// <summary>변환 결과: 같은 등급의 다른 보상 카드 (강화형·같은 카드 제외). 없으면 다른 보상 카드 아무거나.</summary>
        CardDef TransformTarget(CardDef card)
        {
            bool Same(CardDef c) => c.Id == card.Id || (c.Upgraded != null && c.Upgraded.Id == card.Id);
            var pool = data.RewardPool.Where(c => !Same(c) && c.Grade == card.Grade).ToList();
            if (pool.Count == 0) pool = data.RewardPool.Where(c => !Same(c)).ToList();
            return pool.Count == 0 ? null : pool[rng.Next(pool.Count)];
        }

        /// <summary>지금 고르는 용도에서 선택할 수 있는 카드인지</summary>
        public bool IsPickable(CardDef card)
        {
            switch (PickMode)
            {
                case PickMode.Remove: return true;
                case PickMode.Upgrade: return card.Upgraded != null;
                case PickMode.Transform: return true;   // 저주도 바꿀 수 있다
                default: return card.Type != CardType.Curse;   // 복제: 저주는 복제 불가
            }
        }

        void BeginPick(PickMode mode, bool cancelable, int cost, Action onDone, Action onCancel)
        {
            PickMode = mode;
            if (!deck.Any(IsPickable))
            {
                Say(mode == PickMode.Remove ? "없앨 카드가 없다."
                    : mode == PickMode.Upgrade ? "강화할 카드가 없다."
                    : mode == PickMode.Transform ? "바꿀 카드가 없다." : "복제할 카드가 없다.");
                var next = onCancel ?? onDone;
                next?.Invoke();
                return;
            }

            PickCancelable = cancelable;
            pickCost = cost;
            pickDone = onDone;
            pickCancel = onCancel;
            Phase = RunPhase.CardPick;
        }

        /// <summary>index는 Deck 기준</summary>
        public void PickDeckCard(int index)
        {
            if (Phase != RunPhase.CardPick) return;
            if (index < 0 || index >= deck.Count) return;

            var card = deck[index];
            if (!IsPickable(card)) return;

            if (PickMode == PickMode.Remove)
            {
                deck.RemoveAt(index);
                Say($"[{card.Name}]을(를) 덱에서 없앴다.");
            }
            else if (PickMode == PickMode.Upgrade)
            {
                deck[index] = card.Upgraded;
                Say($"[{card.Name}] → [{card.Upgraded.Name}]");
            }
            else if (PickMode == PickMode.Transform)
            {
                var into = TransformTarget(card);
                if (into == null) Say($"[{card.Name}]은(는) 바뀌지 않았다. (바꿀 카드가 없다)");
                else
                {
                    deck[index] = into;
                    Say($"[{card.Name}] → [{into.Name}] (변환)");
                }
            }
            else
            {
                deck.Add(card);
                Say($"[{card.Name}]을(를) 한 장 더 얻었다.");
            }

            Gold -= pickCost;
            var done = pickDone;
            ClearPick();
            done?.Invoke();
        }

        public void CancelPick()
        {
            if (Phase != RunPhase.CardPick || !PickCancelable) return;
            var cancel = pickCancel;
            ClearPick();
            cancel?.Invoke();
        }

        void ClearPick()
        {
            pickCost = 0;
            pickDone = null;
            pickCancel = null;
        }

        // ---------------- 쉼터 ----------------

        public void RestChoose(int index)
        {
            if (Phase != RunPhase.Rest) return;

            if (index == 0)
            {
                int heal = MaxSanity * Rules.RestHealPercent / 100;
                Sanity = Math.Min(MaxSanity, Sanity + heal);
                Say($"숨을 돌렸다. 정신력 +{heal}");
                EndNode();
            }
            else if (index == 1)
            {
                Dongti.Reduce(Rules.PurifyAmount);
                Say($"굿으로 정화했다. 동티 -{Rules.PurifyAmount}");
                EndNode();
            }
            else if (index == 2)
            {
                BeginPick(PickMode.Upgrade, true, 0,
                    onDone: EndNode,
                    onCancel: () => Phase = RunPhase.Rest);
            }
        }

        // ---------------- 상점 ----------------

        void BeginShop()
        {
            shopItems.Clear();
            shopPurifyBought = false;

            // 이벤트에서 만든 외상·할인을 정산한다.
            if (flags.Remove("owes_medicine"))
            {
                int repay = Math.Min(Gold, Rules.ShopOwedRepay);
                Gold -= repay;
                Say($"약값 외상을 갚았다. 엽전 -{repay}");
            }
            bool talismanDiscount = flags.Remove("talisman_discount");

            var cardPool = new List<CardDef>(data.RewardPool);
            for (int i = 0; i < Rules.ShopCards && cardPool.Count > 0; i++)
            {
                int j = PickGradedIndex(cardPool, RewardGradeWeights, 0);
                var grade = cardPool[j].Grade;
                int price = grade == CardGrade.Rare ? Rules.ShopCardPriceRare
                          : grade == CardGrade.Uncommon ? Rules.ShopCardPriceUncommon : Rules.ShopCardPrice;
                if (talismanDiscount && cardPool[j].Type == CardType.Talisman)
                    price = price * (100 - Rules.TalismanDiscountPercent) / 100;
                shopItems.Add(new ShopItem { Card = cardPool[j], Price = price });
                cardPool.RemoveAt(j);
            }

            var relicPool = data.Relics.Where(r => !r.EventOnly && !OwnsRelic(r.Id)).ToList();
            for (int i = 0; i < Rules.ShopRelics && relicPool.Count > 0; i++)
            {
                int j = rng.Next(relicPool.Count);
                shopItems.Add(new ShopItem { Relic = relicPool[j], Price = Rules.ShopRelicPrice });
                relicPool.RemoveAt(j);
            }

            Say("장꾼이 짐을 펼친다.");
            Phase = RunPhase.Shop;
        }

        public bool BuyItem(int index)
        {
            if (Phase != RunPhase.Shop) return false;
            if (index < 0 || index >= shopItems.Count) return false;

            var item = shopItems[index];
            if (item.Sold) return false;
            if (Gold < item.Price)
            {
                Say("엽전이 모자라다.");
                return false;
            }

            Gold -= item.Price;
            item.Sold = true;
            if (item.Card != null)
            {
                deck.Add(item.Card);
                Say($"[{item.Card.Name}]을(를) 샀다. (-{item.Price})");
            }
            else
            {
                AddRelic(item.Relic);
            }
            return true;
        }

        public bool BuyPurify()
        {
            if (Phase != RunPhase.Shop || shopPurifyBought) return false;
            if (Gold < PurifyPrice)
            {
                Say("엽전이 모자라다.");
                return false;
            }

            Gold -= PurifyPrice;
            shopPurifyBought = true;
            Dongti.Reduce(Rules.PurifyAmount);
            Say($"장꾼에게 굿값을 치렀다. 동티 -{Rules.PurifyAmount} (-{PurifyPrice})");
            return true;
        }

        public bool BuyRemove()
        {
            if (Phase != RunPhase.Shop) return false;
            if (Gold < RemovePrice)
            {
                Say("엽전이 모자라다.");
                return false;
            }

            BeginPick(PickMode.Remove, true, RemovePrice,
                onDone: () => { removeCount++; Phase = RunPhase.Shop; },
                onCancel: () => Phase = RunPhase.Shop);
            return true;
        }

        public void LeaveShop()
        {
            if (Phase != RunPhase.Shop) return;
            shopItems.Clear();
            EndNode();
        }

        // ---------------- 이벤트 ----------------

        void BeginEvent()
        {
            CurrentEvent = PickEvent();
            if (CurrentEvent == null)
            {
                Say("아무 일도 일어나지 않았다.");
                EndNode();
                return;
            }

            usedEvents.Add(CurrentEvent.Id);
            eventOptions.Clear();
            foreach (var option in CurrentEvent.Options)
            {
                if (!string.IsNullOrEmpty(option.RequireFlag) && !flags.Contains(option.RequireFlag)) continue;
                if (!string.IsNullOrEmpty(option.HideIfFlag) && flags.Contains(option.HideIfFlag)) continue;
                eventOptions.Add(option);
            }
            if (eventOptions.Count == 0)
            {
                Say($"[이벤트] {CurrentEvent.Title} — 고를 수 있는 선택지가 없다.");
                CurrentEvent = null;
                EndNode();
                return;
            }
            Say($"[이벤트] {CurrentEvent.Title}");
            Phase = RunPhase.Event;
        }

        /// <summary>조건(플래그)에 맞는 이벤트 중 아직 안 나온 것을 무작위로. 다 나왔으면 나온 것 중에서.</summary>
        EventDef PickEvent()
        {
            var fresh = new List<EventDef>();
            var any = new List<EventDef>();
            // 막 단위 런은 막마다 이벤트를 따로 가진다. (1막짜리 런도 ResolveActs가 data.Events를 막에 담아 준다)
            foreach (var e in CurrentAct.Events)
            {
                if (!string.IsNullOrEmpty(e.RequireFlag) && !flags.Contains(e.RequireFlag)) continue;
                any.Add(e);
                if (!usedEvents.Contains(e.Id)) fresh.Add(e);
            }
            var list = fresh.Count > 0 ? fresh : any;
            return list.Count == 0 ? null : list[rng.Next(list.Count)];
        }

        /// <summary>엽전이 모자라면 false (화면에서 버튼을 흐리게 할 때 사용)</summary>
        public bool CanChooseEventOption(int index)
        {
            if (Phase != RunPhase.Event) return false;
            if (index < 0 || index >= eventOptions.Count) return false;
            return Gold >= eventOptions[index].GoldCost;
        }

        /// <summary>index는 EventOptions(지금 보이는 선택지) 기준</summary>
        public void EventChoose(int index)
        {
            if (Phase != RunPhase.Event) return;
            if (index < 0 || index >= eventOptions.Count) return;

            var option = eventOptions[index];
            if (Gold < option.GoldCost)
            {
                Say("엽전이 모자라다.");
                return;
            }
            if (option.GoldCost > 0)
            {
                Gold -= option.GoldCost;
                Say($"[엽전] -{option.GoldCost}");
            }
            if (!string.IsNullOrEmpty(option.ResultText))
            {
                Say(option.ResultText);
                var line = DialogueLine.Parse(option.ResultText);
                if (line.HasSpeaker) OnSpeech?.Invoke(line);
            }

            pendingReward = false;
            pendingRewardGrade = 0;
            pendingFamily = null;
            pendingPick = null;
            pendingCombat = null;
            pendingCombatRelic = false;
            lastRollSucceeded = true;
            if (option.Effects != null)
            {
                foreach (var effect in option.Effects) ApplyEffect(effect);
            }

            CurrentEvent = null;
            eventOptions.Clear();

            if (Sanity <= 0)
            {
                Phase = RunPhase.Defeat;
                Say("런이 끝났다.");
                return;
            }
            if (!SettleDongti()) return;

            bool openReward = pendingReward;
            int rewardGrade = pendingRewardGrade;
            string family = pendingFamily;
            string combat = pendingCombat;
            bool combatRelic = pendingCombatRelic;
            Action finish = () =>
            {
                if (combat != null) StartEventCombat(combat, combatRelic);
                else if (family != null) BeginFamilyReward(family);
                else if (openReward) BeginReward(rewardGrade);
                else EndNode();
            };

            if (pendingPick.HasValue) BeginPick(pendingPick.Value, false, 0, finish, finish);
            else finish();
        }

        /// <summary>이벤트에서 이어지는 전투. 이기면 보통 전투(또는 엘리트)와 같은 보상 흐름을 탄다.</summary>
        void StartEventCombat(string kind, bool relicAfter)
        {
            var act = CurrentAct;
            bool elite = kind == "elite" && act.Elites.Count > 0;
            currentNode = elite ? NodeType.Elite : NodeType.Battle;
            var pool = elite ? act.Elites : act.NormalEnemies;
            if (pool.Count == 0)
            {
                Say("[경고] 이 막에 싸울 넋이 없어 전투를 건너뛴다.");
                CoreLog.Warn($"[이벤트] {ActIndex + 1}막에 {(elite ? "엘리트" : "일반")} 넋이 없어 이벤트 전투를 건너뛴다.");
                EndNode();
                return;
            }
            relicAfterCombat = relicAfter;
            StartCombat(pool[rng.Next(pool.Count)]);
        }

        void ApplyEffect(EffectDef effect)
        {
            // 성공/실패가 갈리는 효과: Chance로 굴리고, OnFail은 바로 앞 굴림이 실패했을 때만 적용
            if (effect.OnFail && lastRollSucceeded) return;
            if (effect.Chance > 0)
            {
                lastRollSucceeded = rng.Next(100) < effect.Chance;
                if (!lastRollSucceeded) return;
            }

            switch (effect.Type)
            {
                case EffectType.Dongti:
                    if (effect.Amount >= 0) Dongti.Add(effect.Amount); else Dongti.Reduce(-effect.Amount);
                    Say($"[동티] {(effect.Amount >= 0 ? "+" : "")}{effect.Amount}");
                    break;

                case EffectType.Sanity:
                    Sanity = Math.Max(0, Math.Min(MaxSanity, Sanity + effect.Amount));
                    Say($"[정신력] {(effect.Amount >= 0 ? "+" : "")}{effect.Amount}");
                    break;

                case EffectType.MaxSanity:
                    MaxSanity = Math.Max(1, MaxSanity + effect.Amount);
                    Sanity = Math.Min(MaxSanity, Sanity + Math.Max(0, effect.Amount));
                    Say($"[최대 정신력] {(effect.Amount >= 0 ? "+" : "")}{effect.Amount}");
                    break;

                case EffectType.GainCard:
                    if (cardsById.TryGetValue(effect.Arg ?? "", out var card))
                    {
                        int copies = Math.Max(1, effect.Amount);
                        for (int i = 0; i < copies; i++) deck.Add(card);
                        Say($"덱에 [{card.Name}] {copies}장 추가");
                    }
                    else
                    {
                        Say($"[경고] 카드를 찾지 못함: {effect.Arg}");
                        CoreLog.Warn($"[이벤트] {CurrentEvent?.Id}: 카드 id '{effect.Arg}'를 찾지 못했다.");
                    }
                    break;

                case EffectType.SetFlag:
                    flags.Add(effect.Arg ?? "");
                    break;

                case EffectType.OpenReward:
                    pendingReward = true;
                    pendingRewardGrade = Math.Max(pendingRewardGrade, Math.Max(0, Math.Min((int)CardGrade.Rare, effect.Amount)));
                    break;

                case EffectType.Gold:
                    Gold = Math.Max(0, Gold + effect.Amount);
                    Say($"[엽전] {(effect.Amount >= 0 ? "+" : "")}{effect.Amount}");
                    break;

                case EffectType.GainRelic:
                    var relic = data.Relics.FirstOrDefault(r => r.Id == effect.Arg);
                    if (relic == null)
                    {
                        Say($"[경고] 유물을 찾지 못함: {effect.Arg}");
                        CoreLog.Warn($"[이벤트] {CurrentEvent?.Id}: 유물 id '{effect.Arg}'를 찾지 못했다.");
                    }
                    else if (OwnsRelic(relic.Id)) Say($"이미 가진 유물이다: [{relic.Name}]");
                    else AddRelic(relic);
                    break;

                case EffectType.RemoveCard:
                    if (!pendingPick.HasValue) pendingPick = PickMode.Remove;
                    break;

                case EffectType.UpgradeCard:
                    if (!pendingPick.HasValue) pendingPick = PickMode.Upgrade;
                    break;

                case EffectType.DuplicateCard:
                    if (!pendingPick.HasValue) pendingPick = PickMode.Duplicate;
                    break;

                case EffectType.TransformCard:
                    if (!pendingPick.HasValue) pendingPick = PickMode.Transform;
                    break;

                case EffectType.PickFamilyCard:
                    pendingFamily = (effect.Arg ?? "").Trim();
                    break;

                case EffectType.StartCombat:
                    pendingCombat = effect.Arg == "elite" ? "elite" : "normal";
                    pendingCombatRelic = effect.Amount == 1;
                    break;

                case EffectType.RevealNext:
                    revealedFloor = Math.Max(revealedFloor, Floor + 1 + Rules.MapRevealFloors);
                    Say("점괘가 앞길에 기다리는 넋들을 비춘다.");
                    break;
            }
        }

        void Say(string message)
        {
            OnLog?.Invoke(message);
        }
    }
}
