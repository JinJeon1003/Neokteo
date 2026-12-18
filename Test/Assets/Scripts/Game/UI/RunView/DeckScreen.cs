using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Neokteo.Core;

namespace Neokteo.Game.UI
{
    /// <summary>RunView: 덱에서 카드 고르기(제거·강화·복제·변환)와 덱 보기 창</summary>
    public sealed partial class RunView
    {
        void BuildCardPick()
        {
            string titleText = run.PickMode == PickMode.Remove ? "없앨 카드를 고른다"
                : run.PickMode == PickMode.Upgrade ? "강화할 카드를 고른다"
                : run.PickMode == PickMode.Transform ? "바꿀 카드를 고른다 (같은 등급의 다른 카드로)" : "복제할 카드를 고른다";
            var title = UiKit.Label(screen, titleText, 40, Pal.Text, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiKit.Place(title.rectTransform, UiKit.TopCenter, new Vector2(0, -24), new Vector2(900, 52));
            if (run.PickMode == PickMode.Upgrade)
            {
                var hint = UiKit.Label(screen, "카드에 마우스를 올리면 강화 후 모습이 보인다", 20, Pal.TextDim);
                UiKit.Place(hint.rectTransform, UiKit.TopCenter, new Vector2(0, -76), new Vector2(900, 30));
            }

            var holder = UiKit.Rect(screen, "Grid");
            UiKit.Fill(holder, 40, 110, 40, 116);
            var content = UiKit.ScrollGrid(holder, CardWidget.GridSize, new Vector2(18, 18), 7);
            UiKit.Fill((RectTransform)content.parent);

            for (int i = 0; i < run.Deck.Count; i++)
            {
                var c = run.Deck[i];
                int index = i;
                bool pickable = run.IsPickable(c);
                var card = CardWidget.Build(content, c, CardWidget.GridSize, ArtFor(c), !pickable);
                UiKit.MakeClickable(card.GetComponent<Image>(), () => Do(() => run.PickDeckCard(index)), pickable);
                if (run.PickMode == PickMode.Upgrade && c.Upgraded != null)
                    AttachTooltip(card, $"<b>강화 후: {c.Upgraded.Name}</b>\n{UiText.CardDesc(c.Upgraded)}", false);
            }

            if (run.PickCancelable)
            {
                var cancel = UiKit.Btn(screen, "취소", Pal.Button, () => Do(run.CancelPick), 26);
                UiKit.Place((RectTransform)cancel.transform, UiKit.BottomCenter, new Vector2(0, 26), new Vector2(220, 64));
            }
        }


        void BuildDeckOverlay()
        {
            var backdrop = UiKit.Panel(overlay, Pal.A(Color.black, 0.82f), "Backdrop", false);
            UiKit.Fill(backdrop.rectTransform);
            backdrop.raycastTarget = true;   // 뒤 화면 클릭 막기

            var title = UiKit.Label(backdrop.transform, $"덱 {run.Deck.Count}장", 40, Pal.Text, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiKit.Place(title.rectTransform, UiKit.TopCenter, new Vector2(0f, -110), new Vector2(800, 52));

            var holder = UiKit.Rect(backdrop.transform, "Grid");
            UiKit.Fill(holder, 60, 120, 60, 180);
            var content = UiKit.ScrollGrid(holder, CardWidget.GridSize, new Vector2(18, 18), 7);
            UiKit.Fill((RectTransform)content.parent);
            foreach (var c in run.Deck) CardWidget.Build(content, c, CardWidget.GridSize, ArtFor(c));

            var close = UiKit.Btn(backdrop.transform, "닫기", Pal.Button, () => { showDeck = false; dirty = true; }, 26);
            UiKit.Place((RectTransform)close.transform, UiKit.BottomCenter, new Vector2(0f, 36), new Vector2(220, 64));
        }
    }
}
