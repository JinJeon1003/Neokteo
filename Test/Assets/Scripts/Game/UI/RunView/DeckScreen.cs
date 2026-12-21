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
            var v = Instantiate(UiLibrarySO.Instance.cardPick, screen, false);
            v.title.text = run.PickMode == PickMode.Remove ? "없앨 카드를 고른다"
                : run.PickMode == PickMode.Upgrade ? "강화할 카드를 고른다"
                : run.PickMode == PickMode.Transform ? "바꿀 카드를 고른다 (같은 등급의 다른 카드로)" : "복제할 카드를 고른다";
            v.upgradeHint.SetActive(run.PickMode == PickMode.Upgrade);

            for (int i = 0; i < run.Deck.Count; i++)
            {
                var c = run.Deck[i];
                int index = i;
                bool pickable = run.IsPickable(c);
                var card = CardWidget.Build(v.grid, c, CardWidget.GridSize, ArtFor(c), !pickable);
                UiKit.MakeClickable(card.GetComponent<Image>(), () => Do(() => run.PickDeckCard(index)), pickable);
                if (run.PickMode == PickMode.Upgrade && c.Upgraded != null)
                    AttachTooltip(card, $"<b>강화 후: {c.Upgraded.Name}</b>\n{UiText.CardDesc(c.Upgraded)}", false);
            }

            v.cancel.gameObject.SetActive(run.PickCancelable);
            v.cancel.OnClick(() => Do(run.CancelPick));
        }

        void BuildDeckOverlay()
        {
            var v = Instantiate(UiLibrarySO.Instance.deck, overlay, false);
            v.title.text = $"덱 {run.Deck.Count}장";
            foreach (var c in run.Deck) CardWidget.Build(v.grid, c, CardWidget.GridSize, ArtFor(c));
            v.close.OnClick(() => { showDeck = false; dirty = true; });
        }
    }
}
