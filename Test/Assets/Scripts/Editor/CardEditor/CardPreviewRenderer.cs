#if UNITY_EDITOR
using System;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Neokteo.Core;
using Neokteo.Game.UI;

namespace Neokteo.EditorTools
{
    /// <summary>
    /// 게임의 CardWidget을 화면 밖 미리보기 씬에 그려 RenderTexture로 돌려준다 (카드 에디터용).
    /// 게임과 같은 코드로 그리므로 글자 넘침·배치가 실제 화면과 같다.
    /// </summary>
    public sealed class CardPreviewRenderer : IDisposable
    {
        public const float Margin = 14f;   // 카드 둘레 여백 (그림자·등급 테두리가 잘리지 않게)

        Scene scene;
        Camera cam;
        Canvas canvas;
        RenderTexture rt;

        public CardPreviewRenderer()
        {
            scene = EditorSceneManager.NewPreviewScene();

            var camGo = new GameObject("CardPreviewCamera") { hideFlags = HideFlags.HideAndDontSave };
            SceneManager.MoveGameObjectToScene(camGo, scene);
            cam = camGo.AddComponent<Camera>();
            cam.enabled = false;
            cam.scene = scene;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.orthographic = true;
            cam.nearClipPlane = 0.01f;
            cam.farClipPlane = 10f;

            var canvasGo = new GameObject("CardPreviewCanvas", typeof(RectTransform)) { hideFlags = HideFlags.HideAndDontSave };
            SceneManager.MoveGameObjectToScene(canvasGo, scene);
            canvasGo.layer = 5;
            canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 1f;
        }

        /// <summary>
        /// 카드 한 장을 그린다. cardSize는 게임 안 크기 (손패 196×274, 보상 240×336).
        /// fitIssue: 설명이 길어 글자가 최소 크기까지 줄었으면 그 안내 (없으면 null).
        /// </summary>
        public Texture Render(CardDef card, Sprite art, Vector2 cardSize, Color background, out string fitIssue)
        {
            fitIssue = null;
            int w = Mathf.CeilToInt(cardSize.x + Margin * 2f), h = Mathf.CeilToInt(cardSize.y + Margin * 2f);
            if (rt == null || rt.width != w || rt.height != h)
            {
                if (rt != null) UnityEngine.Object.DestroyImmediate(rt);
                // sRGB로 둬야 Linear 색 공간 프로젝트에서도 게임 화면과 같은 색으로 보인다
                rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB)
                {
                    hideFlags = HideFlags.HideAndDontSave, antiAliasing = 4,
                };
            }
            cam.targetTexture = rt;
            cam.backgroundColor = background;

            var root = canvas.transform;
            for (int i = root.childCount - 1; i >= 0; i--) UnityEngine.Object.DestroyImmediate(root.GetChild(i).gameObject);
            if (card == null)
            {
                cam.Render();
                return rt;
            }

            var built = CardWidget.Build(root, card, cardSize, art);
            built.anchorMin = built.anchorMax = built.pivot = new Vector2(0.5f, 0.5f);
            built.anchoredPosition = Vector2.zero;
            SetHideFlags(built.gameObject);

            Canvas.ForceUpdateCanvases();
            fitIssue = CheckFit(built);
            cam.Render();
            return rt;
        }

        static void SetHideFlags(GameObject go)
        {
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.hideFlags = HideFlags.HideAndDontSave;
        }

        /// <summary>크기를 맞추는 글자(설명·이름)가 최소 크기까지 줄었는지 본다.</summary>
        static string CheckFit(RectTransform card)
        {
            foreach (var text in card.GetComponentsInChildren<Text>(true))
            {
                if (!text.resizeTextForBestFit || string.IsNullOrEmpty(text.text)) continue;
                var settings = text.GetGenerationSettings(text.rectTransform.rect.size);
                var gen = new TextGenerator();
                gen.Populate(text.text, settings);
                if (gen.fontSizeUsedForBestFit <= text.resizeTextMinSize)
                {
                    string what = text.fontStyle == FontStyle.Bold ? "이름" : "설명";
                    return $"{what}이 길어 글자가 최소 크기({text.resizeTextMinSize})까지 줄었어요. 잘렸을 수 있어요.";
                }
            }
            return null;
        }

        public void Dispose()
        {
            if (rt != null) UnityEngine.Object.DestroyImmediate(rt);
            rt = null;
            if (scene.IsValid()) EditorSceneManager.ClosePreviewScene(scene);
        }
    }
}
#endif
