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
            var v = Instantiate(UiLibrarySO.Instance.end, screen, false);
            bool demoClear = victory && database != null && database.demo;
            v.title.text = demoClear ? "데모는 여기까지입니다" : victory ? "넋길을 모두 건넜다" : "런 종료";   // 데모 문구는 임시 초안
            v.title.color = victory ? Pal.Gold : Pal.Danger;
            v.summary.text = $"{run.CurrentAct.Name}  ·  층 {Math.Min(run.Floor + 1, run.MapRules.MapFloors)}  ·  덱 {run.Deck.Count}장  ·  유물 {run.Relics.Count}개  ·  동티 {run.Dongti.Value}";
            v.again.OnClick(StartFromTitle);   // 캐릭터 고르기부터
            v.toTitle.OnClick(ShowTitle);
        }
    }
}
