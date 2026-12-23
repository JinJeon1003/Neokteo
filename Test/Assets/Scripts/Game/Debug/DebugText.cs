using System.Text;
using Neokteo.Core;

namespace Neokteo.Game
{
    /// <summary>디버그 화면용 글자 변환 모음</summary>
    public static class DebugText
    {
        public static string EmotionName(Emotion e)
        {
            switch (e)
            {
                case Emotion.Longing: return "그리움";
                case Emotion.Fear: return "두려움";
                default: return "원망";
            }
        }

        public static string IntentText(IntentDef intent, int appeaseCost = -1)
        {
            switch (intent.Type)
            {
                case IntentType.Wail:
                    return intent.AppeaseCost > 0
                        ? $"강한 호소 {intent.Value} (정신력 {(appeaseCost >= 0 ? appeaseCost : intent.AppeaseCost)}을 치르면 막을 수 있음)"
                        : $"호소 (정신력 {intent.Value}+격앙 보정)";
                case IntentType.Cling: return $"매달림 (다음 턴 손패 -{intent.Value})";
                default:
                    return intent.NewEmotion.HasValue
                        ? $"감정 변화 → {EmotionName(intent.NewEmotion.Value)}"
                        : "감정 변화";
            }
        }

        public static string CardText(CardDef c)
        {
            var sb = new StringBuilder();
            if (c.Unplayable) sb.Append("사용 불가 ");
            if (c.HanDamage > 0) sb.Append($"한 -{c.HanDamage} ");
            if (c.MatchEmotion.HasValue) sb.Append($"({EmotionName(c.MatchEmotion.Value)}) ");
            if (c.Ward > 0) sb.Append($"방어 {c.Ward} ");
            if (c.GainPower > 0) sb.Append($"신력 +{c.GainPower} ");
            if (c.Draw > 0) sb.Append($"드로 {c.Draw} ");
            if (c.ReduceStacks > 0) sb.Append($"쌓임 -{c.ReduceStacks} ");
            if (c.Debt > 0) sb.Append($"빚 +{c.Debt} ");
            if (c.SanityCost > 0) sb.Append($"정신력 -{c.SanityCost} ");
            if (c.Exhaust) sb.Append("소멸");
            return sb.ToString();
        }

        /// <summary>전투 중인 넋 하나의 상태 한 줄 (한·감정·격앙·예고·기믹)</summary>
        public static string UnitLine(CombatEngine engine, EnemyUnit e)
        {
            if (e.Down) return $"{e.Index + 1}. {e.Def.Name}  (떠났다)";
            string status = e.StatusText;
            return $"{e.Index + 1}. {e.Def.Name}  한 {e.Han}/{e.Def.MaxHan}  감정: {EmotionName(e.Emotion)}  격앙 {e.Agitation}  " +
                   $"예고: {IntentText(e.CurrentIntent, engine.AppeaseCost(e))}" + (string.IsNullOrEmpty(status) ? "" : $"  |  {status}");
        }

        /// <summary>칸에서 마주할 넋의 이름과 한 (여럿이면 한 줄에 하나씩)</summary>
        public static string EnemyLines(MapNode n)
        {
            var list = n.Enemies;
            if (list.Count == 1) return $"{list[0].Name}\n한 {list[0].MaxHan}";
            var sb = new StringBuilder();
            foreach (var e in list) sb.Append(sb.Length > 0 ? "\n" : "").Append($"{e.Name} (한 {e.MaxHan})");
            return sb.ToString();
        }

        public static string NodeText(MapNode n)
        {
            switch (n.Type)
            {
                case NodeType.Battle: return "전투\n" + EnemyLines(n);
                case NodeType.Elite: return $"엘리트\n{n.Enemy.Name}\n한 {n.Enemy.MaxHan}\n(유물 보상)";
                case NodeType.Boss: return $"보스\n{n.Enemy.Name}\n한 {n.Enemy.MaxHan}";
                case NodeType.Rest: return "굿판 쉼터\n회복 / 정화 / 강화";
                case NodeType.Shop: return "장꾼\n(상점)";
                default: return "이벤트\n(무슨 일이?)";
            }
        }
    }
}
