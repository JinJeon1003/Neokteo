using System;
using System.Collections.Generic;
using System.Linq;

namespace Neokteo.Core
{
    /// <summary>
    /// 넋의 행동 패턴을 짧은 글로 적고 읽는다 (코드 데이터·엑셀 시트 공용). 공백으로 구분.
    ///   W6     호소 6
    ///   H18/6  강한 호소 18 (정신력 6을 치르면 막을 수 있음 = 공양)
    ///   C1     매달림 1 (다음 턴 손패 -1)
    ///   SL / SF / SR   감정 변화 (그리움 / 두려움 / 원망)
    /// </summary>
    public static class PatternText
    {
        /// <summary>글을 패턴으로. 잘못된 칸이 있으면 FormatException (메시지에 어느 칸인지 담는다)</summary>
        public static IntentDef[] Parse(string text)
        {
            var list = new List<IntentDef>();
            foreach (var raw in (text ?? "").Split(new[] { ' ', ',', ';', '\t' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string token = raw.Trim().ToUpperInvariant();
                char kind = token[0];
                string rest = token.Substring(1);
                try
                {
                    switch (kind)
                    {
                        case 'W':
                            list.Add(new IntentDef { Type = IntentType.Wail, Value = int.Parse(rest) });
                            break;
                        case 'H':
                        {
                            var parts = rest.Split('/');
                            if (parts.Length != 2) throw new FormatException();
                            list.Add(new IntentDef { Type = IntentType.Wail, Value = int.Parse(parts[0]), AppeaseCost = int.Parse(parts[1]) });
                            break;
                        }
                        case 'C':
                            list.Add(new IntentDef { Type = IntentType.Cling, Value = int.Parse(rest) });
                            break;
                        case 'S':
                            if (rest.Length != 1) throw new FormatException();
                            list.Add(new IntentDef { Type = IntentType.Shift, NewEmotion = EmotionFromLetter(rest[0]) });
                            break;
                        default:
                            throw new FormatException();
                    }
                }
                catch (Exception e) when (e is FormatException || e is OverflowException)
                {
                    throw new FormatException($"알 수 없는 패턴 칸 '{raw}' (W6, H18/6, C1, SL/SF/SR 중 하나)");
                }
            }
            return list.ToArray();
        }

        /// <summary>패턴을 글로 되돌린다 (Parse의 반대. 시트 내보내기용)</summary>
        public static string Format(IEnumerable<IntentDef> pattern)
        {
            return string.Join(" ", (pattern ?? Enumerable.Empty<IntentDef>()).Select(Format));
        }

        /// <summary>행동 하나를 글 한 칸으로 (예: W6, H18/6)</summary>
        public static string Format(IntentDef i)
        {
            switch (i.Type)
            {
                case IntentType.Wail: return i.AppeaseCost > 0 ? $"H{i.Value}/{i.AppeaseCost}" : $"W{i.Value}";
                case IntentType.Cling: return $"C{i.Value}";
                default: return "S" + EmotionLetter(i.NewEmotion ?? Emotion.Longing);
            }
        }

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
