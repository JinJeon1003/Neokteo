using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Neokteo.Core;

namespace Neokteo.Game.UI
{
    /// <summary>RunView: 연출 도구 (숫자 띄우기, 흔들림, 돌진, 베기, 배너 등)</summary>
    public sealed partial class RunView
    {
        static Vector3 WorldCenter(RectTransform rt)
        {
            var corners = new Vector3[4];
            rt.GetWorldCorners(corners);
            return (corners[0] + corners[2]) / 2f;
        }

        void Float(RectTransform target, string text, Color color, int size, float dx = 0f)
        {
            if (target == null) return;
            var label = UiKit.Label(fx, text, size, color, TextAnchor.MiddleCenter, FontStyle.Bold);
            label.gameObject.AddComponent<Outline>().effectColor = new Color(0f, 0f, 0f, 0.85f);
            var rt = label.rectTransform;
            rt.anchorMin = UiKit.Center;
            rt.anchorMax = UiKit.Center;
            rt.sizeDelta = new Vector2(500, size + 20);
            rt.position = WorldCenter(target);
            rt.anchoredPosition += new Vector2(dx + UnityEngine.Random.Range(-30f, 30f), 0f);
            StartCoroutine(FloatRoutine(label));
        }

        IEnumerator FloatRoutine(Text label)
        {
            var rt = label.rectTransform;
            Vector2 start = rt.anchoredPosition;
            Color c = label.color;
            const float duration = 1.1f;
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                if (label == null) yield break;
                float p = t / duration;
                rt.anchoredPosition = start + new Vector2(0f, 90f * (1f - (1f - p) * (1f - p)));
                c.a = p < 0.5f ? 1f : 1f - (p - 0.5f) / 0.5f;
                label.color = c;
                yield return null;
            }
            if (label != null) Destroy(label.gameObject);
        }

        void Shake(RectTransform target, float delay = 0f, float strength = 14f, float duration = ShakeTime)
        {
            if (target != null) StartCoroutine(ShakeRoutine(target, delay, strength, duration));
        }

        IEnumerator ShakeRoutine(RectTransform rt, float delay, float maxStrength, float duration)
        {
            if (delay > 0f) yield return new WaitForSeconds(delay);
            if (rt == null) yield break;
            Vector2 origin = rt.anchoredPosition;
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                if (rt == null) yield break;
                float strength = maxStrength * (1f - t / duration);
                rt.anchoredPosition = origin + UnityEngine.Random.insideUnitCircle * strength;
                yield return null;
            }
            if (rt != null) rt.anchoredPosition = origin;
        }

        // ---------------------------------------------------------------- 공격 연출

        const float ImpactDelay = 0.11f;   // 달려든 뒤 맞는 순간까지
        const float ShakeTime = 0.3f;
        const float ComboShakeTime = 0.12f;   // 연타일 때의 흔들림 (다음 대가 오기 전에 제자리로 돌아와야 한다)
        const float ComboInterval = 0.2f;     // 연타의 한 대와 한 대 사이
        const float EnemyInterval = 0.6f;     // 한 넋의 마지막 타격에서 다음 넋이 움직일 때까지
        const float HitInterval = 0.34f;   // 한 턴에 여러 번 맞을 때 사이 간격 (흔들림이 겹치지 않게 흔들림 시간보다 길게)

        /// <summary>
        /// 달래가 한 대 맞는 연출. 방어로 막은 양이 있으면 푸른 막이 받아 내고(다 막으면 가볍게 밀림),
        /// 뚫고 들어온 피해가 있으면 막이 깨지고 붉게 맞는다.
        /// </summary>
        void PlayerHitFx(int damage, int absorbed, float delay, bool combo = false, float dx = 0f)
        {
            float shakeTime = combo ? ComboShakeTime : ShakeTime;
            int through = damage - absorbed;
            if (absorbed > 0)
            {
                ShieldHit(playerRt, through > 0, delay);
                FloatLater(playerRt, through > 0 ? $"방어 깨짐 -{absorbed}" : $"막음 {absorbed}", Pal.Ward, 38, delay, dx);
            }

            if (through > 0)
            {
                float d = absorbed > 0 ? delay + 0.06f : delay;   // 막이 깨진 다음에 맞는다
                Burst(playerRt, Pal.Han, d);
                HitTint(playerRt, Pal.Danger, d);
                Shake(playerRt, d, 14f, shakeTime);
                StartCoroutine(Delayed(d, () => { if (dallae != null) dallae.Play(FigurePose.Hit); }));   // 예약은 하나만 담기므로 맞는 순간에 부른다
                StartCoroutine(Delayed(d, () => Flash(Pal.Danger, combo ? 0.08f : 0.28f)));   // 연타는 화면이 연달아 번쩍이지 않게 옅게
                FloatLater(sanityRt, $"정신력 -{through}", Pal.Danger, 44, d, dx);
            }
            else
            {
                Shake(playerRt, delay, 5f, shakeTime);   // 다 막았을 때는 살짝 밀리기만 한다
            }
        }

        IEnumerator Delayed(float delay, Action action)
        {
            if (delay > 0f) yield return new WaitForSeconds(delay);
            action();
        }

        void FloatLater(RectTransform target, string text, Color color, int size, float delay, float dx = 0f)
        {
            StartCoroutine(Delayed(delay, () => Float(target, text, color, size, dx)));
        }

        /// <summary>달래를 감싼 방어막이 공격을 받는다. broken이면 깨져 조각이 흩어진다.</summary>
        void ShieldHit(RectTransform target, bool broken, float delay)
        {
            if (target != null) StartCoroutine(ShieldRoutine(target, broken, delay));
        }

        IEnumerator ShieldRoutine(RectTransform target, bool broken, float delay)
        {
            if (delay > 0f) yield return new WaitForSeconds(delay);
            if (target == null) yield break;
            Vector3 center = WorldCenter(target);

            var shield = UiKit.Dot(fx, Pal.A(Pal.Ward, 0.5f), "ShieldHit");
            var srt = shield.rectTransform;
            srt.anchorMin = UiKit.Center;
            srt.anchorMax = UiKit.Center;
            srt.sizeDelta = new Vector2(240f, 240f);   // 방어막 크기와 같게
            srt.position = center;
            shield.transform.SetAsFirstSibling();

            var ring = UiKit.Dot(shield.transform, Pal.A(Color.white, 0.6f), "Ring");
            UiKit.Fill(ring.rectTransform, 30, 30, 30, 30);

            // 깨질 때는 조각이 사방으로 튄다
            var shards = new List<RectTransform>();
            var dirs = new List<Vector2>();
            if (broken)
            {
                const int count = 9;
                for (int i = 0; i < count; i++)
                {
                    float angle = (i / (float)count) * Mathf.PI * 2f + UnityEngine.Random.Range(-0.2f, 0.2f);
                    var piece = UiKit.Panel(fx, Pal.A(Color.Lerp(Pal.Ward, Color.white, 0.4f), 0.95f), "Shard", false);
                    var prt = piece.rectTransform;
                    prt.anchorMin = UiKit.Center;
                    prt.anchorMax = UiKit.Center;
                    prt.sizeDelta = new Vector2(UnityEngine.Random.Range(18f, 34f), UnityEngine.Random.Range(6f, 12f));
                    prt.position = center;
                    prt.localRotation = Quaternion.Euler(0f, 0f, angle * Mathf.Rad2Deg + 90f);
                    shards.Add(prt);
                    dirs.Add(new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)));
                }
            }

            float duration = broken ? 0.45f : 0.35f;
            Vector2 shieldPos = srt.anchoredPosition;
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                if (shield == null) yield break;
                float p = t / duration;
                if (broken)
                {
                    srt.localScale = Vector3.one * (1f + 0.35f * p);
                    shield.color = Pal.A(Pal.Ward, 0.5f * (1f - p) * (1f - p));
                }
                else
                {
                    // 공격 쪽(오른쪽)에서 받아 내며 출렁인다
                    srt.localScale = Vector3.one * (1f + 0.08f * Mathf.Sin(p * Mathf.PI));
                    srt.anchoredPosition = shieldPos + new Vector2(-10f * Mathf.Sin(p * Mathf.PI), 0f);
                    shield.color = Pal.A(Pal.Ward, 0.5f * (1f - p));
                }
                ring.color = Pal.A(Color.white, 0.6f * Mathf.Max(0f, 1f - p * 2.5f));

                for (int i = 0; i < shards.Count; i++)
                {
                    if (shards[i] == null) continue;
                    shards[i].position = center;
                    shards[i].anchoredPosition += dirs[i] * (150f + 40f * (i % 3)) * (1f - (1f - p) * (1f - p))
                                                  + new Vector2(0f, -60f * p * p);   // 살짝 떨어진다
                    var img = shards[i].GetComponent<Image>();
                    var c = img.color;
                    c.a = 0.95f * (1f - p);
                    img.color = c;
                }
                yield return null;
            }

            if (shield != null) Destroy(shield.gameObject);
            foreach (var s in shards) if (s != null) Destroy(s.gameObject);
        }

        /// <summary>상대 쪽으로 달려들었다가 돌아온다. dir: +1 오른쪽(달래→넋), -1 왼쪽(넋→달래)</summary>
        void Lunge(RectTransform rt, float dir, float distance)
        {
            if (rt != null) StartCoroutine(LungeRoutine(rt, dir, distance));
        }

        IEnumerator LungeRoutine(RectTransform rt, float dir, float distance)
        {
            Vector2 origin = rt.anchoredPosition;
            const float outTime = 0.11f, backTime = 0.22f;
            for (float t = 0f; t < outTime + backTime; t += Time.deltaTime)
            {
                if (rt == null) yield break;
                float k = t < outTime
                    ? 1f - (1f - t / outTime) * (1f - t / outTime)          // 빠르게 나갔다가
                    : 1f - (t - outTime) / backTime;                       // 천천히 돌아온다
                rt.anchoredPosition = origin + new Vector2(dir * distance * k, 10f * Mathf.Sin(k * Mathf.PI));
                rt.localScale = Vector3.one * (1f + 0.06f * k);
                yield return null;
            }
            if (rt == null) yield break;
            rt.anchoredPosition = origin;
            rt.localScale = Vector3.one;
        }

        /// <summary>제자리에서 살짝 뛰어오른다 (공격이 아닌 카드)</summary>
        void Hop(RectTransform rt)
        {
            if (rt != null) StartCoroutine(HopRoutine(rt));
        }

        IEnumerator HopRoutine(RectTransform rt)
        {
            Vector2 origin = rt.anchoredPosition;
            const float duration = 0.25f;
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                if (rt == null) yield break;
                rt.anchoredPosition = origin + new Vector2(0f, 18f * Mathf.Sin(t / duration * Mathf.PI));
                yield return null;
            }
            if (rt != null) rt.anchoredPosition = origin;
        }

        /// <summary>맞은 쪽 그림 위에 색을 잠깐 덮는다</summary>
        void HitTint(RectTransform target, Color color, float delay)
        {
            if (target != null) StartCoroutine(HitTintRoutine(target, color, delay));
        }

        IEnumerator HitTintRoutine(RectTransform target, Color color, float delay)
        {
            if (delay > 0f) yield return new WaitForSeconds(delay);
            if (target == null) yield break;
            var img = UiKit.Panel(target, Pal.A(color, 0.7f), "HitTint", false);
            img.sprite = UiKit.Soft;   // 네모 대신 번지는 빛 (액자 없는 넋에도 어울리게)
            UiKit.Fill(img.rectTransform, -40, -40, -40, -40);
            yield return FadeRoutine(img, 0.25f, 0f);
        }

        /// <summary>넋 위로 비스듬한 빛줄기가 지나간다 (달래의 공격)</summary>
        void Slash(RectTransform target, Color color, float delay)
        {
            if (target != null) StartCoroutine(SlashRoutine(target, color, delay));
        }

        IEnumerator SlashRoutine(RectTransform target, Color color, float delay)
        {
            if (delay > 0f) yield return new WaitForSeconds(delay);
            if (target == null) yield break;
            var img = UiKit.Panel(fx, color, "Slash", false);
            var rt = img.rectTransform;
            rt.anchorMin = UiKit.Center;
            rt.anchorMax = UiKit.Center;
            rt.sizeDelta = new Vector2(340f, 12f);
            rt.position = WorldCenter(target);
            rt.localRotation = Quaternion.Euler(0f, 0f, 35f);
            const float duration = 0.28f;
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                if (img == null) yield break;
                float p = t / duration;
                rt.localScale = new Vector3(Mathf.Min(1f, p * 3f), 1f - p * 0.6f, 1f);
                img.color = Pal.A(color, p < 0.35f ? 1f : 1f - (p - 0.35f) / 0.65f);
                yield return null;
            }
            if (img != null) Destroy(img.gameObject);
        }

        /// <summary>맞은 자리에서 둥근 파동이 퍼진다 (넋의 호소, 방어)</summary>
        void Burst(RectTransform target, Color color, float delay)
        {
            if (target != null) StartCoroutine(BurstRoutine(target, color, delay));
        }

        IEnumerator BurstRoutine(RectTransform target, Color color, float delay)
        {
            if (delay > 0f) yield return new WaitForSeconds(delay);
            if (target == null) yield break;
            var img = UiKit.Dot(fx, color, "Burst");
            var rt = img.rectTransform;
            rt.anchorMin = UiKit.Center;
            rt.anchorMax = UiKit.Center;
            rt.sizeDelta = new Vector2(160f, 160f);
            rt.position = WorldCenter(target);
            img.transform.SetAsFirstSibling();   // 숫자·툴팁보다 아래
            const float duration = 0.4f;
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                if (img == null) yield break;
                float p = t / duration;
                rt.localScale = Vector3.one * (0.7f + 1.5f * p);
                img.color = Pal.A(color, 0.55f * (1f - p));
                yield return null;
            }
            if (img != null) Destroy(img.gameObject);
        }

        void Flash(Color color, float alpha)
        {
            var img = UiKit.Panel(fx, Pal.A(color, alpha), "Flash", false);
            UiKit.Fill(img.rectTransform);
            img.transform.SetAsFirstSibling();
            StartCoroutine(FadeRoutine(img, 0.35f, 0f));
        }

        void Banner(string text, Color color)
        {
            var strip = UiKit.Panel(fx, Pal.A(Color.black, 0.7f), "Banner", false);
            var srt = strip.rectTransform;
            srt.anchorMin = new Vector2(0f, 0.5f);
            srt.anchorMax = new Vector2(1f, 0.5f);
            srt.pivot = new Vector2(0.5f, 0.5f);
            srt.sizeDelta = new Vector2(0f, 130f);
            srt.anchoredPosition = new Vector2(0f, 60f);
            var label = UiKit.FillLabel(strip.transform, text, 60, color, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiKit.Brush(label);
            label.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(2, -2);
            var group = strip.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            StartCoroutine(BannerRoutine(group));
        }

        IEnumerator BannerRoutine(CanvasGroup group)
        {
            const float duration = 1.4f;
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                if (group == null) yield break;
                float p = t / duration;
                group.alpha = p < 0.15f ? p / 0.15f : p > 0.7f ? 1f - (p - 0.7f) / 0.3f : 1f;
                yield return null;
            }
            if (group != null) Destroy(group.gameObject);
        }

        IEnumerator FadeRoutine(Image img, float duration, float delay)
        {
            if (delay > 0f) yield return new WaitForSeconds(delay);
            Color c = img.color;
            float startA = c.a;
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                if (img == null) yield break;
                c.a = startA * (1f - t / duration);
                img.color = c;
                yield return null;
            }
            if (img != null) Destroy(img.gameObject);
        }
    }
}
