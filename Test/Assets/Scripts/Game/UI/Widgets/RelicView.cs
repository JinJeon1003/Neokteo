using UnityEngine;
using UnityEngine.UI;
using Neokteo.Core;

namespace Neokteo.Game.UI
{
    /// <summary>유물 패 프리팹: 종류별 링 안에 그림 또는 한자 한 글자. 맨 위 Image는 툴팁·클릭을 받는 투명 판이다.</summary>
    public sealed class RelicView : MonoBehaviour
    {
        [SerializeField] Image ring;
        [SerializeField] Image art;
        [SerializeField] Text glyph;
        [SerializeField] Sprite startRing, combatRing, eventRing;   // 시작 보너스 금 · 전투 발동 빨강 · 이벤트 전용 파랑

        public void Bind(RelicDef relic, float size, Sprite artSprite, string glyphText)
        {
            ring.sprite = relic.EventOnly ? eventRing : relic.Effect >= RelicEffectType.MatchWard ? combatRing : startRing;
            art.gameObject.SetActive(artSprite != null);
            glyph.gameObject.SetActive(artSprite == null);
            art.sprite = artSprite;
            glyph.text = glyphText;
            glyph.fontSize = Mathf.Max(10, Mathf.RoundToInt(size * 0.42f));
            glyph.color = Color.Lerp(Pal.Ink, RelicIcon.RimColor(relic), 0.45f);
        }
    }
}
