#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Neokteo.Core;
using Neokteo.Game;

namespace Neokteo.EditorTools
{
    /// <summary>
    /// 메뉴 Neokteo → Generate Season 1 Data  : 시나리오 문서의 1·2·3막 데이터를 에셋으로 만든다.
    /// 메뉴 Neokteo → Generate Sample Data    : 구조 시연용 샘플(1막짜리)을 에셋으로 만든다.
    /// 둘 다 Assets/Data 아래에 만들고, 이미 있는 에셋은 덮어쓰지 않으므로
    /// 한 번 만든 뒤 마음껏 수정해도 안전하다. (카드·유물은 두 데이터가 공유한다.)
    /// </summary>
    public static class SampleAssetGenerator
    {
        const string Root = "Assets/Data";

        static Dictionary<string, CardDataSO> cardAssets;
        static Dictionary<string, RelicDataSO> relicAssets;
        static Dictionary<string, EnemyDataSO> enemyAssets;
        static Dictionary<string, EventDataSO> eventAssets;

        [MenuItem("Neokteo/Generate Season 1 Data")]
        public static void GenerateSeason1()
        {
            Build(Season1Data.CreateRunData(), "Season1Database");
        }

        [MenuItem("Neokteo/Generate Sample Data")]
        public static void GenerateSample()
        {
            Build(SampleData.CreateRunData(), "GameDatabase");
        }

        /// <summary>
        /// Assets/Data/Rules.asset(밸런스 수치)을 만들고, Rules 칸이 빈 모든 GameDatabase에 연결한다.
        /// 이미 있으면 값은 건드리지 않고 연결만 한다.
        /// </summary>
        [MenuItem("Neokteo/Create Rules Asset")]
        public static void CreateRulesAsset()
        {
            EnsureFolder(Root);
            var rules = EnsureRules();
            int linked = LinkRules(rules);
            AssetDatabase.SaveAssets();
            Selection.activeObject = rules;
            EditorGUIUtility.PingObject(rules);
            Debug.Log($"[Neokteo] {Root}/Rules.asset 준비 완료 (GameDatabase {linked}개에 연결)");
        }

        internal static RulesSO EnsureRules()
        {
            return GetOrCreate<RulesSO>($"{Root}/Rules.asset", r => r.rules = new RuleSet());
        }

        internal static int LinkRules(RulesSO rules)
        {
            int linked = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:GameDatabaseSO"))
            {
                var db = AssetDatabase.LoadAssetAtPath<GameDatabaseSO>(AssetDatabase.GUIDToAssetPath(guid));
                if (db == null || db.rules != null) continue;
                db.rules = rules;
                EditorUtility.SetDirty(db);
                linked++;
            }
            return linked;
        }

        static void Build(RunData data, string databaseName)
        {
            EnsureFolder(Root);
            foreach (var sub in new[] { "Cards", "Enemies", "Events", "Relics", "Acts" })
                EnsureFolder(Root + "/" + sub);

            cardAssets = new Dictionary<string, CardDataSO>();
            relicAssets = new Dictionary<string, RelicDataSO>();
            enemyAssets = new Dictionary<string, EnemyDataSO>();
            eventAssets = new Dictionary<string, EventDataSO>();

            // ---- 카드 (강화형까지 포함) ----
            foreach (var def in data.StarterDeck.Concat(data.RewardPool).Concat(data.ExtraCards)) EnsureCard(def);

            // ---- 유물 ----
            foreach (var def in data.Relics) EnsureRelic(def);

            // ---- 막 / 낱개 콘텐츠 ----
            var actAssets = new List<ActDataSO>();
            EnemyDataSO[] normals = null, elites = null;
            EnemyDataSO boss = null;
            EventDataSO[] events = null;

            if (data.Acts.Count > 0)
            {
                for (int i = 0; i < data.Acts.Count; i++) actAssets.Add(CreateAct(data.Acts[i], i + 1, databaseName));
            }
            else
            {
                normals = data.NormalEnemies.Select(EnsureEnemy).ToArray();
                elites = data.Elites.Select(EnsureEnemy).ToArray();
                boss = data.Boss != null ? EnsureEnemy(data.Boss) : null;
                events = data.Events.Select(EnsureEvent).ToArray();
            }

            // ---- 데이터베이스 ----
            var db = GetOrCreate<GameDatabaseSO>($"{Root}/{databaseName}.asset", d =>
            {
                d.starterDeck = data.StarterDeck.Select(c => cardAssets[c.Id]).ToArray();
                d.rewardPool = data.RewardPool.Select(c => cardAssets[c.Id]).ToArray();
                d.extraCards = data.ExtraCards.Select(c => cardAssets[c.Id]).ToArray();
                d.relics = data.Relics.Select(r => relicAssets[r.Id]).ToArray();
                d.acts = actAssets.ToArray();
                d.normalEnemies = normals;
                d.elites = elites;
                d.boss = boss;
                d.events = events;
            });
            LinkRules(EnsureRules());   // 밸런스 수치 에셋도 함께 준비해 연결한다

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Selection.activeObject = db;
            EditorGUIUtility.PingObject(db);
            Debug.Log($"[Neokteo] 데이터 생성 완료: {Root}/{databaseName}.asset");
        }

        // ---------------- 막 ----------------

        static ActDataSO CreateAct(ActDef def, int number, string databaseName)
        {
            string prefix = databaseName == "Season1Database" ? "season1" : "sample";
            return GetOrCreate<ActDataSO>($"{Root}/Acts/{prefix}_act{number}.asset", so =>
            {
                so.actName = def.Name;
                so.normalEnemies = def.NormalEnemies.Select(EnsureEnemy).ToArray();
                so.elites = def.Elites.Select(EnsureEnemy).ToArray();
                so.bosses = def.Bosses.Select(EnsureEnemy).ToArray();
                so.storyBossIndex = def.StoryBossIndex;
                so.events = def.Events.Select(EnsureEvent).ToArray();
            });
        }

        // ---------------- 카드 / 유물 ----------------

        /// <summary>강화형을 먼저 만들어 두고 연결한다.</summary>
        static CardDataSO EnsureCard(CardDef def)
        {
            if (cardAssets.TryGetValue(def.Id, out var cached)) return cached;

            CardDataSO upgraded = def.Upgraded != null ? EnsureCard(def.Upgraded) : null;
            var asset = GetOrCreate<CardDataSO>($"{Root}/Cards/{def.Id}.asset", so =>
            {
                so.id = def.Id;
                so.displayName = def.Name;
                so.type = def.Type;
                so.cost = def.Cost;
                so.hanDamage = def.AttackAmount;
                so.hasEmotion = def.MatchEmotion.HasValue;
                so.matchEmotion = def.MatchEmotion ?? Emotion.Longing;
                so.ward = def.Base(AbilityStat.Ward);
                so.gainPower = def.Base(AbilityStat.Power);
                so.draw = def.Base(AbilityStat.Draw);
                so.debt = def.Base(AbilityStat.Debt);
                so.sanityCost = def.SanityCost;
                so.exhaust = def.Exhaust;
                so.reduceStacks = def.Base(AbilityStat.ReduceStacks);
                so.abilities = AbilityText.Format(def.Abilities.Where(a => !a.IsPlain || (a.Kind == AbilityKind.Gain && (a.Stat == AbilityStat.Resonance || a.Stat == AbilityStat.Agitation))));   // 수치 칸이 없는 효과만
                so.unplayable = def.Unplayable;
                so.upgraded = upgraded;
            });
            cardAssets[def.Id] = asset;
            return asset;
        }

        static RelicDataSO EnsureRelic(RelicDef def)
        {
            if (relicAssets.TryGetValue(def.Id, out var cached)) return cached;

            var asset = GetOrCreate<RelicDataSO>($"{Root}/Relics/{def.Id}.asset", so =>
            {
                so.id = def.Id;
                so.displayName = def.Name;
                so.description = def.Description;
                if (!RelicPresets.TryRead(def.Abilities, out so.preset, out so.amount))
                    Debug.LogWarning($"유물 {def.Id}: 시트의 효과 낱말로 적을 수 없는 효과라 비워 둡니다.");
                so.eventOnly = def.EventOnly;
            });
            relicAssets[def.Id] = asset;
            return asset;
        }

        // ---------------- 적 ----------------

        /// <summary>다음 단계가 있으면 먼저 만들어 두고 연결한다.</summary>
        static EnemyDataSO EnsureEnemy(EnemyDef def)
        {
            if (enemyAssets.TryGetValue(def.Id, out var cached)) return cached;

            EnemyDataSO next = def.NextPhase != null ? EnsureEnemy(def.NextPhase) : null;
            var asset = GetOrCreate<EnemyDataSO>($"{Root}/Enemies/{def.Id}.asset", so =>
            {
                so.id = def.Id;
                so.displayName = def.Name;
                so.maxHan = def.MaxHan;
                so.startEmotion = def.StartEmotion;
                so.pattern = def.Pattern.Select(EnemyDataSO.IntentEntry.From).ToArray();
                so.shuffle = def.Shuffle;
                if (def.Stack != null)
                {
                    so.hasStack = true;
                    so.stack = new EnemyDataSO.StackEntry
                    {
                        name = def.Stack.Name, gainPerTurn = def.Stack.GainPerTurn, gainOnDamage = def.Stack.GainOnDamage,
                        damagePerStack = def.Stack.DamagePerStack, threshold = def.Stack.Threshold, burstDamage = def.Stack.BurstDamage
                    };
                }
                if (def.Summon != null)
                {
                    so.hasSummon = true;
                    so.summon = new EnemyDataSO.SummonEntry
                    {
                        minionName = def.Summon.MinionName, minionHan = def.Summon.MinionHan, minionDamage = def.Summon.MinionDamage,
                        initialMinions = def.Summon.InitialMinions, summonEvery = def.Summon.SummonEvery,
                        summonCount = def.Summon.SummonCount, maxMinions = def.Summon.MaxMinions,
                        exposedTurns = def.Summon.ExposedTurns, exposedPercent = def.Summon.ExposedPercent
                    };
                }
                so.wardPerTurn = def.WardPerTurn;
                so.allyWardPerTurn = def.AllyWardPerTurn;
                so.allyWardBonusFlag = def.AllyWardBonusFlag;
                so.allyWardBonus = def.AllyWardBonus;
                so.introLines = def.IntroLines;
                so.halfLines = def.HalfLines;
                so.outroLines = def.OutroLines;
                so.altFlags = def.AltFlags;
                so.altIntroLines = def.AltIntroLines;
                so.altHalfLines = def.AltHalfLines;
                so.setFlagOnVictory = def.SetFlagOnVictory;
                so.nextPhase = next;
            });
            enemyAssets[def.Id] = asset;
            return asset;
        }

        // ---------------- 이벤트 ----------------

        static EventDataSO EnsureEvent(EventDef def)
        {
            if (eventAssets.TryGetValue(def.Id, out var cached)) return cached;

            var asset = GetOrCreate<EventDataSO>($"{Root}/Events/{def.Id}.asset", so =>
            {
                so.id = def.Id;
                so.title = def.Title;
                so.description = def.Description;
                so.requireFlag = def.RequireFlag;
                so.options = def.Options.Select(o => new EventDataSO.OptionEntry
                {
                    text = o.Text,
                    resultText = o.ResultText,
                    requireFlag = o.RequireFlag,
                    hideIfFlag = o.HideIfFlag,
                    goldCost = o.GoldCost,
                    safe = o.Safe,
                    effects = (o.Effects ?? new EffectDef[0]).Select(ToEntry).ToArray()
                }).ToArray();
            });
            eventAssets[def.Id] = asset;
            return asset;
        }

        static EventDataSO.EffectEntry ToEntry(EffectDef e)
        {
            var entry = new EventDataSO.EffectEntry
            {
                type = e.Type,
                amount = e.Amount,
                chance = e.Chance,
                onFail = e.OnFail
            };

            if (e.Type == EffectType.GainCard)
            {
                if (cardAssets.TryGetValue(e.Arg ?? "", out var card)) entry.card = card;
            }
            else if (e.Type == EffectType.GainRelic)
            {
                if (relicAssets.TryGetValue(e.Arg ?? "", out var relic)) entry.relic = relic;
            }
            else if (e.Type == EffectType.SetFlag || e.Type == EffectType.StartCombat)
            {
                entry.flag = e.Arg;
            }
            return entry;
        }

        // ---------------- 공통 ----------------

        /// <summary>에셋이 있으면 그대로 쓰고, 없을 때만 새로 만들어 채운다.</summary>
        static T GetOrCreate<T>(string path, System.Action<T> fill) where T : ScriptableObject
        {
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null) return existing;

            var so = ScriptableObject.CreateInstance<T>();
            fill(so);
            AssetDatabase.CreateAsset(so, path);
            return so;
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int slash = path.LastIndexOf('/');
            AssetDatabase.CreateFolder(path.Substring(0, slash), path.Substring(slash + 1));
        }
    }
}
#endif
