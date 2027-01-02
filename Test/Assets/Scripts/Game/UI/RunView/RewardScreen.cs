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
            var v = Instantiate(UiLibrarySO.Instance.reward, screen, false);
            if (run.LastGold > 0) v.subtitle.text += $"   ·   엽전 +{run.LastGold}";
            for (int i = 0; i < run.RewardChoices.Count; i++)
            {
                var c = run.RewardChoices[i];
                int index = i;
                var card = CardWidget.Build(v.cards, c, CardWidget.RewardSize, ArtFor(c));
                UiKit.MakeClickable(card.GetComponent<Image>(), () => Do(() => run.PickReward(index)));
                UiKit.HoverGrow(card, 1.08f);
            }
            v.skip.OnClick(() => Do(run.SkipReward));
        }
    }
}
