using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SoccerGame.UI
{
    /// <summary>
    /// Skærmtekster og knapper til prototypen, bygget i kode med uGUI.
    /// Teksterne kommer udefra (fra Loc), så HUD'en selv indeholder ingen synlig tekst.
    /// </summary>
    public class PrototypeHud : MonoBehaviour
    {
        public event Action ModeClicked;
        public event Action LanguageClicked;

        Text scoreText, resultText, hintText, modeButtonText, languageButtonText;
        Font font;

        public static PrototypeHud Create()
        {
            EnsureEventSystem();

            var go = new GameObject("HUD");
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();

            var hud = go.AddComponent<PrototypeHud>();
            hud.Build();
            return hud;
        }

        void Build()
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            scoreText = MakeText("Score", new Vector2(0.5f, 1f), new Vector2(0f, -60f), new Vector2(900f, 90f), 52, FontStyle.Bold);
            resultText = MakeText("Result", new Vector2(0.5f, 0.62f), Vector2.zero, new Vector2(1400f, 220f), 130, FontStyle.Bold);
            hintText = MakeText("Hint", new Vector2(0.5f, 0f), new Vector2(0f, 70f), new Vector2(1600f, 120f), 40, FontStyle.Normal);
            resultText.gameObject.SetActive(false);

            modeButtonText = MakeButton("ModeButton", new Vector2(1f, 1f), new Vector2(-230f, -70f), new Vector2(400f, 100f),
                () => ModeClicked?.Invoke());
            languageButtonText = MakeButton("LanguageButton", new Vector2(0f, 1f), new Vector2(150f, -70f), new Vector2(240f, 100f),
                () => LanguageClicked?.Invoke());
        }

        public void SetScore(string text) => scoreText.text = text;
        public void SetHint(string text) => hintText.text = text;
        public void SetModeButton(string text) => modeButtonText.text = text;
        public void SetLanguageButton(string text) => languageButtonText.text = text;

        public void ShowResult(string text, Color color)
        {
            resultText.text = text;
            resultText.color = color;
            resultText.gameObject.SetActive(true);
        }

        public void HideResult() => resultText.gameObject.SetActive(false);

        Text MakeText(string name, Vector2 anchor, Vector2 offset, Vector2 size, int fontSize, FontStyle style)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(transform, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = offset;
            rt.sizeDelta = size;

            var text = go.AddComponent<Text>();
            text.font = font;
            text.fontSize = fontSize;
            text.fontStyle = style;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;
            text.raycastTarget = false;
            var outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.7f);
            outline.effectDistance = new Vector2(3f, -3f);
            return text;
        }

        Text MakeButton(string name, Vector2 anchor, Vector2 offset, Vector2 size, Action onClick)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(transform, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = offset;
            rt.sizeDelta = size;

            var image = go.AddComponent<Image>();
            image.color = new Color(0f, 0f, 0f, 0.55f);
            var button = go.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(() => onClick());

            var label = new GameObject("Label", typeof(RectTransform));
            label.transform.SetParent(go.transform, false);
            var lrt = (RectTransform)label.transform;
            lrt.anchorMin = Vector2.zero;
            lrt.anchorMax = Vector2.one;
            lrt.offsetMin = lrt.offsetMax = Vector2.zero;
            var text = label.AddComponent<Text>();
            text.font = font;
            text.fontSize = 36;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;
            text.raycastTarget = false;
            return text;
        }

        static void EnsureEventSystem()
        {
            if (EventSystem.current != null || FindAnyObjectByType<EventSystem>() != null) return;
            var go = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
            go.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
            go.AddComponent<StandaloneInputModule>();
#endif
        }
    }
}
