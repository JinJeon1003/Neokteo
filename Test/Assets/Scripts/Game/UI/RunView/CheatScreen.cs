using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using Neokteo.Core;

namespace Neokteo.Game.UI
{
    /// <summary>RunView: 테스트용 치트 창 (카드 얻기, 유물 얻기, 여러 넋 전투). 기록 창의 "치트" 버튼으로 연다. 에디터·Development Build 전용.</summary>
    public sealed partial class RunView
    {
        bool cheatOpen;
        int cheatTab;   // 0 = 카드, 1 = 유물
        bool cheatToHand;   // 카드 탭: true면 지금 손패에 넣는다

        void BuildCheatOverlay()
        {
            if (run == null) return;

            var v = Instantiate(UiLibrarySO.Instance.cheat, overlay, false);
            v.cardTab.SetPlate(cheatTab == 0 ? Pal.ButtonWarm : Pal.Button);
            v.cardTab.OnClick(() => { cheatTab = 0; dirty = true; });
            v.relicTab.SetPlate(cheatTab == 1 ? Pal.ButtonWarm : Pal.Button);
            v.relicTab.OnClick(() => { cheatTab = 1; dirty = true; });

            v.cardScroll.SetActive(cheatTab == 0);
            v.relicScroll.SetActive(cheatTab == 1);
            if (cheatTab == 0) FillCheatCards(v);
            else FillCheatRelics(v);

            // 카드 탭: 덱에 넣을지, 지금 손패에 넣을지 (손패는 전투 중 내 턴에만)
            bool canHand = run.Phase == RunPhase.Combat && run.Combat != null && run.Combat.Phase == CombatPhase.PlayerTurn;
            if (!canHand) cheatToHand = false;
            v.toDeck.gameObject.SetActive(cheatTab == 0);
            v.toHand.gameObject.SetActive(cheatTab == 0);
            v.toDeck.SetPlate(cheatToHand ? Pal.Button : Pal.ButtonOffer);
            v.toHand.SetPlate(cheatToHand ? Pal.ButtonOffer : Pal.Button);
            v.toDeck.OnClick(() => { cheatToHand = false; dirty = true; });
            v.toHand.OnClick(() => { cheatToHand = true; dirty = true; }, canHand);

            v.fightTwo.OnClick(() => { cheatOpen = false; Do(() => run.CheatFightGroup(2)); }, canHand);
            v.fightThree.OnClick(() => { cheatOpen = false; Do(() => run.CheatFightGroup(3)); }, canHand);

            v.note.text = cheatTab == 1 ? "누르면 바로 얻는다. 전투 중이면 지금 전투에도 적용된다."
                : cheatToHand ? $"누르면 지금 손패에 넣는다. 이번 전투에만 있고 덱에는 남지 않는다. (손패 {run.Combat.Deck.Hand.Count}/{run.Rules.MaxHandSize})"
                : "누르면 덱에 넣는다. 전투 중이면 다음 전투부터 나온다.";
            v.close.OnClick(() => { cheatOpen = false; dirty = true; });
        }

        void FillCheatCards(CheatView v)
        {
            foreach (var c in run.CheatCards.OrderBy(c => c.Id, System.StringComparer.Ordinal))
            {
                var card = CardWidget.Build(v.cardGrid, c, CardWidget.SmallSize, ArtFor(c));
                string id = c.Id;
                UiKit.MakeClickable(card.GetComponent<Image>(), () => Do(() => { if (cheatToHand) run.CheatAddCardToHand(id); else run.CheatAddCard(id); }));
                UiKit.HoverGrow(card, 1.06f);
            }
        }

        void FillCheatRelics(CheatView v)
        {
            foreach (var r in run.CheatRelics)
            {
                bool owned = run.OwnsRelicId(r.Id);
                string id = r.Id;
                var item = UiKit.Clone(v.relicItem);
                item.button.Label.text = $"{r.Name}{(r.EventOnly ? " (이벤트)" : "")}{(owned ? " — 가짐" : "")}\n<size=16>{r.Description}</size>";
                item.button.OnClick(() => Do(() => run.CheatAddRelic(id)), !owned);
                BindRelicIcon(item.icon, r);
            }
        }
    }
}
