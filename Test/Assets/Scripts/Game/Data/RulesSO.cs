using UnityEngine;
using Neokteo.Core;

namespace Neokteo.Game
{
    /// <summary>
    /// 밸런스 수치 에셋. Create → Neokteo → Rules (또는 메뉴 Neokteo → Create Rules Asset).
    /// GameDatabase의 Rules 칸에 넣으면 새 런부터 이 값을 쓴다. 비워 두면 코드 기본값(Core/Rules.cs).
    /// 지도 항목(층 수·가로 칸·길 수·칸 종류 확률)을 바꾸면 진행 중인 저장은 이어할 수 없다.
    /// </summary>
    [CreateAssetMenu(menuName = "Neokteo/Rules", fileName = "Rules")]
    public sealed class RulesSO : ScriptableObject
    {
        [Tooltip("각 항목의 뜻은 Core/Rules.cs 주석 참고")]
        public RuleSet rules = new RuleSet();

        /// <summary>런에 넘길 복사본</summary>
        public RuleSet ToRuleSet()
        {
            return (rules ?? new RuleSet()).Clone();
        }

        [ContextMenu("기본값으로 되돌리기")]
        void ResetToDefault()
        {
            rules = new RuleSet();
        }
    }
}
