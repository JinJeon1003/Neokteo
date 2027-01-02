using System;
using System.Collections.Generic;
using System.Linq;

namespace Neokteo.Core
{
    /// <summary>
    /// 넋의 행동 패턴(넋 카드의 목록)을 짧은 글로 적고 읽는다 (코드 데이터·엑셀 시트 공용). 공백으로 구분.
    ///   W6     호소 6
    ///   W4x3   연타: 호소 4를 3번 (강한 호소도 H6x3/5처럼)
    ///   H18/6  강한 호소 18 (정신력 6을 치르면 막을 수 있음 = 공양)
    ///   C1     매달림 1 (다음 턴 손패 -1)
    ///   SL / SF / SR   감정 변화 (그리움 / 두려움 / 원망)
    ///   BD3/2  XT3/2   버프·디버프만 붙이는 행동 (글자는 StatusModuleText)
    ///   W8+XT3/2       호소하고 나서 디버프도 붙인다. +로 여럿을 잇는다. 뒤에는 버프·디버프와 C1만 올 수 있다
    /// 이름 있는 넋 카드를 부르는 #id는 시트(DataSheets)가 에셋으로 바꾼다.
    /// </summary>
    public static class PatternText
    {
        /// <summary>패턴 글을 칸으로 나눈다</summary>
        public static string[] Split(string text) =>
            (text ?? "").Split(new[] { ' ', ',', ';', '\t' }, StringSplitOptions.RemoveEmptyEntries);

        /// <summary>글을 패턴으로. 잘못된 칸이 있으면 FormatException (메시지에 어느 칸인지 담는다)</summary>
        public static EnemyCardDef[] Parse(string text)
        {
            var list = new List<EnemyCardDef>();
            foreach (var raw in Split(text))
            {
                string token = raw.Trim().ToUpperInvariant();
                try
                {
                    var parts = token.Split('+');
                    if (Array.Exists(parts, m => m.Length < 2)) throw new FormatException();
                    var card = new EnemyCardDef();
                    var abilities = ParseMain(parts[0], card);
                    abilities.AddRange(parts.Skip(1).Select(m => Ability.Attach(ParseModule(m))));
                    card.Abilities = abilities.ToArray();
                    list.Add(card);
                }
                catch (Exception e) when (e is FormatException || e is OverflowException)
                {
                    throw new FormatException($"알 수 없는 패턴 칸 '{raw}' (W6, W4x3, H18/6, C1, SL/SF/SR, BD3/2·BT2/2·BW4/2, XD2/2·XT3/2·XP3/3·XC1/2 중 하나. W8+XT3/2처럼 +로 버프·디버프를 잇는다)");
                }
            }
            return list.ToArray();
        }

        /// <summary>행동의 앞부분을 읽는다 (호소·감정 변화, 나머지는 ParseModule). 강한 호소면 공양 비용을 card에 적는다.</summary>
        static List<Ability> ParseMain(string token, EnemyCardDef card)
        {
            string rest = token.Substring(1);
            switch (token[0])
            {
                case 'W': return ParseAttack(rest);
                case 'H':
                    var parts = rest.Split('/');
                    if (parts.Length != 2) throw new FormatException();
                    card.AppeaseCost = int.Parse(parts[1]);
                    return ParseAttack(parts[0]);
                case 'S':
                    if (rest.Length != 1) throw new FormatException();
                    return new List<Ability> { Ability.ToEmotion(EmotionFromLetter(rest[0])) };
                default: return new List<Ability> { Ability.Attach(ParseModule(token)) };
            }
        }

        /// <summary>호소 피해를 읽는다: 6, 연타면 4X3 (글은 대문자로 바꾼 뒤다)</summary>
        static List<Ability> ParseAttack(string text)
        {
            var parts = text.Split('X');
            if (parts.Length > 2) throw new FormatException();
            var list = new List<Ability> { Ability.Attack(int.Parse(parts[0])) };
            if (parts.Length == 1) return list;
            int times = int.Parse(parts[1]);
            if (times < 2) throw new FormatException();
            list.Add(Ability.MultiHit(times));
            return list;
        }

        /// <summary>버프·디버프 한 칸. C1(매달림 1)은 손패감소 1턴으로 읽는다.</summary>
        static StatusModule ParseModule(string token)
        {
            if (token[0] != 'C') return StatusModuleText.ParsePattern(token);
            return StatusModuleText.ParsePattern("X" + token + "/1");
        }

        /// <summary>패턴을 글로 되돌린다 (Parse의 반대. 시트 내보내기용)</summary>
        public static string Format(IEnumerable<EnemyCardDef> pattern)
        {
            return string.Join(" ", (pattern ?? Enumerable.Empty<EnemyCardDef>()).Select(Format));
        }

        /// <summary>넋 카드 하나를 글 한 칸으로 (예: W6, W4x3, H18/6, W8+XT3/2)</summary>
        public static string Format(EnemyCardDef card) => string.Join("+", card.Abilities.Where(a => a.Kind != AbilityKind.MultiHit).Select(a =>
        {
            switch (a.Kind)
            {
                case AbilityKind.Attack:
                    string damage = a.Amount + (card.HitCount > 1 ? "x" + card.HitCount : "");
                    return card.AppeaseCost > 0 ? $"H{damage}/{card.AppeaseCost}" : $"W{damage}";
                case AbilityKind.SetEmotion: return "S" + EmotionLetter(a.Emotion);
                default: return FormatModule(a.Status);
            }
        }));

        /// <summary>버프·디버프 한 칸을 글로 (ParseModule의 반대). 손패감소 1턴은 C1로 적는다.</summary>
        static string FormatModule(StatusModule m) =>
            m.Kind == StatusKind.DrawDown && m.Turns == 1 ? $"C{m.Amount}" : StatusModuleText.FormatPattern(m);

        /// <summary>감정 글자(L/F/R, 대소문자 무관)를 감정으로. 다른 글자면 FormatException</summary>
        public static Emotion EmotionFromLetter(char c)
        {
            switch (char.ToUpperInvariant(c))
            {
                case 'L': return Emotion.Longing;
                case 'F': return Emotion.Fear;
                case 'R': return Emotion.Resentment;
                default: throw new FormatException($"알 수 없는 감정 글자 '{c}' (L/F/R)");
            }
        }

        /// <summary>감정을 글자로 (그리움 L, 두려움 F, 원망 R)</summary>
        public static char EmotionLetter(Emotion e)
        {
            switch (e)
            {
                case Emotion.Longing: return 'L';
                case Emotion.Fear: return 'F';
                default: return 'R';
            }
        }
    }
}
