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

            var turn = UiKit.Label(screen, $"턴 {e.Turn}", 28, Pal.TextDim, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiKit.Place(turn.rectTransform, UiKit.TopCenter, new Vector2(-60, -22), new Vector2(200, 40));   // 달래와 넋 사이 위쪽

            // 무대: 왼쪽에 달래, 오른쪽에 넋이 마주 선다.
            BuildPlayer(e);

            // ---- 넋 (적) ----
            var name = UiKit.Label(screen, e.Enemy.Name, 30, Pal.Text, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiKit.Brush(name);
            UiKit.Place(name.rectTransform, UiKit.TopCenter, new Vector2(EnemyX, -24), new Vector2(520, 40));

            // 넋은 액자 없이 떠 있다: 감정 색 기운이 일렁이고 몸이 천천히 떠오르내린다
            var portrait = UiKit.Panel(screen, Color.clear, "Enemy");
            enemyRt = portrait.rectTransform;
            UiKit.Place(enemyRt, UiKit.TopCenter, new Vector2(EnemyX, -70), new Vector2(StageSize, StageSize));
            // 그림이 있으면 자세별 그림, 없으면 임시 넋불 (EnemyDataSO의 art / artAttack / artCast / artHit)
            enemyFigure = EnemyFigure.Create(enemyRt, ArtFor(e.Enemy), LookFor(e.Enemy), Pal.Emotion(e.EnemyEmotion), StageSize, e.Enemy.Id);

            var enemyEmo = UiKit.EmotionBadge(portrait.transform, e.EnemyEmotion, 44f);   // 지금 감정
            UiKit.Place(enemyEmo, UiKit.TopLeft, new Vector2(-6f, 6f), enemyEmo.sizeDelta);
            AttachTooltip(enemyEmo, "감정: " + DebugText.EmotionName(e.EnemyEmotion) + $"\n맞는 감정의 카드는 한을 {e.Rules.MatchMultiplier:0.##}배 푼다.", false);

            var han = UiKit.Bar(screen, Pal.Han, (float)e.Han / Mathf.Max(1, e.Enemy.MaxHan), $"한 {e.Han} / {e.Enemy.MaxHan}", 22, "Teal");
            enemyHanRt = han;
            UiKit.Place(han, UiKit.TopCenter, new Vector2(EnemyX, StageBarY), new Vector2(300, 40));
            BuildAgitationGauge(e);

            var chips = new List<KeyValuePair<string, Color>>();
            chips.Add(new KeyValuePair<string, Color>("감정: " + DebugText.EmotionName(e.EnemyEmotion), Pal.Emotion(e.EnemyEmotion)));
            if (e.EnemyWard > 0) chips.Add(new KeyValuePair<string, Color>($"넋의 방어 {e.EnemyWard}", Pal.Ward));
            if (e.ExposedTurnsLeft > 0) chips.Add(new KeyValuePair<string, Color>($"약점 노출 {e.ExposedTurnsLeft}턴", Pal.Exposed));
            if (e.ExhaustedTurnsLeft > 0) chips.Add(new KeyValuePair<string, Color>($"탈진 {e.ExhaustedTurnsLeft}턴", Pal.Exhausted));
            ChipRow(screen, StageBarY - 46, chips, EnemyX);

            if (e.Enemy.Stack != null)
            {
                var st = e.Enemy.Stack;
                string stText = $"{st.Name} {e.Stacks}" + (st.Threshold > 0 ? $" / {st.Threshold}" : "");
                if (st.DamagePerStack > 0) stText += $"  (호소 +{e.Stacks * st.DamagePerStack})";
                var stLabel = UiKit.Label(screen, stText, 22, Pal.TextDim);
                UiKit.Place(stLabel.rectTransform, UiKit.TopCenter, new Vector2(EnemyX, StageBarY - 86), new Vector2(520, 32));
            }

            // 예고
            var intent = e.CurrentIntent;
            bool exhausted = e.ExhaustedTurnsLeft > 0;
            bool enragedWail = e.Enraged && intent.Type == IntentType.Wail && !exhausted;
            var bubble = UiKit.Panel(screen, exhausted ? Pal.Exhausted : enragedWail ? Pal.Agitation : UiText.IntentColor(intent), "Intent");
            UiKit.Place(bubble.rectTransform, UiKit.TopCenter, new Vector2(EnemyX + 210, -90), new Vector2(210, 96));
            var ih = UiKit.Label(bubble.transform, "다음 행동", 18, Pal.A(Pal.Text, 0.7f));
            UiKit.Place(ih.rectTransform, UiKit.TopCenter, new Vector2(0, -8), new Vector2(196, 26));
            string intentTitle = exhausted ? "탈진: 쉰다" : UiText.IntentTitle(intent, e.CurrentWailDamage, enragedWail);
            var it = UiKit.Label(bubble.transform, intentTitle, 22, Pal.Text, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiKit.Place(it.rectTransform, UiKit.TopCenter, new Vector2(0, -36), new Vector2(200, 56));
            string intentTip = exhausted
                ? $"넋이 탈진했다. 이번 차례에는 아무것도 하지 않고, 한을 {e.Rules.ExhaustDamageMultiplier:0.##}배로 받는다."
                : DebugText.IntentText(intent, e.CurrentBlockCost);
            if (exhausted) { }   // 탈진 설명만
            else if (e.Enraged)
                intentTip += $"\n\n폭주: 다음 호소 피해 x{e.Rules.AgitationBurstMultiplier:0.##}. 호소를 하고 나면 격앙이 0으로 가라앉는다.";
            else if (e.Rules.AgitationBurstAt > 0)
                intentTip += $"\n\n격앙이 {e.Rules.AgitationBurstAt}에 닿으면 넋이 폭주한다 (지금 {e.Agitation}).";
            AttachTooltip(bubble.rectTransform, intentTip, false);

            // 이대로 턴을 끝내면 쓰러진다: 말풍선이 떨리고 경고가 맥박 친다 (방어를 쌓거나 공양하면 사라진다)
            int incoming = e.IncomingSanityLoss();
            if (incoming > 0 && incoming >= e.Sanity)
            {
                var tremble = Sway.Add(bubble.rectTransform, 2.2f, 21f);
                tremble.ScaleAmp = 0.03f;
                tremble.ScaleSpeed = 9f;
                var outline = bubble.gameObject.AddComponent<Outline>();
                outline.effectColor = Pal.Danger;
                outline.effectDistance = new Vector2(3f, -3f);

                var warn = UiKit.Label(screen, $"막지 못하면 쓰러진다\n정신력 -{incoming}", 22, Pal.Danger, TextAnchor.MiddleCenter, FontStyle.Bold);
                warn.gameObject.AddComponent<Shadow>().effectColor = Pal.A(Color.black, 0.8f);
                UiKit.Place(warn.rectTransform, UiKit.TopCenter, new Vector2(EnemyX + 210, -192), new Vector2(260, 60));
                var pulse = Sway.Add(warn.rectTransform, 0f, 1f);
                pulse.ScaleAmp = 0.06f;
                pulse.ScaleSpeed = 7f;
            }

            // 소환수
            var minions = e.Minions;
            if (minions.Count > 0 && e.Enemy.Summon != null)
            {
                for (int i = 0; i < minions.Count; i++)
                {
                    var m = UiKit.Panel(screen, Pal.Minion, "Minion");
                    UiKit.Place(m.rectTransform, UiKit.TopCenter, new Vector2(MinionX, -80 - i * 70), new Vector2(190, 62));
                    UiKit.FillLabel(m.transform, $"{e.Enemy.Summon.MinionName}\n한 {minions[i]}", 20, Pal.Text, TextAnchor.MiddleCenter, FontStyle.Normal, 4);
                }
            }

            // 대사 말풍선
            if (speech.Count > 0)
            {
                var sp = UiKit.Panel(screen, Pal.A(Color.black, 0.5f), "Speech");
                UiKit.Place(sp.rectTransform, UiKit.TopCenter, new Vector2(0, StageBarY - 130), new Vector2(760, 30 + speech.Count * 36));
                UiKit.FillLabel(sp.transform, string.Join("\n", speech), 23, Pal.Parchment, TextAnchor.MiddleCenter, FontStyle.Italic, 10);
            }

            // 신력
            var orb = UiKit.Dot(screen, Pal.Power, "Power");
            UiKit.Place(orb.rectTransform, UiKit.BottomLeft, new Vector2(40, 66), new Vector2(150, 150));
            var orbNum = UiKit.Label(orb.transform, $"{e.Power}/{e.PowerPerTurn}", 44, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiKit.Place(orbNum.rectTransform, UiKit.Center, new Vector2(0, 8), new Vector2(150, 56));
            var orbLabel = UiKit.Label(orb.transform, "신력", 20, Pal.A(Color.white, 0.8f));
            UiKit.Place(orbLabel.rectTransform, UiKit.Center, new Vector2(0, -32), new Vector2(150, 28));

            var drawPile = UiKit.Label(screen, $"뽑을 카드 {e.Deck.DrawCount}", 22, Pal.TextDim, TextAnchor.MiddleLeft);
            UiKit.Place(drawPile.rectTransform, UiKit.BottomLeft, new Vector2(40, 20), new Vector2(240, 34));
            var discard = UiKit.Label(screen, $"버린 카드 {e.Deck.DiscardCount} · 소멸 {e.Deck.ExhaustCount}", 22, Pal.TextDim, TextAnchor.MiddleRight);
            UiKit.Place(discard.rectTransform, UiKit.BottomRight, new Vector2(-40, 20), new Vector2(340, 34));

            var end = UiKit.Btn(screen, "턴 종료", Pal.ButtonWarm, () => Do(e.EndTurn), 32);
            UiKit.Place((RectTransform)end.transform, UiKit.BottomRight, new Vector2(-40, 66), new Vector2(230, 84));

            if (e.CanPayBlock)
            {
                int cost = e.CurrentBlockCost;
                var pay = UiKit.Btn(screen, $"공양: 정신력 -{cost}로 막기", Pal.ButtonOffer, () => Do(() => e.PayBlock()), 22);
                UiKit.Place((RectTransform)pay.transform, UiKit.BottomRight, new Vector2(-40, 166), new Vector2(300, 60));
            }

            BuildHand(e);   // 손패는 마지막에 그려야 다른 것 위로 올라온다
        }

        // 전투 무대 배치 (화면 위쪽 가운데 기준 x)
        const float PlayerX = -510f;
        const float EnemyX = 370f;
        const float MinionX = 110f;
        const float StageSize = 200f;    // 달래·넋 그림 크기
        const float StageBarY = -296f;   // 정신력·한 막대 높이 (그림 바로 아래)

        /// <summary>주인공: 왼쪽에 선 모습, 정신력, 방어·빚</summary>
        void BuildPlayer(CombatEngine e)
        {
            var pname = UiKit.Label(screen, run.Character.Name, 30, Pal.Text, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiKit.Place(pname.rectTransform, UiKit.TopCenter, new Vector2(PlayerX, -24), new Vector2(240, 40));

            var portrait = UiKit.Panel(screen, Color.clear, "Player", false);   // 액자 없이 서 있는 모습
            playerRt = portrait.rectTransform;
            UiKit.Place(playerRt, UiKit.TopCenter, new Vector2(PlayerX, -70), new Vector2(StageSize * 0.92f, StageSize));

            // 방어가 있으면 푸른 막이 감싼다
            if (e.Ward > 0)
            {
                var shield = UiKit.Dot(portrait.transform, Pal.A(Pal.Ward, 0.28f), "Shield");
                UiKit.Place(shield.rectTransform, UiKit.Center, Vector2.zero, new Vector2(240, 240));
            }

            // 달래 모습과 곁을 지키는 푸른 불 (엄마의 혼). 그림이 없으면 임시 실루엣.
            dallae = DallaeFigure.Create(playerRt, CharacterArt(run.Character.Id));

            var pbar = UiKit.Bar(screen, Pal.Sanity, (float)e.Sanity / Mathf.Max(1, e.MaxSanity), $"정신력 {e.Sanity} / {e.MaxSanity}", 22, "Red");
            UiKit.Place(pbar, UiKit.TopCenter, new Vector2(PlayerX, StageBarY), new Vector2(280, 40));
            sanityRt = pbar;

            var chips = new List<KeyValuePair<string, Color>>();
            if (e.Ward > 0) chips.Add(new KeyValuePair<string, Color>($"방어 {e.Ward}", Pal.Ward));
            if (e.DebtGained > 0) chips.Add(new KeyValuePair<string, Color>($"빚 {e.DebtGained}", Pal.Debt));
            if (e.Resonance > 0) chips.Add(new KeyValuePair<string, Color>($"공명 {e.Resonance}", Pal.Resonance));
            ChipRow(screen, StageBarY - 46, chips, PlayerX);

            BuildTalismans(e);
        }

        readonly List<RectTransform> talismanRts = new List<RectTransform>();   // 놓인 지속 부적 (연출에서 번쩍인다)

        /// <summary>달래 아래에 놓인 지속 부적 칸 (TalismanMax개). 빈 칸은 옅은 테두리만.</summary>
        void BuildTalismans(CombatEngine e)
        {
            talismanRts.Clear();
            int max = e.Rules.TalismanMax;
            if (max <= 0 || (e.Talismans.Count == 0 && !HasTalismanCards(e))) return;

            const float w = 118f, h = 64f, gap = 8f;
            float x0 = PlayerX - (max * w + (max - 1) * gap) / 2f + w / 2f;
            float y = StageBarY - 92f;
            Color color = Pal.CardTalisman;
            for (int i = 0; i < max; i++)
            {
                var pos = new Vector2(x0 + i * (w + gap), y);
                if (i >= e.Talismans.Count)
                {
                    var slot = UiKit.Panel(screen, Pal.A(color, 0.12f), "TalismanSlot", false);
                    UiKit.Place(slot.rectTransform, UiKit.TopCenter, pos, new Vector2(w, h));
                    continue;
                }
                var t = e.Talismans[i];
                var panel = UiKit.Panel(screen, Pal.Mul(color, 0.55f), "Talisman");
                UiKit.Place(panel.rectTransform, UiKit.TopCenter, pos, new Vector2(w, h));
                string body = TalismanText(t);
                UiKit.FillLabel(panel.transform, $"<b>{t.Name}</b>\n<size=16>{body}</size>", 17, Pal.Text, TextAnchor.MiddleCenter, FontStyle.Normal, 3)
                     .supportRichText = true;
                AttachTooltip(panel.rectTransform, $"지속 부적: {t.Name}\n{body}\n\n부적은 {max}개까지 놓인다. 넘치면 가장 오래된 부적이 사라진다.", false);
                talismanRts.Add(panel.rectTransform);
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
        void BuildAgitationGauge(CombatEngine e)
        {
            int burstAt = e.Rules.AgitationBurstAt;
            bool enraged = e.Enraged;
            Color on = enraged ? Pal.Danger : Pal.Agitation;

            const float pip = 18f, gap = 5f, labelW = 50f;
            var midLeft = new Vector2(0f, 0.5f);
            int pips = burstAt <= 6 ? burstAt : 0;   // 칸이 너무 많으면 칸 없이 숫자로
            bool showNumber = pips == 0;
            float width = labelW + pips * (pip + gap) + (showNumber ? 48f : 0f);

            var box = UiKit.Panel(screen, Color.clear, "Agitation", false);
            UiKit.Place(box.rectTransform, UiKit.TopCenter, new Vector2(EnemyX + 150f + 14f + width / 2f, StageBarY), new Vector2(width, 34));

            var label = UiKit.Label(box.transform, enraged ? "폭주" : "격앙", 20, on, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiKit.Place(label.rectTransform, midLeft, Vector2.zero, new Vector2(labelW, 34));

            for (int i = 0; i < pips; i++)
            {
                bool filled = i < e.Agitation;
                var dot = UiKit.Dot(box.transform, filled ? on : Pal.A(Pal.Agitation, 0.22f), "Pip");
                dot.raycastTarget = false;
                UiKit.Place(dot.rectTransform, midLeft, new Vector2(labelW + i * (pip + gap), 0f), new Vector2(pip, pip));
            }
            if (showNumber)
            {
                var num = UiKit.Label(box.transform, burstAt > 0 ? $"{e.Agitation}/{burstAt}" : e.Agitation.ToString(), 20, on, TextAnchor.MiddleLeft, FontStyle.Bold);
                UiKit.Place(num.rectTransform, midLeft, new Vector2(labelW + pips * (pip + gap), 0f), new Vector2(48f, 34));
            }

            if (enraged)
            {
                var pulse = Sway.Add(box.rectTransform, 0f, 1f);
                pulse.ScaleAmp = 0.08f;
                pulse.ScaleSpeed = 7f;
            }

            string tip = $"격앙 {e.Agitation}: 감정이 어긋난 카드를 내면 오른다. 1당 호소 피해 +{e.Rules.AgitationAttackBonus}.";
            if (burstAt > 0)
                tip += enraged
                    ? $"\n폭주 중: 다음 호소 피해 x{e.Rules.AgitationBurstMultiplier:0.##}. 호소 뒤 격앙 0."
                    : $"\n{burstAt}에 닿으면 폭주한다 (다음 호소 피해 x{e.Rules.AgitationBurstMultiplier:0.##}).";
            AttachTooltip(box.rectTransform, tip, true);
        }

        void ChipRow(RectTransform parent, float y, List<KeyValuePair<string, Color>> chips, float centerX = 0f)
        {
            const float gap = 10f;
            var widths = new float[chips.Count];
            float total = 0f;
            for (int i = 0; i < chips.Count; i++)
            {
                widths[i] = chips[i].Key.Length * 20f + 36f;
                total += widths[i];
            }
            total += gap * Math.Max(0, chips.Count - 1);

            float x = centerX - total / 2f;
            for (int i = 0; i < chips.Count; i++)
            {
                var chip = UiKit.Chip(parent, chips[i].Key, chips[i].Value, 20);
                UiKit.Place(chip, UiKit.TopCenter, new Vector2(x + widths[i] / 2f, y), new Vector2(widths[i], 34));
                x += widths[i] + gap;
            }
        }
    }
}
