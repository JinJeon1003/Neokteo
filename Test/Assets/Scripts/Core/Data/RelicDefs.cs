using System;

namespace Neokteo.Core
{
    /// <summary>유물 정의. 하는 일은 카드와 같은 Ability 목록이다 (언제 발동하는지는 Ability.Trigger).</summary>
    public sealed class RelicDef
    {
        public string Id;
        public string Name;
        public string Description;
        public Ability[] Abilities = new Ability[0];
        public bool EventOnly;       // true면 상점·엘리트 보상에는 나오지 않고 이벤트로만 얻음

        /// <summary>이 때에 이 값을 얼마나 주는가. 없으면 0.</summary>
        public int Sum(AbilityTrigger trigger, AbilityStat stat)
        {
            int sum = 0;
            foreach (var a in Abilities)
                if (a.Kind == AbilityKind.Gain && a.Trigger == trigger && a.Stat == stat) sum += a.Amount;
            return sum;
        }

        /// <summary>이 계산값을 얼마나 바꾸는가. 없으면 0.</summary>
        public int Sum(ModifierKind modifier)
        {
            int sum = 0;
            foreach (var a in Abilities)
                if (a.Kind == AbilityKind.Modify && a.Modifier == modifier) sum += a.Amount;
            return sum;
        }

        /// <summary>전투 도중에 힘을 내는 유물인가 (아니면 시작 보너스형). 아이콘 테두리 색을 나눈다.</summary>
        public bool ActsInCombat => Array.Exists(Abilities, a =>
            a.Trigger == AbilityTrigger.TurnStart || a.Trigger == AbilityTrigger.EmotionMatched
            || (a.Kind == AbilityKind.Modify && (a.Modifier == ModifierKind.MissGuard || a.Modifier == ModifierKind.LowSanityHan || a.Modifier == ModifierKind.AppeaseCost)));
    }

    /// <summary>relics.csv "효과" 칸의 낱말. "수치" 칸과 함께 RelicPresets.Build가 Ability로 바꾼다. 에셋에 번호로 저장되니 끝에만 추가한다.</summary>
    public enum RelicPreset
    {
        MaxSanity,            // 최대 정신력 +수치 (얻는 즉시 같은 만큼 회복)
        StartWard,            // 전투 첫 턴 방어 +수치
        StartPower,           // 전투 첫 턴 신력 +수치
        DebtDongtiReduction,  // 빚 1당 동티 증가량 -수치
        GoldPercent,          // 전투 골드 보상 +수치%
        MatchWard,            // 감정을 맞출 때마다 방어 +수치
        MissGuard,            // 전투마다 처음 수치번은 감정이 어긋나도 격앙이 오르지 않는다
        LowSanityDamage,      // 정신력이 위기(RuleSet.LowSanityPercent 이하)일 때 카드의 한 피해 +수치
        AppeaseDiscount,      // 공양 비용 -수치 (0 아래로는 안 내려감)
        TurnPowerBurden       // 턴마다 신력 +수치, 대신 넋이 격앙 RuleSet.BurdenStartAgitation으로 시작한다
    }

    public static class RelicPresets
    {
        /// <summary>시트의 효과 낱말과 수치를 Ability 목록으로. rules는 무거운 짐의 시작 격앙에 쓴다 (비우면 기본값).</summary>
        public static Ability[] Build(RelicPreset preset, int amount, RuleSet rules = null)
        {
            switch (preset)
            {
                case RelicPreset.MaxSanity: return new[] { Ability.Modify(ModifierKind.MaxSanity, amount) };
                case RelicPreset.StartWard: return new[] { Ability.Gain(AbilityStat.Ward, amount, AbilityTrigger.FightStart) };
                case RelicPreset.StartPower: return new[] { Ability.Gain(AbilityStat.Power, amount, AbilityTrigger.FightStart) };
                case RelicPreset.DebtDongtiReduction: return new[] { Ability.Modify(ModifierKind.DebtDongti, -amount) };
                case RelicPreset.GoldPercent: return new[] { Ability.Modify(ModifierKind.GoldPercent, amount) };
                case RelicPreset.MatchWard: return new[] { Ability.Gain(AbilityStat.Ward, amount, AbilityTrigger.EmotionMatched) };
                case RelicPreset.MissGuard: return new[] { Ability.Modify(ModifierKind.MissGuard, amount) };
                case RelicPreset.LowSanityDamage: return new[] { Ability.Modify(ModifierKind.LowSanityHan, amount) };
                case RelicPreset.AppeaseDiscount: return new[] { Ability.Modify(ModifierKind.AppeaseCost, -amount) };
                case RelicPreset.TurnPowerBurden:
                    return new[]
                    {
                        Ability.Gain(AbilityStat.Power, amount, AbilityTrigger.TurnStart),
                        Ability.Gain(AbilityStat.Agitation, (rules ?? new RuleSet()).BurdenStartAgitation, AbilityTrigger.FightStart),
                    };
                default: throw new ArgumentOutOfRangeException(nameof(preset), preset, "Ability로 바꾸는 법이 없는 유물 효과");
            }
        }

        /// <summary>Ability 목록을 시트의 낱말과 수치로 되돌린다 (샘플 에셋 만들 때). 맞는 낱말이 없으면 false.</summary>
        public static bool TryRead(Ability[] abilities, out RelicPreset preset, out int amount)
        {
            preset = default;
            amount = abilities.Length > 0 ? Math.Abs(abilities[0].Amount) : 0;
            if (abilities.Length == 0) return false;
            foreach (RelicPreset p in Enum.GetValues(typeof(RelicPreset)))
            {
                var a = Build(p, amount)[0];
                if (a.Kind != abilities[0].Kind || a.Trigger != abilities[0].Trigger || a.Stat != abilities[0].Stat || a.Modifier != abilities[0].Modifier) continue;
                preset = p;
                return true;
            }
            return false;
        }
    }
}
