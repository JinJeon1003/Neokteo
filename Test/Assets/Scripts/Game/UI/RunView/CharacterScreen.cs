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

            var v = Instantiate(UiLibrarySO.Instance.characterSelect, titleLayer, false);
            v.atmosphere.SetTheme(-1);
            foreach (var c in list)
            {
                bool on = c.Id == pickedCharacter;
                var rec = profile.Characters?.Find(r => r.Id == c.Id);
                string id = c.Id;

                var card = UiKit.Clone(v.card);
                card.back.color = on ? Pal.PanelLight : Pal.Panel;
                card.glow.SetActive(on);
                card.button.onClick.AddListener(() => { pickedCharacter = id; ShowCharacterSelect(onStart); });
                DallaeFigure.Create(card.figure, CharacterArt(c.Id), CharacterFigure(c.Id));   // 그림이 있으면 그 그림, 없으면 실루엣

                var lines = new List<string>
                {
                    $"정신력 {c.StartSanity(data.Rules)} · 엽전 {c.StartGold(data.Rules)}",
                    $"시작 덱 {data.CommonStarterDeck.Count + c.StarterDeck.Count}장",
                };
                if (c.StartRelics.Count > 0) lines.Add("시작 유물: " + string.Join(", ", c.StartRelics.Select(r => r.Name)));
                if (!string.IsNullOrEmpty(c.Description)) lines.Add("\n" + c.Description);
                card.nameText.text = c.Name;
                card.info.text = string.Join("\n", lines);
                card.stats.text = $"런 {rec?.Runs ?? 0}회 · 완주 {rec?.Wins ?? 0}회";
            }
            v.startButton.OnClick(() => onStart(pickedCharacter));
            v.backButton.OnClick(ShowTitle);
        }

        /// <summary>캐릭터 에셋의 모습 프리팹 (없으면 null → 기본 주인공)</summary>
        DallaeFigure CharacterFigure(string characterId)
        {
            var ch = database != null ? database.FindCharacter(characterId) : null;
            return ch != null ? ch.figurePrefab : null;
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
