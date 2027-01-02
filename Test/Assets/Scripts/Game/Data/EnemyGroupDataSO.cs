using System.Linq;
using UnityEngine;
using Neokteo.Core;

namespace Neokteo.Game
{
    /// <summary>한 칸에 함께 나오는 넋 묶음. groups.csv로 관리한다 (인스펙터에서 고치면 다음 가져오기 때 덮인다).</summary>
    [CreateAssetMenu(menuName = "Neokteo/Enemy Group", fileName = "NewEnemyGroup")]
    public sealed class EnemyGroupDataSO : ScriptableObject
    {
        public string id;
        [Tooltip("나오는 막 (1부터)")]
        [Min(1)] public int act = 1;
        [Tooltip("왼쪽부터 2~3명. 같은 넋을 여러 번 넣어도 된다")]
        public EnemyDataSO[] enemies;
        [Tooltip("원래 한에 곱하는 비율(%)")]
        [Min(1)] public int hanPercent = 100;
        [Tooltip("원래 호소 피해에 곱하는 비율(%)")]
        [Min(1)] public int wailPercent = 100;

        public EnemyGroupDef ToDef()
        {
            return new EnemyGroupDef
            {
                Id = id,
                Enemies = (enemies ?? new EnemyDataSO[0]).Where(e => e != null)
                    .Select(e => e.ToDef().Scaled(hanPercent, wailPercent)).ToList(),
            };
        }
    }
}
