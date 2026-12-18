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
            var title = UiKit.Label(screen, "장꾼의 짐", 44, Pal.Text, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiKit.Place(title.rectTransform, UiKit.TopCenter, new Vector2(0, -40), new Vector2(800, 56));
            var sub = UiKit.Label(screen, "\"좋은 물건 있수다. 값은 엽전으로.\"", 24, Pal.TextDim, TextAnchor.MiddleCenter, FontStyle.Italic);
            UiKit.Place(sub.rectTransform, UiKit.TopCenter, new Vector2(0, -100), new Vector2(800, 36));

            int n = run.ShopItems.Count;
            var size = CardWidget.ShopSize;
            float step = 236f;
            for (int i = 0; i < n; i++)
            {
                var item = run.ShopItems[i];
                int index = i;
                float x = (i - (n - 1) / 2f) * step;

                RectTransform view;
                if (item.Card != null)
                {
                    view = CardWidget.Build(screen, item.Card, size, ArtFor(item.Card), item.Sold);
                }
                else
                {
                    var rp = UiKit.Panel(screen, Pal.ShopItem, "Relic");
                    view = rp.rectTransform;
                    view.sizeDelta = size;
                    var icon = RelicIconFor(rp.transform, item.Relic, 96);
                    UiKit.Place(icon, UiKit.TopCenter, new Vector2(0, -24), new Vector2(96, 96));
                    var rn = UiKit.Label(rp.transform, item.Relic.Name, 24, Pal.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
                    UiKit.Place(rn.rectTransform, UiKit.TopCenter, new Vector2(0, -130), new Vector2(184, 34));
                    var rd = UiKit.Label(rp.transform, item.Relic.Description, 19, Pal.Text);
                    UiKit.Place(rd.rectTransform, UiKit.TopCenter, new Vector2(0, -170), new Vector2(180, 100));
                    if (item.Sold) rp.gameObject.AddComponent<CanvasGroup>().alpha = 0.45f;
                }
                UiKit.Place(view, UiKit.Center, new Vector2(x, 70), size);

                bool canBuy = !item.Sold && run.Gold >= item.Price;
                string price = item.Sold ? "품절" : $"{item.Price}냥";
                var buy = UiKit.Btn(screen, price, Pal.ButtonBuy, () => Do(() => run.BuyItem(index)), 24, canBuy);
                UiKit.Place((RectTransform)buy.transform, UiKit.Center, new Vector2(x, -132), new Vector2(170, 52));
            }

            float by = 70f;
            var remove = UiKit.Btn(screen, $"카드 제거 ({run.RemovePrice}냥)", Pal.Button, () => Do(() => run.BuyRemove()), 24,
                                   run.Gold >= run.RemovePrice);
            UiKit.Place((RectTransform)remove.transform, UiKit.BottomCenter, new Vector2(-380, by), new Vector2(300, 66));
            var purify = UiKit.Btn(screen, $"굿값 치르기: 동티 -{run.Rules.PurifyAmount} ({run.PurifyPrice}냥)", Pal.ButtonCool,
                                   () => Do(() => run.BuyPurify()), 22, run.PurifyAvailable && run.Gold >= run.PurifyPrice);
            UiKit.Place((RectTransform)purify.transform, UiKit.BottomCenter, new Vector2(0, by), new Vector2(400, 66));
            var leave = UiKit.Btn(screen, "떠나기", Pal.ButtonWarm, () => Do(run.LeaveShop), 26);
            UiKit.Place((RectTransform)leave.transform, UiKit.BottomCenter, new Vector2(360, by), new Vector2(220, 66));
        }
    }
}
