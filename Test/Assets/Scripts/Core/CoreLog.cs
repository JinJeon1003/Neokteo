using System;

namespace Neokteo.Core
{
    /// <summary>
    /// Core에서 생긴 경고를 밖으로 내보낸다 (Core는 UnityEngine을 쓰지 않으므로 Debug.Log 대신).
    /// Game 쪽(RunView)이 구독해 Debug.LogWarning으로 남긴다. 구독자가 없으면 조용히 버린다.
    /// 데이터 실수처럼 "멈추지는 않게 넘어갔지만 고쳐야 하는 것"에 쓴다.
    /// </summary>
    public static class CoreLog
    {
        public static event Action<string> OnWarning;

        public static void Warn(string message)
        {
            OnWarning?.Invoke(message);
        }
    }
}
