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

            // 대사 말풍선
            v.speech.gameObject.SetActive(speech.Count > 0);
            v.speech.Bind(string.Join("\n", speech));
            v.speech.Rect.sizeDelta = new Vector2(v.speech.Rect.sizeDelta.x, 30 + speech.Count * 36);

            // 신력·더미
            v.power.text = $"{e.Power}/{e.PowerPerTurn}";
            v.drawPile.text = $"뽑을 카드 {e.Deck.DrawCount}";
            v.discardPile.text = $"버린 카드 {e.Deck.DiscardCount} · 소멸 {e.Deck.ExhaustCount}";

            v.endTurn.OnClick(() => Do(run.EndTurn));
            BuildHand(e, v.hand);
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
            v.payBlock.gameObject.SetActive(false);   // 막을 수 있는 넋이 있으면 BindPayBlock이 켠다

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

            s.emotion.Bind(unit.Emotion);   // 지금 감정
            s.emotion.transform.SetAsLastSibling();
            AttachTooltip((RectTransform)s.emotion.transform, "감정: " + DebugText.EmotionName(unit.Emotion) + $"\n맞는 감정의 카드는 한을 {e.Rules.MatchMultiplier:0.##}배 푼다.", false);

            s.han.Set((float)unit.Han / Mathf.Max(1, def.MaxHan), $"한 {unit.Han} / {def.MaxHan}");
            BindAgitation(s, e, unit);

            AddChip(s.chip, "감정: " + DebugText.EmotionName(unit.Emotion), Pal.Emotion(unit.Emotion));
            if (unit.Ward > 0) AddChip(s.chip, $"넋의 방어 {unit.Ward}", Pal.Ward);
            if (unit.ExposedTurnsLeft > 0) AddChip(s.chip, $"약점 노출 {unit.ExposedTurnsLeft}턴", Pal.Exposed);
            if (unit.ExhaustedTurnsLeft > 0) AddChip(s.chip, $"탈진 {unit.ExhaustedTurnsLeft}턴", Pal.Exhausted);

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
            BindPayBlock(s.payBlock != null ? s.payBlock : v.payBlock, e, unit);
        }

        /// <summary>이 넋의 호소를 막는 공양 버튼 (막을 수 있을 때만 보인다)</summary>
        void BindPayBlock(UiButton button, CombatEngine e, EnemyUnit unit)
        {
            bool can = e.CanBlock(unit);
            button.gameObject.SetActive(can);
            if (!can) return;
            button.Label.text = $"공양: 정신력 -{e.BlockCost(unit)}로 막기";
            button.OnClick(() => Do(() => run.PayBlock(unit)));
        }

        /// <summary>넋의 다음 행동 예고</summary>
        void BindIntent(EnemySlotView s, CombatEngine e, EnemyUnit unit)
        {
            var intent = unit.CurrentIntent;
            bool exhausted = unit.ExhaustedTurnsLeft > 0;
            bool enragedWail = unit.Enraged && intent.Type == IntentType.Wail && !exhausted;
            s.intent.color = exhausted ? Pal.Exhausted : enragedWail ? Pal.Agitation : UiText.IntentColor(intent);
            s.intentTitle.text = exhausted ? "탈진: 쉰다" : UiText.IntentTitle(intent, e.WailDamage(unit), enragedWail);

            string tip = exhausted
                ? $"넋이 탈진했다. 이번 차례에는 아무것도 하지 않고, 한을 {e.Rules.ExhaustDamageMultiplier:0.##}배로 받는다."
                : DebugText.IntentText(intent, e.BlockCost(unit));
            if (exhausted) { }   // 탈진 설명만
            else if (unit.Enraged)
                tip += $"\n\n폭주: 다음 호소 피해 x{e.Rules.AgitationBurstMultiplier:0.##}. 호소를 하고 나면 격앙이 0으로 가라앉는다.";
            else if (e.Rules.AgitationBurstAt > 0)
                tip += $"\n\n격앙이 {e.Rules.AgitationBurstAt}에 닿으면 넋이 폭주한다 (지금 {unit.Agitation}).";
            AttachTooltip(s.intent.rectTransform, tip, false);
        }

        /// <summary>이대로 턴을 끝내면 쓰러진다: 예고가 떨리고 경고가 맥박 친다 (방어를 쌓거나 공양하면 사라진다). 피해는 모든 넋을 합친 값이다.</summary>
        void BindLethalWarning(CombatView v, CombatEngine e)
        {
            int incoming = e.IncomingSanityLoss();
            bool lethal = incoming > 0 && incoming >= e.Sanity;
            v.lethalWarning.gameObject.SetActive(lethal);
            if (!lethal) return;

            foreach (var unit in e.Enemies)
            {
                var s = SlotAt(unit.Index);
                if (s == null || unit.Down) continue;
                bool attacks = unit.CurrentIntent.Type == IntentType.Wail && unit.ExhaustedTurnsLeft == 0;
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
            v.shield.SetActive(e.Ward > 0);   // 방어가 있으면 푸른 막이 감싼다

            // 달래 모습과 곁을 지키는 푸른 불 (엄마의 혼). 그림이 없으면 임시 실루엣.
            dallae = DallaeFigure.Create(playerRt, CharacterArt(run.Character.Id), CharacterFigure(run.Character.Id));

            v.sanity.Set((float)e.Sanity / Mathf.Max(1, e.MaxSanity), $"정신력 {e.Sanity} / {e.MaxSanity}");
            sanityRt = (RectTransform)v.sanity.transform;

            if (e.Ward > 0) AddChip(v.playerChip, $"방어 {e.Ward}", Pal.Ward);
            if (e.DebtGained > 0) AddChip(v.playerChip, $"빚 {e.DebtGained}", Pal.Debt);
            if (e.Resonance > 0) AddChip(v.playerChip, $"공명 {e.Resonance}", Pal.Resonance);

            BindTalismans(v, e);
        }

        readonly List<RectTransform> talismanRts = new List<RectTransform>();   // 놓인 지속 부적 (연출에서 번쩍인다)

        /// <summary>달래 아래에 놓인 지속 부적 칸 (TalismanMax개). 빈 칸은 옅은 판만.</summary>
        void BindTalismans(CombatView v, CombatEngine e)
        {
            talismanRts.Clear();
            int max = e.Rules.TalismanMax;
            if (max <= 0 || (e.Talismans.Count == 0 && !HasTalismanCards(e))) return;

            for (int i = 0; i < max; i++)
            {
                if (i >= e.Talismans.Count)
                {
                    UiKit.Clone(v.talismanSlot.transform);
                    continue;
                }
                var t = e.Talismans[i];
                string body = TalismanText(t);
                var chip = UiKit.Clone(v.talisman);
                chip.Bind($"<b>{t.Name}</b>\n<size=16>{body}</size>");
                AttachTooltip(chip.Rect, $"지속 부적: {t.Name}\n{body}\n\n부적은 {max}개까지 놓인다. 넘치면 가장 오래된 부적이 사라진다.", false);
                talismanRts.Add(chip.Rect);
            }
        }

        static bool HasTalismanCards(CombatEngine e)
        {
            foreach (var c in e.Deck.Hand)
                if (c.Effects != null && Array.Exists(c.Effects, x => x.Kind == CardEffectKind.Talisman)) return true;
            return false;
        }

        static string TalismanText(ActiveTalisman t)
        {
            string body = t.Kind == TalismanKind.TurnWard ? $"턴마다 방어 {t.Amount}"
                        : t.Kind == TalismanKind.WailReduce ? $"호소 -{t.Amount}" : $"턴마다 한 {t.Amount}";
            return t.TurnsLeft > 0 ? $"{body} · {t.TurnsLeft}턴" : body;
        }

        /// <summary>
        /// 넋의 한 막대 오른쪽에 격앙 눈금을 늘 보여 준다. 폭주 기준(AgitationBurstAt)만큼 칸이 있고 격앙만큼 찬다.
        /// 다 차면 붉게 바뀌어 맥박 친다 (폭주). 폭주가 꺼져 있으면 숫자만.
        /// </summary>
        void BindAgitation(EnemySlotView s, CombatEngine e, EnemyUnit unit)
        {
            int burstAt = e.Rules.AgitationBurstAt;
            bool enraged = unit.Enraged;
            Color on = enraged ? Pal.Danger : Pal.Agitation;

            s.agitationLabel.text = enraged ? "폭주" : "격앙";
            s.agitationLabel.color = on;
            int pips = burstAt <= 6 ? burstAt : 0;   // 칸이 너무 많으면 칸 없이 숫자로
            for (int i = 0; i < pips; i++)
                UiKit.Clone(s.agitationPip).color = i < unit.Agitation ? on : Pal.A(Pal.Agitation, 0.22f);
            s.agitationNumber.gameObject.SetActive(pips <= 0);
            s.agitationNumber.text = burstAt > 0 ? $"{unit.Agitation}/{burstAt}" : unit.Agitation.ToString();
            s.agitationNumber.color = on;

            if (enraged)
            {
                var pulse = Sway.Add(s.agitation, 0f, 1f);
                pulse.ScaleAmp = 0.08f;
                pulse.ScaleSpeed = 7f;
            }

            string tip = $"격앙 {unit.Agitation}: 감정이 어긋난 카드를 내면 오른다. 1당 호소 피해 +{e.Rules.AgitationAttackBonus}.";
            if (burstAt > 0)
                tip += enraged
                    ? $"\n폭주 중: 다음 호소 피해 x{e.Rules.AgitationBurstMultiplier:0.##}. 호소 뒤 격앙 0."
                    : $"\n{burstAt}에 닿으면 폭주한다 (다음 호소 피해 x{e.Rules.AgitationBurstMultiplier:0.##}).";
            AttachTooltip(s.agitation, tip, true);
        }

        /// <summary>상태 꼬리표를 줄에 하나 더한다 (가운데 정렬은 줄의 LayoutGroup).</summary>
        static void AddChip(UiChip template, string text, Color color)
        {
            UiKit.Clone(template).Bind(text, color, text.Length * 20f + 36f);
        }
    }
}
