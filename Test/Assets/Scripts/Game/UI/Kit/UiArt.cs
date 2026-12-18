using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Neokteo.Game.UI
{
    /// <summary>
    /// 공용 UI 그림(Resources/Image/Common_UI_Type_N.png의 조각)을 이름으로 찾아 준다.
    /// 조각이 없으면 null을 돌려주고, 부르는 쪽은 예전 도형으로 그린다 (그림을 빼도 게임이 깨지지 않게).
    /// 9-slice 경계는 .meta에 넣지 않고 여기서 런타임 스프라이트로 만든다 (Sliced).
    /// </summary>
    public static class UiArt
    {
        static readonly string[] Sheets = { "7", "8", "9" };
        static Dictionary<string, Sprite> sprites;
        static readonly Dictionary<string, Sprite> sliced = new Dictionary<string, Sprite>();

        // 도메인 리로드 없이 플레이를 다시 시작하면 지난번에 만든 스프라이트는 파괴되어 있다. 시작할 때 비운다.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetCache()
        {
            sprites = null;
            sliced.Clear();
        }

        /// <summary>"9:Frame_Card_Red"처럼 시트 번호와 조각 이름으로 찾는다.</summary>
        public static Sprite Get(string key)
        {
            if (sprites == null)
            {
                sprites = new Dictionary<string, Sprite>();
                foreach (var sheet in Sheets)
                    foreach (var s in Resources.LoadAll<Sprite>("Image/Common_UI_Type_" + sheet))
                        sprites[sheet + ":" + s.name] = s;
            }
            Sprite sp;
            return sprites.TryGetValue(key, out sp) && sp != null ? sp : null;
        }

        /// <summary>테두리(왼·아래·오른·위, 조각 픽셀)를 준 9-slice 스프라이트. 같은 값이면 한 번만 만든다.</summary>
        public static Sprite Sliced(string key, Vector4 border)
        {
            string id = key + "|" + border;
            Sprite sp;
            if (sliced.TryGetValue(id, out sp) && sp != null) return sp;   // 파괴된 것(Unity null)은 다시 만든다
            var src = Get(key);
            if (src == null) return null;
            sp = Sprite.Create(src.texture, src.rect, new Vector2(0.5f, 0.5f), src.pixelsPerUnit, 0, SpriteMeshType.FullRect, border);
            sp.name = src.name + "_Sliced";
            sliced[id] = sp;
            return sp;
        }

        /// <summary>
        /// 이미지에 9-slice 스프라이트를 입힌다. scale은 조각 픽셀 → 화면 단위 비율 (0.5면 테두리가 절반 굵기).
        /// 조각이 없으면 false (이미지는 그대로).
        /// </summary>
        public static bool ApplySliced(Image img, string key, Vector4 border, float scale)
        {
            var sp = Sliced(key, border);
            if (sp == null) return false;
            img.sprite = sp;
            img.type = Image.Type.Sliced;
            img.fillCenter = true;
            img.pixelsPerUnitMultiplier = 1f / Mathf.Max(0.05f, scale);
            img.color = Color.white;
            return true;
        }

        /// <summary>아이콘 하나 (비율 유지). 조각이 없으면 null.</summary>
        public static Image Icon(Transform parent, string key, string name = "Icon")
        {
            var sp = Get(key);
            if (sp == null) return null;
            var rt = UiKit.Rect(parent, name);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sp;
            img.preserveAspect = true;
            img.raycastTarget = false;
            return img;
        }

        // ---------------- 쓰는 곳별 고르기 ----------------

        /// <summary>카드 틀: 종류 색에 맞춘다 (공양 빨강, 말 파랑, 부적 금, 점괘 보라). 맹세·저주는 없음.</summary>
        public static string CardFrame(Neokteo.Core.CardType t)
        {
            switch (t)
            {
                case Neokteo.Core.CardType.Offering: return "9:Frame_Card_Red";
                case Neokteo.Core.CardType.Word: return "9:Frame_Card_Blue";
                case Neokteo.Core.CardType.Talisman: return "9:Frame_Card_Gold";
                case Neokteo.Core.CardType.Oracle: return "9:Frame_Card_Purple";
                case Neokteo.Core.CardType.Oath: return "9:Frame_Card_Purple";
                case Neokteo.Core.CardType.Curse: return "9:Frame_Card_Purple";
                default: return null;
            }
        }

        // 카드 틀 9-slice 경계 (조각 픽셀: 왼·아래·오른·위). 위는 매듭·술, 아래는 연꽃이 늘어나지 않게 넉넉히.
        public static readonly Vector4 CardFrameBorder = new Vector4(46f, 120f, 46f, 190f);
        // 카드 틀 안쪽 한지가 시작하는 곳 (조각 픽셀: 왼·아래·오른·위)
        public static readonly Vector4 CardFrameInset = new Vector4(30f, 26f, 30f, 40f);

        /// <summary>버튼 바탕: 버튼 색에 가까운 판. 모르는 색은 가장 가까운 것.</summary>
        public static string ButtonFor(Color c)
        {
            if (c == Pal.ButtonWarm) return "8:Button_Red";
            if (c == Pal.ButtonCool) return "8:Button_Blue";
            if (c == Pal.ButtonSafe || c == Pal.ButtonOffer) return "8:Button_Teal";
            if (c == Pal.Button || c == Pal.Disabled) return "8:Button_Black";
            // 가까운 색으로
            string best = "8:Button_Black";
            float bestD = float.MaxValue;
            Check(c, Pal.Button, "8:Button_Black", ref best, ref bestD);
            Check(c, Pal.ButtonWarm, "8:Button_Red", ref best, ref bestD);
            Check(c, Pal.ButtonCool, "8:Button_Blue", ref best, ref bestD);
            Check(c, Pal.ButtonOffer, "8:Button_Teal", ref best, ref bestD);
            return best;
        }

        static void Check(Color c, Color sample, string key, ref string best, ref float bestD)
        {
            float d = (c.r - sample.r) * (c.r - sample.r) + (c.g - sample.g) * (c.g - sample.g) + (c.b - sample.b) * (c.b - sample.b);
            if (d < bestD) { bestD = d; best = key; }
        }

        // 버튼 판 9-slice 경계 (조각 픽셀). 둥근 양끝과 금테가 늘어나지 않게.
        public static readonly Vector4 ButtonBorder = new Vector4(24f, 18f, 24f, 18f);

        /// <summary>게이지: 색 이름으로 (Red 정신력, Teal 한, Purple 동티, Blue).</summary>
        public static string Gauge(string color) { return "8:Gauge_" + color; }

        // 게이지 조각에서 채움이 시작·끝나는 곳 (조각 폭에 대한 비율). 왼쪽 연꽃 장식은 늘 보이게 한다.
        public const float GaugeFillStart = 0.25f;
        public const float GaugeFillEnd = 0.985f;

        /// <summary>유물 테: 시작 보너스 금, 전투 발동 빨강, 이벤트 전용 파랑.</summary>
        public static string RelicRing(Neokteo.Core.RelicDef relic)
        {
            if (relic.EventOnly) return "7:Ring_Blue";
            if (relic.Effect >= Neokteo.Core.RelicEffectType.MatchWard) return "7:Ring_Red";
            return "7:Ring_Gold";
        }

        public const string CostIcon = "8:Icon_Flame_Blue";
        public const string HeartIcon = "9:Icon_Heart";
        public const string CoinIcon = "9:Icon_Coin";
    }
}
