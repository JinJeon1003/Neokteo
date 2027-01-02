#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Neokteo.Core;
using Neokteo.Game;
using Neokteo.Game.UI;

namespace Neokteo.EditorTools
{
    /// <summary>
    /// 메뉴 Neokteo → 카드 에디터.
    ///   카드 보기: 카드를 게임과 같은 모양으로 미리 보고(기본형·강화형), 시트 값·효과 해석·시뮬레이션 통계를 본다.
    ///             그림(Art)만 여기서 바꾼다. 수치는 시트(CSV·구글 시트)가 원본이라 읽기만 한다.
    ///   새 카드 줄 만들기: 칸을 채우면 cards.csv 줄과 구글 시트 줄(탭 구분)을 만들어 복사해 준다. 파일에는 쓰지 않는다.
    /// </summary>
    public sealed class CardEditorWindow : EditorWindow
    {
        static readonly Vector2 HandSize = CardWidget.HandSize;       // 손패와 같은 크기
        static readonly Vector2 RewardSize = CardWidget.RewardSize;   // 카드 보상과 같은 크기
        static readonly Color DarkBg = new Color(0.035f, 0.03f, 0.045f);
        static readonly Color LightBg = new Color(0.55f, 0.53f, 0.5f);
        const string AllLabel = "전체";
        const string NoFamily = "계열 없음";

        [MenuItem("Neokteo/카드 에디터", priority = 50)]
        public static void Open()
        {
            var w = GetWindow<CardEditorWindow>("카드 에디터");
            w.minSize = new Vector2(860, 560);
        }

        // ---- 공통 상태 ----
        [SerializeField] int tab;
        [SerializeField] string selectedId;
        [SerializeField] bool rewardSize;
        [SerializeField] bool lightBg;
        [SerializeField] string search = "";
        [SerializeField] string familyFilter = AllLabel;
        [SerializeField] int gradeFilter = -1;
        [SerializeField] int typeFilter = -1;
        [SerializeField] bool hideUpgrades = true;
        [SerializeField] string effectTest = "";

        List<CardDataSO> cards = new List<CardDataSO>();
        readonly HashSet<CardDataSO> upgrades = new HashSet<CardDataSO>();
        readonly Dictionary<string, bool> foldouts = new Dictionary<string, bool>();
        List<string> families = new List<string>();
        GameDatabaseSO db;
        SimReports reports;

        CardPreviewRenderer baseRenderer, upgradeRenderer;
        Texture baseTex, upgradeTex;
        string baseFit, upgradeFit;
        bool previewDirty = true;
        Vector2 listScroll, detailScroll, newScroll;

        CardDataSO Selected => cards.FirstOrDefault(c => c != null && c.id == selectedId);
        Vector2 CardSize => rewardSize ? RewardSize : HandSize;
        Color Background => lightBg ? LightBg : DarkBg;

        void OnEnable()
        {
            Reload();
            EnsureNewCard();
        }

        void OnDisable()
        {
            baseRenderer?.Dispose();
            upgradeRenderer?.Dispose();
            newRenderer?.Dispose();
            newUpRenderer?.Dispose();
            baseRenderer = upgradeRenderer = newRenderer = newUpRenderer = null;
            if (newCard != null) DestroyImmediate(newCard);
            if (newUp != null) DestroyImmediate(newUp);
        }

        void OnProjectChange()
        {
            Reload();
            Repaint();
        }

        /// <summary>카드 에셋·Database·보고서를 다시 읽는다.</summary>
        void Reload()
        {
            db = DataSheets.Database;
            cards = AssetDatabase.FindAssets("t:CardDataSO")
                .Select(g => AssetDatabase.LoadAssetAtPath<CardDataSO>(AssetDatabase.GUIDToAssetPath(g)))
                .Where(c => c != null && !string.IsNullOrEmpty(c.id))
                .OrderBy(c => c.id, StringComparer.Ordinal).ToList();
            upgrades.Clear();
            foreach (var c in cards) if (c.upgraded != null) upgrades.Add(c.upgraded);

            // 계열 순서: 보상 풀에 처음 나오는 순서, 그다음 나머지
            families = new List<string>();
            var pool = db != null ? db.AllRewardCards : Enumerable.Empty<CardDataSO>();
            foreach (var c in pool.Concat(cards))
            {
                string f = FamilyOf(c);
                if (f != null && !families.Contains(f)) families.Add(f);
            }
            reports = SimReports.Load();
            previewDirty = true;
        }

        static string FamilyOf(CardDataSO c) => string.IsNullOrWhiteSpace(c.family) ? null : c.family.Trim();

        void OnGUI()
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                tab = GUILayout.Toolbar(tab, new[] { "카드 보기", "새 카드 줄 만들기" }, EditorStyles.toolbarButton, GUILayout.Width(260));
                GUILayout.FlexibleSpace();
                if (GUILayout.Button(new GUIContent("가져오기 (CSV → 에셋)", "DataSheets/*.csv를 에셋에 반영한다 (결과는 Console)"), EditorStyles.toolbarButton))
                    ImportSheets();
                if (GUILayout.Button("새로 고침", EditorStyles.toolbarButton)) Reload();
            }

            if (tab == 0) DrawViewTab();
            else DrawNewTab();
        }

        void ImportSheets()
        {
            string report = DataSheets.Import();
            Debug.Log("[데이터 시트] " + report);
            ShowNotification(new GUIContent(report.StartsWith("가져오기 완료") ? "가져오기 완료" : "가져오기 실패: Console을 보세요"));
            Reload();
        }

        // ================================================================ 카드 보기

        void DrawViewTab()
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                search = EditorGUILayout.TextField(search, EditorStyles.toolbarSearchField, GUILayout.MinWidth(140));
                var familyOptions = new List<string> { AllLabel };
                familyOptions.AddRange(families);
                familyOptions.Add(NoFamily);
                int fi = Mathf.Max(0, familyOptions.IndexOf(familyFilter));
                fi = EditorGUILayout.Popup(fi, familyOptions.ToArray(), GUILayout.Width(110));
                familyFilter = familyOptions[fi];
                gradeFilter = EditorGUILayout.Popup(gradeFilter + 1, GradeOptions(true), GUILayout.Width(70)) - 1;
                typeFilter = EditorGUILayout.Popup(typeFilter + 1, TypeOptions(true), GUILayout.Width(70)) - 1;
                hideUpgrades = GUILayout.Toggle(hideUpgrades, "강화형 숨김", GUILayout.Width(90));
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                using (var scroll = new EditorGUILayout.ScrollViewScope(listScroll, EditorStyles.helpBox, GUILayout.Width(240)))
                {
                    listScroll = scroll.scrollPosition;
                    DrawCardList();
                }
                using (var scroll = new EditorGUILayout.ScrollViewScope(detailScroll))
                {
                    detailScroll = scroll.scrollPosition;
                    var card = Selected;
                    if (card == null) EditorGUILayout.HelpBox("왼쪽에서 카드를 고르세요.", MessageType.Info);
                    else DrawDetail(card);
                }
            }

            DrawEffectTester();
        }

        bool Matches(CardDataSO c)
        {
            if (hideUpgrades && upgrades.Contains(c)) return false;
            if (gradeFilter >= 0 && (int)c.grade != gradeFilter) return false;
            if (typeFilter >= 0 && (int)c.type != typeFilter) return false;
            string f = FamilyOf(c);
            if (familyFilter == NoFamily && f != null) return false;
            if (familyFilter != AllLabel && familyFilter != NoFamily && f != familyFilter) return false;
            if (!string.IsNullOrWhiteSpace(search))
            {
                string s = search.Trim();
                bool hit = (c.displayName ?? "").IndexOf(s, StringComparison.OrdinalIgnoreCase) >= 0
                        || c.id.IndexOf(s, StringComparison.OrdinalIgnoreCase) >= 0
                        || (c.abilities ?? "").IndexOf(s, StringComparison.OrdinalIgnoreCase) >= 0;
                if (!hit) return false;
            }
            return true;
        }

        void DrawCardList()
        {
            var groups = new List<string>(families) { NoFamily };
            foreach (var group in groups)
            {
                var list = cards.Where(c => (FamilyOf(c) ?? NoFamily) == group && Matches(c))
                                .OrderBy(c => (int)c.grade).ThenBy(c => upgrades.Contains(c) ? 1 : 0)
                                .ThenBy(c => c.displayName, StringComparer.Ordinal).ToList();
                if (list.Count == 0) continue;
                if (!foldouts.TryGetValue(group, out bool open)) open = true;
                open = EditorGUILayout.Foldout(open, $"{group} ({list.Count})", true);
                foldouts[group] = open;
                if (!open) continue;
                foreach (var c in list) DrawListItem(c);
            }
        }

        void DrawListItem(CardDataSO c)
        {
            bool selected = c.id == selectedId;
            var rect = EditorGUILayout.GetControlRect(false, 20);
            if (selected) EditorGUI.DrawRect(rect, new Color(0.24f, 0.37f, 0.6f, 0.6f));
            var nameRect = new Rect(rect.x + 12, rect.y, rect.width - 70, rect.height);
            var tagRect = new Rect(rect.xMax - 58, rect.y, 58, rect.height);
            GUI.Label(nameRect, c.displayName + (upgrades.Contains(c) ? "  (강화)" : ""));
            string tag = db != null && db.StarterCount(c) > 0 ? "시작 덱" : UiText.GradeName(c.grade);
            GUI.Label(tagRect, tag, EditorStyles.miniLabel);
            if (Event.current.type == EventType.MouseDown && rect.Contains(Event.current.mousePosition))
            {
                selectedId = c.id;
                previewDirty = true;
                GUI.FocusControl(null);
                Event.current.Use();
                Repaint();
            }
        }

        void DrawDetail(CardDataSO card)
        {
            // ---- 미리보기 ----
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label("크기", GUILayout.Width(30));
                bool rs = GUILayout.Toolbar(rewardSize ? 1 : 0, new[] { "손패", "보상" }, GUILayout.Width(110)) == 1;
                GUILayout.Space(12);
                GUILayout.Label("배경", GUILayout.Width(30));
                bool lb = GUILayout.Toolbar(lightBg ? 1 : 0, new[] { "어둠", "밝음" }, GUILayout.Width(110)) == 1;
                if (rs != rewardSize || lb != lightBg) { rewardSize = rs; lightBg = lb; previewDirty = true; }
                GUILayout.FlexibleSpace();
            }

            if (previewDirty && Event.current.type == EventType.Layout) RenderSelected(card);

            var size = CardSize + Vector2.one * CardPreviewRenderer.Margin * 2f;
            using (new EditorGUILayout.HorizontalScope())
            {
                DrawPreview(baseTex, size, "기본형");
                if (card.upgraded != null)
                {
                    GUILayout.Label("→", EditorStyles.boldLabel, GUILayout.Width(16), GUILayout.Height(size.y));
                    DrawPreview(upgradeTex, size, "강화형");
                }
                GUILayout.FlexibleSpace();
            }
            if (baseFit != null) EditorGUILayout.HelpBox("기본형: " + baseFit, MessageType.Warning);
            if (upgradeFit != null) EditorGUILayout.HelpBox("강화형: " + upgradeFit, MessageType.Warning);

            // ---- 시트 값 (읽기 전용) ----
            EditorGUILayout.Space(6);
            EditorGUILayout.LabelField("정보 (시트 값, 읽기 전용)", EditorStyles.boldLabel);
            DrawInfo(card);
            if (card.upgraded != null)
            {
                EditorGUILayout.Space(2);
                EditorGUILayout.LabelField($"강화형: {card.upgraded.displayName}", EditorStyles.miniBoldLabel);
                DrawInfo(card.upgraded);
            }

            // ---- 그림 ----
            EditorGUILayout.Space(6);
            EditorGUILayout.LabelField("그림 (에셋에서 관리)", EditorStyles.boldLabel);
            DrawArt(card, "기본형");
            if (card.upgraded != null) DrawArt(card.upgraded, "강화형");

            // ---- 시뮬레이션 ----
            EditorGUILayout.Space(6);
            DrawStats(card);

            // ---- 버튼 ----
            EditorGUILayout.Space(6);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("에셋 선택"))
                {
                    Selection.activeObject = card;
                    EditorGUIUtility.PingObject(card);
                }
                if (GUILayout.Button(new GUIContent("시트 줄 복사", "cards.csv 줄 (강화형 포함)")))
                    Copy(SheetLines(card, Csv.Line), "CSV 줄을 복사했어요");
                if (GUILayout.Button(new GUIContent("구글 시트 줄 복사", "탭으로 나눈 줄: 시트에 붙이면 칸마다 들어간다")))
                    Copy(SheetLines(card, Csv.TsvLine), "구글 시트 줄을 복사했어요");
            }
        }

        void RenderSelected(CardDataSO card)
        {
            previewDirty = false;
            if (baseRenderer == null) baseRenderer = new CardPreviewRenderer();
            baseTex = baseRenderer.Render(card.ToDef(), card.art, CardSize, Background, out baseFit);
            upgradeTex = null;
            upgradeFit = null;
            if (card.upgraded != null)
            {
                if (upgradeRenderer == null) upgradeRenderer = new CardPreviewRenderer();
                upgradeTex = upgradeRenderer.Render(card.upgraded.ToDef(), card.upgraded.art, CardSize, Background, out upgradeFit);
            }
        }

        static void DrawPreview(Texture tex, Vector2 size, string label)
        {
            using (new EditorGUILayout.VerticalScope(GUILayout.Width(size.x)))
            {
                GUILayout.Label(label, EditorStyles.centeredGreyMiniLabel, GUILayout.Width(size.x));
                var rect = GUILayoutUtility.GetRect(size.x, size.y, GUILayout.Width(size.x), GUILayout.Height(size.y));
                if (tex != null) GUI.DrawTexture(rect, tex, ScaleMode.ScaleToFit, false);
            }
        }

        void DrawInfo(CardDataSO c)
        {
            string emotion = c.hasEmotion ? " · " + EmotionName(c.matchEmotion) : "";
            Line("id", $"{c.id}    종류 {UiText.TypeName(c.type)}{emotion}    등급 {UiText.GradeName(c.grade)}");
            var nums = new List<string> { $"비용 {c.cost}" };
            if (c.hanDamage != 0) nums.Add($"한 {c.hanDamage}");
            if (c.ward != 0) nums.Add($"방어 {c.ward}");
            if (c.draw != 0) nums.Add($"뽑기 {c.draw}");
            if (c.gainPower != 0) nums.Add($"신력 {c.gainPower}");
            if (c.debt != 0) nums.Add($"빚 {c.debt}");
            if (c.sanityCost != 0) nums.Add($"정신력 대가 {c.sanityCost}");
            if (c.reduceStacks != 0) nums.Add($"쌓임 풀기 {c.reduceStacks}");
            if (c.exhaust) nums.Add("소멸");
            if (c.unplayable) nums.Add("낼 수 없음");
            Line("수치", string.Join("  ", nums));
            if (!string.IsNullOrWhiteSpace(c.abilities))
            {
                Line("효과", c.abilities);
                Line("해석", DescribeAbilities(c.abilities, out _));
            }
            if (FamilyOf(c) != null) Line("계열", FamilyOf(c));
            if (db != null && !upgrades.Contains(c))
            {
                int starter = db.StarterCount(c);
                var owner = db.OwnerOf(c);
                var parts = new List<string> { owner != null ? $"캐릭터 {owner.displayName}" : "공용" };
                if (starter > 0) parts.Add($"시작 덱 {starter}장");
                if (db.InRewardPool(c)) parts.Add("보상 풀");
                if (db.extraCards != null && db.extraCards.Contains(c)) parts.Add("이벤트 카드");
                Line("구성", parts.Count > 0 ? string.Join(" · ", parts) : "없음 (어디에도 나오지 않음)");
            }
            if (!string.IsNullOrWhiteSpace(c.description)) Line("설명", c.description + "  (자동 설명 대신 씀)");
        }

        static void Line(string label, string value)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField(label, GUILayout.Width(40));
                EditorGUILayout.SelectableLabel(value, GUILayout.Height(EditorGUIUtility.singleLineHeight));
            }
        }

        void DrawArt(CardDataSO c, string label)
        {
            EditorGUI.BeginChangeCheck();
            var art = (Sprite)EditorGUILayout.ObjectField(label, c.art, typeof(Sprite), false);
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(c, "카드 그림 바꾸기");
                c.art = art;
                EditorUtility.SetDirty(c);
                AssetDatabase.SaveAssetIfDirty(c);
                previewDirty = true;
            }
        }

        void DrawStats(CardDataSO card)
        {
            EditorGUILayout.LabelField("시뮬레이션 (BalanceReport)", EditorStyles.boldLabel);
            if (reports == null || reports.Entries.Count == 0)
            {
                EditorGUILayout.HelpBox("보고서가 없어요. 메뉴 Neokteo → 밸런스 시뮬레이션을 돌리면 여기에 나와요.", MessageType.None);
                return;
            }
            string[] heads = { "봇", "제시", "고름", "삼", "낸 횟수", "들어간 덱", "승리 덱" };
            float[] widths = { 90, 50, 50, 40, 60, 70, 60 };
            StatRow(heads, widths, EditorStyles.miniBoldLabel);
            foreach (var e in reports.Entries)
            {
                if (!e.Cards.TryGetValue(card.id, out var s))
                {
                    StatRow(new[] { e.Label, "-", "-", "-", "-", "-", "-" }, widths, EditorStyles.miniLabel);
                    continue;
                }
                StatRow(new[]
                {
                    e.Label, s.offered.ToString(), s.picked.ToString(), s.bought.ToString(),
                    s.plays.ToString(), s.inDecks.ToString(), s.inWinDecks.ToString(),
                }, widths, EditorStyles.miniLabel);
            }
            var first = reports.Entries[0];
            EditorGUILayout.LabelField($"{first.Runs}런씩 · 만든 때 {first.Generated} · '봇'은 자유 또는 노린 계열", EditorStyles.miniLabel);
        }

        static void StatRow(string[] cells, float[] widths, GUIStyle style)
        {
            using (new EditorGUILayout.HorizontalScope())
                for (int i = 0; i < cells.Length; i++) GUILayout.Label(cells[i], style, GUILayout.Width(widths[i]));
        }

        string SheetLines(CardDataSO card, Func<IList<string>, string> format)
        {
            var lines = new List<string> { format(DataSheets.CardRow(card, db)) };
            if (card.upgraded != null) lines.Add(format(DataSheets.CardRow(card.upgraded, db)));
            return string.Join("\n", lines);
        }

        void Copy(string text, string message)
        {
            EditorGUIUtility.systemCopyBuffer = text;
            ShowNotification(new GUIContent(message));
        }

        void DrawEffectTester()
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.helpBox))
            {
                GUILayout.Label("효과 글 실험", GUILayout.Width(72));
                effectTest = EditorGUILayout.TextField(effectTest, GUILayout.MinWidth(200));
                bool empty = string.IsNullOrWhiteSpace(effectTest);
                bool ok = true;
                string result = empty ? "예: 공명당한2 맞춤:뽑기1 부적[호소-3,3턴]" : DescribeAbilities(effectTest, out ok);
                var style = new GUIStyle(EditorStyles.label) { wordWrap = true };
                if (!empty) style.normal.textColor = ok ? new Color(0.45f, 0.8f, 0.5f) : new Color(0.95f, 0.45f, 0.4f);
                GUILayout.Label(result, style, GUILayout.MinWidth(260));
            }
        }

        /// <summary>효과 글 → 사람이 읽는 설명 (틀렸으면 오류 글)</summary>
        static string DescribeAbilities(string text, out bool ok)
        {
            try
            {
                var effects = AbilityText.Parse(text);
                ok = true;
                return effects.Length == 0 ? "(효과 없음)" : "✓ " + string.Join(" · ", effects.Select(AbilityText.Describe)).Replace("<b>", "").Replace("</b>", "");
            }
            catch (FormatException e)
            {
                ok = false;
                return "✗ " + e.Message;
            }
        }

        static string EmotionName(Emotion e) => e == Emotion.Longing ? "그리움" : e == Emotion.Fear ? "두려움" : "원망";

        static string[] GradeOptions(bool withAll)
        {
            var list = Enum.GetValues(typeof(CardGrade)).Cast<CardGrade>().Select(UiText.GradeName).ToList();
            if (withAll) list.Insert(0, "등급");
            return list.ToArray();
        }

        static string[] TypeOptions(bool withAll)
        {
            var list = Enum.GetValues(typeof(CardType)).Cast<CardType>().Select(UiText.TypeName).ToList();
            if (withAll) list.Insert(0, "종류");
            return list.ToArray();
        }

        // ================================================================ 새 카드 줄 만들기

        [SerializeField] bool newReward = true;
        [SerializeField] int newStarter;
        [SerializeField] bool newExtra;
        [SerializeField] bool newMakeUpgrade = true;
        CardDataSO newCard, newUp;   // 칸 값을 담는 임시 카드 (에셋이 아니다)
        CardPreviewRenderer newRenderer, newUpRenderer;
        Texture newTex, newUpTex;
        string newFit, newUpFit;
        string newPreviewKey;

        void EnsureNewCard()
        {
            if (newCard == null)
            {
                newCard = CreateInstance<CardDataSO>();
                newCard.hideFlags = HideFlags.HideAndDontSave;
                newCard.id = "new_card";
                newCard.displayName = "새 카드";
                newCard.cost = 1;
            }
            if (newUp == null)
            {
                newUp = CreateInstance<CardDataSO>();
                newUp.hideFlags = HideFlags.HideAndDontSave;
                CopyNumbers(newCard, newUp);
            }
        }

        static void CopyNumbers(CardDataSO from, CardDataSO to)
        {
            to.cost = from.cost;
            to.hanDamage = from.hanDamage;
            to.ward = from.ward;
            to.gainPower = from.gainPower;
            to.draw = from.draw;
            to.abilities = from.abilities;
        }

        /// <summary>강화형은 수치(비용·한·방어·신력·뽑기·효과)만 따로 정하고, 나머지는 기본형을 따른다.</summary>
        void SyncUpgrade()
        {
            newUp.id = newCard.id + "_plus";
            newUp.displayName = newCard.displayName + "+";
            newUp.type = newCard.type;
            newUp.grade = newCard.grade;
            newUp.hasEmotion = newCard.hasEmotion;
            newUp.matchEmotion = newCard.matchEmotion;
            newUp.debt = newCard.debt;
            newUp.sanityCost = newCard.sanityCost;
            newUp.exhaust = newCard.exhaust;
            newUp.reduceStacks = newCard.reduceStacks;
            newUp.unplayable = newCard.unplayable;
            newUp.family = newCard.family;
            newUp.description = "";
            newCard.upgraded = newMakeUpgrade ? newUp : null;
        }

        void DrawNewTab()
        {
            EnsureNewCard();
            using (var scroll = new EditorGUILayout.ScrollViewScope(newScroll))
            {
                newScroll = scroll.scrollPosition;
                using (new EditorGUILayout.HorizontalScope())
                {
                    using (new EditorGUILayout.VerticalScope(GUILayout.MinWidth(380)))
                    {
                        DrawNewForm();
                    }
                    GUILayout.Space(10);
                    using (new EditorGUILayout.VerticalScope())
                    {
                        DrawNewPreview();
                    }
                }
                EditorGUILayout.Space(8);
                DrawNewOutput();
            }
        }

        void DrawNewForm()
        {
            var c = newCard;
            EditorGUILayout.LabelField("기본형", EditorStyles.boldLabel);
            c.id = EditorGUILayout.TextField("id", c.id ?? "").Trim();
            c.displayName = EditorGUILayout.TextField("이름", c.displayName ?? "");
            c.type = (CardType)EditorGUILayout.Popup("종류", (int)c.type, TypeOptions(false));
            c.grade = (CardGrade)EditorGUILayout.Popup("등급", (int)c.grade, GradeOptions(false));
            int emo = EditorGUILayout.Popup("감정", c.hasEmotion ? (int)c.matchEmotion + 1 : 0, new[] { "없음", "그리움", "두려움", "원망" });
            c.hasEmotion = emo > 0;
            if (emo > 0) c.matchEmotion = (Emotion)(emo - 1);
            NumberFields(c);
            c.debt = EditorGUILayout.IntField("빚", c.debt);
            c.sanityCost = EditorGUILayout.IntField("정신력 대가", c.sanityCost);
            c.reduceStacks = EditorGUILayout.IntField("쌓임 풀기", c.reduceStacks);
            c.exhaust = EditorGUILayout.Toggle("소멸", c.exhaust);
            c.unplayable = EditorGUILayout.Toggle("낼 수 없음", c.unplayable);

            using (new EditorGUILayout.HorizontalScope())
            {
                c.family = EditorGUILayout.TextField("계열", c.family ?? "");
                if (families.Count > 0)
                {
                    int pick = EditorGUILayout.Popup(0, new[] { "고르기…" }.Concat(families).ToArray(), GUILayout.Width(90));
                    if (pick > 0) { c.family = families[pick - 1]; GUI.FocusControl(null); }
                }
            }
            c.description = EditorGUILayout.TextField(new GUIContent("설명", "비우면 효과로 자동 설명"), c.description ?? "");

            EditorGUILayout.Space(4);
            EditorGUILayout.LabelField("구성", EditorStyles.boldLabel);
            newReward = EditorGUILayout.Toggle("보상 풀", newReward);
            newStarter = Mathf.Max(0, EditorGUILayout.IntField("시작 덱 장수", newStarter));
            newExtra = EditorGUILayout.Toggle("이벤트 카드", newExtra);

            EditorGUILayout.Space(4);
            newMakeUpgrade = EditorGUILayout.ToggleLeft("강화형도 만들기 (수치만 따로, 나머지는 기본형을 따른다)", newMakeUpgrade, EditorStyles.boldLabel);
            SyncUpgrade();
            if (newMakeUpgrade)
            {
                using (new EditorGUI.DisabledScope(true))
                    EditorGUILayout.TextField("id / 이름", $"{newUp.id} / {newUp.displayName}");
                NumberFields(newUp);
                if (GUILayout.Button("기본형 수치를 강화형에 복사")) CopyNumbers(newCard, newUp);
            }
        }

        void NumberFields(CardDataSO c)
        {
            c.cost = EditorGUILayout.IntField("비용", c.cost);
            c.hanDamage = EditorGUILayout.IntField("한 피해", c.hanDamage);
            c.ward = EditorGUILayout.IntField("방어", c.ward);
            c.gainPower = EditorGUILayout.IntField("신력", c.gainPower);
            c.draw = EditorGUILayout.IntField("뽑기", c.draw);
            c.abilities = EditorGUILayout.TextField("효과", c.abilities ?? "");
            if (!string.IsNullOrWhiteSpace(c.abilities))
            {
                string d = DescribeAbilities(c.abilities, out bool ok);
                EditorGUILayout.HelpBox(d, ok ? MessageType.None : MessageType.Error);
            }
        }

        void DrawNewPreview()
        {
            // 칸이 바뀌었을 때만 다시 그린다
            string key = string.Join("|", Csv.Line(NewRow(newCard, false)), newMakeUpgrade ? Csv.Line(NewRow(newUp, true)) : "", rewardSize, lightBg);
            if (key != newPreviewKey && Event.current.type == EventType.Layout)
            {
                newPreviewKey = key;
                if (newRenderer == null) newRenderer = new CardPreviewRenderer();
                newTex = newRenderer.Render(SafeDef(newCard), null, CardSize, Background, out newFit);
                newUpTex = null;
                newUpFit = null;
                if (newMakeUpgrade)
                {
                    if (newUpRenderer == null) newUpRenderer = new CardPreviewRenderer();
                    newUpTex = newUpRenderer.Render(SafeDef(newUp), null, CardSize, Background, out newUpFit);
                }
            }
            var size = CardSize + Vector2.one * CardPreviewRenderer.Margin * 2f;
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label("크기", GUILayout.Width(30));
                rewardSize = GUILayout.Toolbar(rewardSize ? 1 : 0, new[] { "손패", "보상" }, GUILayout.Width(110)) == 1;
                GUILayout.Label("배경", GUILayout.Width(30));
                lightBg = GUILayout.Toolbar(lightBg ? 1 : 0, new[] { "어둠", "밝음" }, GUILayout.Width(110)) == 1;
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                DrawPreview(newTex, size, "기본형");
                if (newMakeUpgrade) DrawPreview(newUpTex, size, "강화형");
            }
            if (newFit != null) EditorGUILayout.HelpBox("기본형: " + newFit, MessageType.Warning);
            if (newUpFit != null) EditorGUILayout.HelpBox("강화형: " + newUpFit, MessageType.Warning);
        }

        /// <summary>효과 글이 틀려도 미리보기는 그린다 (효과 없이)</summary>
        static CardDef SafeDef(CardDataSO c)
        {
            string effects = c.abilities;
            try { AbilityText.Parse(effects); }
            catch (FormatException) { c.abilities = ""; }
            var def = c.ToDef();
            c.abilities = effects;
            def.Upgraded = null;
            return def;
        }

        List<string> NewRow(CardDataSO c, bool isUpgrade)
        {
            return isUpgrade
                ? DataSheets.CardRow(c, "", 0, false, false)
                : DataSheets.CardRow(c, newMakeUpgrade ? newUp.id : "", newStarter, newReward, newExtra);
        }

        List<string> Problems()
        {
            var list = new List<string>();
            var ids = new HashSet<string>(cards.Select(x => x.id));
            if (string.IsNullOrWhiteSpace(newCard.id)) list.Add("id가 비었어요.");
            else
            {
                if (newCard.id.IndexOfAny(new[] { ' ', ',', '\t', '"' }) >= 0) list.Add("id에 빈칸·쉼표·따옴표를 쓸 수 없어요.");
                if (ids.Contains(newCard.id)) list.Add($"id '{newCard.id}'는 이미 있어요.");
                if (newMakeUpgrade && ids.Contains(newUp.id)) list.Add($"강화형 id '{newUp.id}'는 이미 있어요.");
            }
            if (string.IsNullOrWhiteSpace(newCard.displayName)) list.Add("이름이 비었어요.");
            DescribeAbilities(newCard.abilities ?? "", out bool ok);
            if (!ok) list.Add("기본형 효과 글이 틀렸어요.");
            if (newMakeUpgrade)
            {
                DescribeAbilities(newUp.abilities ?? "", out ok);
                if (!ok) list.Add("강화형 효과 글이 틀렸어요.");
            }
            if (newCard.cost < 0) list.Add("비용이 음수예요.");
            return list;
        }

        void DrawNewOutput()
        {
            EditorGUILayout.LabelField("결과", EditorStyles.boldLabel);
            var problems = Problems();
            foreach (var p in problems) EditorGUILayout.HelpBox(p, MessageType.Error);

            var rows = new List<List<string>> { NewRow(newCard, false) };
            if (newMakeUpgrade) rows.Add(NewRow(newUp, true));
            string csv = string.Join("\n", rows.Select(r => Csv.Line(r)));
            string tsv = string.Join("\n", rows.Select(r => Csv.TsvLine(r)));

            EditorGUILayout.LabelField("cards.csv 줄", EditorStyles.miniBoldLabel);
            EditorGUILayout.SelectableLabel(csv, EditorStyles.textArea, GUILayout.Height(18 * rows.Count + 6));
            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUI.DisabledScope(problems.Count > 0))
                {
                    if (GUILayout.Button("CSV 줄 복사")) Copy(csv, "CSV 줄을 복사했어요");
                    if (GUILayout.Button(new GUIContent("구글 시트 줄 복사", "탭으로 나눈 줄: 시트에 붙이면 칸마다 들어간다"))) Copy(tsv, "구글 시트 줄을 복사했어요");
                }
                if (GUILayout.Button("머리글 복사", GUILayout.Width(90))) Copy(Csv.Line(DataSheets.CardHeaders()), "머리글을 복사했어요");
            }
            EditorGUILayout.HelpBox("파일에는 쓰지 않아요. 시트(cards.csv 또는 구글 시트)에 붙인 뒤 가져오기를 하세요.", MessageType.Info);
        }
    }
}
#endif
