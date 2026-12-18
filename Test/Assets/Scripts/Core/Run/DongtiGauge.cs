using System;

namespace Neokteo.Core
{
    public enum DongtiStage { Calm, Warning, Alert, Triggered }

    /// <summary>
    /// 동티 게이지: 런(맵) 단위로 관리하는 재앙 게이지. 전투 규칙과는 분리되어 있다.
    /// 경고 / 예고 / 발동 기준값은 RuleSet(DongtiWarningAt / DongtiAlertAt / DongtiMax)에서 받는다.
    /// </summary>
    public sealed class DongtiGauge
    {
        public int Max { get; }
        public int WarningAt { get; }
        public int AlertAt { get; }

        public DongtiGauge() : this(new RuleSet()) { }

        public DongtiGauge(RuleSet rules)
        {
            Max = rules.DongtiMax;
            WarningAt = rules.DongtiWarningAt;
            AlertAt = rules.DongtiAlertAt;
        }

        public int Value { get; private set; }
        public DongtiStage Stage { get; private set; } = DongtiStage.Calm;

        public event Action<DongtiStage> OnStageChanged;

        public void Add(int amount) { Set(Value + amount); }
        public void Reduce(int amount) { Set(Value - amount); }

        void Set(int value)
        {
            Value = Math.Max(0, Math.Min(Max, value));
            var next = Evaluate(Value);
            if (next != Stage)
            {
                Stage = next;
                OnStageChanged?.Invoke(next);
            }
        }

        DongtiStage Evaluate(int v)
        {
            if (v >= Max) return DongtiStage.Triggered;
            if (v >= AlertAt) return DongtiStage.Alert;
            if (v >= WarningAt) return DongtiStage.Warning;
            return DongtiStage.Calm;
        }
    }
}
