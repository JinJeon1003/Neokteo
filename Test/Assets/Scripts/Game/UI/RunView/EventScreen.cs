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

            var v = Instantiate(UiLibrarySO.Instance.eventScreen, screen, false);
            v.title.text = ev.Title;
            v.desc.text = ev.Description;
            v.Fit(run.EventOptions.Count);
            for (int i = 0; i < run.EventOptions.Count; i++)
            {
                int index = i;
                var option = run.EventOptions[i];
                bool safe = run.ActIndex == 0 && option.Safe;   // 1막에서는 엄마 혼의 푸른 불이 안전한 길을 비춘다
                var btn = UiKit.Clone(v.option);
                btn.Label.text = (safe ? "<color=#5fb7ff>푸른 불</color>   " : "") + option.Text;
                btn.SetPlate(safe ? Pal.ButtonSafe : Pal.Button);
                btn.OnClick(() => Do(() => run.EventChoose(index)), run.CanChooseEventOption(i));
            }
        }
    }
}
