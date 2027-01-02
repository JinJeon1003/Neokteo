using UnityEngine;
using UnityEngine.UI;

namespace Neokteo.Game.UI
{
    /// <summary>위 상태 줄: 막·층·정신력·동티·엽전·덱·유물·시작 화면으로</summary>
    public sealed class TopBarView : MonoBehaviour
    {
        public Text act, floor;
        public GaugeView sanity, dongti;
        public RectTransform warningTick, alertTick;   // 동티 게이지의 경고·위험 눈금
        public Text gold;
        public UiButton deck;
        public GridLayoutGroup relics;                 // 유물 아이콘이 왼쪽부터 놓이는 칸
        public float relicMaxSize = 52f;
        public UiButton toTitle;

        /// <summary>유물 수에 맞춰 아이콘이 가장 커지는 줄 수를 골라 칸을 맞춘다. 아이콘 크기를 돌려준다.</summary>
        public float FitRelics(int count)
        {
            Vector2 area = ((RectTransform)relics.transform).sizeDelta, gap = relics.spacing;
            float best = 0f;
            for (int rows = 1; rows <= 3; rows++)
            {
                int cols = Mathf.Max(1, Mathf.CeilToInt(count / (float)rows));
                float size = Mathf.Min(relicMaxSize, (area.x + gap.x) / cols - gap.x, (area.y + gap.y) / rows - gap.y);
                if (size <= best) continue;
                best = size;
                relics.constraintCount = cols;
            }
            relics.cellSize = new Vector2(best, best);
            return best;
        }

        /// <summary>게이지 눈금을 비율 자리로 옮긴다.</summary>
        public void PlaceTick(RectTransform tick, GaugeView gauge, float at)
        {
            float x = gauge.At(at);
            tick.anchorMin = new Vector2(x, tick.anchorMin.y);
            tick.anchorMax = new Vector2(x, tick.anchorMax.y);
        }
    }
}
