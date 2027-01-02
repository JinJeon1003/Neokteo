using System.Linq;
using UnityEngine;
using Neokteo.Core;

namespace Neokteo.Game
{
    /// <summary>한 막의 콘텐츠(일반 적, 엘리트, 보스 후보, 이벤트). Create → Neokteo → Act</summary>
    [CreateAssetMenu(menuName = "Neokteo/Act", fileName = "NewAct")]
    public sealed class ActDataSO : ScriptableObject
    {
        public string actName = "1막";
        public EnemyDataSO[] normalEnemies;
        public EnemyDataSO[] elites;
        [Tooltip("보스 후보. 1명이면 고정, 여러 명이면 런마다 무작위")]
        public EnemyDataSO[] bosses;
        [Tooltip("첫 클리어 런에서 고정으로 나오는 스토리 보스의 번호 (-1이면 없음)")]
        public int storyBossIndex = -1;
        public EventDataSO[] events;

        [Header("지도 (0이면 Rules 값)")]
        [Tooltip("층 수. 마지막 층은 보스, 그 바로 앞 층은 모두 쉼터 (4~30)")]
        [Min(0)] public int mapFloors;
        [Tooltip("가로 칸 수 (2~15)")]
        [Min(0)] public int mapLanes;
        [Tooltip("아래에서 위로 그어 보는 길 수. 많을수록 한 층의 칸이 늘어난다 (2~20)")]
        [Min(0)] public int mapPaths;
        [Tooltip("초반 구간 뒤의 일반 전투 칸이 넋 묶음이 될 확률(%)")]
        [Range(0, 100)] public int groupPercent;

        public ActDef ToDef()
        {
            return new ActDef
            {
                Name = actName,
                NormalEnemies = Defs(normalEnemies),
                Elites = Defs(elites),
                Bosses = Defs(bosses),
                StoryBossIndex = storyBossIndex,
                Events = (events ?? new EventDataSO[0]).Where(e => e != null).Select(e => e.ToDef()).ToList(),
                MapFloors = mapFloors,
                MapLanes = mapLanes,
                MapPaths = mapPaths,
                GroupPercent = groupPercent,
            };
        }

        static System.Collections.Generic.List<EnemyDef> Defs(EnemyDataSO[] enemies)
        {
            return (enemies ?? new EnemyDataSO[0]).Where(e => e != null).Select(e => e.ToDef()).ToList();
        }
    }
}
