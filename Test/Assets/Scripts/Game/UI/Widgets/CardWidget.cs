using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Neokteo.Core;

namespace Neokteo.Game.UI
{
    /// <summary>카드 프리팹(CardView)을 만들어 값을 채운다. 크기만 주면 안의 글자·배치는 비율로 맞춘다.</summary>
    public static class CardWidget
    {
        // 화면별 카드 크기. 꽃 틀 그림(폭:높이 약 1:1.5~1.58)을 1:1.55로 늘여 맞춘다.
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
            var card = UnityEngine.Object.Instantiate(UiLibrarySO.Instance.card, parent, false);
            card.Bind(c, size, art, dim);
            return (RectTransform)card.transform;
        }
    }
}
