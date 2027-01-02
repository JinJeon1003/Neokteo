using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Neokteo.Core;

namespace Neokteo.Game.UI
{
    /// <summary>RunView: 손패 (부채꼴 배치, 돌리기·버리기, 낸 카드 날리기)</summary>
    public sealed partial class RunView
    {
        /// <summary>직전에 그린 손패 (같은 카드는 그 자리에서 이어 움직이고, 사라진 카드는 날아간다)</summary>
        readonly List<KeyValuePair<CardDef, RectTransform>> lastHand = new List<KeyValuePair<CardDef, RectTransform>>();
        int playedIndex = -1;    // 방금 낸 카드의 직전 손패 자리 (넋 쪽으로 날린다. 같은 카드가 여러 장이어도 이 자리 것만)
        int playedEnemy = -1;    // 그 카드가 향한 넋 (EnemyUnit.Index)

        void BuildHand(CombatEngine e, RectTransform handRt)
        {
            var hand = e.Deck.Hand;
            int n = hand.Count;

            var size = CardWidget.HandSize;
            float step = n > 1 ? Mathf.Min(180f, HandSpread / (n - 1)) : 0f;
            var cards = new RectTransform[n];
            var motions = new UiMotion[n];
            var hits = new RectTransform[n];   // 마우스를 받는 칸 (움직이지 않는다)
            var dealtHits = new List<KeyValuePair<Image, UiMotion>>();   // 새로 돌리는 카드의 칸 (도착한 뒤에 켠다)
            int hovered = -1;

            // 직전 손패와 맞춰 보기: 같은 카드는 그 자리에서 이어 움직이고, 새 카드는 뽑을 더미에서 날아온다
            var old = new List<KeyValuePair<CardDef, RectTransform>>(lastHand);
            var oldUsed = new bool[old.Count];
            int played = playedIndex;
            playedIndex = -1;
            lastHand.Clear();
            int dealt = 0;

            // 부채꼴 배치. 호버한 카드는 들어 올리고, 옆 카드는 비켜난다.
            Action layout = () =>
            {
                for (int i = 0; i < n; i++)
                {
                    float off = i - (n - 1) / 2f;
                    var pos = new Vector2(off * step, FanY(off, n));
                    float rot = FanRot(off, n);
                    float scale = 1f;
                    if (hovered >= 0)
                    {
                        if (i == hovered)
                        {
                            pos = new Vector2(pos.x, HoverLift);
                            rot = 0f;
                            scale = HoverScale;
                        }
                        else
                        {
                            int d = i - hovered;
                            pos.x += Math.Sign(d) * (Math.Abs(d) == 1 ? 70f : 40f);
                        }
                    }
                    motions[i].To(pos, rot, scale);
                    PlaceHit(hits[i], i, n, step, size, i == hovered);
                }
                // 겹치는 순서: 왼쪽부터 쌓고 호버한 카드는 맨 위
                for (int i = 0; i < n; i++) cards[i].SetSiblingIndex(i);
                if (hovered >= 0) cards[hovered].SetAsLastSibling();
                for (int i = 0; i < n; i++) hits[i].SetAsLastSibling();   // 칸은 카드보다 위
                if (hovered >= 0) hits[hovered].SetAsLastSibling();      // 호버한 칸이 넓어진 몫을 이긴다
            };

            for (int i = 0; i < n; i++)
            {
                var c = hand[i];
                int index = i;
                bool playable = e.CanPlay(i);

                var card = CardWidget.Build(handRt, c, size, ArtFor(c), !playable);
                card.anchorMin = UiKit.BottomCenter;
                card.anchorMax = UiKit.BottomCenter;
                card.pivot = UiKit.BottomCenter;
                cards[i] = card;

                // 시작 모습: 직전 손패의 같은 카드 자리, 없으면 뽑을 더미(왼쪽 아래)
                int match = -1;
                for (int j = 0; j < old.Count; j++)
                    if (!oldUsed[j] && j != played && old[j].Key == c && old[j].Value != null) { match = j; break; }
                if (match >= 0)
                {
                    oldUsed[match] = true;
                    var prev = old[match].Value;
                    card.anchoredPosition = prev.anchoredPosition;
                    card.localRotation = prev.localRotation;
                    card.localScale = prev.localScale;
                }
                else
                {
                    card.anchoredPosition = DrawPilePos;
                    card.localRotation = Quaternion.Euler(0f, 0f, 25f);
                    card.localScale = Vector3.zero;   // 기다리는 동안 보이지 않다가 더미에서 커지며 나온다
                }
                motions[i] = UiMotion.Attach(card);
                if (match < 0) motions[i].Delay = DealInterval * dealt++;
                lastHand.Add(new KeyValuePair<CardDef, RectTransform>(c, card));

                // 카드 그림은 마우스를 받지 않는다. 움직이는 그림으로 호버를 재면 카드가 뜨고 내려올 때 마우스가 빠졌다 들어왔다 하며 떨린다.
                // 대신 쉬는 자리에 고정된 투명 칸이 호버와 클릭을 받는다 (PlaceHit).
                foreach (var g in card.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;

                var hit = UiKit.Panel(handRt, Color.clear, "Hit", false);
                hits[i] = hit.rectTransform;
                UiKit.MakeClickable(hit, () =>
                {
                    Do(() => run.PlayCard(index, CardTarget(e)));   // 낸 자리는 CardPlayed 이벤트로 안다
                }, playable);
                if (match < 0) dealtHits.Add(new KeyValuePair<Image, UiMotion>(hit, motions[i]));
                UiKit.Hover(hit.gameObject,
                    () => { hovered = index; layout(); ShowCardDamage(e, c, card); },
                    () => { card.GetComponent<CardView>().HideDamage(); if (hovered == index) { hovered = -1; layout(); } });
            }
            layout();

            // 손에서 사라진 카드: 낸 카드는 넋 쪽으로, 나머지는 하나씩 버린 더미로
            int discarded = 0;
            for (int j = 0; j < old.Count; j++)
                if (!oldUsed[j] && SendOffCard(old[j].Key, old[j].Value, handRt, j == played, DiscardInterval * discarded))
                    discarded++;

            // 턴 종료처럼 카드를 버렸으면, 다 버리고 한숨 돌린 뒤 새 카드를 돌린다
            if (discarded > 0)
            {
                float wait = DiscardInterval * (discarded - 1) + DiscardDuration + DealPause;
                for (int i = 0; i < n; i++)
                    if (motions[i].Delay > 0f || cards[i].localScale.x == 0f) motions[i].Delay += wait;
            }

            // 새 카드는 날아와 자리에 닿기 전까지 호버·클릭을 받지 않는다 (아직 오지 않은 카드가 먼저 들리지 않게)
            foreach (var h in dealtHits)
            {
                h.Key.raycastTarget = false;
                StartCoroutine(EnableHitAfterDeal(h.Key, h.Value));
            }
        }

        /// <summary>마우스를 올린 카드가 한 피해를 주는 카드면, 설명의 숫자를 지금 고른 넋에게 줄 값으로 바꾼다 (평소에는 숨겨 플레이어가 먼저 감정을 보고 고르게 한다)</summary>
        void ShowCardDamage(CombatEngine e, CardDef c, RectTransform card)
        {
            var target = CardTarget(e);
            if (!c.IsAttack || !e.CanTarget(target)) return;
            card.GetComponent<CardView>().ShowDamage(e.CardDamage(c, target), e.CardHitCount(c, target), c.MatchEmotion == target.Emotion);
        }

        /// <summary>돌리는 카드의 대기 시간이 끝나고 날아온 뒤 마우스 칸을 켠다. 켜진 다음 프레임에 커서가 위에 있으면 그때 호버가 들어간다.</summary>
        static IEnumerator EnableHitAfterDeal(Image hit, UiMotion motion)
        {
            while (hit != null && motion != null && motion.Delay > 0f) yield return null;
            for (float t = 0f; t < DealArrive; t += Time.unscaledDeltaTime) yield return null;
            if (hit != null) hit.raycastTarget = true;
        }

        static readonly Vector2 DrawPilePos = new Vector2(-700f, -60f);
        static readonly Vector2 DiscardPilePos = new Vector2(700f, -60f);
        /// <summary>
        /// 카드 한 장의 마우스 칸. 쉬는 자리 기준으로 고정되어 카드 그림이 움직여도 따라가지 않는다.
        /// 폭은 카드 사이 간격(겹친 부분은 반씩 나눔), 높이는 쉬는 카드 높이.
        /// 호버 중인 칸만 들어 올린 카드 꼭대기까지 늘리고 양옆으로 조금 넓힌다 (넓어진 칸에 마우스가 있으니 떨리지 않는다).
        /// </summary>
        static void PlaceHit(RectTransform hit, int i, int n, float step, Vector2 size, bool hovered)
        {
            float off = i - (n - 1) / 2f;
            float w = n > 1 ? Mathf.Min(step, size.x) : size.x;
            float left = off * step - w / 2f, right = off * step + w / 2f;
            if (i == 0) left = off * step - size.x / 2f;            // 양끝 카드는 바깥쪽 끝까지
            if (i == n - 1) right = off * step + size.x / 2f;
            float bottom = FanY(off, n) - 24f;                   // 부채꼴로 내려앉은 자리와 기운 모서리까지
            float top = FanY(off, n) + size.y;
            if (hovered)
            {
                left -= HoverWiden;
                right += HoverWiden;
                top = HoverLift + size.y * HoverScale;
            }

            hit.anchorMin = hit.anchorMax = UiKit.BottomCenter;
            hit.pivot = new Vector2(0.5f, 0f);
            hit.anchoredPosition = new Vector2((left + right) / 2f, bottom);
            hit.sizeDelta = new Vector2(right - left, top - bottom);
        }

        // 부채꼴: 5장일 때 양끝이 FanDrop만큼 내려앉고 FanTilt도 기운다.
        // 장수가 늘면 양끝 카드가 화면 밖으로 떨어지거나 심하게 눕지 않게, 끝 카드의 내려앉음·기울기를 5장 때와 같게 맞춘다.
        const float FanDrop = 24f;     // 양끝 카드가 내려앉는 높이
        const float FanTilt = 7f;      // 양끝 카드의 기울기 (도)

        static float FanEdge(int n) => Mathf.Max(2f, (n - 1) / 2f);   // 양끝 카드의 off (5장 이하면 2로 고정)

        static float FanY(float off, int n)
        {
            float t = off / FanEdge(n);
            return -t * t * FanDrop;
        }

        static float FanRot(float off, int n)
        {
            return -off / FanEdge(n) * FanTilt;
        }

        const float HandSpread = 1000f;       // 손패가 많을 때 양끝 카드 사이 거리 (턴 종료 버튼과 겹치지 않을 만큼)
        const float HoverWiden = 24f;         // 호버 중인 칸을 양옆으로 넓히는 폭 (옆 칸과의 경계에서 왔다 갔다 하지 않게)
        const float HoverLift = 40f;         // 호버한 카드를 들어 올리는 높이 (카드 바닥 기준)
        const float HoverScale = 1.18f;       // 호버한 카드 크기
        const float DealInterval = 0.08f;     // 새 카드끼리 돌리는 간격
        const float DealArrive = 0.5f;       // 돌리는 카드가 날기 시작해 자리에 닿을 때까지 (이 뒤에 호버를 받는다)
        const float DiscardInterval = 0.05f;  // 버리는 카드끼리 간격
        const float DiscardDuration = 0.4f;   // 버린 카드가 더미에 닿는 시간
        const float DealPause = 0.35f;        // 다 버린 뒤 새 카드를 돌리기 전 쉬는 시간

        /// <summary>붙잡아 둔 화면에서 손패를 모두 버린 더미로 보낸다. 다시 그릴 때는 모두 새 카드로 돌린다.</summary>
        /// <returns>버린 장수</returns>
        int DiscardHeldHand()
        {
            int discarded = 0;
            foreach (var kv in lastHand)
            {
                if (kv.Value == null) continue;
                if (SendOffCard(kv.Key, kv.Value, (RectTransform)kv.Value.parent, false, DiscardInterval * discarded)) discarded++;
                kv.Value.gameObject.SetActive(false);
            }
            lastHand.Clear();
            return discarded;
        }

        /// <summary>
        /// 손에서 사라진 카드를 fx 층에 복제해 날려 보낸다. 원본은 이번 프레임 끝에 지워진다.
        /// 버린 더미로 보냈으면 true (낸 카드는 false).
        /// </summary>
        bool SendOffCard(CardDef c, RectTransform from, RectTransform handRt, bool played, float delay = 0f)
        {
            if (from == null || c == null) return false;

            // 복제 카드는 가운데 기준으로 둔다 (손패 카드는 아래 가운데 기준이라 그대로 옮기면 어긋난다)
            var ghost = CardWidget.Build(fx, c, from.sizeDelta, ArtFor(c));
            ghost.anchorMin = ghost.anchorMax = ghost.pivot = UiKit.Center;
            ghost.position = from.TransformPoint(from.rect.center);
            ghost.rotation = from.rotation;
            ghost.localScale = from.localScale;
            var group = ghost.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;

            // 도착점도 넋 그림의 한가운데 (넋 그림은 위 가운데 기준이다)
            Vector3 to;
            var target = SlotAt(playedEnemy);
            if (played)
                to = target != null ? target.enemy.TransformPoint(target.enemy.rect.center) : screen.TransformPoint(new Vector3(0f, 200f, 0f));
            else
                to = handRt != null ? handRt.TransformPoint(DiscardPilePos) : screen.TransformPoint(new Vector3(700f, -400f, 0f));
            StartCoroutine(played ? PlayedCardRoutine(ghost, group, to) : DiscardRoutine(ghost, group, to, delay));
            return !played;
        }

        /// <summary>낸 카드: 넋 쪽으로 곧게 날아가며 작아지고, 가는 동안 서서히 사라진다.</summary>
        IEnumerator PlayedCardRoutine(RectTransform rt, CanvasGroup group, Vector3 to)
        {
            Vector3 from = rt.position;
            float fromScale = rt.localScale.x;
            float fromRot = rt.localEulerAngles.z;
            const float dur = 0.38f;
            for (float t = 0f; t < dur; t += Time.unscaledDeltaTime)
            {
                if (rt == null) yield break;
                float k = t / dur;
                float move = k * k * (3f - 2f * k);   // 부드럽게 출발해 부드럽게 닿는다
                rt.position = Vector3.Lerp(from, to, move);
                float s = Mathf.Lerp(fromScale, 0.45f, move);
                rt.localScale = new Vector3(s, s, 1f);
                rt.localRotation = Quaternion.Euler(0f, 0f, Mathf.LerpAngle(fromRot, 0f, move));
                group.alpha = 1f - k * k;   // 처음엔 또렷하다가 넋에 닿을 때쯤 사라진다
                yield return null;
            }
            if (rt != null) Destroy(rt.gameObject);
        }

        /// <summary>버린 카드: 버린 더미로 빙글 돌며 작아진다.</summary>
        IEnumerator DiscardRoutine(RectTransform rt, CanvasGroup group, Vector3 to, float delay)
        {
            for (float w = 0f; w < delay; w += Time.unscaledDeltaTime) yield return null;   // 한 장씩 차례로
            if (rt == null) yield break;
            Vector3 from = rt.position;
            float fromScale = rt.localScale.x;
            float fromRot = rt.localEulerAngles.z;
            const float dur = DiscardDuration;
            for (float t = 0f; t < dur; t += Time.unscaledDeltaTime)
            {
                if (rt == null) yield break;
                float k = t / dur;
                float ease = 1f - (1f - k) * (1f - k);
                rt.position = Vector3.Lerp(from, to, ease);
                float s = Mathf.Lerp(fromScale, 0.3f, ease);
                rt.localScale = new Vector3(s, s, 1f);
                rt.localRotation = Quaternion.Euler(0f, 0f, Mathf.LerpAngle(fromRot, -30f, ease));
                group.alpha = 1f - Mathf.Clamp01((k - 0.4f) / 0.6f);
                yield return null;
            }
            if (rt != null) Destroy(rt.gameObject);
        }
    }
}
