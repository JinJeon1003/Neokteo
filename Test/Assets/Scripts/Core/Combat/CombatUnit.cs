using System;
using System.Collections.Generic;

namespace Neokteo.Core
{
    /// <summary>
    /// 전투에 선 쪽 하나의 공통 상태 (주인공 PlayerUnit, 넋 EnemyUnit). 양쪽이 똑같이 갖는 것만 둔다.
    /// 규칙은 CombatEngine이 갖고, 여기 값도 CombatEngine만 바꾼다. 넋의 종류(보스·엘리트)는 상속이 아니라 EnemyDef의 기능 칸으로 나눈다.
    /// </summary>
    public abstract class CombatUnit
    {
        /// <summary>전투 글에 쓰는 이름</summary>
        public abstract string Name { get; }

        /// <summary>남은 체력. 0이면 주인공은 쓰러지고 넋은 한이 다 풀린다. 게임 용어로는 정신력(PlayerUnit.Sanity)과 한(EnemyUnit.Han)이다.</summary>
        public int Hp { get; internal set; }
        public abstract int MaxHp { get; }

        /// <summary>방어: 피해를 먼저 막아 준다. 언제 사라지는지는 CombatEngine.EndTurn이 정한다.</summary>
        public int Ward { get; internal set; }

        /// <summary>
        /// 피해를 받는다: 방어가 먼저 막고, 뚫은 만큼 체력을 깎는다 (0까지). 체력을 깎는 피해는 모두 여기를 지난다 (카드 대가와 공양은 피해가 아니다).
        /// 배율·버프는 부르는 쪽이 미리 계산하고, 알림(Emit)과 쓰러짐 처리도 부르는 쪽이 한다.
        /// </summary>
        /// <param name="ignoreWard">방어를 무시하는가 (턴피해)</param>
        internal DamageResult TakeDamage(int damage, bool ignoreWard = false)
        {
            int before = Hp;
            int absorbed = ignoreWard ? 0 : Math.Min(Ward, damage);
            Ward -= absorbed;
            Hp = Math.Max(0, before - (damage - absorbed));
            return new DamageResult(before, absorbed, damage - absorbed);
        }

        // ---- 버프·디버프 ----

        /// <summary>붙어 있는 버프·디버프와 지속 부적 (오래된 것부터)</summary>
        public IReadOnlyList<StatusEffect> Statuses => statuses;
        internal readonly List<StatusEffect> statuses = new List<StatusEffect>();

        /// <summary>붙어 있는 것 중 이 종류의 양을 모두 더한다. 없으면 0.</summary>
        /// <param name="talismans">지속 부적도 더하는가. 하나씩 발동시키거나 따로 보여 줄 때는 false</param>
        public int StatusSum(StatusKind kind, bool talismans = true)
        {
            int sum = 0;
            foreach (var s in statuses) if (s.Kind == kind && (talismans || !s.IsTalisman)) sum += s.Amount;
            return sum;
        }

        /// <summary>붙어 있는 것을 모두 뗀다 (넋의 단계 전환)</summary>
        internal void ClearStatuses() => statuses.Clear();
    }

    /// <summary>피해를 한 번 받은 결과 (CombatUnit.TakeDamage)</summary>
    internal readonly struct DamageResult
    {
        public readonly int Before;     // 받기 전 체력
        public readonly int Absorbed;   // 방어가 막은 양
        public readonly int Through;    // 방어를 뚫은 양 (남은 체력보다 클 수 있다)

        public DamageResult(int before, int absorbed, int through)
        {
            Before = before;
            Absorbed = absorbed;
            Through = through;
        }
    }
}
