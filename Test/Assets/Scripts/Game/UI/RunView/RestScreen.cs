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
            var v = Instantiate(UiLibrarySO.Instance.rest, screen, false);
            var options = run.RestOptions;
            for (int i = 0; i < v.options.Length; i++)
            {
                int index = i;
                var o = v.options[i];
                o.gameObject.SetActive(i < options.Length);
                if (i >= options.Length) continue;
                o.label.text = options[i];
                UiKit.MakeClickable(o.back, () => Do(() => run.RestChoose(index)));
                UiKit.HoverGrow((RectTransform)o.transform, 1.06f);
            }
        }
    }
}
