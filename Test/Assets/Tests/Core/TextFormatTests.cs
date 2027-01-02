using System;
using NUnit.Framework;

namespace Neokteo.Core.Tests
{
    /// <summary>시트에 적는 효과·패턴 글을 읽고 되돌린다. 틀린 글은 조용히 넘어가지 않고 오류가 난다.</summary>
    public class TextFormatTests
    {
        [TestCase("한6 방어5 뽑기1 신력1 빚1 쌓임풀기2")]
        [TestCase("공명+1 공명-1 격앙+2 격앙-3")]
        [TestCase("공명당한2 격앙당한6 부적당방어3")]
        [TestCase("폭주시키기 탈진시키기 공명비우기 전체 감정=원망")]
        [TestCase("한3 연타2 맞춤:연타3")]
        [TestCase("부적[방어3] 부적[호소-3,3턴] 부적[한2,1턴]")]
        [TestCase("나[턴방어4,3턴] 넋[받는피해+3,2턴] 넋[주는피해-2] 나[손패감소1,1턴] 넋[턴피해4,3턴]")]
        [TestCase("맞춤:뽑기1 어긋남:격앙+1 폭주:탈진시키기 탈진:한6")]
        public void 카드_효과_글은_되돌려도_같다(string text) =>
            Assert.AreEqual(text, AbilityText.Format(AbilityText.Parse(text)));

        [TestCase("한")]
        [TestCase("한0")]
        [TestCase("방어-3")]
        [TestCase("공명당공명+1")]
        [TestCase("넋[손패감소1,1턴]")]
        [TestCase("나[턴방어4,0턴]")]
        [TestCase("부적[방어]")]
        [TestCase("없는말3")]
        [TestCase("없는조건:한3")]
        [TestCase("호소5")]
        [TestCase("연타1")]
        [TestCase("연타")]
        [TestCase("공명당연타2")]
        public void 틀린_카드_효과_글은_오류가_난다(string text) =>
            Assert.Throws<FormatException>(() => AbilityText.Parse(text));

        [TestCase("호소5 상대[손패감소1,1턴] 자신[주는피해+2,2턴]")]
        [TestCase("호소4 연타3 상대[받는피해+1,2턴]")]
        [TestCase("감정=두려움")]
        public void 넋_카드_효과_글은_되돌려도_같다(string text) =>
            Assert.AreEqual(text, AbilityText.FormatEnemy(AbilityText.ParseEnemy(text)));

        [TestCase("방어5")]
        [TestCase("감정=두려움 호소5")]
        [TestCase("한5")]
        [TestCase("연타3")]
        [TestCase("호소5 상대[손패감소1,1턴] 연타3")]
        [TestCase("호소5 연타2 연타3")]
        [TestCase("부적[방어3]")]
        [TestCase("나[손패감소1,1턴]")]
        public void 넋이_쓸_수_없는_효과는_오류가_난다(string text) =>
            Assert.Throws<FormatException>(() => AbilityText.ParseEnemy(text));

        [TestCase("W6 H18/6 C1 SL SF SR")]
        [TestCase("W4x3 H6x3/5 W4x2+XT1/2")]
        [TestCase("BD3/2 BT2/2 BW4/2 XD2/2 XT3/2 XP3/3 XC1/2 W8+XT3/2+C1")]
        public void 넋_패턴_글은_되돌려도_같다(string text) =>
            Assert.AreEqual(text, PatternText.Format(PatternText.Parse(text)));

        [TestCase("Q3")]
        [TestCase("W")]
        [TestCase("H18")]
        [TestCase("W6+W3")]
        [TestCase("W4x1")]
        [TestCase("W4x")]
        [TestCase("W4x2x3")]
        [TestCase("BD0/2")]
        public void 틀린_넋_패턴_글은_오류가_난다(string text) =>
            Assert.Throws<FormatException>(() => PatternText.Parse(text));
    }
}
