using UnityEngine;
using UnityEngine.Serialization;
using Neokteo.Core;

namespace Neokteo.Game
{
    /// <summary>유물 데이터 에셋. Create → Neokteo → Relic</summary>
    [CreateAssetMenu(menuName = "Neokteo/Relic", fileName = "NewRelic")]
    public sealed class RelicDataSO : ScriptableObject
    {
        public string id;
        public string displayName;
        [TextArea] public string description;
        [FormerlySerializedAs("effect"), Tooltip("시트의 효과 낱말. 수치와 함께 Ability로 바뀐다")]
        public RelicPreset preset;
        public int amount;
        [Tooltip("true면 상점·엘리트 보상에는 안 나오고 이벤트로만 얻는다")]
        public bool eventOnly;

        [Header("그림 (시트에 없음, 에셋에서 관리)")]
        [Tooltip("아이콘 그림. 비우면 아래 글자로 만든 임시 아이콘이 나온다")]
        public Sprite art;
        [Tooltip("임시 아이콘의 글자 (한 글자). 비우면 효과 종류별 기본 글자")]
        public string glyph;

        /// <summary>rules는 무거운 짐의 시작 격앙(BurdenStartAgitation)에 쓴다</summary>
        public RelicDef ToDef(RuleSet rules)
        {
            return new RelicDef
            {
                Id = id,
                Name = displayName,
                Description = description,
                Abilities = RelicPresets.Build(preset, amount, rules),
                EventOnly = eventOnly
            };
        }
    }
}
