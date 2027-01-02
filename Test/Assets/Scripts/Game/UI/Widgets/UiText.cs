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

        // 카드 설명에서 실제 피해가 적힌 값보다 클 때 / 작을 때의 숫자 색 (밝은 종이 위에서 읽히는 진한 색)
        const string NumberUp = "#1f7a34";
        const string NumberDown = "#b3261e";

        /// <summary>카드에 적힌 그대로의 설명</summary>
        public static string CardDesc(CardDef c)
        {
            if (!string.IsNullOrEmpty(c.Description)) return c.Description;
            return CardLines(c, null, false);
        }

        /// <summary>
        /// 지금 이 넋에게 냈을 때의 설명: 피해 숫자를 실제 값으로 바꾼다 (크면 초록, 작으면 빨강. 연타면 한 대의 값).
        /// 숫자 하나로 바꿀 수 없는 카드(피해가 여러 줄, 비례·조건 피해, 대마다 다른 연타, 직접 쓴 설명)는 글을 그대로 두고 합계 한 줄을 더한다.
        /// </summary>
        /// <param name="amount">모두 더한 한 피해</param>
        /// <param name="hits">때리는 횟수</param>
        /// <param name="matched">카드의 감정이 넋과 맞는가</param>
        public static string CardDescNow(CardDef c, int amount, int hits, bool matched)
        {
            var attacks = System.Array.FindAll(c.Abilities, a => a.Kind == AbilityKind.Attack);
            bool single = string.IsNullOrEmpty(c.Description) && attacks.Length == 1 && attacks[0].IsPlain && amount % hits == 0;
            if (single) return CardLines(c, amount / hits, matched);
            string text = string.IsNullOrEmpty(c.Description) ? CardLines(c, null, matched) : c.Description;
            return text + $"\n(지금 한 <b>{amount}</b> 풀기)";
        }

        /// <param name="attack">기본 공격 숫자 대신 적을 한 대의 실제 피해 (없으면 적힌 값)</param>
        static string CardLines(CardDef c, int? attack, bool matched)
        {
            var lines = new List<string>();
            if (c.Unplayable) lines.Add("낼 수 없음");
            foreach (var a in c.Abilities)
            {
                string line = AbilityText.Describe(a);
                bool plainAttack = a.IsPlain && a.Kind == AbilityKind.Attack;
                if (plainAttack && attack.HasValue && attack.Value != a.Amount)
                    line = line.Replace($"<b>{a.Amount}</b>", $"<color={(attack.Value > a.Amount ? NumberUp : NumberDown)}><b>{attack.Value}</b></color>");
                if (plainAttack && c.MatchEmotion.HasValue)
                    line += $"\n({DebugText.EmotionName(c.MatchEmotion.Value)}에 {(matched ? "맞아" : "맞으면")} {MatchMultiplier:0.##}배)";
                lines.Add(line);
            }
            if (c.SanityCost > 0) lines.Add($"정신력 -{c.SanityCost}");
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

        public static string IntentTitle(EnemyCardDef intent, int attackDamage = -1, bool enraged = false)
        {
            if (intent.IsAttack)
            {
                int dmg = attackDamage >= 0 ? attackDamage : intent.AttackAmount;
                string name = intent.AppeaseCost > 0 ? "강한 호소" : "호소";
                string hits = intent.HitCount > 1 ? $" ({intent.HitCount}연타)" : "";   // 피해는 모두 더한 값
                return enraged ? $"폭주 {name} {dmg}{hits}" : $"{name} {dmg}{hits}";
            }
            if (intent.IsCling) return $"매달림 (손패 -{intent.Abilities[0].Status.Amount})";
            if (intent.OnlyStatuses) return "기운을 건다";
            return intent.NewEmotion.HasValue ? $"감정 변화 → {DebugText.EmotionName(intent.NewEmotion.Value)}" : "가만히 머문다";
        }

        /// <summary>행동에 이어지는 버프·디버프 (한 줄에 하나). 없으면 빈 글.</summary>
        public static string IntentModules(EnemyCardDef intent)
        {
            return string.Join("\n", System.Array.ConvertAll(intent.Statuses, StatusModuleText.Describe));
        }

        /// <summary>이어지는 버프·디버프를 한 낱말로 (넋이 여럿이라 자리가 좁을 때). 없으면 빈 글.</summary>
        public static string IntentModuleTag(EnemyCardDef intent)
        {
            bool toEnemy = System.Array.Exists(intent.Statuses, m => m.Target == StatusTarget.Enemy);
            bool toPlayer = System.Array.Exists(intent.Statuses, m => m.Target == StatusTarget.Player);
            return toEnemy && toPlayer ? "버프·디버프" : toEnemy ? "버프" : toPlayer ? "디버프" : "";
        }

        /// <summary>버프·디버프 한 종류의 툴팁: 합계, 하나씩의 남은 턴, 설명</summary>
        public static string StatusTip(CombatUnit unit, StatusKind kind)
        {
            var lines = new List<string>();
            int count = 0;
            foreach (var s in unit.Statuses)
            {
                if (s.Kind != kind || s.IsTalisman) continue;
                count++;
                lines.Add("· " + StatusModuleText.Describe(kind, s.Amount, s.TurnsLeft) + (s.TurnsLeft > 0 ? "" : " (전투 내내)"));
            }
            if (count > 1) lines.Insert(0, "합계: " + StatusModuleText.Describe(kind, unit.StatusSum(kind, talismans: false), 0));
            lines.Add("");
            lines.Add(StatusHelp(kind, unit is PlayerUnit));
            return string.Join("\n", lines);
        }

        static string StatusHelp(StatusKind kind, bool player)
        {
            switch (kind)
            {
                case StatusKind.DrawDown: return "다음 턴에 뽑는 손패가 줄어든다.";
                case StatusKind.TurnWard: return player ? "내 턴이 시작될 때 방어를 얻는다." : "넋이 행동한 뒤 방어를 쌓는다.";
                case StatusKind.TurnDamage: return player ? "내 턴이 끝날 때 정신력을 잃는다. 방어로 막을 수 없다." : "넋의 차례가 끝날 때 한이 풀린다. 넋의 방어와 소환수를 무시한다.";
                case StatusKind.TurnHan: return "내 턴이 시작될 때 가장 왼쪽 넋의 한을 푼다.";
                case StatusKind.DamageDealt: return player ? "카드의 한 피해에 더한다." : "넋의 호소에 더한다.";
                default: return player ? "넋의 호소로 받는 피해에 더한다." : "카드로 받는 한 피해에 더한다.";
            }
        }

        public static Color IntentColor(EnemyCardDef intent)
        {
            if (intent.IsAttack) return Pal.IntentAttack;
            if (intent.IsCling) return Pal.IntentCling;
            // 버프·디버프만 거는 행동: 주인공에게 거는 것이 있으면 매달림 색
            return intent.OnlyStatuses && System.Array.Exists(intent.Statuses, m => m.Target == StatusTarget.Player) ? Pal.IntentCling : Pal.IntentShift;
        }
    }
}
