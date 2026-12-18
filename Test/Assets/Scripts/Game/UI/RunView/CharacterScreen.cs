using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using Neokteo.Core;

namespace Neokteo.Game.UI
{
    /// <summary>RunView: 새 런을 시작하기 전 주인공 고르기 (시작 화면 위에 그린다)</summary>
    public sealed partial class RunView
    {
        string pickedCharacter;   // 고르는 중인 캐릭터 id

        /// <summary>캐릭터 고르기. 시작을 누르면 onStart(캐릭터 id)를 부른다.</summary>
        void ShowCharacterSelect(Action<string> onStart)
        {
            var data = LoadRunData();
            var list = data.Characters.Count > 0 ? data.Characters : new List<CharacterDef> { data.CharacterOrDefault };
            if (pickedCharacter == null || !list.Any(c => c.Id == pickedCharacter)) pickedCharacter = list[0].Id;

            HideTooltip();
            UiKit.Clear(titleLayer);
            titleLayer.gameObject.SetActive(true);

            var bg = UiKit.Panel(titleLayer, Pal.Bg, "CharacterBg", false);
            UiKit.Fill(bg.rectTransform);
            bg.raycastTarget = true;
            Atmosphere.Create(bg.transform, -1, false);

            var head = UiKit.Label(bg.transform, "누구로 넋터에 들어설까", 56, Pal.Text, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiKit.Brush(head);
            UiKit.Place(head.rectTransform, UiKit.TopCenter, new Vector2(0, -90), new Vector2(1200, 100));

            // 캐릭터 패: 가로로 나란히
            const float W = 360f, H = 560f, Gap = 40f;
            float x0 = -(list.Count - 1) * (W + Gap) / 2f;
            for (int i = 0; i < list.Count; i++)
            {
                var c = list[i];
                bool on = c.Id == pickedCharacter;
                var rec = profile.Characters?.Find(r => r.Id == c.Id);

                var card = UiKit.Panel(bg.transform, on ? Pal.PanelLight : Pal.Panel, "Character_" + c.Id);
                UiKit.Place(card.rectTransform, UiKit.Center, new Vector2(x0 + i * (W + Gap), -10), new Vector2(W, H));
                if (on)
                {
                    var glow = UiKit.Panel(card.transform, Pal.A(Pal.BlueFire, 0.25f), "Glow", false);
                    glow.sprite = UiKit.Soft;
                    UiKit.Place(glow.rectTransform, UiKit.Center, Vector2.zero, new Vector2(W + 80, H + 80));
                    glow.transform.SetAsFirstSibling();
                }
                string id = c.Id;
                var btn = card.gameObject.AddComponent<Button>();
                btn.onClick.AddListener(() => { pickedCharacter = id; ShowCharacterSelect(onStart); });

                // 모습 (그림이 있으면 그 그림, 없으면 실루엣)
                var figureBox = UiKit.Panel(card.transform, Color.clear, "Figure", false);
                UiKit.Place(figureBox.rectTransform, UiKit.TopCenter, new Vector2(0, -30), new Vector2(180, 200));
                DallaeFigure.Create(figureBox.rectTransform, CharacterArt(c.Id));

                var name = UiKit.Label(card.transform, c.Name, 48, Pal.Text, TextAnchor.MiddleCenter, FontStyle.Bold);
                UiKit.Brush(name);
                UiKit.Place(name.rectTransform, UiKit.TopCenter, new Vector2(0, -260), new Vector2(W - 20, 64));

                var lines = new List<string>
                {
                    $"정신력 {c.StartSanity(data.Rules)} · 엽전 {c.StartGold(data.Rules)}",
                    $"시작 덱 {data.CommonStarterDeck.Count + c.StarterDeck.Count}장",
                };
                if (c.StartRelics.Count > 0) lines.Add("시작 유물: " + string.Join(", ", c.StartRelics.Select(r => r.Name)));
                if (!string.IsNullOrEmpty(c.Description)) lines.Add("\n" + c.Description);
                var info = UiKit.Label(card.transform, string.Join("\n", lines), 22, Pal.TextDim, TextAnchor.UpperCenter);
                UiKit.Place(info.rectTransform, UiKit.TopCenter, new Vector2(0, -330), new Vector2(W - 40, 180));

                var stats = UiKit.Label(card.transform, $"런 {rec?.Runs ?? 0}회 · 완주 {rec?.Wins ?? 0}회", 20, Pal.A(Pal.TextDim, 0.7f));
                UiKit.Place(stats.rectTransform, UiKit.BottomCenter, new Vector2(0, 20), new Vector2(W - 20, 30));
            }

            var start = UiKit.Btn(bg.transform, "시작", Pal.ButtonWarm, () => onStart(pickedCharacter), 32);
            UiKit.Place((RectTransform)start.transform, UiKit.BottomCenter, new Vector2(130, 70), new Vector2(240, 80));
            var back = UiKit.Btn(bg.transform, "뒤로", Pal.Button, ShowTitle, 28);
            UiKit.Place((RectTransform)back.transform, UiKit.BottomCenter, new Vector2(-130, 70), new Vector2(240, 80));
        }

        /// <summary>캐릭터 그림: 캐릭터 에셋에 그림이 있으면 그것, 없으면 RunView의 기본 그림 (둘 다 없으면 DallaeFigure가 도형 실루엣)</summary>
        PoseArt CharacterArt(string characterId)
        {
            var ch = database != null ? database.FindCharacter(characterId) : null;
            if (ch != null && ch.art != null)
                return new PoseArt { Idle = ch.art, Attack = ch.artAttack, Cast = ch.artCast, Hit = ch.artHit };
            return new PoseArt { Idle = playerArt, Attack = playerArtAttack, Cast = playerArtCast, Hit = playerArtHit };
        }
    }
}
