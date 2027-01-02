using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Neokteo.Core;

namespace Neokteo.Game
{
    /// <summary>
    /// 런에 쓰는 모든 데이터를 한곳에 모은 에셋. Create → Neokteo → Game Database.
    /// 메뉴 Neokteo → Generate Season 1 Data(실제 시나리오) 또는 Generate Sample Data(구조 시연용)로 자동 생성된다.
    /// Acts를 채우면 막 단위로 진행하고, 비워 두면 아래 낱개 목록으로 1막짜리 런을 만든다.
    /// </summary>
    [CreateAssetMenu(menuName = "Neokteo/Game Database", fileName = "GameDatabase")]
    public sealed class GameDatabaseSO : ScriptableObject
    {
        [Tooltip("플레이할 수 있는 주인공. 비우면 기본 주인공(달래)이 아래 공용 시작 덱·보상 풀만으로 시작한다")]
        public CharacterDataSO[] characters;
        [Tooltip("공용 시작 덱 (모든 캐릭터의 시작 덱에 들어간다). 같은 카드를 여러 장 넣으려면 여러 번 넣는다.")]
        public CardDataSO[] starterDeck;
        [Tooltip("공용 보상 풀 (모든 캐릭터의 전투 보상·상점에 나온다)")]
        public CardDataSO[] rewardPool;
        [Tooltip("보상에는 안 나오지만 이벤트로 얻는 카드 (저주 등)")]
        public CardDataSO[] extraCards;
        public RelicDataSO[] relics;
        [Tooltip("밸런스 수치. 비우면 코드 기본값(Core/Rules.cs)")]
        public RulesSO rules;
        [Tooltip("배경 음악·효과음. 비우면 효과음은 임시 합성음, 음악은 없음")]
        public SoundBankSO sounds;

        [Header("막 단위 구성 (채우면 아래 낱개 목록은 무시)")]
        public ActDataSO[] acts;
        [Tooltip("한 칸에 함께 나오는 넋 묶음 (groups.csv 가져오기가 채운다). 묶음마다 나오는 막을 적는다")]
        public EnemyGroupDataSO[] enemyGroups;

        [Header("1막짜리 구성 (Acts가 비었을 때만 사용)")]
        public EnemyDataSO[] normalEnemies;
        public EnemyDataSO[] elites;
        public EnemyDataSO boss;
        public EventDataSO[] events;

        [Header("데모")]
        [Tooltip("1막 데모용 데이터인지 (끝 화면이 데모 문구로 바뀐다). 공개본을 만드는 Tools/strip-acts.ps1이 켠다")]
        public bool demo;

        /// <summary>새 런을 만든다. 필수 데이터가 비어 있으면 null.</summary>
        public RunController CreateRun(int seed, bool firstClear = true, string characterId = null)
        {
            var data = BuildRunData(characterId);
            return data != null ? new RunController(data, seed, firstClear) : null;
        }

        /// <summary>쓸 수 있는 캐릭터 에셋 (빈 칸은 뺀다)</summary>
        public CharacterDataSO[] Characters => (characters ?? new CharacterDataSO[0]).Where(c => c != null && !string.IsNullOrEmpty(c.id)).ToArray();

        /// <summary>id의 캐릭터 에셋 (없으면 null)</summary>
        public CharacterDataSO FindCharacter(string id) => Characters.FirstOrDefault(c => c.id == id);

        /// <summary>카드가 속한 캐릭터 (공용이면 null)</summary>
        public CharacterDataSO OwnerOf(CardDataSO card) =>
            Characters.FirstOrDefault(ch => (ch.cardPool != null && ch.cardPool.Contains(card)) || (ch.starterDeck != null && ch.starterDeck.Contains(card)));

        /// <summary>시작 덱에 든 장 수 (공용 + 모든 캐릭터)</summary>
        public int StarterCount(CardDataSO card) =>
            (starterDeck ?? new CardDataSO[0]).Count(x => x == card) + Characters.Sum(ch => (ch.starterDeck ?? new CardDataSO[0]).Count(x => x == card));

        /// <summary>보상 풀에 있는지 (공용 또는 어느 캐릭터든)</summary>
        public bool InRewardPool(CardDataSO card) =>
            (rewardPool != null && rewardPool.Contains(card)) || Characters.Any(ch => ch.cardPool != null && ch.cardPool.Contains(card));

        /// <summary>보상 풀 카드 전부 (공용 → 캐릭터 순)</summary>
        public System.Collections.Generic.IEnumerable<CardDataSO> AllRewardCards =>
            (rewardPool ?? new CardDataSO[0]).Concat(Characters.SelectMany(ch => ch.cardPool ?? new CardDataSO[0])).Where(c => c != null).Distinct();

        /// <summary>시작 덱 카드 전부 (공용 → 캐릭터 순, 중복 포함)</summary>
        public System.Collections.Generic.IEnumerable<CardDataSO> AllStarterCards =>
            (starterDeck ?? new CardDataSO[0]).Concat(Characters.SelectMany(ch => ch.starterDeck ?? new CardDataSO[0])).Where(c => c != null);

        /// <summary>
        /// 에셋을 Core의 RunData로 바꾼다 (새 런·불러오기 공용). characterId의 캐릭터로 시작 덱·보상 풀을 맞춘다 (비면 첫 캐릭터).
        /// 필수 데이터가 비어 있으면 null.
        /// </summary>
        public RunData BuildRunData(string characterId = null)
        {
            var common = Defs(starterDeck);
            var commonPool = Defs(rewardPool);
            var ruleSet = rules != null ? rules.ToRuleSet() : new RuleSet();
            var data = new RunData
            {
                StarterDeck = common,
                RewardPool = commonPool,
                CommonStarterDeck = common,
                CommonRewardPool = commonPool,
                Characters = Characters.Select(c => c.ToDef(ruleSet)).ToList(),
                ExtraCards = Defs(extraCards),
                Relics = (relics ?? new RelicDataSO[0]).Where(r => r != null).Select(r => r.ToDef(ruleSet)).ToList(),
                Rules = ruleSet,
            };

            var actDefs = (acts ?? new ActDataSO[0]).Where(a => a != null).Select(a => a.ToDef()).ToList();
            if (actDefs.Count > 0)
            {
                data.Acts = actDefs;
                AddGroups(actDefs);
            }
            else
            {
                data.NormalEnemies = Defs(normalEnemies);
                data.Elites = Defs(elites);
                data.Boss = boss != null ? boss.ToDef() : null;
                data.Events = (events ?? new EventDataSO[0]).Where(e => e != null).Select(e => e.ToDef()).ToList();
            }

            if (!Validate(data)) return null;
            return data.ForCharacter(characterId);
        }

        /// <summary>넋 묶음을 나오는 막에 나눠 넣는다. 막이나 넋 수가 맞지 않는 묶음은 빼고 경고한다.</summary>
        void AddGroups(System.Collections.Generic.List<ActDef> actDefs)
        {
            foreach (var g in enemyGroups ?? new EnemyGroupDataSO[0])
            {
                if (g == null) continue;
                var def = g.ToDef();
                if (g.act < 1 || g.act > actDefs.Count || def.Enemies.Count < 2 || def.Enemies.Count > CombatEngine.MaxEnemies)
                {
                    Debug.LogWarning($"[GameDatabase] 넋 묶음 {g.id}을(를) 뺐습니다 (막 {g.act}, 넋 {def.Enemies.Count}명). 막은 1~{actDefs.Count}, 넋은 2~{CombatEngine.MaxEnemies}명이어야 합니다.", this);
                    continue;
                }
                actDefs[g.act - 1].Groups.Add(def);
            }
        }

        bool Validate(RunData data)
        {
            if (data.Characters.Count == 0 && data.CommonStarterDeck.Count == 0)
            {
                Debug.LogError("[GameDatabase] 시작 덱이 비어 있습니다.", this);
                return false;
            }
            foreach (var c in data.Characters)
            {
                if (data.CommonStarterDeck.Count + c.StarterDeck.Count == 0)
                {
                    Debug.LogError($"[GameDatabase] 캐릭터 {c.Id}({c.Name})의 시작 덱이 비어 있습니다.", this);
                    return false;
                }
            }
            if (data.Characters.Select(c => c.Id).Distinct().Count() != data.Characters.Count)
                Debug.LogWarning("[GameDatabase] 캐릭터 id가 겹칩니다. 앞의 것만 쓰입니다.", this);

            var resolved = data.ResolveActs();
            for (int i = 0; i < resolved.Count; i++)
            {
                var act = resolved[i];
                if (act.NormalEnemies.Count == 0 || act.Bosses.Count == 0)
                {
                    Debug.LogError($"[GameDatabase] {i + 1}번째 막({act.Name})에 일반 적과 보스가 필요합니다.", this);
                    return false;
                }
            }
            WarnSuspicious(data, resolved);
            return true;
        }

        /// <summary>런은 막지 않지만 멈춤·이상한 동작을 부를 수 있는 데이터를 경고로 남긴다.</summary>
        void WarnSuspicious(RunData data, System.Collections.Generic.List<ActDef> acts)
        {
            if (data.CommonRewardPool.Count == 0 && data.Characters.All(c => c.CardPool.Count == 0))
                Debug.LogWarning("[GameDatabase] 보상 풀이 비어 있습니다. 전투 보상·상점에 카드가 나오지 않습니다.", this);

            var seen = new System.Collections.Generic.HashSet<EnemyDef>();
            foreach (var act in acts)
                foreach (var list in new[] { act.NormalEnemies, act.Elites, act.Bosses })
                    foreach (var enemy in list)
                        for (var e = enemy; e != null && seen.Add(e); e = e.NextPhase)
                        {
                            if (e.Pattern == null || e.Pattern.Length == 0)
                                Debug.LogWarning($"[GameDatabase] 넋 {e.Id}({e.Name})의 패턴이 비어 있습니다. 전투에서 아무 행동도 하지 않습니다.", this);
                            if (e.MaxHan <= 0)
                                Debug.LogWarning($"[GameDatabase] 넋 {e.Id}({e.Name})의 한이 {e.MaxHan}입니다. 1 이상이어야 합니다.", this);
                        }
        }

        static List<CardDef> Defs(CardDataSO[] cards)
        {
            return (cards ?? new CardDataSO[0]).Where(c => c != null).Select(c => c.ToDef()).ToList();
        }

        static List<EnemyDef> Defs(EnemyDataSO[] enemies)
        {
            return (enemies ?? new EnemyDataSO[0]).Where(e => e != null).Select(e => e.ToDef()).ToList();
        }
    }
}
