#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using Neokteo.Core;
using Neokteo.Game;

namespace Neokteo.EditorTools
{
    /// <summary>
    /// 엑셀(CSV)로 수치 데이터를 관리한다. 시트는 프로젝트 폴더의 DataSheets/ 에 있다 (Assets 밖, git에 함께 올린다).
    ///   cards.csv    카드 수치 + 시작 덱·보상 풀·이벤트 카드 구성 (캐릭터 칸: 비면 공용, 아니면 그 캐릭터의 카드)
    ///   characters.csv  주인공 캐릭터 (시작 정신력·엽전·시작 유물, 그림은 에셋에서 관리). 없으면 캐릭터는 건드리지 않는다
    ///   enemies.csv  넋 수치·행동 패턴·기믹 (대사와 그림은 에셋에서 관리)
    ///   enemy_cards.csv  이름 있는 넋 카드 (효과 글·공양 비용). 넋의 패턴 칸에서 #id로 부른다. 없으면 넋 카드는 건드리지 않는다
    ///   groups.csv   한 칸에 함께 나오는 넋 묶음 (막, 넋 id 2~3개, 한%·호소%). 없으면 묶음은 건드리지 않는다
    ///   relics.csv   유물
    ///   rules.csv    밸런스 규칙 (Rules.asset)
    ///
    /// 메뉴 Neokteo → 데이터 시트:
    ///   내보내기  에셋 → CSV (처음 한 번, 또는 에셋 쪽을 기준으로 다시 만들 때)
    ///   가져오기  CSV → 에셋. id로 찾아 시트에 있는 칸만 덮어쓴다. 없는 id는 새 에셋을 만든다.
    ///            그림(Art)·대사·막 구성은 건드리지 않는다. 한 칸이라도 잘못되면 아무것도 바꾸지 않고 알려 준다.
    /// 규칙: 수치는 시트에서만 고친다 (인스펙터에서 고치면 다음 가져오기 때 시트 값으로 덮인다).
    /// </summary>
    public static class DataSheets
    {
        const string DataRoot = "Assets/Data";
        const string DatabasePath = "Assets/Data/Season1Database.asset";
        const string Id = "id";

        internal static string SheetDir { get; set; } = Path.Combine(Path.GetDirectoryName(Application.dataPath), "DataSheets");
        internal static string SheetPath(string name) => Path.Combine(SheetDir, name);

        // ================================================================ 메뉴

        [MenuItem("Neokteo/데이터 시트/가져오기 (CSV → 에셋)", priority = 100)]
        public static void ImportMenu()
        {
            var report = Import();
            Debug.Log("[데이터 시트] " + report);
            EditorUtility.DisplayDialog("데이터 시트 가져오기", report.Length > 1500 ? report.Substring(0, 1500) + "\n…(나머지는 Console)" : report, "확인");
        }

        [MenuItem("Neokteo/데이터 시트/내보내기 (에셋 → CSV)", priority = 101)]
        public static void ExportMenu()
        {
            bool exists = new[] { "cards.csv", "enemies.csv", "relics.csv", "rules.csv", "characters.csv", "groups.csv", "enemy_cards.csv" }.Any(f => File.Exists(SheetPath(f)));
            if (exists && !EditorUtility.DisplayDialog("데이터 시트 내보내기",
                    "DataSheets 폴더의 시트를 지금 에셋 값으로 덮어씁니다.\n엑셀에서 고치고 아직 가져오지 않은 내용은 사라집니다.", "덮어쓰기", "취소"))
                return;
            Export();
            Debug.Log($"[데이터 시트] 내보내기 완료: {SheetDir}");
            EditorUtility.RevealInFinder(SheetPath("cards.csv"));
        }

        [MenuItem("Neokteo/데이터 시트/폴더 열기", priority = 102)]
        public static void OpenFolder()
        {
            Directory.CreateDirectory(SheetDir);
            EditorUtility.RevealInFinder(SheetDir + Path.DirectorySeparatorChar);
        }

        // ================================================================ 칸 정의

        /// <summary>시트의 한 칸: 내보낼 때 값을 읽고, 가져올 때 글을 검사해 적용할 동작을 돌려준다 (틀리면 null + 오류 기록)</summary>
        sealed class Col<T>
        {
            public string Name;
            public Func<T, string> Get;
            public Func<string, Ctx, Action<T>> Parse;
        }

        sealed class Ctx
        {
            public string File;
            public int Line;
            public string Column;
            public List<string> Errors;
            public void Error(string message) => Errors.Add($"{File} {Line}줄 [{Column}]: {message}");
        }

        static Col<T> Str<T>(string name, Func<T, string> get, Action<T, string> set)
        {
            return new Col<T> { Name = name, Get = get, Parse = (s, c) => t => set(t, s) };
        }

        static Col<T> Int<T>(string name, Func<T, int> get, Action<T, int> set)
        {
            return new Col<T>
            {
                Name = name,
                Get = t => get(t).ToString(CultureInfo.InvariantCulture),
                Parse = (s, c) =>
                {
                    if (!TryInt(s, out int v)) { c.Error($"정수가 아니다: '{s}'"); return null; }
                    return t => set(t, v);
                },
            };
        }

        static Col<T> Bool<T>(string name, Func<T, bool> get, Action<T, bool> set)
        {
            return new Col<T>
            {
                Name = name,
                Get = t => get(t) ? "O" : "",
                Parse = (s, c) =>
                {
                    if (!TryBool(s, out bool v)) { c.Error($"O / 빈칸(또는 1/0) 중 하나여야 한다: '{s}'"); return null; }
                    return t => set(t, v);
                },
            };
        }

        static Col<T> Enum<T, E>(string name, Dictionary<string, E> korean, Func<T, E> get, Action<T, E> set) where E : struct
        {
            return new Col<T>
            {
                Name = name,
                Get = t => KoreanName(korean, get(t)),
                Parse = (s, c) =>
                {
                    if (!TryEnum(s, korean, out E v)) { c.Error($"알 수 없는 값 '{s}' ({string.Join("/", korean.Keys)})"); return null; }
                    return t => set(t, v);
                },
            };
        }

        static readonly Dictionary<string, CardGrade> CardGrades = new Dictionary<string, CardGrade>
        {
            { "일반", CardGrade.Common }, { "고급", CardGrade.Uncommon }, { "희귀", CardGrade.Rare },
        };

        static readonly Dictionary<string, CardType> CardTypes = new Dictionary<string, CardType>
        {
            { "말", CardType.Word }, { "부적", CardType.Talisman }, { "제물", CardType.Offering },
            { "공수", CardType.Oracle }, { "약속", CardType.Oath }, { "저주", CardType.Curse },
        };

        static readonly Dictionary<string, Emotion> Emotions = new Dictionary<string, Emotion>
        {
            { "그리움", Emotion.Longing }, { "두려움", Emotion.Fear }, { "원망", Emotion.Resentment },
        };

        static readonly Dictionary<string, RelicPreset> RelicWords = new Dictionary<string, RelicPreset>
        {
            { "최대정신력", RelicPreset.MaxSanity }, { "첫턴방어", RelicPreset.StartWard },
            { "첫턴신력", RelicPreset.StartPower }, { "빚동티감소", RelicPreset.DebtDongtiReduction },
            { "엽전보너스", RelicPreset.GoldPercent },
            { "감정맞춤방어", RelicPreset.MatchWard }, { "격앙막기", RelicPreset.MissGuard },
            { "위기피해", RelicPreset.LowSanityDamage }, { "공양할인", RelicPreset.AppeaseDiscount },
            { "무거운짐신력", RelicPreset.TurnPowerBurden },
        };

        // ---------------- 카드 ----------------

        const string ColUpgraded = "강화", ColCharacter = "캐릭터", ColStarter = "시작덱", ColReward = "보상", ColExtra = "이벤트카드";

        static readonly List<Col<CardDataSO>> CardCols = new List<Col<CardDataSO>>
        {
            Str<CardDataSO>("이름", c => c.displayName, (c, v) => c.displayName = v),
            Enum<CardDataSO, CardType>("종류", CardTypes, c => c.type, (c, v) => c.type = v),
            new Col<CardDataSO>
            {
                Name = "등급",   // 빈칸이면 일반
                Get = c => KoreanName(CardGrades, c.grade),
                Parse = (s, ctx) =>
                {
                    if (string.IsNullOrWhiteSpace(s)) return c => c.grade = CardGrade.Common;
                    if (!TryEnum(s, CardGrades, out CardGrade g)) { ctx.Error($"알 수 없는 등급 '{s}' (일반/고급/희귀, 빈칸=일반)"); return null; }
                    return c => c.grade = g;
                },
            },
            Int<CardDataSO>("비용", c => c.cost, (c, v) => c.cost = v),
            Int<CardDataSO>("한피해", c => c.hanDamage, (c, v) => c.hanDamage = v),
            new Col<CardDataSO>
            {
                Name = "감정",   // 빈칸이면 감정 상성 없음
                Get = c => c.hasEmotion ? KoreanName(Emotions, c.matchEmotion) : "",
                Parse = (s, ctx) =>
                {
                    if (string.IsNullOrWhiteSpace(s)) return c => c.hasEmotion = false;
                    if (!TryEmotion(s, out var e)) { ctx.Error($"알 수 없는 감정 '{s}' (그리움/두려움/원망, 빈칸=없음)"); return null; }
                    return c => { c.hasEmotion = true; c.matchEmotion = e; };
                },
            },
            Int<CardDataSO>("방어", c => c.ward, (c, v) => c.ward = v),
            Int<CardDataSO>("신력", c => c.gainPower, (c, v) => c.gainPower = v),
            Int<CardDataSO>("드로우", c => c.draw, (c, v) => c.draw = v),
            Int<CardDataSO>("빚", c => c.debt, (c, v) => c.debt = v),
            Int<CardDataSO>("정신력대가", c => c.sanityCost, (c, v) => c.sanityCost = v),
            Bool<CardDataSO>("소멸", c => c.exhaust, (c, v) => c.exhaust = v),
            Int<CardDataSO>("쌓임풀기", c => c.reduceStacks, (c, v) => c.reduceStacks = v),
            Bool<CardDataSO>("사용불가", c => c.unplayable, (c, v) => c.unplayable = v),
            new Col<CardDataSO>
            {
                Name = "효과",   // AbilityText: 공명당한2 맞춤:뽑기1 부적[방어3,3턴]
                Get = c => c.abilities ?? "",
                Parse = (s, ctx) =>
                {
                    Ability[] defs;
                    try { defs = AbilityText.Parse(s); }
                    catch (FormatException e) { ctx.Error(e.Message); return null; }
                    string text = AbilityText.Format(defs);   // 고른 글로 맞춰 둔다
                    return c => c.abilities = text;
                },
            },
            Str<CardDataSO>("계열", c => c.family, (c, v) => c.family = (v ?? "").Trim()),
            Str<CardDataSO>("설명", c => c.description, (c, v) => c.description = v),
        };

        // ---------------- 넋 카드 ----------------

        const string ColCardAbilities = "효과", ColCardAppease = "공양";

        static readonly List<Col<EnemyCardDataSO>> EnemyCardCols = new List<Col<EnemyCardDataSO>>
        {
            Str<EnemyCardDataSO>("이름", c => c.displayName, (c, v) => c.displayName = v),
            new Col<EnemyCardDataSO>
            {
                Name = ColCardAbilities,   // AbilityText.ParseEnemy: 호소5 상대[손패감소1,1턴] 자신[주는피해+2,2턴] 감정=두려움
                Get = c => c.abilities ?? "",
                Parse = (s, ctx) =>
                {
                    try { if (AbilityText.ParseEnemy(s).Length == 0) { ctx.Error("효과가 비어 있다 (예: 호소5)"); return null; } }
                    catch (FormatException ex) { ctx.Error(ex.Message); return null; }
                    return c => c.abilities = s.Trim();
                },
            },
            Int<EnemyCardDataSO>(ColCardAppease, c => c.appeaseCost, (c, v) => c.appeaseCost = v),
        };

        /// <summary>공양은 호소하는 카드에만 적을 수 있다</summary>
        static void CheckAppease(Csv.Table table, List<string> errors)
        {
            var ctx = new Ctx { File = "enemy_cards.csv", Column = ColCardAppease, Errors = errors };
            foreach (var row in table.Rows)
            {
                ctx.Line = row.Line;
                if (!TryInt(row[ColCardAppease], out int cost) || cost == 0) continue;
                if (cost < 0) ctx.Error($"0 이상의 정수여야 한다: '{cost}'");
                else if (!row[ColCardAbilities].TrimStart().StartsWith("호소")) ctx.Error("호소가 없는 카드에는 공양 비용을 적을 수 없다");
            }
        }

        // 넋의 패턴 칸이 #id를 찾을 때 쓴다. 가져오기가 채운다: 시트·에셋에 있는 id, 그리고 (넋을 적용할 때는) 에셋
        static HashSet<string> knownEnemyCards = new HashSet<string>();
        static Dictionary<string, EnemyCardDataSO> enemyCards = new Dictionary<string, EnemyCardDataSO>();

        static string FormatPattern(EnemyDataSO e) =>
            string.Join(" ", (e.pattern ?? new EnemyDataSO.IntentEntry[0]).Select(p => p.card != null ? "#" + p.card.id : PatternText.Format(p.ToDef())));

        /// <summary>패턴 한 칸을 읽는다. #id는 넋 카드 에셋을 가리키게 하는데, 새 카드는 적용할 때 생기므로 그때 찾는다.</summary>
        static Func<EnemyDataSO.IntentEntry> ParsePatternToken(string token)
        {
            if (token[0] != '#')
            {
                var entry = EnemyDataSO.IntentEntry.From(PatternText.Parse(token)[0]);
                return () => entry;
            }
            string id = token.Substring(1);
            if (!knownEnemyCards.Contains(id)) throw new FormatException($"'{id}'라는 넋 카드가 enemy_cards.csv와 에셋 어디에도 없다");
            return () => new EnemyDataSO.IntentEntry { card = enemyCards[id] };
        }

        // ---------------- 넋 ----------------

        const string ColNextPhase = "다음단계";

        static readonly List<Col<EnemyDataSO>> EnemyCols = new List<Col<EnemyDataSO>>
        {
            Str<EnemyDataSO>("이름", e => e.displayName, (e, v) => e.displayName = v),
            Int<EnemyDataSO>("한", e => e.maxHan, (e, v) => e.maxHan = v),
            new Col<EnemyDataSO>
            {
                Name = "감정",
                Get = e => KoreanName(Emotions, e.startEmotion),
                Parse = (s, ctx) =>
                {
                    if (!TryEmotion(s, out var em)) { ctx.Error($"알 수 없는 감정 '{s}' (그리움/두려움/원망)"); return null; }
                    return e => e.startEmotion = em;
                },
            },
            new Col<EnemyDataSO>
            {
                Name = "패턴",   // PatternText: W6 H18/6 C1 SL W8+XT3/2, 넋 카드는 #id
                Get = FormatPattern,
                Parse = (s, ctx) =>
                {
                    var entries = new List<Func<EnemyDataSO.IntentEntry>>();
                    bool ok = true;
                    foreach (var token in PatternText.Split(s))
                    {
                        try { entries.Add(ParsePatternToken(token)); }
                        catch (FormatException ex) { ctx.Error(ex.Message); ok = false; }
                    }
                    if (!ok) return null;
                    if (entries.Count == 0) { ctx.Error("패턴이 비어 있다 (예: W6 C1 SF W8)"); return null; }
                    return e => e.pattern = entries.Select(make => make()).ToArray();
                },
            },
            new Col<EnemyDataSO>
            {
                Name = "행동방식",   // 빈칸 = 패턴을 순서대로
                Get = e => e.shuffle ? "섞기" : "",
                Parse = (s, ctx) =>
                {
                    s = s.Trim();
                    if (s != "" && s != "순서" && s != "섞기") { ctx.Error($"빈칸(순서대로) / 섞기 중 하나여야 한다: '{s}'"); return null; }
                    return e => e.shuffle = s == "섞기";
                },
            },
            Int<EnemyDataSO>("넋방어", e => e.wardPerTurn, (e, v) => e.wardPerTurn = v),
            Int<EnemyDataSO>("아군방어", e => e.allyWardPerTurn, (e, v) => e.allyWardPerTurn = v),
            Str<EnemyDataSO>("아군방어플래그", e => e.allyWardBonusFlag, (e, v) => e.allyWardBonusFlag = v),
            Int<EnemyDataSO>("아군방어보너스", e => e.allyWardBonus, (e, v) => e.allyWardBonus = v),

            // 쌓임: 이름이 빈칸이면 기믹 없음
            new Col<EnemyDataSO>
            {
                Name = "쌓임",
                Get = e => e.hasStack ? e.stack.name : "",
                Parse = (s, ctx) => e => { e.hasStack = !string.IsNullOrWhiteSpace(s); var st = e.stack; st.name = s; e.stack = st; },
            },
            StackInt("쌓임_턴당", st => st.gainPerTurn, (st, v) => { st.gainPerTurn = v; return st; }),
            StackInt("쌓임_피해시", st => st.gainOnDamage, (st, v) => { st.gainOnDamage = v; return st; }),
            StackInt("쌓임_피해당", st => st.damagePerStack, (st, v) => { st.damagePerStack = v; return st; }),
            StackInt("쌓임_한계", st => st.threshold, (st, v) => { st.threshold = v; return st; }),
            StackInt("쌓임_폭발", st => st.burstDamage, (st, v) => { st.burstDamage = v; return st; }),

            // 소환: 소환수 이름이 빈칸이면 기믹 없음
            new Col<EnemyDataSO>
            {
                Name = "소환",
                Get = e => e.hasSummon ? e.summon.minionName : "",
                Parse = (s, ctx) => e => { e.hasSummon = !string.IsNullOrWhiteSpace(s); var su = e.summon; su.minionName = s; e.summon = su; },
            },
            SummonInt("소환_한", su => su.minionHan, (su, v) => { su.minionHan = v; return su; }),
            SummonInt("소환_피해", su => su.minionDamage, (su, v) => { su.minionDamage = v; return su; }),
            SummonInt("소환_처음", su => su.initialMinions, (su, v) => { su.initialMinions = v; return su; }),
            SummonInt("소환_주기", su => su.summonEvery, (su, v) => { su.summonEvery = v; return su; }),
            SummonInt("소환_수", su => su.summonCount, (su, v) => { su.summonCount = v; return su; }),
            SummonInt("소환_최대", su => su.maxMinions, (su, v) => { su.maxMinions = v; return su; }),
            SummonInt("약점_턴", su => su.exposedTurns, (su, v) => { su.exposedTurns = v; return su; }),
            SummonInt("약점_배율", su => su.exposedPercent, (su, v) => { su.exposedPercent = v; return su; }),

            Str<EnemyDataSO>("승리플래그", e => e.setFlagOnVictory, (e, v) => e.setFlagOnVictory = v),
            Bool<EnemyDataSO>("초반", e => e.early, (e, v) => e.early = v),
        };

        // 구조체 칸을 바꾼 복사본을 돌려준다 (EnemyDataSO의 stack·summon은 구조체)

        static Col<EnemyDataSO> StackInt(string name, Func<EnemyDataSO.StackEntry, int> get, Func<EnemyDataSO.StackEntry, int, EnemyDataSO.StackEntry> set)
        {
            return new Col<EnemyDataSO>
            {
                Name = name,
                Get = e => e.hasStack ? get(e.stack).ToString(CultureInfo.InvariantCulture) : "",
                Parse = (s, c) =>
                {
                    if (!TryInt(s, out int v)) { c.Error($"정수가 아니다: '{s}'"); return null; }
                    return e => e.stack = set(e.stack, v);
                },
            };
        }

        static Col<EnemyDataSO> SummonInt(string name, Func<EnemyDataSO.SummonEntry, int> get, Func<EnemyDataSO.SummonEntry, int, EnemyDataSO.SummonEntry> set)
        {
            return new Col<EnemyDataSO>
            {
                Name = name,
                Get = e => e.hasSummon ? get(e.summon).ToString(CultureInfo.InvariantCulture) : "",
                Parse = (s, c) =>
                {
                    if (!TryInt(s, out int v)) { c.Error($"정수가 아니다: '{s}'"); return null; }
                    return e => e.summon = set(e.summon, v);
                },
            };
        }

        // ---------------- 넋 묶음 ----------------

        const string ColGroupEnemies = "넋";   // 넋 id를 왼쪽부터 띄어쓰기로 (가져오기 때 넋 시트·에셋에서 찾는다)

        static readonly List<Col<EnemyGroupDataSO>> GroupCols = new List<Col<EnemyGroupDataSO>>
        {
            new Col<EnemyGroupDataSO>
            {
                Name = "막",
                Get = g => g.act.ToString(CultureInfo.InvariantCulture),
                Parse = (s, ctx) =>
                {
                    int acts = LoadDatabase()?.acts?.Count(a => a != null) ?? 0;
                    if (!TryInt(s, out int v) || v < 1 || (acts > 0 && v > acts)) { ctx.Error($"1~{Math.Max(1, acts)} 사이의 막 번호여야 한다: '{s}'"); return null; }
                    return g => g.act = v;
                },
            },
            GroupPercent("한%", g => g.hanPercent, (g, v) => g.hanPercent = v),
            GroupPercent("호소%", g => g.wailPercent, (g, v) => g.wailPercent = v),
        };

        static Col<EnemyGroupDataSO> GroupPercent(string name, Func<EnemyGroupDataSO, int> get, Action<EnemyGroupDataSO, int> set)
        {
            return new Col<EnemyGroupDataSO>
            {
                Name = name,   // 빈칸이면 100
                Get = g => get(g).ToString(CultureInfo.InvariantCulture),
                Parse = (s, ctx) =>
                {
                    if (string.IsNullOrWhiteSpace(s)) return g => set(g, 100);
                    if (!TryInt(s, out int v) || v < 1 || v > 1000) { ctx.Error($"1~1000 사이의 정수여야 한다 (빈칸=100): '{s}'"); return null; }
                    return g => set(g, v);
                },
            };
        }

        static List<string> GroupHeaders()
        {
            var headers = new List<string> { Id };
            headers.AddRange(GroupCols.Select(c => c.Name));
            headers.Insert(2, ColGroupEnemies);   // id, 막, 넋, 한%, 호소%
            return headers;
        }

        // ---------------- 유물 ----------------

        static readonly List<Col<RelicDataSO>> RelicCols = new List<Col<RelicDataSO>>
        {
            Str<RelicDataSO>("이름", r => r.displayName, (r, v) => r.displayName = v),
            Enum<RelicDataSO, RelicPreset>("효과", RelicWords, r => r.preset, (r, v) => r.preset = v),
            Int<RelicDataSO>("수치", r => r.amount, (r, v) => r.amount = v),
            Bool<RelicDataSO>("이벤트전용", r => r.eventOnly, (r, v) => r.eventOnly = v),
            Str<RelicDataSO>("설명", r => r.description, (r, v) => r.description = v),
        };

        // ---------------- 캐릭터 ----------------

        const string ColStartRelics = "시작유물";   // 유물 id를 띄어쓰기로 구분 (가져오기 때 유물 시트·에셋에서 찾는다)

        static readonly List<Col<CharacterDataSO>> CharacterCols = new List<Col<CharacterDataSO>>
        {
            Str<CharacterDataSO>("이름", c => c.displayName, (c, v) => c.displayName = v),
            new Col<CharacterDataSO>
            {
                Name = "정신력",   // 빈칸이나 0이면 규칙의 StartSanity
                Get = c => c.maxSanity > 0 ? c.maxSanity.ToString(CultureInfo.InvariantCulture) : "",
                Parse = (s, ctx) =>
                {
                    if (string.IsNullOrWhiteSpace(s)) return c => c.maxSanity = 0;
                    if (!TryInt(s, out int v) || v < 0) { ctx.Error($"0 이상의 정수여야 한다 (빈칸=규칙 값): '{s}'"); return null; }
                    return c => c.maxSanity = v;
                },
            },
            new Col<CharacterDataSO>
            {
                Name = "엽전",   // 빈칸이면 규칙의 StartGold
                Get = c => c.gold >= 0 ? c.gold.ToString(CultureInfo.InvariantCulture) : "",
                Parse = (s, ctx) =>
                {
                    if (string.IsNullOrWhiteSpace(s)) return c => c.gold = -1;
                    if (!TryInt(s, out int v) || v < 0) { ctx.Error($"0 이상의 정수여야 한다 (빈칸=규칙 값): '{s}'"); return null; }
                    return c => c.gold = v;
                },
            },
            Str<CharacterDataSO>("설명", c => c.description, (c, v) => c.description = v),
        };

        static List<string> CharacterHeaders()
        {
            var headers = new List<string> { Id };
            headers.AddRange(CharacterCols.Select(c => c.Name));
            headers.Insert(headers.IndexOf("설명"), ColStartRelics);
            return headers;
        }

        // ================================================================ 내보내기

        /// <summary>cards.csv 머리글 (id, 카드 칸들, 강화·시작덱·보상·이벤트카드, 설명)</summary>
        internal static List<string> CardHeaders()
        {
            var headers = new List<string> { Id };
            headers.AddRange(CardCols.Select(c => c.Name));
            headers.InsertRange(headers.IndexOf("설명"), new[] { ColUpgraded, ColCharacter, ColStarter, ColReward, ColExtra });
            return headers;
        }

        /// <summary>카드 하나의 cards.csv 줄. 구성(시작 덱·보상·이벤트 카드)은 Database에서 읽는다.</summary>
        internal static List<string> CardRow(CardDataSO c, GameDatabaseSO db)
        {
            int starter = db != null ? db.StarterCount(c) : 0;
            return CardRow(c, c.upgraded != null ? c.upgraded.id : "", starter,
                           db != null && db.InRewardPool(c),
                           db?.extraCards != null && db.extraCards.Contains(c),
                           db?.OwnerOf(c)?.id ?? "");
        }

        /// <summary>카드 하나의 cards.csv 줄 (구성을 직접 준다: 카드 에디터의 새 카드 줄 만들기용)</summary>
        internal static List<string> CardRow(CardDataSO c, string upgradedId, int starter, bool reward, bool extra, string character = "")
        {
            var row = new List<string> { c.id };
            row.AddRange(CardCols.Select(col => col.Get(c)));
            row.InsertRange(row.Count - 1, new[]   // 설명 앞
            {
                upgradedId ?? "",
                character ?? "",
                starter > 0 ? starter.ToString(CultureInfo.InvariantCulture) : "",
                reward ? "O" : "",
                extra ? "O" : "",
            });
            return row;
        }

        internal static GameDatabaseSO Database => LoadDatabase();

        public static void Export()
        {
            var db = LoadDatabase();

            // 카드: 시작 덱 → 보상 풀 → 이벤트 카드 → 나머지(강화형 등) 순서
            var cards = LoadAll<CardDataSO>(c => c.id);
            var order = new List<CardDataSO>();
            void AddOrdered(IEnumerable<CardDataSO> list)
            {
                foreach (var c in list ?? Enumerable.Empty<CardDataSO>())
                {
                    if (c == null || order.Contains(c)) continue;
                    order.Add(c);
                    for (var up = c.upgraded; up != null && !order.Contains(up); up = up.upgraded) order.Add(up);
                }
            }
            if (db != null) { AddOrdered(db.AllStarterCards); AddOrdered(db.AllRewardCards); AddOrdered(db.extraCards); }
            AddOrdered(cards.Values.OrderBy(c => c.id, StringComparer.Ordinal));

            Csv.WriteFile(SheetPath("cards.csv"), CardHeaders(), order.Select(c => (IList<string>)CardRow(c, db)));

            // 넋: 막 순서(일반 → 엘리트 → 보스, 다음 단계 포함) → 나머지
            var enemies = LoadAll<EnemyDataSO>(e => e.id);
            var enemyOrder = new List<EnemyDataSO>();
            void AddEnemies(IEnumerable<EnemyDataSO> list)
            {
                foreach (var e in list ?? Enumerable.Empty<EnemyDataSO>())
                    for (var x = e; x != null && !enemyOrder.Contains(x); x = x.nextPhase) enemyOrder.Add(x);
            }
            if (db?.acts != null)
                foreach (var act in db.acts.Where(a => a != null)) { AddEnemies(act.normalEnemies); AddEnemies(act.elites); AddEnemies(act.bosses); }
            AddEnemies(enemies.Values.OrderBy(e => e.id, StringComparer.Ordinal));

            var enemyHeaders = new List<string> { Id };
            enemyHeaders.AddRange(EnemyCols.Select(c => c.Name));
            enemyHeaders.Add(ColNextPhase);
            Csv.WriteFile(SheetPath("enemies.csv"), enemyHeaders, enemyOrder.Select(e =>
            {
                var row = new List<string> { e.id };
                row.AddRange(EnemyCols.Select(col => col.Get(e)));
                row.Add(e.nextPhase != null ? e.nextPhase.id : "");
                return (IList<string>)row;
            }));

            // 넋 카드: 넋이 쓰는 순서 → 나머지
            var enemyCardOrder = enemyOrder.SelectMany(e => e.pattern ?? new EnemyDataSO.IntentEntry[0]).Select(p => p.card).Where(c => c != null).Distinct().ToList();
            enemyCardOrder.AddRange(LoadAll<EnemyCardDataSO>(c => c.id).Values.Where(c => !enemyCardOrder.Contains(c)).OrderBy(c => c.id, StringComparer.Ordinal));
            var enemyCardHeaders = new List<string> { Id };
            enemyCardHeaders.AddRange(EnemyCardCols.Select(c => c.Name));
            Csv.WriteFile(SheetPath("enemy_cards.csv"), enemyCardHeaders, enemyCardOrder.Select(c =>
            {
                var row = new List<string> { c.id };
                row.AddRange(EnemyCardCols.Select(col => col.Get(c)));
                return (IList<string>)row;
            }));

            // 넋 묶음: GameDatabase 순서 → 나머지
            var groups = LoadAll<EnemyGroupDataSO>(g => g.id);
            var groupOrder = (db?.enemyGroups ?? new EnemyGroupDataSO[0]).Where(g => g != null).ToList();
            groupOrder.AddRange(groups.Values.Where(g => !groupOrder.Contains(g)).OrderBy(g => g.id, StringComparer.Ordinal));
            Csv.WriteFile(SheetPath("groups.csv"), GroupHeaders(), groupOrder.Select(g =>
            {
                var row = new List<string> { g.id };
                row.AddRange(GroupCols.Select(col => col.Get(g)));
                row.Insert(2, string.Join(" ", (g.enemies ?? new EnemyDataSO[0]).Where(e => e != null).Select(e => e.id)));
                return (IList<string>)row;
            }));

            // 유물
            var relics = LoadAll<RelicDataSO>(r => r.id);
            var relicOrder = (db?.relics ?? new RelicDataSO[0]).Where(r => r != null).ToList();
            relicOrder.AddRange(relics.Values.Where(r => !relicOrder.Contains(r)).OrderBy(r => r.id, StringComparer.Ordinal));
            var relicHeaders = new List<string> { Id };
            relicHeaders.AddRange(RelicCols.Select(c => c.Name));
            Csv.WriteFile(SheetPath("relics.csv"), relicHeaders, relicOrder.Select(r =>
            {
                var row = new List<string> { r.id };
                row.AddRange(RelicCols.Select(col => col.Get(r)));
                return (IList<string>)row;
            }));

            // 캐릭터: GameDatabase 순서 → 나머지
            var characters = LoadAll<CharacterDataSO>(c => c.id);
            var characterOrder = (db != null ? db.Characters : new CharacterDataSO[0]).ToList();
            characterOrder.AddRange(characters.Values.Where(c => !characterOrder.Contains(c)).OrderBy(c => c.id, StringComparer.Ordinal));
            Csv.WriteFile(SheetPath("characters.csv"), CharacterHeaders(), characterOrder.Select(c =>
            {
                var row = new List<string> { c.id };
                row.AddRange(CharacterCols.Select(col => col.Get(c)));
                row.Insert(row.Count - 1, string.Join(" ", (c.startRelics ?? new RelicDataSO[0]).Where(r => r != null).Select(r => r.id)));
                return (IList<string>)row;
            }));

            // 규칙
            var rules = (db != null && db.rules != null) ? db.rules.rules : new RuleSet();
            Csv.WriteFile(SheetPath("rules.csv"), new[] { "키", "값", "설명" }, RuleFields().Select(f => (IList<string>)new[]
            {
                f.Name,
                Convert.ToString(f.GetValue(rules), CultureInfo.InvariantCulture),
                f.GetCustomAttribute<DescriptionAttribute>()?.Description ?? "",
            }));
        }

        // ================================================================ 가져오기

        sealed class Plan<T>
        {
            public string Id;
            public int Line;
            public readonly List<Action<T>> Sets = new List<Action<T>>();
            public string RefId;          // 강화 / 다음단계 (null이면 시트에 그 칸이 없음)
        }

        public static string Import()
        {
            var errors = new List<string>();
            var notes = new List<string>();
            var db = LoadDatabase();

            var cardAssets = LoadAll<CardDataSO>(c => c.id);
            var enemyAssets = LoadAll<EnemyDataSO>(e => e.id);
            var relicAssets = LoadAll<RelicDataSO>(r => r.id);
            var characterAssets = LoadAll<CharacterDataSO>(c => c.id);
            var groupAssets = LoadAll<EnemyGroupDataSO>(g => g.id);
            enemyCards = LoadAll<EnemyCardDataSO>(c => c.id);

            // ---- 1. 모두 읽고 검사 (아직 아무것도 바꾸지 않는다) ----
            var cardTable = ReadSheet("cards.csv", errors);
            var enemyTable = ReadSheet("enemies.csv", errors);
            var relicTable = ReadSheet("relics.csv", errors);
            var ruleTable = ReadSheet("rules.csv", errors);
            var characterTable = ReadSheet("characters.csv", errors);
            var groupTable = ReadSheet("groups.csv", errors);
            var enemyCardTable = ReadSheet("enemy_cards.csv", errors);
            if (cardTable == null && enemyTable == null && relicTable == null && ruleTable == null && characterTable == null && groupTable == null && enemyCardTable == null && errors.Count == 0)
                return $"시트가 없다: {SheetDir}\n먼저 \"내보내기\"로 만들어 주세요.";

            var cardPlans = cardTable != null ? ParseRows("cards.csv", cardTable, CardCols, ColUpgraded, cardAssets.Keys, errors, notes,
                                                          ColCharacter, ColStarter, ColReward, ColExtra) : null;
            var enemyCardPlans = enemyCardTable != null ? ParseRows("enemy_cards.csv", enemyCardTable, EnemyCardCols, null, enemyCards.Keys, errors, notes) : null;
            if (enemyCardTable != null) CheckAppease(enemyCardTable, errors);
            knownEnemyCards = new HashSet<string>(enemyCards.Keys);
            if (enemyCardPlans != null) foreach (var c in enemyCardPlans) knownEnemyCards.Add(c.Id);
            var enemyPlans = enemyTable != null ? ParseRows("enemies.csv", enemyTable, EnemyCols, ColNextPhase, enemyAssets.Keys, errors, notes) : null;
            var relicPlans = relicTable != null ? ParseRows("relics.csv", relicTable, RelicCols, null, relicAssets.Keys, errors, notes) : null;
            var characterPlans = characterTable != null ? ParseRows("characters.csv", characterTable, CharacterCols, null, characterAssets.Keys, errors, notes, ColStartRelics) : null;

            var groupPlans = groupTable != null ? ParseRows("groups.csv", groupTable, GroupCols, null, groupAssets.Keys, errors, notes, ColGroupEnemies) : null;

            // 묶음의 넋 (넋 시트·에셋에 있는 id로 2~3명)
            var groupEnemies = new Dictionary<string, List<string>>();
            if (groupTable != null)
            {
                foreach (var name in GroupHeaders().Where(h => !groupTable.HasColumn(h))) errors.Add($"groups.csv: 첫 줄에 '{name}' 칸이 없다.");
                var enemyIds = new HashSet<string>(enemyAssets.Keys);
                if (enemyPlans != null) foreach (var e in enemyPlans) enemyIds.Add(e.Id);
                var ctx = new Ctx { File = "groups.csv", Column = ColGroupEnemies, Errors = errors };
                if (groupTable.HasColumn(ColGroupEnemies))
                    foreach (var row in groupTable.Rows)
                    {
                        ctx.Line = row.Line;
                        var ids = row[ColGroupEnemies].Split(new[] { ' ', ',' }, StringSplitOptions.RemoveEmptyEntries).ToList();
                        if (ids.Count < 2 || ids.Count > CombatEngine.MaxEnemies) ctx.Error($"넋을 2~{CombatEngine.MaxEnemies}명 적어야 한다 (지금 {ids.Count}명)");
                        foreach (var id in ids.Where(id => !enemyIds.Contains(id))) ctx.Error($"'{id}'라는 넋이 시트와 에셋 어디에도 없다");
                        groupEnemies[row[Id]] = ids;
                    }
            }

            // 캐릭터 id: 시트에 있으면 시트 기준, 없으면 지금 에셋
            var characterIds = characterPlans != null ? new HashSet<string>(characterPlans.Select(c => c.Id)) : new HashSet<string>(characterAssets.Keys);

            // 시작 유물 (유물 시트·에셋에 있는 id만)
            var startRelics = new Dictionary<string, List<string>>();
            if (characterTable != null && characterTable.HasColumn(ColStartRelics))
            {
                var relicIds = new HashSet<string>(relicAssets.Keys);
                if (relicPlans != null) foreach (var r in relicPlans) relicIds.Add(r.Id);
                var ctx = new Ctx { File = "characters.csv", Column = ColStartRelics, Errors = errors };
                foreach (var row in characterTable.Rows)
                {
                    ctx.Line = row.Line;
                    var ids = row[ColStartRelics].Split(new[] { ' ', ',' }, StringSplitOptions.RemoveEmptyEntries).ToList();
                    foreach (var id in ids.Where(id => !relicIds.Contains(id))) ctx.Error($"'{id}'라는 유물이 시트와 에셋 어디에도 없다");
                    startRelics[row[Id]] = ids;
                }
            }

            // 카드 구성 (캐릭터, 시작 덱 수, 보상, 이벤트 카드)
            List<(string id, int count)> starter = null;
            List<string> reward = null, extra = null;
            var owner = new Dictionary<string, string>();   // 카드 id → 캐릭터 id (빈 문자열 = 공용)
            if (cardTable != null)
            {
                var ctx = new Ctx { File = "cards.csv", Errors = errors };
                foreach (var row in cardTable.Rows)
                {
                    string ch = cardTable.HasColumn(ColCharacter) ? row[ColCharacter].Trim() : "";
                    ctx.Line = row.Line; ctx.Column = ColCharacter;
                    if (ch.Length > 0 && !characterIds.Contains(ch)) ctx.Error($"'{ch}'라는 캐릭터가 characters.csv와 에셋 어디에도 없다 (빈칸=공용)");
                    owner[row[Id]] = ch;
                }
                if (cardTable.HasColumn(ColStarter))
                {
                    starter = new List<(string, int)>();
                    foreach (var row in cardTable.Rows)
                    {
                        ctx.Line = row.Line; ctx.Column = ColStarter;
                        if (!TryInt(row[ColStarter], out int n) || n < 0) ctx.Error($"0 이상의 정수여야 한다: '{row[ColStarter]}'");
                        else if (n > 0) starter.Add((row[Id], n));
                    }
                    // 캐릭터마다 (공용 + 자기 것) 시작 덱이 있어야 한다. 캐릭터가 없으면 공용만으로
                    int common = starter.Where(s => owner[s.id].Length == 0).Sum(s => s.count);
                    ctx.Line = 1; ctx.Column = ColStarter;
                    if (characterIds.Count == 0 && common == 0) ctx.Error("시작 덱이 비게 된다 (시작덱 칸에 장 수를 적어 주세요)");
                    foreach (var ch in characterIds)
                        if (common + starter.Where(s => owner[s.id] == ch).Sum(s => s.count) == 0)
                            ctx.Error($"캐릭터 '{ch}'의 시작 덱이 비게 된다 (공용 카드나 그 캐릭터 카드의 시작덱 칸에 장 수를 적어 주세요)");
                }
                reward = BoolList(cardTable, ColReward, ctx);
                extra = BoolList(cardTable, ColExtra, ctx);
                if ((starter != null || reward != null || extra != null) && db == null)
                    notes.Add("GameDatabase를 찾지 못해 시작덱·보상·이벤트카드 구성은 적용하지 않는다.");
            }

            var ruleSets = ruleTable != null ? ParseRules(ruleTable, errors) : null;

            if (errors.Count > 0)
            {
                return $"오류 {errors.Count}개 — 아무것도 바꾸지 않았다. 시트를 고친 뒤 다시 가져와 주세요.\n\n" +
                       string.Join("\n", errors.Take(30)) + (errors.Count > 30 ? $"\n…외 {errors.Count - 30}개" : "");
            }

            // ---- 2. 적용 ----
            var summary = new List<string>();
            try
            {
                if (cardPlans != null)
                {
                    var (made, changed) = Apply(cardPlans, cardAssets, DataRoot + "/Cards", (c, id) => c.id = id);
                    foreach (var p in cardPlans.Where(p => p.RefId != null))
                        cardAssets[p.Id].upgraded = p.RefId.Length == 0 ? null : cardAssets[p.RefId];
                    summary.Add($"카드: 갱신 {changed}, 새로 만듦 {made}");

                }
                if (relicPlans != null) ApplyRelics(relicPlans, relicAssets, db, summary);
                if (characterPlans != null)
                {
                    var (made, changed) = Apply(characterPlans, characterAssets, DataRoot + "/Characters", (c, id) => c.id = id);
                    foreach (var kv in startRelics)
                    {
                        var ch = characterAssets[kv.Key];
                        ch.startRelics = kv.Value.Select(id => relicAssets[id]).ToArray();
                        EditorUtility.SetDirty(ch);
                    }
                    // GameDatabase의 Characters를 시트 순서로 맞춘다 (시트에 없는 캐릭터는 뺀다)
                    if (db != null)
                    {
                        Undo.RecordObject(db, "데이터 시트 가져오기");
                        db.characters = characterPlans.Select(p => characterAssets[p.Id]).ToArray();
                        EditorUtility.SetDirty(db);
                    }
                    summary.Add($"캐릭터: 갱신 {changed}, 새로 만듦 {made}" + (db == null ? " (GameDatabase가 없어 연결하지 못했다)" : ""));
                }
                if (cardPlans != null && db != null && (starter != null || reward != null || extra != null))
                {
                    Undo.RecordObject(db, "데이터 시트 가져오기");
                    string Owner(string id) => owner.TryGetValue(id, out var o) ? o : "";
                    if (starter != null) db.starterDeck = starter.Where(s => Owner(s.id).Length == 0).SelectMany(s => Enumerable.Repeat(cardAssets[s.id], s.count)).ToArray();
                    if (reward != null) db.rewardPool = reward.Where(id => Owner(id).Length == 0).Select(id => cardAssets[id]).ToArray();
                    if (extra != null) db.extraCards = extra.Select(id => cardAssets[id]).ToArray();
                    var parts = new List<string> { $"공용 시작 덱 {db.starterDeck.Length}장, 공용 보상 {db.rewardPool.Length}종" };
                    foreach (var ch in db.Characters)
                    {
                        Undo.RecordObject(ch, "데이터 시트 가져오기");
                        if (starter != null) ch.starterDeck = starter.Where(s => Owner(s.id) == ch.id).SelectMany(s => Enumerable.Repeat(cardAssets[s.id], s.count)).ToArray();
                        if (reward != null) ch.cardPool = reward.Where(id => Owner(id) == ch.id).Select(id => cardAssets[id]).ToArray();
                        EditorUtility.SetDirty(ch);
                        parts.Add($"{ch.displayName} 시작 덱 {ch.starterDeck?.Length ?? 0}장·보상 {ch.cardPool?.Length ?? 0}종");
                    }
                    EditorUtility.SetDirty(db);
                    summary.Add("카드 구성: " + string.Join(", ", parts) + $", 이벤트 카드 {db.extraCards.Length}종");
                }
                if (enemyCardPlans != null)
                {
                    var (made, changed) = Apply(enemyCardPlans, enemyCards, DataRoot + "/EnemyCards", (c, id) => c.id = id);
                    summary.Add($"넋 카드: 갱신 {changed}, 새로 만듦 {made}");
                }
                if (enemyPlans != null)
                {
                    var (made, changed) = Apply(enemyPlans, enemyAssets, DataRoot + "/Enemies", (e, id) => e.id = id);
                    foreach (var p in enemyPlans.Where(p => p.RefId != null))
                        enemyAssets[p.Id].nextPhase = p.RefId.Length == 0 ? null : enemyAssets[p.RefId];
                    summary.Add($"넋: 갱신 {changed}, 새로 만듦 {made}" + (made > 0 ? " (막 에셋의 목록에 넣어야 등장한다)" : ""));
                }
                if (groupPlans != null)
                {
                    var (made, changed) = Apply(groupPlans, groupAssets, DataRoot + "/EnemyGroups", (g, id) => g.id = id);
                    foreach (var p in groupPlans)
                        groupAssets[p.Id].enemies = groupEnemies[p.Id].Select(id => enemyAssets[id]).ToArray();
                    // GameDatabase의 묶음 목록을 시트와 똑같이 맞춘다 (시트에 없는 묶음은 나오지 않는다)
                    if (db != null)
                    {
                        Undo.RecordObject(db, "데이터 시트 가져오기");
                        db.enemyGroups = groupPlans.Select(p => groupAssets[p.Id]).ToArray();
                        EditorUtility.SetDirty(db);
                    }
                    summary.Add($"넋 묶음: 갱신 {changed}, 새로 만듦 {made}" + (db == null ? " (GameDatabase가 없어 연결하지 못했다)" : ""));
                }
                if (ruleSets != null)
                {
                    var rulesAsset = SampleAssetGenerator.EnsureRules();
                    SampleAssetGenerator.LinkRules(rulesAsset);
                    Undo.RecordObject(rulesAsset, "데이터 시트 가져오기");
                    if (rulesAsset.rules == null) rulesAsset.rules = new RuleSet();
                    foreach (var set in ruleSets) set(rulesAsset.rules);
                    string fixedNote = rulesAsset.rules.Clone().Sanitize();
                    EditorUtility.SetDirty(rulesAsset);
                    summary.Add($"규칙: {ruleSets.Count}개 값 적용" + (fixedNote != null ? $" (경고: 게임이 쓸 때 보정됨 — {fixedNote})" : ""));
                }
            }
            finally
            {
                AssetDatabase.SaveAssets();   // 중간에 예외가 나도 이미 바꾼 것은 저장한다 (Undo로 되돌릴 수 있다)
            }

            if (notes.Count > 0) summary.Add("\n참고:\n" + string.Join("\n", notes.Take(20)));
            return "가져오기 완료\n" + string.Join("\n", summary);
        }

        /// <summary>유물 시트 적용. 새로 만든 유물은 GameDatabase의 Relics 끝에 넣는다</summary>
        static void ApplyRelics(List<Plan<RelicDataSO>> relicPlans, Dictionary<string, RelicDataSO> relicAssets, GameDatabaseSO db, List<string> summary)
        {
            var (made, changed) = Apply(relicPlans, relicAssets, DataRoot + "/Relics", (r, id) => r.id = id);
            // 새로 만든 유물은 GameDatabase의 Relics 끝에 넣는다 (넣지 않으면 상점·보상·이벤트에 나오지 않는다)
            int linked = 0;
            if (db != null)
            {
                var list = (db.relics ?? new RelicDataSO[0]).Where(r => r != null).ToList();
                foreach (var p in relicPlans)
                    if (relicAssets.TryGetValue(p.Id, out var asset) && !list.Contains(asset)) { list.Add(asset); linked++; }
                if (linked > 0)
                {
                    Undo.RecordObject(db, "데이터 시트 가져오기");
                    db.relics = list.ToArray();
                    EditorUtility.SetDirty(db);
                }
            }
            summary.Add($"유물: 갱신 {changed}, 새로 만듦 {made}" + (linked > 0 ? $", GameDatabase에 {linked}개 연결" : "") +
                        (made > linked ? " (GameDatabase가 없어 연결하지 못한 유물이 있다)" : ""));
        }

        static Csv.Table ReadSheet(string file, List<string> errors)
        {
            string path = SheetPath(file);
            if (!File.Exists(path)) return null;
            try
            {
                var table = Csv.ReadFile(path);
                if (!table.HasColumn(Id) && file != "rules.csv") { errors.Add($"{file}: 첫 줄에 '{Id}' 칸이 없다."); return null; }
                return table;
            }
            catch (Exception e) when (e is IOException || e is InvalidDataException || e is UnauthorizedAccessException)
            {
                errors.Add($"{file}: 읽지 못했다 — {e.Message} (엑셀에서 파일을 열어 둔 채면 닫아 주세요)");
                return null;
            }
        }

        static List<Plan<T>> ParseRows<T>(string file, Csv.Table table, List<Col<T>> cols, string refColumn,
                                          IEnumerable<string> existingIds, List<string> errors, List<string> notes,
                                          params string[] extraColumns)
        {
            var plans = new List<Plan<T>>();
            var seen = new Dictionary<string, int>();
            var known = new HashSet<string>(existingIds);
            foreach (var row in table.Rows) if (!string.IsNullOrWhiteSpace(row[Id])) known.Add(row[Id]);

            var allowed = new HashSet<string>(cols.Select(c => c.Name)) { Id };
            if (refColumn != null) allowed.Add(refColumn);
            foreach (var x in extraColumns) allowed.Add(x);
            foreach (var h in table.Headers.Where(h => h.Length > 0 && !allowed.Contains(h)))
                notes.Add($"{file}: 모르는 칸 '{h}'은(는) 무시했다.");

            foreach (var row in table.Rows)
            {
                var ctx = new Ctx { File = file, Line = row.Line, Column = Id, Errors = errors };
                string id = row[Id];
                if (string.IsNullOrWhiteSpace(id)) { ctx.Error("id가 비어 있다"); continue; }
                if (seen.TryGetValue(id, out int first)) { ctx.Error($"id '{id}'가 {first}줄과 겹친다"); continue; }
                seen[id] = row.Line;

                var plan = new Plan<T> { Id = id, Line = row.Line };
                foreach (var col in cols)
                {
                    if (!table.HasColumn(col.Name)) continue;
                    ctx.Column = col.Name;
                    var act = col.Parse(row[col.Name], ctx);
                    if (act != null) plan.Sets.Add(act);
                }
                if (refColumn != null && table.HasColumn(refColumn))
                {
                    string target = row[refColumn];
                    ctx.Column = refColumn;
                    if (target.Length > 0 && !known.Contains(target)) ctx.Error($"'{target}'라는 id가 시트와 에셋 어디에도 없다");
                    else plan.RefId = target;
                }
                plans.Add(plan);
            }
            return plans;
        }

        static List<string> BoolList(Csv.Table table, string column, Ctx ctx)
        {
            if (!table.HasColumn(column)) return null;
            var list = new List<string>();
            foreach (var row in table.Rows)
            {
                ctx.Line = row.Line; ctx.Column = column;
                if (!TryBool(row[column], out bool v)) ctx.Error($"O / 빈칸 중 하나여야 한다: '{row[column]}'");
                else if (v) list.Add(row[Id]);
            }
            return list;
        }

        static List<Action<RuleSet>> ParseRules(Csv.Table table, List<string> errors)
        {
            var sets = new List<Action<RuleSet>>();
            if (!table.HasColumn("키") || !table.HasColumn("값"))
            {
                errors.Add("rules.csv: 첫 줄에 '키', '값' 칸이 있어야 한다.");
                return sets;
            }
            var fields = RuleFields().ToDictionary(f => f.Name, StringComparer.OrdinalIgnoreCase);
            foreach (var row in table.Rows)
            {
                var ctx = new Ctx { File = "rules.csv", Line = row.Line, Column = row["키"], Errors = errors };
                if (!fields.TryGetValue(row["키"], out var field)) { ctx.Error("모르는 규칙 이름"); continue; }
                string s = row["값"];
                if (field.FieldType == typeof(int))
                {
                    if (string.IsNullOrWhiteSpace(s) || !TryInt(s, out int v)) { ctx.Error($"정수가 아니다: '{s}'"); continue; }
                    sets.Add(r => field.SetValue(r, v));
                }
                else if (field.FieldType == typeof(double))
                {
                    if (!double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out double d)) { ctx.Error($"숫자가 아니다: '{s}'"); continue; }
                    sets.Add(r => field.SetValue(r, d));
                }
            }
            return sets;
        }

        static (int made, int changed) Apply<T>(List<Plan<T>> plans, Dictionary<string, T> assets, string folder, Action<T, string> setId)
            where T : ScriptableObject
        {
            int made = 0, changed = 0;
            EnsureFolder(folder);
            // 에셋을 새로 만들면 Unity가 다른 에셋을 파일에서 다시 읽어, 저장하지 않은 값이 사라질 수 있다.
            // 그래서 지금까지 바꾼 것을 먼저 저장하고, 새 에셋은 값을 다 채운 뒤에 만들고, 있던 에셋은 그 다음에 고친다.
            if (plans.Any(p => !assets.ContainsKey(p.Id))) AssetDatabase.SaveAssets();
            var existing = plans.Where(p => assets.ContainsKey(p.Id)).ToList();
            foreach (var p in plans)
            {
                if (assets.ContainsKey(p.Id)) continue;
                var asset = ScriptableObject.CreateInstance<T>();
                setId(asset, p.Id);
                foreach (var set in p.Sets) set(asset);
                AssetDatabase.CreateAsset(asset, AssetDatabase.GenerateUniqueAssetPath($"{folder}/{SafeFileName(p.Id)}.asset"));
                assets[p.Id] = asset;
                made++;
            }
            foreach (var p in existing)
            {
                var asset = assets[p.Id];
                Undo.RecordObject(asset, "데이터 시트 가져오기");
                foreach (var set in p.Sets) set(asset);
                EditorUtility.SetDirty(asset);
                changed++;
            }
            return (made, changed);
        }

        // ================================================================ 도우미

        static IEnumerable<FieldInfo> RuleFields()
        {
            return typeof(RuleSet).GetFields(BindingFlags.Public | BindingFlags.Instance)
                .Where(f => f.FieldType == typeof(int) || f.FieldType == typeof(double))
                .OrderBy(f => f.MetadataToken);
        }

        static GameDatabaseSO LoadDatabase()
        {
            var db = AssetDatabase.LoadAssetAtPath<GameDatabaseSO>(DatabasePath);
            if (db != null) return db;
            var guid = AssetDatabase.FindAssets("t:GameDatabaseSO").FirstOrDefault();
            return guid != null ? AssetDatabase.LoadAssetAtPath<GameDatabaseSO>(AssetDatabase.GUIDToAssetPath(guid)) : null;
        }

        static Dictionary<string, T> LoadAll<T>(Func<T, string> id) where T : ScriptableObject
        {
            var dict = new Dictionary<string, T>();
            foreach (var guid in AssetDatabase.FindAssets("t:" + typeof(T).Name))
            {
                var asset = AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid));
                if (asset == null) continue;
                string key = id(asset);
                if (!string.IsNullOrEmpty(key) && !dict.ContainsKey(key)) dict[key] = asset;
            }
            return dict;
        }

        static bool TryInt(string s, out int v)
        {
            if (string.IsNullOrWhiteSpace(s)) { v = 0; return true; }
            return int.TryParse(s.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out v);
        }

        static bool TryBool(string s, out bool v)
        {
            switch ((s ?? "").Trim().ToUpperInvariant())
            {
                case "": case "0": case "X": case "FALSE": case "N": case "아니오": v = false; return true;
                case "O": case "1": case "TRUE": case "Y": case "예": case "○": v = true; return true;
                default: v = false; return false;
            }
        }

        static bool TryEnum<E>(string s, Dictionary<string, E> korean, out E v) where E : struct
        {
            s = (s ?? "").Trim();
            if (korean.TryGetValue(s, out v)) return true;
            return System.Enum.TryParse(s, true, out v) && System.Enum.IsDefined(typeof(E), v);
        }

        static bool TryEmotion(string s, out Emotion e)
        {
            s = (s ?? "").Trim();
            if (TryEnum(s, Emotions, out e)) return true;
            if (s.Length == 1)
            {
                try { e = PatternText.EmotionFromLetter(s[0]); return true; }
                catch (FormatException) { }
            }
            return false;
        }

        static string KoreanName<E>(Dictionary<string, E> korean, E value)
        {
            foreach (var kv in korean) if (EqualityComparer<E>.Default.Equals(kv.Value, value)) return kv.Key;
            return value.ToString();
        }

        static string SafeFileName(string id)
        {
            foreach (char c in Path.GetInvalidFileNameChars()) id = id.Replace(c, '_');
            return id;
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int slash = path.LastIndexOf('/');
            EnsureFolder(path.Substring(0, slash));
            AssetDatabase.CreateFolder(path.Substring(0, slash), path.Substring(slash + 1));
        }
    }
}
#endif
