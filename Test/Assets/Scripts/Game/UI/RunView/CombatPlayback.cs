using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Neokteo.Core;

namespace Neokteo.Game.UI
{
    /// <summary>RunView: 입력 결과를 연출로 바꾸기 (전투 이벤트 재생, 전투 끝 마무리, 전투 밖 변화)</summary>
    public sealed partial class RunView
    {
        /// <summary>입력 전 값 (전투 밖의 변화를 띄우는 데만 쓴다. 전투 안의 일은 전투 이벤트로 안다)</summary>
        struct Snapshot
        {
            public bool InCombat;
            public int Dongti, Gold, Sanity;
        }

        readonly List<CombatEvent> combatEvents = new List<CombatEvent>(); // 이번 입력 동안 전투에서 일어난 일 (차례로 연출한다)
        bool holdingScreen;  // 전투 마무리 연출 중 (입력을 막고 화면을 다시 그리지 않는다)
        const float CombatEndHold = 1.3f;   // 전투가 끝난 뒤 보상 화면이 나오기까지 (연출 시간, 밸런스 수치 아님)

        /// <summary>
        /// 전투가 끝나면 곧바로 다음 화면으로 넘어가지 않고, 지금 전투 화면 위에서 마지막 일격(또는 쓰러짐)과
        /// 넋이 풀려 사라지는 모습, 배너를 보여 준 뒤 다시 그린다.
        /// </summary>
        IEnumerator CombatEndRoutine(List<CombatEvent> events)
        {
            holdingScreen = true;
            var blocker = UiKit.Panel(overlay, Color.clear, "InputBlocker", false);   // 다시 그릴 때 overlay와 함께 지워진다
            blocker.raycastTarget = true;
            UiKit.Fill(blocker.rectTransform);

            // 아직 그대로 있는 전투 화면 위에서 마지막 일들을 재생한다 (막대도 맞는 순간마다 줄어든다)
            float end = 0f;
            try { end = PlayCombatFx(events, true); }
            catch (System.Exception e)
            {
                // 연출만 건너뛴다. 여기서 멈추면 holdingScreen이 풀리지 않아 입력이 영원히 막힌다.
                Debug.LogError("[연출] 전투 끝 연출 실패. 건너뛴다. " + RunContext());
                Debug.LogException(e);
            }
            bool defeat = run.Phase == RunPhase.Defeat;
            yield return new WaitForSeconds(defeat ? end : Mathf.Max(end, 0.45f));
            if (defeat) { Banner("정신을 잃었다…", Pal.Danger); Sfx(SoundId.Defeat); }
            else
            {
                var last = events.FindLast(x => x.Type == CombatEventType.EnemyDefeated);
                var slot = last != null ? SlotAt(last.EnemyIndex) : null;
                if (slot != null) StartCoroutine(DissolveRoutine(slot.enemy, 0.8f));
                Banner("한이 풀렸다", Pal.Gold);
                Sfx(SoundId.Victory);
            }

            yield return new WaitForSeconds(CombatEndHold);
            holdingScreen = false;
            dirty = true;
        }

        /// <summary>넋이 풀려 사라진다: 위로 떠오르며 커지고 옅어진다.</summary>
        IEnumerator DissolveRoutine(RectTransform rt, float duration)
        {
            var group = rt.GetComponent<CanvasGroup>();
            if (group == null) group = rt.gameObject.AddComponent<CanvasGroup>();
            Vector2 origin = rt.anchoredPosition;
            for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
            {
                if (rt == null) yield break;
                float k = t / duration;
                group.alpha = 1f - k * k;
                rt.anchoredPosition = origin + new Vector2(0f, 40f * k);
                rt.localScale = Vector3.one * (1f + 0.15f * k);
                yield return null;
            }
            if (rt != null) group.alpha = 0f;
        }

        Snapshot TakeSnapshot()
        {
            var s = new Snapshot
            {
                InCombat = run.Phase == RunPhase.Combat && run.Combat != null,
                Dongti = run.Dongti.Value,
                Gold = run.Gold,
                Sanity = run.Sanity,
            };
            return s;
        }

        /// <summary>
        /// 입력 결과를 연출로 바꾼다. 전투 안의 일은 전투 이벤트를 차례로 재생하고(PlayCombatFx),
        /// 전투 밖의 동티·엽전·정신력 변화는 전후 값을 비교한다.
        /// </summary>
        /// <returns>이번 입력으로 전투가 끝났으면 true (화면을 붙잡고 CombatEndRoutine으로 마무리)</returns>
        bool QueueEffects(Snapshot s, List<CombatEvent> events)
        {
            bool inCombat = run.Phase == RunPhase.Combat && run.Combat != null;
            bool combatEnded = false;

            if (s.InCombat && inCombat)
            {
                foreach (var e in events)
                    if (e.Type == CombatEventType.EnemyDefeated) leavingEnemies.Add(e.EnemyIndex);
                if (events.Count > 0) afterBuild.Add(() => PlayCombatFx(events, false));
            }
            else if (s.InCombat && !inCombat)
            {
                combatEnded = true;
            }
            else if (!s.InCombat && inCombat)
            {
                var names = new List<string>();
                foreach (var unit in run.Combat.Enemies) names.Add(unit.Def.Name);
                afterBuild.Add(() => Banner(string.Join(" · ", names), Pal.Text));
            }

            int dDongti = run.Dongti.Value - s.Dongti;
            if (dDongti != 0)
            {
                string text = dDongti > 0 ? $"동티 +{dDongti}" : $"동티 {dDongti}";
                Color c = dDongti > 0 ? Pal.Danger : Pal.Good;
                afterBuild.Add(() => Float(dongtiRt, text, c, 34));
            }

            int dGold = run.Gold - s.Gold;
            if (dGold != 0)
            {
                string text = dGold > 0 ? $"엽전 +{dGold}" : $"엽전 {dGold}";
                afterBuild.Add(() => Float(goldRt, text, Pal.Gold, 34));
                if (dGold > 0) Sfx(SoundId.Coin);
            }

            if (!s.InCombat && !inCombat)
            {
                int dSan = run.Sanity - s.Sanity;
                if (dSan != 0)
                {
                    string text = dSan > 0 ? $"정신력 +{dSan}" : $"정신력 {dSan}";
                    Color c = dSan > 0 ? Pal.Good : Pal.Danger;
                    afterBuild.Add(() => Float(sanityRt, text, c, 34));
                }
            }
            return combatEnded;
        }

        /// <summary>
        /// 전투 이벤트를 일어난 순서대로 연출한다. held면 다시 그리지 않은 (입력 전) 전투 화면 위에서 재생한다.
        /// 막대는 맞기 전 값에서 시작해 맞는 순간마다 줄어든다.
        /// </summary>
        /// <returns>마지막 타격이 끝나는 시각 (초)</returns>
        float PlayCombatFx(List<CombatEvent> events, bool held)
        {
            bool cardHits = events.Exists(e => e.Type == CombatEventType.EnemyDamaged || e.Type == CombatEventType.MinionDamaged);
            bool enemyAttacks = events.Exists(e => e.Type == CombatEventType.PlayerHit);
            bool matched = false;
            int hitCount = 0;
            float end = 0f;

            // 막대를 맞기 전 값으로 되돌려 두고 (다시 그린 화면은 이미 결과 값이다)
            var phaseChanged = new HashSet<int>();   // 모습을 바꾼 넋 (한 막대가 이미 새 모습의 것이라 되돌리지 않는다)
            foreach (var e in events)
                if (e.Type == CombatEventType.EnemyPhaseChanged) phaseChanged.Add(e.EnemyIndex);
            for (int i = 0; i < enemySlots.Length; i++)
            {
                var firstDamage = events.Find(e => e.Type == CombatEventType.EnemyDamaged && e.EnemyIndex == i);
                if (firstDamage != null && !phaseChanged.Contains(i))
                    SetHanBar(enemySlots[i], firstDamage.Before, firstDamage.Max);
            }
            var firstHit = events.Find(e => e.Type == CombatEventType.PlayerHit);
            if (firstHit != null)
                SetSanityBar(firstHit.Before, firstHit.Max);

            var actAt = AttackTimes(events);   // 넋마다 달려드는 시각 (여럿이면 왼쪽부터 차례로)

            foreach (var e in events)
            {
                var slot = SlotAt(e.EnemyIndex);   // 이 일이 일어난 넋의 자리 (넋과 상관없으면 null)
                var enemyRt = slot != null ? slot.enemy : null;
                var enemyFigure = slot != null ? slot.Figure : null;
                float turnAt = slot != null ? Mathf.Max(0f, actAt[e.EnemyIndex]) : 0f;   // 넋의 차례에 일어난 일은 그 넋이 움직인 뒤에
                switch (e.Type)
                {
                    case CombatEventType.CardPlayed:
                        if (held) SendPlayedCard(e.HandIndex);
                        Sfx(SoundId.CardPlay);
                        if (cardHits)
                        {
                            Lunge(playerRt, 1f, 70f);   // 한을 깎는 카드: 방울을 흔들며 달려든다
                            if (dallae != null) dallae.Play(FigurePose.Attack);
                        }
                        else
                        {
                            Hop(playerRt);              // 그 밖의 카드: 제자리에서 기운을 모은다
                            if (dallae != null) dallae.Play(FigurePose.Cast);
                        }
                        break;

                    case CombatEventType.EmotionMatched:
                        matched = true;
                        FloatLater(enemyRt, "마음이 닿았다", Pal.Good, 30, ImpactDelay + 0.08f);
                        break;

                    case CombatEventType.EmotionMissed:
                        Float(enemyRt, "격앙", Pal.Agitation, 30);
                        break;

                    case CombatEventType.EnemyEnraged:   // 격앙이 찼다: 넋이 부풀며 몸을 떨고 띠가 뜬다
                        if (enemyFigure != null) enemyFigure.Play(FigurePose.Cast, ImpactDelay + 0.25f);
                        Burst(enemyRt, Pal.Agitation, ImpactDelay + 0.25f);
                        Shake(enemyRt, ImpactDelay + 0.25f, 12f);
                        StartCoroutine(Delayed(ImpactDelay + 0.3f, () => Banner("넋이 폭주한다", Pal.Agitation)));
                        Sfx(SoundId.Enraged, ImpactDelay + 0.15f);
                        break;

                    case CombatEventType.RelicTriggered:   // 위 상태 줄의 유물이 번쩍이고 달래 위에 이름이 뜬다
                    {
                        if (e.Text != null && relicChips.TryGetValue(e.Text, out var chip))
                        {
                            Burst(chip, Pal.Gold, 0f);
                            Shake(chip, 0f, 6f);
                        }
                        FloatLater(playerRt, $"[{e.Text}]", Pal.Gold, 28, 0.15f);
                        Sfx(SoundId.Relic, 0.1f);
                        break;
                    }

                    case CombatEventType.HandFull:
                        FloatLater(playerRt, $"손패가 가득 찼다 ({e.Amount}장)", Pal.Parchment, 26, 0.2f);
                        break;

                    case CombatEventType.EnemyCalmed:
                        FloatLater(enemyRt, "격앙이 가라앉는다", Pal.TextDim, 26, turnAt + ImpactDelay + 0.5f);
                        break;

                    case CombatEventType.EnemyDamaged:
                    case CombatEventType.MinionDamaged:
                    {
                        var hit = e;
                        bool big = matched;
                        bool updateBar = e.Type == CombatEventType.EnemyDamaged && !phaseChanged.Contains(e.EnemyIndex);
                        Slash(enemyRt, Pal.Gold, ImpactDelay);
                        Sfx(big ? SoundId.MatchHit : SoundId.HanHit, ImpactDelay);
                        if (enemyFigure != null && e.Type == CombatEventType.EnemyDamaged) enemyFigure.Play(FigurePose.Hit, ImpactDelay);
                        HitTint(enemyRt, Color.white, ImpactDelay);
                        Shake(enemyRt, ImpactDelay);
                        StartCoroutine(Delayed(ImpactDelay, () =>
                        {
                            if (hit.Amount > 0) Float(enemyRt, $"-{hit.Amount}", Pal.Gold, big ? 76 : 64);
                            if (hit.Absorbed > 0) Float(enemyRt, $"넋의 방어 {hit.Absorbed}", Pal.Ward, 30);
                            if (updateBar) SetHanBar(slot, hit.Remaining, hit.Max);
                        }));
                        end = Mathf.Max(end, ImpactDelay + 0.3f);
                        break;
                    }

                    case CombatEventType.WardGained:
                        Burst(playerRt, Pal.Ward, 0f);
                        Sfx(SoundId.Ward);
                        Float(sanityRt, $"방어 +{e.Amount}", Pal.Ward, 36);
                        break;

                    case CombatEventType.SanityPaid:
                        Float(sanityRt, $"정신력 -{e.Amount}", Pal.Danger, 44);
                        if (!enemyAttacks) SetSanityBar(e.Remaining, e.Max);
                        break;

                    case CombatEventType.EnemyTurn:
                        for (int i = 0; i < enemySlots.Length; i++)
                        {
                            var actor = enemySlots[i];
                            if (actor == null) continue;
                            bool attacks = actAt[i] >= 0f;
                            StartCoroutine(Delayed(Mathf.Max(0f, actAt[i]), () =>
                            {
                                if (actor == null) return;   // 기다리는 사이 화면을 다시 그렸다
                                Lunge(actor.enemy, -1f, attacks ? 70f : 28f);   // 공격이 없으면 몸만 들썩인다
                                if (actor.Figure != null) actor.Figure.Play(attacks ? FigurePose.Attack : FigurePose.Cast);
                            }));
                        }
                        break;

                    case CombatEventType.PlayerHit:
                    {
                        var hit = e;
                        float at = ImpactDelay + hitCount++ * HitInterval;   // 여러 번 맞으면 한 대씩 차례로
                        PlayerHitFx(hit.Amount, hit.Absorbed, at);
                        Sfx(SoundId.PlayerHit, at);
                        StartCoroutine(Delayed(at, () => SetSanityBar(hit.Remaining, hit.Max)));
                        end = Mathf.Max(end, at + 0.3f);
                        break;
                    }

                    case CombatEventType.ResonanceChanged:
                        FloatLater(playerRt, e.Amount > 0 ? $"공명 +{e.Amount}" : $"공명 {e.Amount}",
                                   e.Amount > 0 ? Pal.Resonance : Pal.TextDim, 28, ImpactDelay + 0.15f);
                        if (e.Amount > 0) Burst(playerRt, Pal.Resonance, ImpactDelay + 0.1f);
                        break;

                    case CombatEventType.AgitationChanged:
                        Float(enemyRt, e.Amount > 0 ? $"격앙 +{e.Amount}" : $"격앙 {e.Amount}", Pal.Agitation, 30);
                        break;

                    case CombatEventType.EnemyExhausted:   // 넋이 지쳐 늘어진다
                        Burst(enemyRt, Pal.Exhausted, turnAt + ImpactDelay + 0.5f);
                        StartCoroutine(Delayed(turnAt + ImpactDelay + 0.5f, () => { if (enemyFigure != null) enemyFigure.Play(FigurePose.Hit); }));
                        StartCoroutine(Delayed(turnAt + ImpactDelay + 0.6f, () => Banner("넋이 탈진했다", Pal.Exhausted)));
                        Sfx(SoundId.MatchHit, turnAt + ImpactDelay + 0.5f);
                        end = Mathf.Max(end, turnAt + ImpactDelay + 0.8f);
                        break;

                    case CombatEventType.EnemyIdle:
                        FloatLater(enemyRt, "탈진: 아무것도 하지 못한다", Pal.Exhausted, 26, 0.2f);
                        break;

                    case CombatEventType.EnemyRecovered:
                        FloatLater(enemyRt, "기운을 되찾는다", Pal.TextDim, 26, 0.6f);
                        break;

                    case CombatEventType.TalismanPlaced:
                        Burst(playerRt, Pal.CardTalisman, 0.1f);
                        FloatLater(playerRt, $"부적: {e.Text}", Pal.CardTalisman, 28, 0.15f);
                        Sfx(SoundId.Ward, 0.1f);
                        if (!held)
                        {
                            var placed = TalismanSlot(e);
                            if (placed != null) Burst(placed, Pal.Gold, 0.15f);
                        }
                        break;

                    case CombatEventType.TalismanTriggered:
                    {
                        var talisman = TalismanSlot(e);
                        if (talisman != null)
                        {
                            Burst(talisman, Pal.Gold, 0f);
                            Shake(talisman, 0f, 5f);
                        }
                        Sfx(SoundId.Relic);
                        break;
                    }

                    case CombatEventType.TalismanExpired:
                        FloatLater(playerRt, $"[{e.Text}] 부적이 사라진다", Pal.TextDim, 24, 0.3f);
                        break;

                    case CombatEventType.EnemyPhaseChanged:
                        StartCoroutine(Delayed(ImpactDelay + 0.3f, () => Banner("넋이 모습을 바꾼다", Pal.Han)));
                        break;

                    case CombatEventType.EnemyDefeated:
                        if (e.Remaining == 0 || slot == null) break;   // 마지막 넋은 CombatEndRoutine이 배웅한다
                        FloatLater(enemyRt, "한이 풀렸다", Pal.Gold, 34, ImpactDelay + 0.35f);
                        StartCoroutine(Delayed(ImpactDelay + 0.35f, () =>
                        {
                            if (slot != null) StartCoroutine(DissolveRoutine((RectTransform)slot.transform, 0.8f));
                        }));
                        end = Mathf.Max(end, ImpactDelay + 0.5f);
                        break;
                }
            }
            return end;
        }

        /// <summary>
        /// 부적 이벤트가 가리키는 칸. 이벤트의 순번은 그 순간 기준이라, 같은 차례에 앞선 부적이 사라졌으면
        /// 지금 화면의 순번과 어긋난다. 그래서 순번의 부적 이름이 같을 때만 그 칸을 쓰고, 아니면 이름으로 찾는다.
        /// 사라져서 화면에 없으면 null.
        /// </summary>
        RectTransform TalismanSlot(CombatEvent e)
        {
            var list = run.Combat != null ? run.Combat.Talismans : null;
            if (list == null)   // 전투가 끝나 붙잡아 둔 화면: 그 화면은 이벤트 전 상태라 순번이 맞다
                return e.Index >= 0 && e.Index < talismanRts.Count ? talismanRts[e.Index] : null;
            int n = Mathf.Min(list.Count, talismanRts.Count);
            if (e.Index >= 0 && e.Index < n && list[e.Index].Name == e.Text) return talismanRts[e.Index];
            for (int i = 0; i < n; i++)
                if (list[i].Name == e.Text) return talismanRts[i];
            return null;
        }

        /// <summary>넋마다 처음 때리는 시각 (PlayerHit의 순서대로 HitInterval씩). 이번 차례에 때리지 않은 넋은 -1.</summary>
        float[] AttackTimes(List<CombatEvent> events)
        {
            var at = new float[enemySlots.Length];
            for (int i = 0; i < at.Length; i++) at[i] = -1f;
            int hits = 0;
            foreach (var e in events)
            {
                if (e.Type != CombatEventType.PlayerHit) continue;
                if (e.EnemyIndex >= 0 && e.EnemyIndex < at.Length && at[e.EnemyIndex] < 0f) at[e.EnemyIndex] = hits * HitInterval;
                hits++;
            }
            return at;
        }

        void SetHanBar(EnemySlotView slot, int han, int max)
        {
            if (slot != null) slot.han.Set((float)han / Mathf.Max(1, max), $"한 {han} / {max}");
        }

        void SetSanityBar(int sanity, int max)
        {
            UiKit.SetBar(sanityRt, (float)sanity / Mathf.Max(1, max), $"정신력 {sanity} / {max}");
            danger.SetSanity(sanity, max, run.Rules.LowSanityPercent);
        }

        /// <summary>다시 그리지 않는 화면에서 낸 카드를 넋에게 날린다 (평소에는 BuildHand가 한다).</summary>
        void SendPlayedCard(int handIndex)
        {
            if (handIndex < 0 || handIndex >= lastHand.Count || lastHand[handIndex].Value == null) return;
            var kv = lastHand[handIndex];
            SendOffCard(kv.Key, kv.Value, null, true);
            kv.Value.gameObject.SetActive(false);
            lastHand[handIndex] = new KeyValuePair<CardDef, RectTransform>(kv.Key, null);   // 다시 그릴 때 또 날리지 않게
            playedIndex = -1;
        }
    }
}
