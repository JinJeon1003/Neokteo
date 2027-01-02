using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Neokteo.Core;

namespace Neokteo.Game.UI
{
    /// <summary>RunView: 전투 화면 (무대, 넋, 달래, 꼬리표 줄)</summary>
    public sealed partial class RunView
    {
        void BuildCombat()
        {
            var e = run.Combat;
            if (e == null) return;

            var v = Instantiate(UiLibrarySO.Instance.combat, screen, false);
            v.turn.text = $"턴 {e.Turn}";

            // 무대: 왼쪽에 달래, 오른쪽에 넋이 마주 선다.
            BindPlayer(v, e);

            BuildEnemies(v, e);
            BindLethalWarning(v, e);

            BuildSpeech(v);

            // 신력·더미
            v.power.text = $"{e.Player.Power}/{e.PowerPerTurn}";
            v.drawPile.text = $"뽑을 카드 {e.Deck.DrawCount}";
            v.discardPile.text = $"버린 카드 {e.Deck.DiscardCount} · 소멸 {e.Deck.ExhaustCount}";

            v.endTurn.OnClick(() => Do(run.EndTurn));
            BuildHand(e, v.hand);
        }

        // ================================================================ 대사

        // 연출 시간 (밸런스 수치 아님)
        const float SpeechHold = 2.5f;       // 한 줄짜리 대사가 또렷하게 보이는 시간
        const float SpeechHoldLine = 1f;     // 한 줄 늘 때마다 더 보이는 시간
        const float SpeechFade = 0.6f;       // 서서히 사라지는 시간
        float speechShownAt = -1f;           // 지금 대사가 처음 보인 시각 (음수면 아직). 다시 그려도 이어서 사라지게 한다

        const int SpeechMaxLines = 3;        // 한 넋의 대사가 길 때 마지막 몇 줄까지 보일지

        /// <summary>
        /// 이번 입력에서 나온 대사 중 화면에 띄울 것을 speech에 넣는다. 여럿이 한꺼번에 말해도 한 넋의 대사만 띄운다.
        /// 조우 때는 층마다 돌아가며 한 넋, 그 밖에는 마지막에 말한 넋 (보통 가장 나중 일인 퇴장 대사가 남는다).
        /// </summary>
        void PickSpeech(bool encounter)
        {
            var lines = newSpeech;
            var spoken = combatEvents.FindAll(e => e.Type == CombatEventType.Speech && e.Line.HasSpeaker);
            if (spoken.Count > 0)
            {
                var speakers = new List<int>();   // 말한 넋 (말한 순서)
                foreach (var e in spoken)
                    if (!speakers.Contains(e.EnemyIndex)) speakers.Add(e.EnemyIndex);
                int who = encounter ? speakers[run.Floor % speakers.Count] : spoken[spoken.Count - 1].EnemyIndex;
                lines = newSpeech.GetRange(0, Mathf.Max(0, newSpeech.Count - spoken.Count));   // 넋보다 먼저 나온 이벤트의 대사 (달래와 아이 등)는 남긴다
                lines.AddRange(spoken.FindAll(e => e.EnemyIndex == who).ConvertAll(e => e.Line.ToString()));
            }
            for (int i = Mathf.Max(0, lines.Count - SpeechMaxLines); i < lines.Count; i++) speech.Add(lines[i]);
        }

        void BuildSpeech(CombatView v)
        {
            float hold = SpeechHold + SpeechHoldLine * (speech.Count - 1);
            if (speech.Count > 0 && speechShownAt < 0f) speechShownAt = Time.time;
            bool visible = speech.Count > 0 && Time.time < speechShownAt + hold + SpeechFade;
            v.speech.gameObject.SetActive(visible);
            if (!visible) return;

            v.speech.Bind(string.Join("\n", speech));
            v.speech.Rect.sizeDelta = new Vector2(v.speech.Rect.sizeDelta.x, 30 + speech.Count * 36);
            var back = v.speech.GetComponent<Image>();
            back.pixelsPerUnitMultiplier = back.sprite.rect.height / v.speech.Rect.sizeDelta.y;   // 줄 수가 늘어도 띠의 나뭇가지 그림이 위아래로 늘어지지 않게
            StartCoroutine(SpeechFadeRoutine(v.speechGroup, speechShownAt + hold));
        }

        /// <summary>fadeAt이 되면 대사를 서서히 지운다. 다시 그려 말풍선이 바뀌면 멈춘다 (새 말풍선이 이어받는다).</summary>
        IEnumerator SpeechFadeRoutine(CanvasGroup group, float fadeAt)
        {
            while (group != null && Time.time < fadeAt + SpeechFade)
            {
                group.alpha = Mathf.Clamp01(1f - (Time.time - fadeAt) / SpeechFade);
                yield return null;
            }
            if (group != null) group.gameObject.SetActive(false);
        }

        // ================================================================ 넋

        EnemySlotView[] enemySlots = new EnemySlotView[0];   // 넋마다의 자리 (EnemyUnit.Index 순서, 떠난 넋은 null). 연출이 여기를 가리킨다
        readonly HashSet<int> leavingEnemies = new HashSet<int>();   // 이번 입력에서 떠난 넋 (한 번 더 그려 두고 연출에서 사라지게 한다)
        EnemyUnit pinnedTarget;   // 플레이어가 고른 넋. 떠났거나 지난 전투의 넋이면 무시한다

        /// <summary>카드가 향할 넋: 고른 넋, 없으면 엔진의 기본 대상(남은 넋 중 가장 왼쪽)</summary>
        EnemyUnit CardTarget(CombatEngine e) => e.CanTarget(pinnedTarget) ? pinnedTarget : e.Target;

        /// <summary>이벤트의 EnemyIndex가 가리키는 자리. 넋과 상관없는 일이거나 이미 떠났으면 null.</summary>
        EnemySlotView SlotAt(int enemyIndex) => enemyIndex >= 0 && enemyIndex < enemySlots.Length ? enemySlots[enemyIndex] : null;

        void BuildEnemies(CombatView v, CombatEngine e)
        {
            int count = e.Enemies.Count;
            bool group = count > 1;
            var prefab = group ? UiLibrarySO.Instance.enemySlotCompact : UiLibrarySO.Instance.enemySlot;
            enemySlots = new EnemySlotView[count];
            v.appease.gameObject.SetActive(false);   // 막을 수 있는 넋이 있으면 BindAppease가 켠다

            foreach (var unit in e.Enemies)
            {
                if (unit.Down && !leavingEnemies.Contains(unit.Index)) continue;
                var s = Instantiate(prefab, v.EnemySpot(count, unit.Index), false);
                enemySlots[unit.Index] = s;
                BindEnemy(v, s, e, unit);
                s.hit.raycastTarget = group && !unit.Down;
                if (s.hit.raycastTarget) UiKit.MakeClickable(s.hit, () => { pinnedTarget = unit; MarkTarget(e); });
            }
            leavingEnemies.Clear();
            MarkTarget(e);

            if (!group) return;
            PlaceAt(v.lethalWarning.rectTransform, v.lethalGroupSpot);
            PlaceAt(v.speech.Rect, v.speechGroupSpot);
        }

        /// <summary>카드가 향할 넋에 표시를 붙인다 (넋이 하나면 표시하지 않는다)</summary>
        void MarkTarget(CombatEngine e)
        {
            var target = CardTarget(e);
            for (int i = 0; i < enemySlots.Length; i++)
                if (enemySlots[i] != null) enemySlots[i].targetMark.SetActive(e.Enemies.Count > 1 && i == target.Index && !target.Down);
        }

        static void PlaceAt(RectTransform rt, RectTransform spot)
        {
            rt.anchorMin = spot.anchorMin;
            rt.anchorMax = spot.anchorMax;
            rt.pivot = spot.pivot;
            rt.anchoredPosition = spot.anchoredPosition;
            rt.sizeDelta = spot.sizeDelta;
        }

        void BindEnemy(CombatView v, EnemySlotView s, CombatEngine e, EnemyUnit unit)
        {
            var def = unit.Def;
            s.enemyName.text = def.Name;
            // 그림이 있으면 자세별 그림, 없으면 모습 프리팹 (EnemyDataSO의 art / artAttack / artCast / artHit / lookPrefab)
            s.Figure = EnemyFigure.Create(s.enemy, ArtFor(def), LookFor(def), Pal.Emotion(unit.Emotion), def.Id);
            s.Figure.transform.localScale = new Vector3(s.figureScale, s.figureScale, 1f);

            s.emotion.Bind(unit.Emotion);   // 지금 감정
            s.emotion.transform.SetAsLastSibling();
            AttachTooltip((RectTransform)s.emotion.transform, "감정: " + DebugText.EmotionName(unit.Emotion) + $"\n맞는 감정의 카드는 한을 {e.Rules.MatchMultiplier:0.##}배 푼다.", false);

            s.han.Set((float)unit.Han / Mathf.Max(1, def.MaxHan), $"한 {unit.Han} / {def.MaxHan}");
            BindAgitation(s, e, unit);

            bool group = e.Enemies.Count > 1;   // 여럿이면 자리가 좁아 꼬리표 글을 줄인다
            AddChip(s.chip, (group ? "" : "감정: ") + DebugText.EmotionName(unit.Emotion), Pal.Emotion(unit.Emotion));
            if (unit.Ward > 0) AddChip(s.chip, $"{(group ? "" : "넋의 ")}방어 {unit.Ward}", Pal.Ward);
            if (unit.ExposedTurnsLeft > 0) AddChip(s.chip, $"약점 노출 {unit.ExposedTurnsLeft}턴", Pal.Exposed);
            if (unit.StaggeredTurnsLeft > 0) AddChip(s.chip, $"탈진 {unit.StaggeredTurnsLeft}턴", Pal.Staggered);
            AddStatusChips(s.chip, unit, group ? 1 : 3);
            FitChips(s.chip, ((RectTransform)s.transform).rect.width, group);

            s.stack.gameObject.SetActive(def.Stack != null);
            if (def.Stack != null)
            {
                var st = def.Stack;
                string stText = $"{st.Name} {unit.Stacks}" + (st.Threshold > 0 ? $" / {st.Threshold}" : "");
                if (st.DamagePerStack > 0) stText += $"  (호소 +{unit.Stacks * st.DamagePerStack})";
                s.stack.text = stText;
            }

            if (def.Summon != null)
                foreach (int han in unit.Minions) UiKit.Clone(s.minion).Bind($"{def.Summon.MinionName}\n한 {han}");

            s.intent.gameObject.SetActive(!unit.Down);
            if (!unit.Down) BindIntent(s, e, unit);
            BindAppease(s.appease != null ? s.appease : v.appease, e, unit);
        }

        /// <summary>이 넋의 호소를 막는 공양 버튼 (막을 수 있을 때만 보인다)</summary>
        void BindAppease(UiButton button, CombatEngine e, EnemyUnit unit)
        {
            bool can = e.CanAppease(unit);
            button.gameObject.SetActive(can);
            if (!can) return;
            button.Label.text = $"공양: 정신력 -{e.AppeaseCost(unit)}로 막기";
            button.OnClick(() => Do(() => run.Appease(unit)));
        }

        /// <summary>넋의 다음 행동 예고</summary>
        void BindIntent(EnemySlotView s, CombatEngine e, EnemyUnit unit)
        {
            var intent = unit.CurrentIntent;
            bool staggered = unit.StaggeredTurnsLeft > 0;
            bool enragedAttack = unit.Enraged && intent.IsAttack && !staggered;
            s.intent.color = staggered ? Pal.Staggered : enragedAttack ? Pal.Agitation : UiText.IntentColor(intent);
            s.intentTitle.text = staggered ? "탈진: 쉰다" : UiText.IntentTitle(intent, e.EnemyAttackDamage(unit), enragedAttack);
            if (!staggered) ShowIntentModules(s, intent, e.Enemies.Count > 1);
            if (!staggered && !string.IsNullOrEmpty(intent.Name)) s.intentHead.text = intent.Name;

            string tip = staggered
                ? $"넋이 탈진했다. 이번 차례에는 아무것도 하지 않고, 한을 {e.Rules.StaggerDamageMultiplier:0.##}배로 받는다."
                : DebugText.IntentText(intent, e.AppeaseCost(unit));
            if (staggered) { }   // 탈진 설명만
            else if (unit.Enraged)
                tip += $"\n\n폭주: 다음 호소 피해 x{e.Rules.EnrageMultiplier:0.##}. 호소를 하고 나면 격앙이 0으로 가라앉는다.";
            else if (e.Rules.EnrageAt > 0)
                tip += $"\n\n격앙이 {e.Rules.EnrageAt}에 닿으면 넋이 폭주한다 (지금 {unit.Agitation}).";
            AttachTooltip(s.intent.rectTransform, tip, false);
        }

        /// <summary>행동에 이어지는 버프·디버프를 예고에 붙인다. 넋이 하나면 한 줄씩 적고 상자를 위로 늘린다. 여럿이면 낱말만 붙인다 (자세한 것은 툴팁).</summary>
        static void ShowIntentModules(EnemySlotView s, EnemyCardDef intent, bool group)
        {
            int lines = intent.Statuses.Length;
            if (lines == 0) return;
            if (group)
            {
                string tag = UiText.IntentModuleTag(intent);
                s.intentTitle.text = intent.OnlyStatuses ? tag : $"{s.intentTitle.text} + {tag}";
                return;
            }
            const float LineHeight = 24f;   // 16 크기 글 한 줄. 첫 줄은 원래 상자에 들어간다
            s.intentTitle.text += $"\n<size=16>{UiText.IntentModules(intent)}</size>";
            float extra = (lines - 1) * LineHeight;
            var box = s.intent.rectTransform;
            box.sizeDelta += new Vector2(0f, extra);
            box.anchoredPosition += new Vector2(0f, extra);
            s.intentTitle.rectTransform.sizeDelta += new Vector2(0f, extra);
        }

        /// <summary>이대로 턴을 끝내면 쓰러진다: 예고가 떨리고 경고가 맥박 친다 (방어를 쌓거나 공양하면 사라진다). 피해는 모든 넋을 합친 값이다.</summary>
        void BindLethalWarning(CombatView v, CombatEngine e)
        {
            int incoming = e.IncomingSanityLoss();
            bool lethal = incoming > 0 && incoming >= e.Player.Sanity;
            v.lethalWarning.gameObject.SetActive(lethal);
            if (!lethal) return;

            foreach (var unit in e.Enemies)
            {
                var s = SlotAt(unit.Index);
                if (s == null || unit.Down) continue;
                bool attacks = unit.CurrentIntent.IsAttack && unit.StaggeredTurnsLeft == 0;
                if (e.Enemies.Count > 1 && !attacks) continue;   // 여럿이면 공격할 넋의 예고만 떨린다
                var tremble = Sway.Add(s.intent.rectTransform, 2.2f, 21f);
                tremble.ScaleAmp = 0.03f;
                tremble.ScaleSpeed = 9f;
                var outline = s.intent.gameObject.AddComponent<Outline>();
                outline.effectColor = Pal.Danger;
                outline.effectDistance = new Vector2(3f, -3f);
            }

            v.lethalWarning.text = $"막지 못하면 쓰러진다\n정신력 -{incoming}";
            var pulse = Sway.Add(v.lethalWarning.rectTransform, 0f, 1f);
            pulse.ScaleAmp = 0.06f;
            pulse.ScaleSpeed = 7f;
        }

        /// <summary>주인공: 왼쪽에 선 모습, 정신력, 방어·빚</summary>
        void BindPlayer(CombatView v, CombatEngine e)
        {
            v.playerName.text = run.Character.Name;
            playerRt = v.player;
            v.shield.SetActive(e.Player.Ward > 0);   // 방어가 있으면 푸른 막이 감싼다

            // 달래 모습과 곁을 지키는 푸른 불 (엄마의 혼). 그림이 없으면 임시 실루엣.
            dallae = DallaeFigure.Create(playerRt, CharacterArt(run.Character.Id), CharacterFigure(run.Character.Id));

            v.sanity.Set((float)e.Player.Sanity / Mathf.Max(1, e.Player.MaxSanity), $"정신력 {e.Player.Sanity} / {e.Player.MaxSanity}");
            sanityRt = (RectTransform)v.sanity.transform;

            if (e.Player.Ward > 0) AddChip(v.playerChip, $"방어 {e.Player.Ward}", Pal.Ward);
            if (e.DebtGained > 0) AddChip(v.playerChip, $"빚 {e.DebtGained}", Pal.Debt);
            if (e.Player.Resonance > 0) AddChip(v.playerChip, $"공명 {e.Player.Resonance}", Pal.Resonance);
            AddStatusChips(v.playerChip, e.Player, 3);
            FitChips(v.playerChip, PlayerChipsWidth, false);

            BindTalismans(v, e);
        }

        readonly List<RectTransform> talismanRts = new List<RectTransform>();   // 놓인 지속 부적 (연출에서 번쩍인다)

        /// <summary>달래 아래에 놓인 지속 부적 칸 (TalismanMax개). 빈 칸은 옅은 판만.</summary>
        void BindTalismans(CombatView v, CombatEngine e)
        {
            talismanRts.Clear();
            int max = e.Rules.TalismanMax;
            var talismans = e.Player.Talismans;
            if (max <= 0 || (talismans.Count == 0 && !HasTalismanCards(e))) return;

            for (int i = 0; i < max; i++)
            {
                if (i >= talismans.Count)
                {
                    UiKit.Clone(v.talismanSlot.transform);
                    continue;
                }
                var t = talismans[i];
                string body = TalismanText(t);
                var chip = UiKit.Clone(v.talisman);
                chip.Bind($"<b>{t.TalismanName}</b>\n<size=16>{body}</size>");
                AttachTooltip(chip.Rect, $"지속 부적: {t.TalismanName}\n{body}\n\n부적은 {max}개까지 놓인다. 넘치면 턴 수가 있는 부적부터, 없으면 가장 오래된 부적이 사라진다.", false);
                talismanRts.Add(chip.Rect);
            }
        }

        static bool HasTalismanCards(CombatEngine e)
        {
            foreach (var c in e.Deck.Hand)
                if (Array.Exists(c.Abilities, x => x.PlacesTalisman)) return true;
            return false;
        }

        static string TalismanText(StatusEffect t)
        {
            string body = t.Kind == StatusKind.TurnHan ? $"턴마다 한 {t.Amount}"   // 칸이 좁아 "풀기"를 뺀다
                        : StatusModuleText.DescribeTalisman(t.Kind, t.Amount, 0);
            return t.TurnsLeft > 0 ? $"{body} · {t.TurnsLeft}턴" : body;
        }

        /// <summary>
        /// 넋의 한 막대 오른쪽에 격앙 눈금을 늘 보여 준다. 폭주 기준(EnrageAt)만큼 칸이 있고 격앙만큼 찬다.
        /// 다 차면 붉게 바뀌어 맥박 친다 (폭주). 폭주가 꺼져 있으면 숫자만.
        /// </summary>
        void BindAgitation(EnemySlotView s, CombatEngine e, EnemyUnit unit)
        {
            int enrageAt = e.Rules.EnrageAt;
            bool enraged = unit.Enraged;
            Color on = enraged ? Pal.Danger : Pal.Agitation;

            s.agitationLabel.text = enraged ? "폭주" : "격앙";
            s.agitationLabel.color = on;
            int pips = enrageAt <= 6 ? enrageAt : 0;   // 칸이 너무 많으면 칸 없이 숫자로
            for (int i = 0; i < pips; i++)
                UiKit.Clone(s.agitationPip).color = i < unit.Agitation ? on : Pal.A(Pal.Agitation, 0.22f);
            s.agitationNumber.gameObject.SetActive(pips <= 0);
            s.agitationNumber.text = enrageAt > 0 ? $"{unit.Agitation}/{enrageAt}" : unit.Agitation.ToString();
            s.agitationNumber.color = on;

            if (enraged)
            {
                var pulse = Sway.Add(s.agitation, 0f, 1f);
                pulse.ScaleAmp = 0.08f;
                pulse.ScaleSpeed = 7f;
            }

            string tip = $"격앙 {unit.Agitation}: 감정이 어긋난 카드를 내면 오른다. 1당 호소 피해 +{e.Rules.AgitationAttackBonus}.";
            if (enrageAt > 0)
                tip += enraged
                    ? $"\n폭주 중: 다음 호소 피해 x{e.Rules.EnrageMultiplier:0.##}. 호소 뒤 격앙 0."
                    : $"\n{enrageAt}에 닿으면 폭주한다 (다음 호소 피해 x{e.Rules.EnrageMultiplier:0.##}).";
            AttachTooltip(s.agitation, tip, true);
        }

        /// <summary>상태 꼬리표를 줄에 하나 더한다 (가운데 정렬은 줄의 LayoutGroup).</summary>
        static UiChip AddChip(UiChip template, string text, Color color)
        {
            var chip = UiKit.Clone(template);
            chip.Bind(text, color, text.Length * 20f + 36f);
            return chip;
        }

        /// <summary>
        /// 붙어 있는 버프·디버프 꼬리표 (지속 부적은 BindTalismans가 따로 보여 준다): 종류마다 하나로 합쳐 보이고, 하나씩의 남은 턴은 툴팁에 적는다.
        /// 종류가 max보다 많으면 자리가 모자라니 "버프 n"·"디버프 n" 둘로 묶는다.
        /// </summary>
        void AddStatusChips(UiChip template, CombatUnit unit, int max)
        {
            var kinds = new List<StatusKind>();
            foreach (var s in unit.Statuses)
                if (!s.IsTalisman && !kinds.Contains(s.Kind) && unit.StatusSum(s.Kind, talismans: false) != 0) kinds.Add(s.Kind);

            if (kinds.Count <= max)
            {
                foreach (var kind in kinds)
                {
                    int count = 0, turns = 0;
                    foreach (var s in unit.Statuses)
                        if (s.Kind == kind && !s.IsTalisman) { count++; turns = s.TurnsLeft; }
                    int sum = unit.StatusSum(kind, talismans: false);
                    AddStatusChip(template, StatusModuleText.Describe(kind, sum, count == 1 ? turns : 0),
                                  StatusModuleText.IsBuff(kind, sum), UiText.StatusTip(unit, kind));
                }
                return;
            }

            foreach (bool buff in new[] { true, false })
            {
                var same = kinds.FindAll(k => StatusModuleText.IsBuff(k, unit.StatusSum(k, talismans: false)) == buff);
                if (same.Count == 0) continue;
                AddStatusChip(template, $"{(buff ? "버프" : "디버프")} {same.Count}", buff,
                              string.Join("\n\n", same.ConvertAll(k => UiText.StatusTip(unit, k))));
            }
        }

        void AddStatusChip(UiChip template, string text, bool buff, string tip)
        {
            var chip = AddChip(template, text, buff ? Pal.Buff : Pal.Debuff);
            TightenChip(chip);
            AttachTooltip(chip.Rect, tip, false);
        }

        const float ChipPadding = 42f;   // 글 양옆 여백의 합 (꼬리표 그림의 뾰족한 양끝에 글이 닿지 않게)

        /// <summary>꼬리표 폭을 글에 맞춰 좁힌다</summary>
        static void TightenChip(UiChip chip)
        {
            chip.Rect.sizeDelta = new Vector2(chip.Label.preferredWidth + ChipPadding, chip.Rect.sizeDelta.y);
        }

        const float PlayerChipsWidth = 820f;   // 주인공 꼬리표 줄의 최대 폭 (정신력 막대 왼쪽 끝에서 넋 자리 앞까지)

        /// <summary>꼬리표 줄이 maxWidth를 넘으면 줄 전체를 줄여 옆 넋의 꼬리표와 겹치지 않게 한다. tighten이면 먼저 하나하나를 글에 맞춰 좁힌다.</summary>
        static void FitChips(UiChip template, float maxWidth, bool tighten)
        {
            var row = template.transform.parent;
            float width = 0f;
            int count = 0;
            foreach (Transform child in row)
            {
                if (!child.gameObject.activeSelf) continue;
                if (tighten) TightenChip(child.GetComponent<UiChip>());
                width += ((RectTransform)child).sizeDelta.x;
                count++;
            }
            width += Mathf.Max(0, count - 1) * row.GetComponent<HorizontalLayoutGroup>().spacing;
            row.localScale = Vector3.one * (width > maxWidth ? maxWidth / width : 1f);
        }
    }
}
