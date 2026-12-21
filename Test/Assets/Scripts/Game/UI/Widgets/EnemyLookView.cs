using System;
using UnityEngine;
using UnityEngine.UI;

namespace Neokteo.Game.UI
{
    /// <summary>
    /// 넋의 모습 프리팹 (Prefabs/Figures/Looks). 그림(art)이 없는 넋에 쓰고, EnemyDataSO의 lookPrefab에서 고른다.
    /// 200x200 칸의 가운데가 원점이고, 넋은 왼쪽(달래 쪽)을 본다.
    /// 감정에 따라 물드는 부위는 tints에 적는다: 색 = 바탕색 + 감정 색 x 물드는 정도 (투명도는 바탕색 것).
    /// </summary>
    public sealed class EnemyLookView : MonoBehaviour
    {
        [Serializable]
        public struct Tint
        {
            [Tooltip("Image·Text 또는 Shadow")] public Component target;
            public Color baseColor;
            [Range(0f, 1f)] public float amount;
        }

        [Tooltip("숨쉬듯 커졌다 작아질 빛")]
        [SerializeField] Image core;
        [SerializeField] Tint[] tints;

        public Image Core => core;

        public void SetEmotion(Color emotion)
        {
            if (tints == null) return;
            foreach (var t in tints)
            {
                var c = new Color(t.baseColor.r + emotion.r * t.amount, t.baseColor.g + emotion.g * t.amount,
                                  t.baseColor.b + emotion.b * t.amount, t.baseColor.a);
                if (t.target is Graphic graphic) graphic.color = c;
                else if (t.target is Shadow shadow) shadow.effectColor = c;
            }
        }
    }
}
