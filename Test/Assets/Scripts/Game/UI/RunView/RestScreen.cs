using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Neokteo.Core;

namespace Neokteo.Game.UI
{
    /// <summary>RunView: 굿판 쉼터 화면</summary>
    public sealed partial class RunView
    {
        void BuildRest()
        {
            var title = UiKit.Label(screen, "굿판 쉼터", 44, Pal.Text, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiKit.Place(title.rectTransform, UiKit.TopCenter, new Vector2(0, -80), new Vector2(800, 56));
            var sub = UiKit.Label(screen, "모닥불 곁에서 하나만 할 수 있다", 24, Pal.TextDim);
            UiKit.Place(sub.rectTransform, UiKit.TopCenter, new Vector2(0, -140), new Vector2(800, 36));

            string[] glyphs = { "休", "淨", "鍛" };
            Color[] colors = { Pal.Sanity, Pal.ButtonCool, Pal.ButtonWarm };
            var options = run.RestOptions;
            int n = options.Length;
            for (int i = 0; i < n; i++)
            {
                int index = i;
                var panel = UiKit.Panel(screen, Pal.PanelLight, "Rest");
                var prt = panel.rectTransform;
                UiKit.Place(prt, UiKit.Center, new Vector2((i - (n - 1) / 2f) * 340f, 0), new Vector2(300, 300));
                UiKit.MakeClickable(panel, () => Do(() => run.RestChoose(index)));
                UiKit.HoverGrow(prt, 1.06f);

                var icon = UiKit.Dot(panel.transform, colors[i % colors.Length], "Icon");
                UiKit.Place(icon.rectTransform, UiKit.TopCenter, new Vector2(0, -30), new Vector2(120, 120));
                UiKit.FillLabel(icon.transform, glyphs[i % glyphs.Length], 60, Pal.Text, TextAnchor.MiddleCenter, FontStyle.Bold);
                var label = UiKit.Label(panel.transform, options[i], 24, Pal.Text);
                UiKit.Place(label.rectTransform, UiKit.TopCenter, new Vector2(0, -170), new Vector2(270, 100));
            }
        }
    }
}
