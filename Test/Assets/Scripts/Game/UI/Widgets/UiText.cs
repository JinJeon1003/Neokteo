using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Neokteo.Core;

namespace Neokteo.Game.UI
{
    /// <summary>화면에 보이는 글자 모음 (디버그용 DebugText보다 읽기 쉽게)</summary>
    public static class UiText
    {
        public static string TypeName(CardType t)
        {
            switch (t)
            {
                case CardType.Word: return "말";
                case CardType.Talisman: return "부적";
                case CardType.Offering: return "제물";
                case CardType.Oracle: return "공수";
                case CardType.Oath: return "약속";
                default: return "저주";
            }
        }

        /// <summary>그림이 없을 때 그림 칸에 크게 찍는 한자</summary>
        public static string TypeGlyph(CardType t)
        {
            switch (t)
            {
                case CardType.Word: return "言";
                case CardType.Talisman: return "符";
                case CardType.Offering: return "祭";
                case CardType.Oracle: return "神";
                case CardType.Oath: return "約";
                default: return "呪";
            }
        }

        public static Color TypeColor(CardType t)
        {
            switch (t)
            {
                case CardType.Word: return Pal.CardWord;
                case CardType.Talisman: return Pal.CardTalisman;
                case CardType.Offering: return Pal.CardOffering;
                case CardType.Oracle: return Pal.CardOracle;
                case CardType.Oath: return Pal.CardOath;
                default: return Pal.CardCurse;
            }
        }

        /// <summary>감정이 맞을 때 배율 (RunView가 런을 시작할 때 RuleSet 값으로 채운다)</summary>
        public static double MatchMultiplier = new RuleSet().MatchMultiplier;

        public static string GradeName(CardGrade g)
        {
            switch (g)
            {
                case CardGrade.Uncommon: return "고급";
                case CardGrade.Rare: return "희귀";
                default: return "일반";
            }
        }

        public static string CardDesc(CardDef c)
        {
            if (!string.IsNullOrEmpty(c.Description)) return c.Description;
            var lines = new List<string>();
            if (c.Unplayable) lines.Add("낼 수 없음");
            if (c.HanDamage > 0)
            {
                string s = $"한 <b>{c.HanDamage}</b> 풀기";
                if (c.MatchEmotion.HasValue) s += $"\n({DebugText.EmotionName(c.MatchEmotion.Value)}에 맞으면 {MatchMultiplier:0.##}배)";
                lines.Add(s);
            }
            if (c.Ward > 0) lines.Add($"방어 <b>{c.Ward}</b>");
            if (c.GainPower > 0) lines.Add($"신력 +<b>{c.GainPower}</b>");
            if (c.Draw > 0) lines.Add($"카드 <b>{c.Draw}</b>장 뽑기");
            if (c.ReduceStacks > 0) lines.Add($"쌓임 <b>{c.ReduceStacks}</b> 풀기");
            if (c.Debt > 0) lines.Add($"빚 +{c.Debt} (동티 상승)");
            if (c.SanityCost > 0) lines.Add($"정신력 -{c.SanityCost}");
            if (c.Effects != null)
                foreach (var e in c.Effects) lines.Add(CardEffectText.Describe(e));
            if (c.Exhaust) lines.Add("<i>소멸</i>");
            return string.Join("\n", lines);
        }

        public static string NodeName(NodeType t)
        {
            switch (t)
            {
                case NodeType.Battle: return "전투";
                case NodeType.Elite: return "엘리트";
                case NodeType.Boss: return "보스";
                case NodeType.Rest: return "굿판 쉼터";
                case NodeType.Shop: return "장꾼";
                default: return "이벤트";
            }
        }

        public static string NodeGlyph(NodeType t)
        {
            switch (t)
            {
                case NodeType.Battle: return "戰";
                case NodeType.Elite: return "強";
                case NodeType.Boss: return "王";
                case NodeType.Rest: return "休";
                case NodeType.Shop: return "市";
                default: return "異";
            }
        }

        public static Color NodeColor(NodeType t)
        {
            switch (t)
            {
                case NodeType.Battle: return Pal.NodeBattle;
                case NodeType.Elite: return Pal.NodeElite;
                case NodeType.Boss: return Pal.NodeBoss;
                case NodeType.Rest: return Pal.NodeRest;
                case NodeType.Shop: return Pal.NodeShop;
                default: return Pal.NodeEvent;
            }
        }

        public static string IntentTitle(IntentDef intent, int wailDamage = -1, bool enraged = false)
        {
            switch (intent.Type)
            {
                case IntentType.Wail:
                {
                    int dmg = wailDamage >= 0 ? wailDamage : intent.Value;
                    string name = intent.AppeaseCost > 0 ? "강한 호소" : "호소";
                    return enraged ? $"폭주 {name} {dmg}" : $"{name} {dmg}";
                }
                case IntentType.Cling: return $"매달림 (손패 -{intent.Value})";
                default:
                    return intent.NewEmotion.HasValue ? $"감정 변화 → {DebugText.EmotionName(intent.NewEmotion.Value)}" : "감정 변화";
            }
        }

        public static Color IntentColor(IntentDef intent)
        {
            switch (intent.Type)
            {
                case IntentType.Wail: return Pal.IntentWail;
                case IntentType.Cling: return Pal.IntentCling;
                default: return Pal.IntentShift;
            }
        }
    }
}
