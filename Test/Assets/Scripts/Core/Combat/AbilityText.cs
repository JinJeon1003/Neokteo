using System;
using System.Collections.Generic;
using System.Linq;

namespace Neokteo.Core
{
    /// <summary>
    /// 효과(Ability)를 짧은 글로 적고 읽는다 (엑셀 시트 "효과" 칸). 공백으로 구분.
    ///   한6 / 방어5 / 뽑기1 / 신력1      값 더하기 (시트의 수치 칸과 같은 효과. 같은 값끼리 합쳐 한 번에 준다)
    ///   빚1 / 쌓임풀기2                   빚 지기 / 넋의 쌓임 풀기
    ///   공명+1 / 공명-1 / 격앙+1          공명·격앙 바꾸기
    ///   공명당한2 / 격앙당한6 / 부적당방어3   카드를 낸 순간의 공명·격앙·부적 수 1당
    ///   폭주시키기 / 탈진시키기 / 감정=원망 / 공명비우기 (공명을 모두 쓴다)
    ///   전체                              이 카드의 한 피해를 다른 넋에게도 준다 (감정 판정·나머지 효과는 고른 넋만)
    ///   부적[방어3] / 부적[호소-3,3턴] / 부적[한2]   지속 부적 (턴 수가 없으면 전투 내내)
    ///   나[턴방어4,3턴] / 넋[받는피해+3,2턴]   버프·디버프 붙이기 (종류는 StatusModuleText, 넋은 고른 넋만)
    ///   연타2     이 카드의 공격을 2번 때린다 (맞춤:연타3처럼 조건을 붙일 수 있고, 가장 큰 것 하나만 쓴다)
    ///   호소5 / 호소4 연타3 / 감정=두려움 / 상대[손패감소1,1턴] / 자신[주는피해+2,2턴]   넋의 카드에 쓰는 효과 (ParseEnemy)
    ///   맞춤: / 어긋남: / 폭주: / 탈진:     앞에 붙이면 조건 (예: 맞춤:뽑기1)
    /// </summary>
    public static class AbilityText
    {
        // 공격(Attack)은 달래의 카드에서 "한6", 넋의 카드에서 "호소6"으로 적는다
        const string CardAttack = "한", EnemyAttack = "호소", MultiHit = "연타";

        static readonly (string word, AbilityStat stat)[] Stats =
        {
            ("방어", AbilityStat.Ward), ("뽑기", AbilityStat.Draw),
            ("신력", AbilityStat.Power), ("공명", AbilityStat.Resonance), ("격앙", AbilityStat.Agitation),
            ("빚", AbilityStat.Debt), ("쌓임풀기", AbilityStat.ReduceStacks),
        };

        static readonly (string word, AbilityScale per)[] Scales =
        {
            ("공명", AbilityScale.Resonance), ("격앙", AbilityScale.Agitation), ("부적", AbilityScale.Talismans),
        };

        static readonly (string word, AbilityCondition cond)[] Conditions =
        {
            ("맞춤", AbilityCondition.Matched), ("어긋남", AbilityCondition.Missed),
            ("폭주", AbilityCondition.Enraged), ("탈진", AbilityCondition.Staggered),
        };

        static readonly (string word, Emotion emotion)[] Emotions =
        {
            ("그리움", Emotion.Longing), ("두려움", Emotion.Fear), ("원망", Emotion.Resentment),
        };

        const string Help = "한6, 방어5, 뽑기1, 신력1, 빚1, 쌓임풀기2, 공명+1, 격앙+1, 공명당한2, 공명비우기, 폭주시키기, 탈진시키기, 전체, 연타2, 감정=원망, 부적[방어3], 부적[호소-3,3턴], 나[턴방어4,3턴], 넋[받는피해+3,2턴] (손패감소·턴방어·턴피해·주는피해·받는피해), 앞에 맞춤:/어긋남:/폭주:/탈진:";

        const string EnemyHelp = "호소5 (맨 앞에 하나만), 연타3 (호소 바로 뒤에), 감정=두려움, 상대[손패감소1,1턴], 자신[주는피해+2,2턴]";

        /// <summary>넋의 카드가 쓸 수 있는 효과인가. 달래의 카드는 호소만 빼고 모두 쓴다.</summary>
        static bool EnemyCanUse(Ability a) =>
            a.Condition == AbilityCondition.None
            && (a.Kind == AbilityKind.Attack || a.Kind == AbilityKind.MultiHit || a.Kind == AbilityKind.SetEmotion || (a.Kind == AbilityKind.Status && !a.Status.Talisman));

        /// <summary>넋 카드의 효과 글을 읽는다. 넋이 쓸 수 없는 효과거나 호소가 맨 앞 하나가 아니거나 연타가 호소 바로 뒤가 아니면 FormatException.</summary>
        public static Ability[] ParseEnemy(string text)
        {
            var list = new List<Ability>();
            foreach (var raw in Tokens(text))
            {
                Ability a = null;
                try { a = ParseEnemyOne(raw); }
                catch (Exception e) when (e is FormatException || e is OverflowException) { }
                if (a == null || !EnemyCanUse(a) || (a.Kind == AbilityKind.Attack && list.Count > 0)
                    || (a.Kind == AbilityKind.MultiHit && (list.Count != 1 || list[0].Kind != AbilityKind.Attack)))
                    throw new FormatException($"넋의 카드에 쓸 수 없는 효과 '{raw}' ({EnemyHelp})");
                list.Add(a);
            }
            return list.ToArray();
        }

        static Ability ParseEnemyOne(string t)
        {
            if (t.StartsWith(EnemyAttack))
            {
                int amount = int.Parse(t.Substring(EnemyAttack.Length));
                return amount > 0 ? Ability.Attack(amount) : null;
            }
            var status = StatusModuleText.ParseCard(t, enemyCard: true);
            if (status != null) return Ability.Attach(status);
            if (t.StartsWith("나[") || t.StartsWith("넋[")) return null;   // 달래의 카드에서 쓰는 말. 누구인지 헷갈리지 않게 막는다
            var a = ParseOne(t);
            return a.Kind == AbilityKind.Attack ? null : a;   // "한6"은 달래의 공격. 넋의 공격은 "호소6"으로만 적는다
        }

        /// <summary>넋 카드의 효과 목록을 글로 되돌린다 (ParseEnemy의 반대)</summary>
        public static string FormatEnemy(IEnumerable<Ability> abilities) =>
            string.Join(" ", (abilities ?? Enumerable.Empty<Ability>()).Select(a =>
                a.Kind == AbilityKind.Attack ? EnemyAttack + a.Amount
                : a.Kind == AbilityKind.Status ? StatusModuleText.FormatCard(a.Status, enemyCard: true) : Format(a)));

        static string[] Tokens(string text) =>
            (text ?? "").Split(new[] { ' ', ';', '\t', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);

        /// <summary>글을 효과 목록으로. 잘못된 칸이 있으면 FormatException (메시지에 어느 칸인지 담는다)</summary>
        public static Ability[] Parse(string text)
        {
            var list = new List<Ability>();
            foreach (var raw in Tokens(text))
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
        static Ability ParseOne(string token)
        {
            var cond = AbilityCondition.None;
            int colon = token.IndexOf(':');
            if (colon >= 0)
            {
                string head = token.Substring(0, colon);
                int ci = Array.FindIndex(Conditions, c => c.word == head);
                if (ci < 0) throw new FormatException();
                cond = Conditions[ci].cond;
                token = token.Substring(colon + 1);
            }

            Ability e = ParseBody(token);
            e.Condition = cond;
            return e;
        }

        /// <summary>조건을 뗀 효과를 읽는다. 정해진 낱말 → 감정= → 부적[ ]·나[ ]·넋[ ] → (○○당)수치 순으로 맞춰 보고, 없으면 FormatException.</summary>
        static Ability ParseBody(string t)
        {
            if (t == "폭주시키기") return new Ability { Kind = AbilityKind.ForceEnrage };
            if (t == "탈진시키기") return new Ability { Kind = AbilityKind.StaggerEnemy };

            if (t == "공명비우기") return new Ability { Kind = AbilityKind.SpendResonance };

            if (t == "전체") return new Ability { Kind = AbilityKind.HitAll };

            if (t.StartsWith(MultiHit))
            {
                int times = int.Parse(t.Substring(MultiHit.Length));
                if (times < 2) throw new FormatException();
                return Ability.MultiHit(times);
            }

            if (t.StartsWith("감정="))
            {
                string name = t.Substring(3);
                int ei = Array.FindIndex(Emotions, x => x.word == name);
                if (ei < 0) throw new FormatException();
                return new Ability { Kind = AbilityKind.SetEmotion, Emotion = Emotions[ei].emotion };
            }

            var status = StatusModuleText.ParseCard(t);
            if (status != null) return new Ability { Kind = AbilityKind.Status, Status = status };

            // ○○당 비례
            var per = AbilityScale.None;
            int dang = t.IndexOf('당');
            if (dang > 0)
            {
                string head = t.Substring(0, dang);
                int si = Array.FindIndex(Scales, x => x.word == head);
                if (si < 0) throw new FormatException();
                per = Scales[si].per;
                t = t.Substring(dang + 1);
            }

            if (t.StartsWith(CardAttack))
            {
                int amount = int.Parse(t.Substring(CardAttack.Length));
                if (amount <= 0) throw new FormatException();
                return new Ability { Kind = AbilityKind.Attack, Per = per, Amount = amount };
            }

            foreach (var (word, stat) in Stats)
            {
                if (!t.StartsWith(word)) continue;
                string num = t.Substring(word.Length);
                if (num.Length == 0) throw new FormatException();
                int amount = int.Parse(num);
                // 공명·격앙만 줄일 수 있다. 비례 효과는 공명·격앙을 바꾸지 않는다 (되먹임 방지).
                bool signed = stat == AbilityStat.Resonance || stat == AbilityStat.Agitation;
                if (amount == 0 || (!signed && amount < 0)) throw new FormatException();
                if (signed && per != AbilityScale.None) throw new FormatException();
                return new Ability { Kind = AbilityKind.Gain, Stat = stat, Per = per, Amount = amount };
            }
            throw new FormatException();
        }

        // ---------------- 글로 되돌리기 ----------------

        /// <summary>효과 목록을 시트에 적는 글로 되돌린다 (Parse의 반대)</summary>
        public static string Format(IEnumerable<Ability> abilities)
        {
            return string.Join(" ", (abilities ?? Enumerable.Empty<Ability>()).Select(Format));
        }

        /// <summary>효과 하나를 시트에 적는 글로 (조건 포함)</summary>
        public static string Format(Ability e)
        {
            string head = e.Condition == AbilityCondition.None ? "" : Conditions.First(c => c.cond == e.Condition).word + ":";
            return head + FormatBody(e);
        }

        /// <summary>조건을 뺀 효과 부분만 시트 글로</summary>
        static string FormatBody(Ability e)
        {
            switch (e.Kind)
            {
                case AbilityKind.ForceEnrage: return "폭주시키기";
                case AbilityKind.StaggerEnemy: return "탈진시키기";
                case AbilityKind.SpendResonance: return "공명비우기";
                case AbilityKind.HitAll: return "전체";
                case AbilityKind.MultiHit: return MultiHit + e.Amount;
                case AbilityKind.Attack: return PerWord(e) + CardAttack + e.Amount;
                case AbilityKind.Status: return StatusModuleText.FormatCard(e.Status);
                case AbilityKind.SetEmotion: return "감정=" + Emotions.First(x => x.emotion == e.Emotion).word;
                default:
                {
                    string word = Stats.First(x => x.stat == e.Stat).word;
                    bool signed = e.Stat == AbilityStat.Resonance || e.Stat == AbilityStat.Agitation;
                    return PerWord(e) + word + (signed && e.Amount > 0 ? "+" : "") + e.Amount;
                }
            }
        }

        /// <summary>비례 효과의 앞말 ("공명당"). 비례가 아니면 빈 글</summary>
        static string PerWord(Ability e) => e.Per == AbilityScale.None ? "" : Scales.First(x => x.per == e.Per).word + "당";

        // ---------------- 설명 (화면용) ----------------

        /// <summary>효과 하나를 사람이 읽는 글로 (달래의 카드 설명에 쓴다). 조건·비례가 없는 기본 수치는 굵게 쓴다</summary>
        public static string Describe(Ability e)
        {
            string head;
            switch (e.Condition)
            {
                case AbilityCondition.Matched: head = "감정이 맞으면 "; break;
                case AbilityCondition.Missed: head = "감정이 어긋나면 "; break;
                case AbilityCondition.Enraged: head = "폭주 중이면 "; break;
                case AbilityCondition.Staggered: head = "탈진 중이면 "; break;
                default: head = ""; break;
            }
            return head + DescribeBody(e);
        }

        /// <summary>조건을 뺀 효과 부분만 읽는 글로</summary>
        static string DescribeBody(Ability e)
        {
            string per = e.Per == AbilityScale.None ? ""
                       : e.Per == AbilityScale.Resonance ? "공명 1당 "
                       : e.Per == AbilityScale.Agitation ? "격앙 1당 " : "부적 1개당 ";
            string n = e.IsPlain ? $"<b>{e.Amount}</b>" : e.Amount.ToString();
            switch (e.Kind)
            {
                case AbilityKind.Attack: return $"{per}한 {n} 풀기";
                case AbilityKind.ForceEnrage: return "넋을 폭주시킨다";
                case AbilityKind.StaggerEnemy: return "넋을 탈진시킨다";
                case AbilityKind.SpendResonance: return "공명을 모두 쓴다";
                case AbilityKind.HitAll: return "모든 넋의 한을 함께 푼다";
                case AbilityKind.MultiHit: return $"{e.Amount}번 이어서 푼다";
                case AbilityKind.Status: return StatusModuleText.Describe(e.Status);
                case AbilityKind.SetEmotion: return $"넋의 감정을 {Emotions.First(x => x.emotion == e.Emotion).word}(으)로";
                default:
                {
                    switch (e.Stat)
                    {
                        case AbilityStat.Ward: return $"{per}방어 {n}";
                        case AbilityStat.Draw: return $"{per}카드 {n}장 뽑기";
                        case AbilityStat.Power: return $"{per}신력 +{n}";
                        case AbilityStat.Debt: return $"{per}빚 +{e.Amount} (동티 상승)";
                        case AbilityStat.ReduceStacks: return $"{per}쌓임 {n} 풀기";
                        case AbilityStat.Resonance: return e.Amount > 0 ? $"공명 +{e.Amount}" : $"공명 {e.Amount}";
                        default: return e.Amount > 0 ? $"격앙 +{e.Amount}" : $"격앙 {e.Amount}";
                    }
                }
            }
        }
    }
}
