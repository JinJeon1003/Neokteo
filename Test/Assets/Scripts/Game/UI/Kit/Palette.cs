using System;
using UnityEngine;
using UnityEngine.UI;

namespace Neokteo.Game.UI
{
    /// <summary>막마다 바뀌는 배경 분위기 (그라디언트·안개·가라앉는 재·달빛 색)</summary>
    public struct Theme
    {
        public Color Top, Bottom, Mist, Ash, Glow;
    }

    /// <summary>
    /// 임시 그래픽에 쓰는 색 모음. 나중에 아트가 정해지면 여기만 바꾸면 된다.
    /// 톤: 호러. 빛 빠진 먹빛 바탕 · 바랜 한지(카드) · 탁한 단청색 · 어둠 속에서 홀로 밝은 엄마의 푸른 불.
    /// </summary>
    public static class Pal
    {
        // 바탕과 글자
        public static readonly Color Bg = Hex("09080b");          // 빛 빠진 먹빛
        public static readonly Color Panel = Hex("15131a");
        public static readonly Color PanelLight = Hex("211d26");
        public static readonly Color Parchment = Hex("d8ccad");   // 바랜 한지
        public static readonly Color Ink = Hex("1d1712");
        public static readonly Color Text = Hex("e4dccb");
        public static readonly Color TextDim = Hex("8a8377");

        // 수치
        public static readonly Color Gold = Hex("e0b54f");        // 황
        public static readonly Color Sanity = Hex("3f9a86");      // 청록
        public static readonly Color Han = Hex("a3324f");         // 연지
        public static readonly Color Power = Hex("3a5fae");       // 쪽빛
        public static readonly Color Ward = Hex("8295ad");
        public static readonly Color Danger = Hex("d24a35");      // 단청 주홍
        public static readonly Color Good = Hex("6fbf73");
        public static readonly Color BlueFire = Hex("6cc8ff");    // 엄마의 푸른 불

        // 버튼
        public static readonly Color Button = Hex("2d3045");      // 바랜 쪽빛
        public static readonly Color ButtonWarm = Hex("8e3426");  // 검붉은 주홍
        public static readonly Color ButtonCool = Hex("344660");
        public static readonly Color ButtonSafe = Hex("2a5a6a");
        public static readonly Color ButtonBuy = Hex("7a6226");
        public static readonly Color ButtonOffer = Hex("2a6f68");
        public static readonly Color Disabled = Hex("3a3b42");

        // 꼬리표·작은 패널
        public static readonly Color Relic = Hex("6a5230");
        public static readonly Color Agitation = Hex("c8662a");
        public static readonly Color Exposed = Hex("3a7d5a");
        public static readonly Color Debt = Hex("8a6a2a");
        public static readonly Color Resonance = Hex("b48ad6");   // 공명: 마음이 이어진 보랏빛
        public static readonly Color Buff = Hex("4a7a5a");        // 버프 꼬리표
        public static readonly Color Debuff = Hex("8a3f5f");      // 디버프 꼬리표
        public static readonly Color Staggered = Hex("5f6f80");   // 탈진한 넋
        public static readonly Color GradeUncommon = Hex("cfd8e3"); // 고급 카드: 은빛
        public static readonly Color GradeRare = Hex("f0c75a");     // 희귀 카드: 금빛
        public static readonly Color Minion = Hex("2c283c");
        public static readonly Color ShopItem = Hex("262938");

        // 카드 종류 (테두리)
        public static readonly Color CardWord = Hex("2f6f78");
        public static readonly Color CardTalisman = Hex("c2972e");
        public static readonly Color CardOffering = Hex("a8392b");
        public static readonly Color CardOracle = Hex("6a4ca0");
        public static readonly Color CardOath = Hex("7a6a4f");
        public static readonly Color CardCurse = Hex("2b2730");
        public static readonly Color CardCurseInner = Hex("4a4450");

        // 지도 칸
        public static readonly Color NodeBattle = Hex("b5523b");
        public static readonly Color NodeElite = Hex("8e2f4e");
        public static readonly Color NodeBoss = Hex("6b1d1d");
        public static readonly Color NodeRest = Hex("3f7d5a");
        public static readonly Color NodeShop = Hex("b08a3e");
        public static readonly Color NodeEvent = Hex("4a5f9a");

        // 넋의 의도
        public static readonly Color IntentAttack = Hex("8f2d2d");
        public static readonly Color IntentCling = Hex("5a3f7a");
        public static readonly Color IntentShift = Hex("2f5a7a");

        /// <summary>막별 배경 분위기. 시작 화면은 -1.</summary>
        // 달래 (임시 실루엣): 흰 저고리, 다홍치마, 쪽빛 깃·끝동, 자주 고름, 댕기머리
        public static readonly Color DallaeSkin = Hex("e3c4a2");
        public static readonly Color DallaeBlush = Hex("e8858a");
        public static readonly Color DallaeHair = Hex("17121a");
        public static readonly Color DallaeJeogori = Hex("ece3cf");
        public static readonly Color DallaeChima = Hex("a8323a");
        public static readonly Color DallaeTrim = Hex("2f4f8f");
        public static readonly Color DallaeGoreum = Hex("6b2a55");
        public static readonly Color DallaeDaenggi = Hex("c0392b");
        public static readonly Color DallaeBellStick = Hex("7a5a2e");

        public static Theme ActTheme(int act)
        {
            switch (act < 0 ? -1 : act % 3)   // 막이 더 늘면 돌아가며 쓴다
            {
                case 0:   // 1막 서낭당 길: 빛이 죽은 잿빛 밤, 차가운 회색 안개, 내려앉는 재
                    return new Theme { Top = Hex("191b22"), Bottom = Hex("060608"), Mist = Hex("6c727c"), Ash = Hex("8c8781"), Glow = Hex("8e9aa8") };
                case 1:   // 2막 넋터 외곽: 썩은 물빛 녹색 어둠, 병든 안개
                    return new Theme { Top = Hex("19201a"), Bottom = Hex("050705"), Mist = Hex("6f7d5e"), Ash = Hex("7d8670"), Glow = Hex("98a688") };
                case 2:   // 3막 넋터 깊은 곳: 핏빛 어둠, 검붉은 재
                    return new Theme { Top = Hex("2a0a0d"), Bottom = Hex("050203"), Mist = Hex("6e3030"), Ash = Hex("8a4038"), Glow = Hex("9a3a36") };
                default:  // 시작 화면: 거의 검정, 차가운 달
                    return new Theme { Top = Hex("141318"), Bottom = Hex("040405"), Mist = Hex("625f68"), Ash = Hex("85817c"), Glow = Hex("a6acb6") };
            }
        }

        public static Color Emotion(Neokteo.Core.Emotion e)
        {
            switch (e)
            {
                case Neokteo.Core.Emotion.Longing: return Hex("5b8fd9");
                case Neokteo.Core.Emotion.Fear: return Hex("8a6bc9");
                default: return Hex("d0533f");
            }
        }

        /// <summary>감정 표식에 찍는 한자 (그리움 思 · 두려움 懼 · 원망 怨)</summary>
        public static string EmotionGlyph(Neokteo.Core.Emotion e)
        {
            switch (e)
            {
                case Neokteo.Core.Emotion.Longing: return "思";
                case Neokteo.Core.Emotion.Fear: return "懼";
                default: return "怨";
            }
        }

        public static Color Dongti(Neokteo.Core.DongtiStage stage)
        {
            switch (stage)
            {
                case Neokteo.Core.DongtiStage.Calm: return Hex("8a8a6a");
                case Neokteo.Core.DongtiStage.Warning: return Hex("d9a23a");
                default: return Hex("d0533f");
            }
        }

        public static Color Hex(string hex)
        {
            Color c;
            return ColorUtility.TryParseHtmlString("#" + hex, out c) ? c : Color.magenta;
        }

        public static Color A(Color c, float alpha)
        {
            c.a = alpha;
            return c;
        }

        public static Color Mul(Color c, float k)
        {
            return new Color(c.r * k, c.g * k, c.b * k, c.a);
        }
    }
}
