using UnityEngine;
using UnityEngine.UI;

namespace Neokteo.Game.UI
{
    /// <summary>색 판 위에 글자 (상태 꼬리표·소환수·부적·대사)</summary>
    public sealed class UiChip : MonoBehaviour
    {
        [SerializeField] Image back;
        [SerializeField] Text label;

        public RectTransform Rect => (RectTransform)transform;
        public Text Label => label;

        public void Bind(string text)
        {
            label.text = text;
        }

        public void Bind(string text, Color color, float width)
        {
            label.text = text;
            back.color = color;
            Rect.sizeDelta = new Vector2(width, Rect.sizeDelta.y);
        }
    }
}
