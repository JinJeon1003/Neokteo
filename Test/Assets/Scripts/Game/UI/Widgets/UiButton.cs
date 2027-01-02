using System;
using UnityEngine;
using UnityEngine.UI;

namespace Neokteo.Game.UI
{
    /// <summary>버튼 프리팹: 그림 판 + 글자. 판은 버튼 색(Pal.Button…)에 가장 가까운 것으로 고른다.</summary>
    public sealed class UiButton : MonoBehaviour
    {
        static readonly Color DisabledTint = new Color(0.55f, 0.55f, 0.58f, 1f);

        [SerializeField] Button button;
        [SerializeField] Image plate;
        [SerializeField] Text label;
        [SerializeField] Sprite black, red, blue, teal;

        /// <summary>버튼이 눌릴 때마다 불린다 (클릭 소리. RunView가 연결)</summary>
        public static Action Clicked;

        public Text Label => label;

        /// <summary>누르면 할 일을 잇는다. interactable이 거짓이면 어둡게 하고 누를 수 없다.</summary>
        public void OnClick(Action action, bool interactable = true)
        {
            button.interactable = interactable;
            plate.color = interactable ? Color.white : DisabledTint;
            label.color = interactable ? Pal.Text : Pal.TextDim;
            button.onClick.AddListener(() =>
            {
                if (Clicked != null) Clicked();
                if (action != null) action();
            });
        }

        public void SetPlate(Color color)
        {
            if (color == Pal.ButtonSafe) { plate.sprite = teal; return; }
            plate.sprite = black;
            float best = Distance(color, Pal.Button);
            Nearer(color, Pal.ButtonWarm, red, ref best);
            Nearer(color, Pal.ButtonCool, blue, ref best);
            Nearer(color, Pal.ButtonOffer, teal, ref best);
        }

        void Nearer(Color c, Color sample, Sprite sprite, ref float best)
        {
            float d = Distance(c, sample);
            if (d < best) { best = d; plate.sprite = sprite; }
        }

        static float Distance(Color a, Color b)
        {
            return (a.r - b.r) * (a.r - b.r) + (a.g - b.g) * (a.g - b.g) + (a.b - b.b) * (a.b - b.b);
        }
    }
}
