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

        /// <summary>행동 하나의 설명. 이어지는 버프·디버프도 붙인다.</summary>
        public static string IntentText(EnemyCardDef intent, int appeaseCost = -1)
        {
            string modules = string.Join(", ", System.Array.ConvertAll(intent.Statuses, StatusModuleText.Describe));
            string name = string.IsNullOrEmpty(intent.Name) ? "" : $"[{intent.Name}] ";
            if (intent.OnlyStatuses) return name + modules;
            return name + IntentMainText(intent, appeaseCost) + (modules.Length > 0 ? $"\n그 뒤 {modules}" : "");
        }

        static string IntentMainText(EnemyCardDef intent, int appeaseCost)
        {
            string hits = intent.HitCount > 1 ? $"씩 {intent.HitCount}번" : "";
            if (intent.IsAttack)
                return intent.AppeaseCost > 0
                    ? $"강한 호소 {intent.AttackAmount}{hits} (정신력 {(appeaseCost >= 0 ? appeaseCost : intent.AppeaseCost)}을 치르면 막을 수 있음)"
                    : intent.HitCount > 1 ? $"호소 (정신력 {intent.AttackAmount}{hits}, 격앙 보정은 첫 번째에만)"
                    : $"호소 (정신력 {intent.AttackAmount}+격앙 보정)";
            if (intent.IsCling) return $"매달림 (다음 턴 손패 -{intent.Abilities[0].Status.Amount})";
            return intent.NewEmotion.HasValue ? $"감정 변화 → {EmotionName(intent.NewEmotion.Value)}" : "가만히 머문다";
        }

        public static string CardText(CardDef c)
        {
            var sb = new StringBuilder();
            if (c.Unplayable) sb.Append("사용 불가 ");
            if (c.MatchEmotion.HasValue) sb.Append($"({EmotionName(c.MatchEmotion.Value)}) ");
            if (c.Abilities.Length > 0) sb.Append(AbilityText.Format(c.Abilities)).Append(' ');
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
