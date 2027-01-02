using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Neokteo.Core;

namespace Neokteo.Game.UI
{
    /// <summary>지도 칸 하나: 한지색 원 + 먹 테두리 + 종류 한자</summary>
    public sealed class MapNodeView : MonoBehaviour
    {
        public RectTransform halo;           // 고를 수 있는 칸의 숨 쉬는 테
        public Image emotion;                // 넋의 감정 색 테두리
        public Image disc;                   // 마우스를 받는 칸
        public Image[] rings;
        public Text glyph;
        public GameObject countBadge;        // 넋이 여럿인 칸의 수 표시 (보스 칸에는 없다)
        public Text count;
        public RectTransform visited;        // 지나온 칸의 주홍 붓 동그라미

        /// <summary>종류와 진하기 (지나친 칸은 흐리게)</summary>
        public void Bind(string nodeGlyph, Color ink, float alpha)
        {
            glyph.text = nodeGlyph;
            glyph.color = Pal.A(ink, alpha);
            disc.color = Pal.A(disc.color, alpha);
            foreach (var r in rings) r.color = Pal.A(ink, r.color.a * alpha);
        }

        /// <summary>감정 색 테두리와 넋의 수. 넋마다 테두리를 똑같이 나눠 칠한다 (같은 감정이 이어지면 한 색으로 보인다).</summary>
        public void BindEnemies(IReadOnlyList<EnemyDef> enemies, float alpha)
        {
            emotion.gameObject.SetActive(enemies.Count > 0);
            for (int i = 0; i < enemies.Count; i++)
            {
                var ring = emotion;
                if (i > 0)
                {
                    ring = Instantiate(emotion, emotion.transform.parent, false);
                    ring.transform.SetSiblingIndex(emotion.transform.GetSiblingIndex() + 1);   // 칸(disc) 뒤에 둔다
                }
                ring.color = Pal.A(Pal.Emotion(enemies[i].StartEmotion), 0.9f * alpha);
                if (enemies.Count == 1) continue;
                ring.type = Image.Type.Filled;
                ring.fillMethod = Image.FillMethod.Radial360;
                ring.fillOrigin = (int)Image.Origin360.Top;
                ring.fillClockwise = false;   // 왼쪽 넋의 색이 왼쪽에 오게
                ring.fillAmount = 1f / enemies.Count;
                ring.transform.localRotation = Quaternion.Euler(0f, 0f, 360f * i / enemies.Count);
            }

            if (countBadge == null) return;
            countBadge.SetActive(enemies.Count > 1);
            count.text = $"×{enemies.Count}";
            foreach (var g in countBadge.GetComponentsInChildren<Graphic>(true)) g.color = Pal.A(g.color, g.color.a * alpha);
        }
    }
}
