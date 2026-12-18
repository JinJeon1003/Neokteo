using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Neokteo.Core;

namespace Neokteo.Game.UI
{
    /// <summary>카드 한 장을 그린다. 크기만 주면 안의 글자·배치는 비율로 맞춘다.</summary>
    public static class CardWidget
    {
        // 화면별 카드 크기. 그림 틀(폭:높이 약 1:1.66)에 가깝게 1:1.55로 맞춘다.
        public const float Aspect = 1.55f;
        public static readonly Vector2 HandSize = Size(200f);     // 손패
        public static readonly Vector2 RewardSize = Size(260f);   // 카드 보상
        public static readonly Vector2 ShopSize = Size(200f);     // 상점
        public static readonly Vector2 GridSize = Size(180f);     // 덱 보기·카드 고르기
        public static readonly Vector2 SmallSize = Size(160f);    // 치트 창

        public static Vector2 Size(float width) { return new Vector2(width, Mathf.Round(width * Aspect)); }

        /// <param name="art">카드 그림. null이면 종류 한자로 대신한다.</param>
        public static RectTransform Build(Transform parent, CardDef c, Vector2 size, Sprite art, bool dim = false)
        {
            float k = size.x / 200f;   // 기준 카드 폭 200
            var frameColor = UiText.TypeColor(c.Type);

            bool curse = c.Type == CardType.Curse;
            var frame = UiKit.Panel(parent, frameColor, "Card");
            var rt = frame.rectTransform;
            rt.sizeDelta = size;
            frame.raycastTarget = true;
            var drop = frame.gameObject.AddComponent<Shadow>();   // 바닥에 드리운 그림자
            drop.effectColor = new Color(0f, 0f, 0f, 0.45f);
            drop.effectDistance = new Vector2(3f * k, -5f * k);

            // 그림 틀 (Resources/Image의 카드 틀 조각). 있으면 그 위에 글자만 올리고, 없으면 예전 도형 틀.
            string frameKey = UiArt.CardFrame(c.Type);
            var frameSprite = frameKey != null ? UiArt.Get(frameKey) : null;
            bool art9 = frameSprite != null;
            float s = art9 ? size.x / frameSprite.rect.width : 1f;   // 조각 픽셀 → 화면 단위 (폭을 카드에 맞춘다)
            if (art9) UiArt.ApplySliced(frame, frameKey, UiArt.CardFrameBorder, s);

            // 부적 종이: 한지 바탕 + 결 + 안쪽 겹테두리 (그림 틀이면 틀의 한지를 그대로 쓴다)
            var inner = UiKit.Panel(frame.transform, art9 ? Color.clear : curse ? Pal.CardCurseInner : Pal.Parchment, "Inner");
            if (art9)
            {
                var ins = UiArt.CardFrameInset;
                UiKit.Fill(inner.rectTransform, ins.x * s, ins.y * s, ins.z * s, ins.w * s);
            }
            else UiKit.Fill(inner.rectTransform, 7 * k, 7 * k, 7 * k, 7 * k);
            Color ink = curse && !art9 ? Pal.Text : Pal.Ink;   // 그림 틀은 한지라서 저주도 먹색 글자

            var grain = UiKit.Panel(inner.transform, Pal.A(curse ? Color.black : Pal.Ink, curse ? 0.25f : 0.09f), "Grain", false);
            grain.sprite = UiKit.Paper;
            grain.type = Image.Type.Tiled;
            UiKit.Fill(grain.rectTransform);
            grain.enabled = !art9;

            var line = UiKit.Panel(inner.transform, Pal.A(frameColor, curse ? 0.9f : 0.7f), "Line", false);
            line.sprite = UiKit.RoundedRing;
            line.type = Image.Type.Sliced;
            line.pixelsPerUnitMultiplier = 1.6f / Mathf.Max(0.5f, k);   // 선 굵기를 카드 크기에 비례시킨다
            UiKit.Fill(line.rectTransform, 4 * k, 4 * k, 4 * k, 4 * k);
            line.enabled = !art9;

            // 네 모서리의 작은 마름모 장식 (등급: 일반은 종류 색, 고급은 은빛, 희귀는 금빛으로 조금 크게)
            bool graded = c.Grade != CardGrade.Common && !curse;
            Color gemColor = c.Grade == CardGrade.Rare ? Pal.GradeRare : c.Grade == CardGrade.Uncommon ? Pal.GradeUncommon : frameColor;
            float gemSize = c.Grade == CardGrade.Rare ? 11f : graded ? 9f : 7f;
            if (graded && !art9)
            {
                // 바깥 테두리에 등급 색 테를 한 겹 더 두른다
                var rim = UiKit.Panel(frame.transform, Pal.A(gemColor, c.Grade == CardGrade.Rare ? 0.95f : 0.8f), "GradeRim", false);
                rim.sprite = UiKit.RoundedRing;
                rim.type = Image.Type.Sliced;
                rim.pixelsPerUnitMultiplier = 1.2f / Mathf.Max(0.5f, k);
                UiKit.Fill(rim.rectTransform, 1f * k, 1f * k, 1f * k, 1f * k);
            }
            var corners = new[] { UiKit.TopLeft, UiKit.TopRight, UiKit.BottomLeft, UiKit.BottomRight };
            foreach (var corner in corners)
            {
                if (art9 && !graded) break;   // 그림 틀에는 장식이 있으니 등급 표시용으로만 둔다
                var gem = UiKit.Panel(inner.transform, gemColor, "Corner", false);
                var grt = gem.rectTransform;
                grt.anchorMin = grt.anchorMax = corner;
                grt.pivot = UiKit.Center;
                grt.anchoredPosition = new Vector2(corner.x > 0.5f ? -9f * k : 9f * k, corner.y > 0.5f ? -9f * k : 9f * k);
                grt.sizeDelta = new Vector2(gemSize * k, gemSize * k);
                grt.localRotation = Quaternion.Euler(0f, 0f, 45f);
            }

            // 이름 띠
            var nameBand = UiKit.Panel(inner.transform, Pal.A(frameColor, 0.9f), "NameBand");
            UiKit.Span(nameBand.rectTransform, new Vector2(0f, 0.85f), new Vector2(1f, 1f));
            nameBand.rectTransform.offsetMin = new Vector2(16f * k, 0f);   // 겹테두리와 모서리 장식이 보이게 안쪽으로
            nameBand.rectTransform.offsetMax = new Vector2(-16f * k, (art9 ? -13f : -8f) * k);   // 그림 틀은 위 장식 아래로
            // 긴 이름은 한 줄에 들어가게 글자를 줄인다 (한글 한 글자 폭 ≈ 글자 크기, 띠 높이로 재면 짧은 이름까지 작아져서 폭으로만 잰다)
            float bandWidth = size.x - (art9 ? (UiArt.CardFrameInset.x + UiArt.CardFrameInset.z) * s : 14f * k) - 36f * k;
            int nameSize = Mathf.RoundToInt(Mathf.Clamp(bandWidth / Mathf.Max(1, c.Name.Length), 12f * k, 22f * k));
            var nameLabel = UiKit.FillLabel(nameBand.transform, c.Name, nameSize, Pal.Text, TextAnchor.MiddleCenter, FontStyle.Bold, 2);
            nameLabel.horizontalOverflow = HorizontalWrapMode.Overflow;

            // 그림 칸
            var artBox = UiKit.Panel(inner.transform, Pal.Mul(frameColor, 0.55f), "Art", false);
            var art_rt = artBox.rectTransform;
            art_rt.anchorMin = new Vector2(0.06f, 0.49f);
            art_rt.anchorMax = new Vector2(0.94f, 0.83f);
            art_rt.offsetMin = Vector2.zero;
            art_rt.offsetMax = Vector2.zero;
            if (art != null)
            {
                artBox.sprite = art;
                artBox.color = Color.white;
                artBox.preserveAspect = true;
            }
            else
            {
                UiKit.FillLabel(artBox.transform, UiText.TypeGlyph(c.Type), Mathf.RoundToInt(64 * k), Pal.A(Pal.Text, 0.55f));
            }

            // 종류 · 감정
            string typeLine = UiText.TypeName(c.Type);
            if (c.MatchEmotion.HasValue) typeLine += " · " + DebugText.EmotionName(c.MatchEmotion.Value);
            if (graded) typeLine += " · " + UiText.GradeName(c.Grade);
            var typeLabel = UiKit.Label(inner.transform, typeLine, Mathf.RoundToInt(16 * k), Pal.A(ink, 0.7f));
            UiKit.Span(typeLabel.rectTransform, new Vector2(0f, 0.41f), new Vector2(1f, 0.49f));

            // 설명 (그림 틀 아래쪽 구름 무늬 위에서도 읽히게 한지 바탕을 깐다)
            if (art9)
            {
                var back = UiKit.Panel(inner.transform, Pal.A(Pal.Parchment, 0.82f), "DescBack");
                UiKit.Span(back.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0.41f));
                back.rectTransform.offsetMin = new Vector2(2 * k, 2 * k);
                back.rectTransform.offsetMax = new Vector2(-2 * k, 0f);
            }
            var desc = UiKit.Label(inner.transform, UiText.CardDesc(c), Mathf.RoundToInt(19 * k), ink);
            var drt = desc.rectTransform;
            drt.anchorMin = new Vector2(0f, 0f);
            drt.anchorMax = new Vector2(1f, 0.41f);
            drt.offsetMin = new Vector2(8 * k, 6 * k);
            drt.offsetMax = new Vector2(-8 * k, 0);
            desc.verticalOverflow = VerticalWrapMode.Truncate;
            desc.resizeTextForBestFit = true;
            desc.resizeTextMinSize = Mathf.RoundToInt(11 * k);
            desc.resizeTextMaxSize = Mathf.RoundToInt(19 * k);

            // 신력 비용 (왼쪽 위 원)
            if (!c.Unplayable)
            {
                var flame = UiArt.Icon(frame.transform, UiArt.CostIcon, "Cost");   // 푸른 불 아이콘, 없으면 동그라미
                if (flame != null)
                {
                    UiKit.Place(flame.rectTransform, UiKit.TopLeft, new Vector2(-10 * k, 14 * k), new Vector2(48 * k, 62 * k));
                    var num = UiKit.FillLabel(flame.transform, c.Cost.ToString(), Mathf.RoundToInt(26 * k), Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
                    num.rectTransform.offsetMax = new Vector2(0f, -14 * k);   // 불꽃 아래쪽 둥근 곳에
                    var o = num.gameObject.AddComponent<Outline>();
                    o.effectColor = Pal.A(Color.black, 0.8f);
                    o.effectDistance = new Vector2(1.2f, -1.2f) * k;
                }
                else
                {
                    var cost = UiKit.Dot(frame.transform, Pal.Power, "Cost");
                    UiKit.Place(cost.rectTransform, UiKit.TopLeft, new Vector2(-8 * k, 8 * k), new Vector2(46 * k, 46 * k));
                    UiKit.FillLabel(cost.transform, c.Cost.ToString(), Mathf.RoundToInt(26 * k), Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
                }
            }

            // 감정 표식 (오른쪽 위, 한자 배지)
            if (c.MatchEmotion.HasValue)
            {
                var emo = UiKit.EmotionBadge(frame.transform, c.MatchEmotion.Value, 38 * k);
                UiKit.Place(emo, UiKit.TopRight, new Vector2(8 * k, 8 * k), emo.sizeDelta);
            }

            if (dim)
            {
                var group = frame.gameObject.AddComponent<CanvasGroup>();
                group.alpha = 0.45f;
            }
            return rt;
        }
    }
}
