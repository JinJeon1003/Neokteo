using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Neokteo.Core;

namespace Neokteo.Game.UI
{
    /// <summary>RunView: 카드 보상 화면</summary>
    public sealed partial class RunView
    {
        void BuildReward()
        {
            var title = UiKit.Label(screen, "카드 보상", 44, Pal.Text, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiKit.Place(title.rectTransform, UiKit.TopCenter, new Vector2(0, -60), new Vector2(800, 56));
            string sub = "한 장을 덱에 넣거나 건너뛴다";
            if (run.LastGold > 0) sub += $"   ·   엽전 +{run.LastGold}";
            var subLabel = UiKit.Label(screen, sub, 24, Pal.TextDim);
            UiKit.Place(subLabel.rectTransform, UiKit.TopCenter, new Vector2(0, -120), new Vector2(900, 36));

            int n = run.RewardChoices.Count;
            var size = CardWidget.RewardSize;
            for (int i = 0; i < n; i++)
            {
                var c = run.RewardChoices[i];
                int index = i;
                var card = CardWidget.Build(screen, c, size, ArtFor(c));
                UiKit.Place(card, UiKit.Center, new Vector2((i - (n - 1) / 2f) * 300f, 10), size);
                UiKit.MakeClickable(card.GetComponent<Image>(), () => Do(() => run.PickReward(index)));
                UiKit.HoverGrow(card, 1.08f);
            }

            var skip = UiKit.Btn(screen, "건너뛰기", Pal.Button, () => Do(run.SkipReward), 26);
            UiKit.Place((RectTransform)skip.transform, UiKit.BottomCenter, new Vector2(0, 90), new Vector2(240, 70));
        }
    }
}
