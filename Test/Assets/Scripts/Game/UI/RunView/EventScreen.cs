using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Neokteo.Core;

namespace Neokteo.Game.UI
{
    /// <summary>RunView: 이벤트 화면</summary>
    public sealed partial class RunView
    {
        void BuildEvent()
        {
            var ev = run.CurrentEvent;
            if (ev == null) return;

            int n = run.EventOptions.Count;
            float optionH = 64f, optionGap = 12f;
            float optionsHeight = n * optionH + Math.Max(0, n - 1) * optionGap;
            float height = Mathf.Min(900f, 380f + optionsHeight);

            var panel = UiKit.Panel(screen, Pal.A(Pal.Panel, 0.97f), "Event");
            UiKit.Place(panel.rectTransform, UiKit.Center, Vector2.zero, new Vector2(1040, height));

            var title = UiKit.Label(panel.transform, ev.Title, 40, Pal.Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiKit.Place(title.rectTransform, UiKit.TopLeft, new Vector2(40, -26), new Vector2(960, 52));

            var desc = UiKit.Label(panel.transform, ev.Description, 26, Pal.Text, TextAnchor.UpperLeft);
            var drt = desc.rectTransform;
            drt.anchorMin = new Vector2(0f, 1f);
            drt.anchorMax = new Vector2(1f, 1f);
            drt.pivot = new Vector2(0.5f, 1f);
            drt.offsetMin = new Vector2(40f, -(height - optionsHeight - 60f));
            drt.offsetMax = new Vector2(-40f, -96f);
            desc.verticalOverflow = VerticalWrapMode.Truncate;
            desc.resizeTextForBestFit = true;
            desc.resizeTextMinSize = 18;
            desc.resizeTextMaxSize = 26;

            for (int i = 0; i < n; i++)
            {
                int index = i;
                var option = run.EventOptions[i];
                bool safe = run.ActIndex == 0 && option.Safe;   // 1막에서는 엄마 혼의 푸른 불이 안전한 길을 비춘다
                string text = (safe ? "<color=#5fb7ff>푸른 불</color>   " : "") + option.Text;
                var btn = UiKit.Btn(panel.transform, text, safe ? Pal.ButtonSafe : Pal.Button,
                                    () => Do(() => run.EventChoose(index)), 24, run.CanChooseEventOption(i));
                float y = 30f + (n - 1 - i) * (optionH + optionGap);
                UiKit.Place((RectTransform)btn.transform, UiKit.BottomCenter, new Vector2(0, y), new Vector2(960, optionH));
            }
        }
    }
}
