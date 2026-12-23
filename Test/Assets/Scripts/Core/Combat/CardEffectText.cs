using System;
using System.Collections.Generic;
using System.Linq;

namespace Neokteo.Core
{
    /// <summary>
    /// 카드 효과를 짧은 글로 적고 읽는다 (엑셀 시트 "효과" 칸). 공백으로 구분.
    ///   한6 / 방어5 / 뽑기1 / 신력1      값 더하기 (한 피해는 카드의 한피해와 합쳐 한 번에 준다)
    ///   공명+1 / 공명-1 / 격앙+1          공명·격앙 바꾸기
    ///   공명당한2 / 격앙당한6 / 부적당방어3   카드를 낸 순간의 공명·격앙·부적 수 1당
    ///   폭주시키기 / 탈진시키기 / 감정=원망
    ///   전체                              이 카드의 한 피해를 다른 넋에게도 준다 (감정 판정·나머지 효과는 고른 넋만)
    ///   부적[방어3] / 부적[호소-3,3턴] / 부적[한2]   지속 부적 (턴 수가 없으면 전투 내내)
    ///   맞춤: / 어긋남: / 폭주: / 탈진:     앞에 붙이면 조건 (예: 맞춤:뽑기1)
    /// </summary>
    public static class CardEffectText
    {
        static readonly (string word, EffectStat stat)[] Stats =
        {
            ("한", EffectStat.Han), ("방어", EffectStat.Ward), ("뽑기", EffectStat.Draw),
            ("신력", EffectStat.Power), ("공명", EffectStat.Resonance), ("격앙", EffectStat.Agitation),
        };

        static readonly (string word, EffectScale per)[] Scales =
        {
            ("공명", EffectScale.Resonance), ("격앙", EffectScale.Agitation), ("부적", EffectScale.Talismans),
        };

        static readonly (string word, EffectCondition cond)[] Conditions =
        {
            ("맞춤", EffectCondition.Matched), ("어긋남", EffectCondition.Missed),
            ("폭주", EffectCondition.Enraged), ("탈진", EffectCondition.Staggered),
        };

        static readonly (string word, Emotion emotion)[] Emotions =
        {
            ("그리움", Emotion.Longing), ("두려움", Emotion.Fear), ("원망", Emotion.Resentment),
        };

        const string Help = "한6, 방어5, 뽑기1, 신력1, 공명+1, 격앙+1, 공명당한2, 폭주시키기, 탈진시키기, 전체, 감정=원망, 부적[방어3], 부적[호소-3,3턴], 앞에 맞춤:/어긋남:/폭주:/탈진:";

        /// <summary>글을 효과 목록으로. 잘못된 칸이 있으면 FormatException (메시지에 어느 칸인지 담는다)</summary>
        public static CardEffect[] Parse(string text)
        {
            var list = new List<CardEffect>();
            foreach (var raw in (text ?? "").Split(new[] { ' ', ';', '\t', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries))
            {
                try { list.Add(ParseOne(raw.Trim())); }
                catch (Exception e) when (e is FormatException || e is OverflowException)
                {
                    throw new FormatException($"알 수 없는 효과 '{raw}' ({Help})");
                }
            }
            return list.ToArray();
        }

        /// <summary>효과 한 칸을 읽는다: 앞의 "조건:"을 떼어 내고 나머지는 ParseBody에 맡긴다.</summary>
        static CardEffect ParseOne(string token)
        {
            var cond = EffectCondition.None;
            int colon = token.IndexOf(':');
            if (colon >= 0)
            {
                string head = token.Substring(0, colon);
                int ci = Array.FindIndex(Conditions, c => c.word == head);
                if (ci < 0) throw new FormatException();
                cond = Conditions[ci].cond;
                token = token.Substring(colon + 1);
            }

            CardEffect e = ParseBody(token);
            e.Condition = cond;
            return e;
        }

        /// <summary>조건을 뗀 효과를 읽는다. 정해진 낱말 → 감정= → 부적[ ] → (○○당)수치 순으로 맞춰 보고, 없으면 FormatException.</summary>
        static CardEffect ParseBody(string t)
        {
            if (t == "폭주시키기") return new CardEffect { Kind = CardEffectKind.ForceEnrage };
            if (t == "탈진시키기") return new CardEffect { Kind = CardEffectKind.StaggerEnemy };

            if (t == "전체") return new CardEffect { Kind = CardEffectKind.HitAll };

            if (t.StartsWith("감정="))
            {
                string name = t.Substring(3);
                int ei = Array.FindIndex(Emotions, x => x.word == name);
                if (ei < 0) throw new FormatException();
                return new CardEffect { Kind = CardEffectKind.SetEmotion, Emotion = Emotions[ei].emotion };
            }

            if (t.StartsWith("부적[") && t.EndsWith("]"))
                return ParseTalisman(t.Substring(3, t.Length - 4));

            // ○○당 비례
            var per = EffectScale.None;
            int dang = t.IndexOf('당');
            if (dang > 0)
            {
                string head = t.Substring(0, dang);
                int si = Array.FindIndex(Scales, x => x.word == head);
                if (si < 0) throw new FormatException();
                per = Scales[si].per;
                t = t.Substring(dang + 1);
            }

            foreach (var (word, stat) in Stats)
            {
                if (!t.StartsWith(word)) continue;
                string num = t.Substring(word.Length);
                if (num.Length == 0) throw new FormatException();
                int amount = int.Parse(num);
                // 공명·격앙만 줄일 수 있다. 비례 효과는 공명·격앙을 바꾸지 않는다 (되먹임 방지).
                bool signed = stat == EffectStat.Resonance || stat == EffectStat.Agitation;
                if (amount == 0 || (!signed && amount < 0)) throw new FormatException();
                if (signed && per != EffectScale.None) throw new FormatException();
                return new CardEffect { Kind = CardEffectKind.Gain, Stat = stat, Per = per, Amount = amount };
            }
            throw new FormatException();
        }

        /// <summary>부적[ ] 안쪽을 읽는다: "방어3", "호소-3,3턴", "한2". 턴 수가 없으면 Turns = 0 (전투 내내).</summary>
        static CardEffect ParseTalisman(string inner)
        {
            var parts = inner.Split(',');
            if (parts.Length < 1 || parts.Length > 2) throw new FormatException();
            string body = parts[0].Trim();
            var e = new CardEffect { Kind = CardEffectKind.Talisman };
            if (body.StartsWith("방어")) { e.Talisman = TalismanKind.TurnWard; e.Amount = int.Parse(body.Substring(2)); }
            else if (body.StartsWith("호소-")) { e.Talisman = TalismanKind.WailReduce; e.Amount = int.Parse(body.Substring(3)); }
            else if (body.StartsWith("한")) { e.Talisman = TalismanKind.TurnHan; e.Amount = int.Parse(body.Substring(1)); }
            else throw new FormatException();
            if (e.Amount <= 0) throw new FormatException();

            if (parts.Length == 2)
            {
                string turns = parts[1].Trim();
                if (!turns.EndsWith("턴")) throw new FormatException();
                e.Turns = int.Parse(turns.Substring(0, turns.Length - 1));
                if (e.Turns <= 0) throw new FormatException();
            }
            return e;
        }

        // ---------------- 글로 되돌리기 ----------------

        /// <summary>효과 목록을 시트에 적는 글로 되돌린다 (Parse의 반대)</summary>
        public static string Format(IEnumerable<CardEffect> effects)
        {
            return string.Join(" ", (effects ?? Enumerable.Empty<CardEffect>()).Select(Format));
        }

        /// <summary>효과 하나를 시트에 적는 글로 (조건 포함)</summary>
        public static string Format(CardEffect e)
        {
            string head = e.Condition == EffectCondition.None ? "" : Conditions.First(c => c.cond == e.Condition).word + ":";
            return head + FormatBody(e);
        }

        /// <summary>조건을 뺀 효과 부분만 시트 글로</summary>
        static string FormatBody(CardEffect e)
        {
            switch (e.Kind)
            {
                case CardEffectKind.ForceEnrage: return "폭주시키기";
                case CardEffectKind.StaggerEnemy: return "탈진시키기";
                case CardEffectKind.HitAll: return "전체";
                case CardEffectKind.SetEmotion: return "감정=" + Emotions.First(x => x.emotion == e.Emotion).word;
                case CardEffectKind.Talisman:
                {
                    string body = e.Talisman == TalismanKind.TurnWard ? $"방어{e.Amount}"
                                : e.Talisman == TalismanKind.WailReduce ? $"호소-{e.Amount}" : $"한{e.Amount}";
                    return e.Turns > 0 ? $"부적[{body},{e.Turns}턴]" : $"부적[{body}]";
                }
                default:
                {
                    string per = e.Per == EffectScale.None ? "" : Scales.First(x => x.per == e.Per).word + "당";
                    string word = Stats.First(x => x.stat == e.Stat).word;
                    bool signed = e.Stat == EffectStat.Resonance || e.Stat == EffectStat.Agitation;
                    return per + word + (signed && e.Amount > 0 ? "+" : "") + e.Amount;
                }
            }
        }

        // ---------------- 설명 (화면용) ----------------

        /// <summary>효과 하나를 사람이 읽는 글로 (카드 설명에 쓴다)</summary>
        public static string Describe(CardEffect e)
        {
            string head;
            switch (e.Condition)
            {
                case EffectCondition.Matched: head = "감정이 맞으면 "; break;
                case EffectCondition.Missed: head = "감정이 어긋나면 "; break;
                case EffectCondition.Enraged: head = "폭주 중이면 "; break;
                case EffectCondition.Staggered: head = "탈진 중이면 "; break;
                default: head = ""; break;
            }
            return head + DescribeBody(e);
        }

        /// <summary>조건을 뺀 효과 부분만 읽는 글로</summary>
        static string DescribeBody(CardEffect e)
        {
            switch (e.Kind)
            {
                case CardEffectKind.ForceEnrage: return "넋을 폭주시킨다";
                case CardEffectKind.StaggerEnemy: return "넋을 탈진시킨다";
                case CardEffectKind.HitAll: return "모든 넋의 한을 함께 푼다";
                case CardEffectKind.SetEmotion: return $"넋의 감정을 {Emotions.First(x => x.emotion == e.Emotion).word}(으)로";
                case CardEffectKind.Talisman:
                {
                    string body = e.Talisman == TalismanKind.TurnWard ? $"턴마다 방어 {e.Amount}"
                                : e.Talisman == TalismanKind.WailReduce ? $"호소 -{e.Amount}" : $"턴마다 한 {e.Amount} 풀기";
                    return $"부적: {body}" + (e.Turns > 0 ? $" ({e.Turns}턴)" : "");
                }
                default:
                {
                    string per = e.Per == EffectScale.None ? ""
                               : e.Per == EffectScale.Resonance ? "공명 1당 "
                               : e.Per == EffectScale.Agitation ? "격앙 1당 " : "부적 1개당 ";
                    switch (e.Stat)
                    {
                        case EffectStat.Han: return $"{per}한 {e.Amount} 풀기";
                        case EffectStat.Ward: return $"{per}방어 {e.Amount}";
                        case EffectStat.Draw: return $"{per}카드 {e.Amount}장 뽑기";
                        case EffectStat.Power: return $"{per}신력 +{e.Amount}";
                        case EffectStat.Resonance: return e.Amount > 0 ? $"공명 +{e.Amount}" : $"공명 {e.Amount}";
                        default: return e.Amount > 0 ? $"격앙 +{e.Amount}" : $"격앙 {e.Amount}";
                    }
                }
            }
        }
    }
}
