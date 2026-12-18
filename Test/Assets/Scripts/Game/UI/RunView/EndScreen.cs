using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Neokteo.Core;

namespace Neokteo.Game.UI
{
    /// <summary>RunView: 런이 끝난 화면 (승리·패배)</summary>
    public sealed partial class RunView
    {
        void BuildEnd(bool victory)
        {
            var title = UiKit.Label(screen, victory ? "넋길을 모두 건넜다" : "런 종료", 64,
                                    victory ? Pal.Gold : Pal.Danger, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiKit.Brush(title);
            UiKit.Place(title.rectTransform, UiKit.Center, new Vector2(0, 130), new Vector2(1200, 110));
            string summary = $"{run.CurrentAct.Name}  ·  층 {Math.Min(run.Floor + 1, run.MapRules.MapFloors)}  ·  덱 {run.Deck.Count}장  ·  유물 {run.Relics.Count}개  ·  동티 {run.Dongti.Value}";
            var sub = UiKit.Label(screen, summary, 26, Pal.TextDim);
            UiKit.Place(sub.rectTransform, UiKit.Center, new Vector2(0, 30), new Vector2(1100, 40));

            var again = UiKit.Btn(screen, "새 런 시작", Pal.ButtonWarm, StartFromTitle, 30);   // 캐릭터 고르기부터
            UiKit.Place((RectTransform)again.transform, UiKit.Center, new Vector2(0, -80), new Vector2(280, 80));
            var toTitle = UiKit.Btn(screen, "시작 화면으로", Pal.Button, ShowTitle, 26);
            UiKit.Place((RectTransform)toTitle.transform, UiKit.Center, new Vector2(0, -180), new Vector2(280, 68));
        }
    }
}
