using UnityEngine;
using UnityEngine.UI;
using Neokteo.Core;

namespace Neokteo.Game.UI
{
    /// <summary>감정 표식 프리팹: 먹색 테두리 원 + 감정 색 + 한자</summary>
    public sealed class EmotionBadgeView : MonoBehaviour
    {
        [SerializeField] Image fill;
        [SerializeField] Text glyph;

        public void Bind(Emotion e)
        {
            fill.color = Pal.Emotion(e);
            glyph.text = Pal.EmotionGlyph(e);
            glyph.fontSize = Mathf.Max(8, Mathf.RoundToInt(((RectTransform)transform).sizeDelta.x * 0.5f));
        }
    }
}
