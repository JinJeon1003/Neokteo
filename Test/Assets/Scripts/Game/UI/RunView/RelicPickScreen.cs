using UnityEngine;
using UnityEngine.UI;
using Neokteo.Core;

namespace Neokteo.Game.UI
{
    /// <summary>RunView: 막 보스를 이긴 뒤 유물 하나를 고르는 화면</summary>
    public sealed partial class RunView
    {
        void BuildRelicPick()
        {
            var title = UiKit.Label(screen, "보스의 유물", 44, Pal.Text, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiKit.Place(title.rectTransform, UiKit.TopCenter, new Vector2(0, -60), new Vector2(800, 56));
            string sub = "풀려난 한이 남긴 물건 중 하나를 고른다";
            if (run.LastGold > 0) sub += $"   ·   엽전 +{run.LastGold}";
            var subLabel = UiKit.Label(screen, sub, 24, Pal.TextDim);
            UiKit.Place(subLabel.rectTransform, UiKit.TopCenter, new Vector2(0, -120), new Vector2(900, 36));

            int n = run.RelicChoices.Count;
            var size = new Vector2(260, 320);
            for (int i = 0; i < n; i++)
            {
                var relic = run.RelicChoices[i];
                int index = i;
                var rp = UiKit.Panel(screen, Pal.ShopItem, "Relic");
                var view = rp.rectTransform;
                var icon = RelicIconFor(rp.transform, relic, 104);
                UiKit.Place(icon, UiKit.TopCenter, new Vector2(0, -28), new Vector2(104, 104));
                var rn = UiKit.Label(rp.transform, relic.Name, 26, Pal.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
                UiKit.Place(rn.rectTransform, UiKit.TopCenter, new Vector2(0, -146), new Vector2(240, 36));
                var rd = UiKit.Label(rp.transform, relic.Description, 20, Pal.Text);
                UiKit.Place(rd.rectTransform, UiKit.TopCenter, new Vector2(0, -192), new Vector2(220, 116));
                UiKit.Place(view, UiKit.Center, new Vector2((i - (n - 1) / 2f) * 320f, 10), size);
                UiKit.MakeClickable(rp, () => Do(() => run.PickRelic(index)));
                UiKit.HoverGrow(view, 1.06f);
            }

            var skip = UiKit.Btn(screen, "받지 않기", Pal.Button, () => Do(run.SkipRelic), 26);
            UiKit.Place((RectTransform)skip.transform, UiKit.BottomCenter, new Vector2(0, 90), new Vector2(240, 70));
        }
    }
}
