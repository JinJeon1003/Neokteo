using System;
using UnityEngine;
using UnityEngine.UI;
using Neokteo.Core;

namespace Neokteo.Game.UI
{
    /// <summary>
    /// 카드 프리팹 한 장. 배치는 프리팹(폭 DesignWidth)에 있고, 여기서는 값만 채운다.
    /// 안쪽(content)을 통째로 줄이고 키워 화면별 크기에 맞춘다. 맨 위 Image는 클릭·툴팁을 받는 투명 판이다.
    /// </summary>
    public sealed class CardView : MonoBehaviour
    {
        [Serializable]
        public struct FrameSkin { public CardType type; public Sprite sprite; }

        public const float DesignWidth = 260f;   // 가장 크게 쓰는 카드 보상 크기 (줄이기만 해서 글자가 흐려지지 않게)
        const int NameMax = 29, NameMin = 16;    // 이름 글자 크기

        [SerializeField] RectTransform content;
        [SerializeField] CanvasGroup contentGroup;
        [SerializeField] Image frame;
        [SerializeField] Image nameBand;
        [SerializeField] Text nameLabel;
        [SerializeField] Image art;
        [SerializeField] Text artGlyph;          // 그림이 없을 때의 종류 한자
        [SerializeField] Text typeLabel;
        [SerializeField] Text desc;
        [SerializeField] Image[] gems;           // 네 모서리 등급 장식 (고급 은빛, 희귀 금빛)
        [SerializeField] GameObject cost;
        [SerializeField] Text costLabel;
        [SerializeField] EmotionBadgeView emotion;
        [SerializeField] FrameSkin[] frames;     // 종류별 틀

        public void Bind(CardDef c, Vector2 size, Sprite artSprite, bool dim)
        {
            ((RectTransform)transform).sizeDelta = size;
            float scale = size.x / DesignWidth;
            content.localScale = new Vector3(scale, scale, 1f);
            contentGroup.alpha = dim ? 0.45f : 1f;

            var color = UiText.TypeColor(c.Type);
            foreach (var f in frames)
                if (f.type == c.Type)
                {
                    frame.sprite = f.sprite;
                    frame.pixelsPerUnitMultiplier = f.sprite.rect.width / DesignWidth;   // 테두리 굵기를 카드 폭에 맞춘다
                }

            nameBand.color = Pal.A(color, 0.9f);
            nameLabel.text = c.Name;
            // 긴 이름은 한 줄에 들어가게 줄인다 (한글 한 글자 폭 ≈ 글자 크기)
            nameLabel.fontSize = Mathf.Clamp(Mathf.RoundToInt(nameBand.rectTransform.rect.width / Mathf.Max(1, c.Name.Length)), NameMin, NameMax);

            art.sprite = artSprite;
            art.color = artSprite != null ? Color.white : Pal.Mul(color, 0.55f);
            artGlyph.gameObject.SetActive(artSprite == null);
            artGlyph.text = UiText.TypeGlyph(c.Type);

            bool graded = c.Grade != CardGrade.Common && c.Type != CardType.Curse;
            string typeLine = UiText.TypeName(c.Type);
            if (c.MatchEmotion.HasValue) typeLine += " · " + DebugText.EmotionName(c.MatchEmotion.Value);
            if (graded) typeLine += " · " + UiText.GradeName(c.Grade);
            typeLabel.text = typeLine;
            desc.text = UiText.CardDesc(c);

            bool rare = c.Grade == CardGrade.Rare;
            foreach (var gem in gems)
            {
                gem.gameObject.SetActive(graded);
                gem.color = rare ? Pal.GradeRare : Pal.GradeUncommon;
                gem.rectTransform.sizeDelta = Vector2.one * (rare ? 14.3f : 11.7f);
            }

            cost.SetActive(!c.Unplayable);
            costLabel.text = c.Cost.ToString();
            emotion.gameObject.SetActive(c.MatchEmotion.HasValue);
            if (c.MatchEmotion.HasValue) emotion.Bind(c.MatchEmotion.Value);
        }
    }
}
