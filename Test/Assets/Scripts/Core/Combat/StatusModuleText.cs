using System;

namespace Neokteo.Core
{
    /// <summary>
    /// 버프·디버프·지속 부적 모듈을 짧은 글로 적고 읽는다. 턴 수가 없으면 전투 내내.
    ///   카드 효과 칸   나[턴방어4,3턴] / 넋[받는피해+3,2턴] / 넋[주는피해-2,2턴] / 넋[턴피해4,3턴] / 나[손패감소1,1턴]
    ///                  부적[방어3] / 부적[호소-3,3턴] / 부적[한2,3턴]   (달래의 카드만. 호소-3은 받는피해 -3과 같다)
    ///   넋 카드의 효과   상대[손패감소1,1턴] / 자신[주는피해+2,2턴]   (상대 = 주인공, 자신 = 그 넋)
    ///   넋 패턴 칸     B = 넋 자신에게 좋게, X = 주인공에게 나쁘게. 뒤에 종류 글자, 양, /턴
    ///     BD3/2  넋이 주는 피해 +3, 2턴      XD2/2  주인공이 주는 피해 -2, 2턴
    ///     BT2/2  넋이 받는 피해 -2, 2턴      XT3/2  주인공이 받는 피해 +3, 2턴
    ///     BW4/2  넋 턴방어 4, 2턴            XP3/3  주인공 턴피해 3, 3턴
    ///                                        XC1/2  주인공 손패감소 1, 2턴
    /// </summary>
    public static class StatusModuleText
    {
        static readonly (string word, char letter, StatusKind kind)[] Kinds =
        {
            ("손패감소", 'C', StatusKind.DrawDown), ("턴방어", 'W', StatusKind.TurnWard), ("턴피해", 'P', StatusKind.TurnDamage),
            ("주는피해", 'D', StatusKind.DamageDealt), ("받는피해", 'T', StatusKind.DamageTaken),
        };

        /// <summary>부적[ ] 안에 적는 낱말. 낱말 뒤의 양은 늘 양수로 적고, sign을 곱한 값이 모듈의 양이 된다.</summary>
        static readonly (string word, StatusKind kind, int sign)[] TalismanKinds =
        {
            ("방어", StatusKind.TurnWard, 1), ("호소-", StatusKind.DamageTaken, -1), ("한", StatusKind.TurnHan, 1),
        };

        /// <summary>양이 음수일 수 있는 종류인가 (주는피해·받는피해)</summary>
        static bool Signed(StatusKind kind) => kind == StatusKind.DamageDealt || kind == StatusKind.DamageTaken;

        /// <summary>쓸 수 있는 모듈인지 보고 돌려준다. 양이 0이거나, 음수가 안 되는 종류의 음수이거나, 넋의 손패를 줄이려 하면 FormatException.</summary>
        static StatusModule Checked(StatusModule m)
        {
            if (m.Amount == 0 || (m.Amount < 0 && !Signed(m.Kind))) throw new FormatException();
            if (m.Kind == StatusKind.DrawDown && m.Target == StatusTarget.Enemy) throw new FormatException();
            return m;
        }

        /// <summary>0보다 큰 턴 수를 읽는다. 아니면 FormatException.</summary>
        static int ParseTurns(string text)
        {
            int turns = int.Parse(text);
            if (turns <= 0) throw new FormatException();
            return turns;
        }

        // ---------------- 카드 효과 칸 ----------------

        /// <summary>대상을 적는 낱말. 넋의 카드에서는 주인공이 "상대", 넋이 "자신"이다.</summary>
        static string TargetWord(StatusTarget target, bool enemyCard) =>
            target == StatusTarget.Player ? (enemyCard ? "상대" : "나") : (enemyCard ? "자신" : "넋");

        /// <summary>"나[…]" / "넋[…]" (넋의 카드면 "상대[…]" / "자신[…]") 이나 "부적[…]" 꼴이면 모듈로 읽는다. 이 꼴이 아니면 null, 안이 틀렸으면 FormatException.</summary>
        public static StatusModule ParseCard(string text, bool enemyCard = false)
        {
            if (text.StartsWith("부적[") && text.EndsWith("]")) return ParseTalisman(text.Substring(3, text.Length - 4));

            string toPlayer = TargetWord(StatusTarget.Player, enemyCard) + "[", toEnemy = TargetWord(StatusTarget.Enemy, enemyCard) + "[";
            bool player = text.StartsWith(toPlayer), enemy = text.StartsWith(toEnemy);
            if ((!player && !enemy) || !text.EndsWith("]")) return null;

            int open = text.IndexOf('[') + 1;
            var parts = text.Substring(open, text.Length - open - 1).Split(',');
            if (parts.Length > 2) throw new FormatException();
            int k = Array.FindIndex(Kinds, x => parts[0].StartsWith(x.word));
            if (k < 0) throw new FormatException();

            var m = new StatusModule
            {
                Target = player ? StatusTarget.Player : StatusTarget.Enemy,
                Kind = Kinds[k].kind,
                Amount = int.Parse(parts[0].Substring(Kinds[k].word.Length)),
            };
            if (parts.Length == 2)
            {
                if (!parts[1].EndsWith("턴")) throw new FormatException();
                m.Turns = ParseTurns(parts[1].Substring(0, parts[1].Length - 1));
            }
            return Checked(m);
        }

        /// <summary>부적[ ] 안쪽을 읽는다: "방어3", "호소-3,3턴", "한2"</summary>
        static StatusModule ParseTalisman(string inner)
        {
            var parts = inner.Split(',');
            if (parts.Length > 2) throw new FormatException();
            string body = parts[0].Trim();
            int k = Array.FindIndex(TalismanKinds, x => body.StartsWith(x.word));
            if (k < 0) throw new FormatException();
            int amount = int.Parse(body.Substring(TalismanKinds[k].word.Length));
            if (amount <= 0) throw new FormatException();

            var m = new StatusModule { Target = StatusTarget.Player, Kind = TalismanKinds[k].kind, Amount = amount * TalismanKinds[k].sign, Talisman = true };
            if (parts.Length == 2)
            {
                string turns = parts[1].Trim();
                if (!turns.EndsWith("턴")) throw new FormatException();
                m.Turns = ParseTurns(turns.Substring(0, turns.Length - 1));
            }
            return m;
        }

        /// <summary>카드 효과 칸에 적는 글로 되돌린다 (ParseCard의 반대)</summary>
        public static string FormatCard(StatusModule m, bool enemyCard = false)
        {
            if (m.Talisman)
            {
                var k = Array.Find(TalismanKinds, x => x.kind == m.Kind);
                return $"부적[{k.word}{m.Amount * k.sign}" + (m.Turns > 0 ? $",{m.Turns}턴]" : "]");
            }
            string body = Word(m.Kind) + Number(m.Kind, m.Amount) + (m.Turns > 0 ? $",{m.Turns}턴" : "");
            return $"{TargetWord(m.Target, enemyCard)}[{body}]";
        }

        // ---------------- 넋 패턴 칸 ----------------

        /// <summary>패턴 글자 하나(BD3/2, XT3)를 모듈로 읽는다. 틀리면 FormatException.</summary>
        public static StatusModule ParsePattern(string token)
        {
            if (token.Length < 3 || (token[0] != 'B' && token[0] != 'X')) throw new FormatException();
            int k = Array.FindIndex(Kinds, x => x.letter == token[1]);
            if (k < 0) throw new FormatException();
            var parts = token.Substring(2).Split('/');
            if (parts.Length > 2) throw new FormatException();

            var m = new StatusModule { Target = token[0] == 'X' ? StatusTarget.Player : StatusTarget.Enemy, Kind = Kinds[k].kind };
            m.Amount = int.Parse(parts[0]) * PatternSign(m);
            if (parts.Length == 2) m.Turns = ParseTurns(parts[1]);
            return Checked(m);
        }

        /// <summary>패턴 칸에 적는 글로 되돌린다 (ParsePattern의 반대)</summary>
        public static string FormatPattern(StatusModule m)
        {
            char who = m.Target == StatusTarget.Player ? 'X' : 'B';
            char letter = Array.Find(Kinds, x => x.kind == m.Kind).letter;
            return $"{who}{letter}{m.Amount * PatternSign(m)}" + (m.Turns > 0 ? $"/{m.Turns}" : "");
        }

        /// <summary>패턴에서는 넋에게 유리한 쪽을 양수로 적는다: XD2는 주인공이 주는 피해 -2, BT2는 넋이 받는 피해 -2.</summary>
        static int PatternSign(StatusModule m)
        {
            if (m.Kind == StatusKind.DamageDealt) return m.Target == StatusTarget.Enemy ? 1 : -1;
            if (m.Kind == StatusKind.DamageTaken) return m.Target == StatusTarget.Player ? 1 : -1;
            return 1;
        }

        // ---------------- 설명 (화면용) ----------------

        static string Word(StatusKind kind) => Array.Find(Kinds, x => x.kind == kind).word;

        static string Number(StatusKind kind, int amount) => Signed(kind) && amount > 0 ? $"+{amount}" : amount.ToString();

        /// <summary>붙은 쪽에게 좋은 것인가 (버프). 아니면 디버프.</summary>
        public static bool IsBuff(StatusKind kind, int amount)
        {
            switch (kind)
            {
                case StatusKind.TurnWard: return true;
                case StatusKind.TurnHan: return true;
                case StatusKind.DamageDealt: return amount > 0;
                case StatusKind.DamageTaken: return amount < 0;
                default: return false;
            }
        }

        /// <summary>붙어 있는 버프·디버프를 읽는 글로: "받는 피해 +3 (2턴)"</summary>
        public static string Describe(StatusKind kind, int amount, int turns)
        {
            string tail = turns > 0 ? $" ({turns}턴)" : "";
            switch (kind)
            {
                case StatusKind.DrawDown: return $"뽑는 손패 -{amount}{tail}";
                case StatusKind.TurnWard: return $"턴마다 방어 {amount}{tail}";
                case StatusKind.TurnHan: return $"턴마다 한 {amount} 풀기{tail}";
                case StatusKind.DamageDealt: return $"주는 피해 {Number(kind, amount)}{tail}";
                case StatusKind.DamageTaken: return $"받는 피해 {Number(kind, amount)}{tail}";
                default: return $"턴마다 피해 {amount}{tail}";
            }
        }

        /// <summary>지속 부적을 읽는 글로: "턴마다 방어 3", "호소 -3 (3턴)"</summary>
        public static string DescribeTalisman(StatusKind kind, int amount, int turns) =>
            kind == StatusKind.DamageTaken ? $"호소 {Number(kind, amount)}" + (turns > 0 ? $" ({turns}턴)" : "") : Describe(kind, amount, turns);

        /// <summary>모듈을 읽는 글로 (카드 설명용): "넋: 받는 피해 +3 (2턴)", "부적: 턴마다 방어 3"</summary>
        public static string Describe(StatusModule m) =>
            m.Talisman ? "부적: " + DescribeTalisman(m.Kind, m.Amount, m.Turns) :
            (m.Target == StatusTarget.Player ? "나: " : "넋: ") + Describe(m.Kind, m.Amount, m.Turns);
    }
}
