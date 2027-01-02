using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Neokteo.Core;

namespace Neokteo.Game.UI
{
    /// <summary>RunView: 장꾼(상점) 화면</summary>
    public sealed partial class RunView
    {
        void BuildShop()
        {
            var v = Instantiate(UiLibrarySO.Instance.shop, screen, false);
            for (int i = 0; i < run.ShopItems.Count; i++)
            {
                var item = run.ShopItems[i];
                int index = i;
                var slot = UiKit.Clone(v.slot);
                slot.relic.gameObject.SetActive(item.Card == null);
                if (item.Card != null) CardWidget.Build(slot.cardHolder, item.Card, CardWidget.ShopSize, ArtFor(item.Card), item.Sold);
                else BindRelicItem(slot.relic, item.Relic, item.Sold);
                slot.buy.Label.text = item.Sold ? "품절" : $"{item.Price}냥";
                slot.buy.OnClick(() => Do(() => run.BuyItem(index)), !item.Sold && run.Gold >= item.Price);
            }

            v.remove.Label.text = $"카드 제거 ({run.RemovePrice}냥)";
            v.remove.OnClick(() => Do(() => run.BuyRemove()), run.Gold >= run.RemovePrice);
            v.purify.Label.text = $"굿값 치르기: 동티 -{run.Rules.PurifyAmount} ({run.PurifyPrice}냥)";
            v.purify.OnClick(() => Do(() => run.BuyPurify()), run.PurifyAvailable && run.Gold >= run.PurifyPrice);
            v.leave.OnClick(() => Do(run.LeaveShop));
        }
    }
}
