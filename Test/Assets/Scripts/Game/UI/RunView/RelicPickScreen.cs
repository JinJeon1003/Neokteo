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
            var v = Instantiate(UiLibrarySO.Instance.relicPick, screen, false);
            if (run.LastGold > 0) v.subtitle.text += $"   ·   엽전 +{run.LastGold}";
            for (int i = 0; i < run.RelicChoices.Count; i++)
            {
                int index = i;
                var item = UiKit.Clone(v.item);
                BindRelicItem(item, run.RelicChoices[i], false);
                UiKit.MakeClickable(item.back, () => Do(() => run.PickRelic(index)));
                UiKit.HoverGrow((RectTransform)item.transform, 1.06f);
            }
            v.skip.OnClick(() => Do(run.SkipRelic));
        }

        /// <summary>유물 설명 판을 채운다 (팔린 유물은 흐리게).</summary>
        void BindRelicItem(RelicItemView item, RelicDef relic, bool sold)
        {
            BindRelicIcon(item.icon, relic);
            item.nameText.text = relic.Name;
            item.desc.text = relic.Description;
            item.group.alpha = sold ? 0.45f : 1f;
        }
    }
}
