using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using Neokteo.Core;

namespace Neokteo.Game.UI
{
    /// <summary>RunView: 테스트용 치트 창 (카드 얻기, 유물 얻기). 기록 창의 "치트" 버튼으로 연다. 에디터·Development Build 전용.</summary>
    public sealed partial class RunView
    {
        bool cheatOpen;
        int cheatTab;   // 0 = 카드, 1 = 유물
        bool cheatToHand;   // 카드 탭: true면 지금 손패에 넣는다

        void BuildCheatOverlay()
        {
            if (run == null) return;

            var backdrop = UiKit.Panel(overlay, Pal.A(Color.black, 0.85f), "CheatBackdrop", false);
            UiKit.Fill(backdrop.rectTransform);
            backdrop.raycastTarget = true;   // 뒤 화면 클릭 막기

            var title = UiKit.Label(backdrop.transform, "치트 (테스트용)", 36, Pal.Danger, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiKit.Place(title.rectTransform, UiKit.TopCenter, new Vector2(0f, -100), new Vector2(600, 48));

            string[] tabs = { "카드 얻기", "유물 얻기" };
            for (int i = 0; i < tabs.Length; i++)
            {
                int t = i;
                var tab = UiKit.Btn(backdrop.transform, tabs[i], t == cheatTab ? Pal.ButtonWarm : Pal.Button, () => { cheatTab = t; dirty = true; }, 22);
                UiKit.Place((RectTransform)tab.transform, UiKit.TopCenter, new Vector2((i - 0.5f) * 200f, -160), new Vector2(180, 50));
            }

            var holder = UiKit.Rect(backdrop.transform, "Grid");
            UiKit.Fill(holder, 60, 120, 60, 200);

            if (cheatTab == 0) BuildCheatCards(holder);
            else BuildCheatRelics(holder);

            // 카드 탭: 덱에 넣을지, 지금 손패에 넣을지 (손패는 전투 중 내 턴에만)
            bool canHand = run.Phase == RunPhase.Combat && run.Combat != null && run.Combat.Phase == CombatPhase.PlayerTurn;
            if (!canHand) cheatToHand = false;
            if (cheatTab == 0)
            {
                string[] modes = { "덱에 넣기", "손패에 넣기" };
                for (int i = 0; i < modes.Length; i++)
                {
                    bool toHand = i == 1;
                    bool on = cheatToHand == toHand;
                    var mode = UiKit.Btn(backdrop.transform, modes[i], on ? Pal.ButtonOffer : Pal.Button,
                        () => { cheatToHand = toHand; dirty = true; }, 18, !toHand || canHand);
                    UiKit.Place((RectTransform)mode.transform, UiKit.TopRight, new Vector2(-60 - (1 - i) * 150f, -166), new Vector2(140, 40));
                }
            }

            string noteText = cheatTab == 1 ? "누르면 바로 얻는다. 전투 중이면 지금 전투에도 적용된다."
                : cheatToHand ? $"누르면 지금 손패에 넣는다. 이번 전투에만 있고 덱에는 남지 않는다. (손패 {run.Combat.Deck.Hand.Count}/{run.Rules.MaxHandSize})"
                : "누르면 덱에 넣는다. 전투 중이면 다음 전투부터 나온다.";
            var note = UiKit.Label(backdrop.transform, noteText, 20, Pal.TextDim);
            UiKit.Place(note.rectTransform, UiKit.BottomCenter, new Vector2(0f, 104), new Vector2(900, 30));

            var close = UiKit.Btn(backdrop.transform, "닫기", Pal.Button, () => { cheatOpen = false; dirty = true; }, 26);
            UiKit.Place((RectTransform)close.transform, UiKit.BottomCenter, new Vector2(0f, 30), new Vector2(220, 64));
        }

        void BuildCheatCards(RectTransform holder)
        {
            var size = CardWidget.SmallSize;
            var content = UiKit.ScrollGrid(holder, size, new Vector2(16, 16), 8);
            UiKit.Fill((RectTransform)content.parent);

            foreach (var c in run.CheatCards.OrderBy(c => c.Id, System.StringComparer.Ordinal))
            {
                var card = CardWidget.Build(content, c, size, ArtFor(c));
                string id = c.Id;
                UiKit.MakeClickable(card.GetComponent<Image>(), () => Do(() => { if (cheatToHand) run.CheatAddCardToHand(id); else run.CheatAddCard(id); }));
                UiKit.HoverGrow(card, 1.06f);
            }
        }

        void BuildCheatRelics(RectTransform holder)
        {
            var size = new Vector2(400, 96);
            var content = UiKit.ScrollGrid(holder, size, new Vector2(16, 16), 3);
            UiKit.Fill((RectTransform)content.parent);

            foreach (var r in run.CheatRelics)
            {
                bool owned = run.OwnsRelicId(r.Id);
                string id = r.Id;
                string label = $"{r.Name}{(r.EventOnly ? " (이벤트)" : "")}{(owned ? " — 가짐" : "")}\n<size=16>{r.Description}</size>";
                var btn = UiKit.Btn(content, label, Pal.Relic, () => Do(() => run.CheatAddRelic(id)), 20, !owned);
                var text = btn.GetComponentInChildren<Text>();
                if (text != null)
                {
                    text.supportRichText = true;
                    text.rectTransform.offsetMin = new Vector2(88f, text.rectTransform.offsetMin.y);   // 왼쪽은 아이콘 자리
                }
                var icon = RelicIconFor(btn.transform, r, 68);
                UiKit.Place(icon, new Vector2(0f, 0.5f), new Vector2(12, 0), new Vector2(68, 68));
            }
        }
    }
}
