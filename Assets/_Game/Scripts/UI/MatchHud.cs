using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SoccerGame.UI
{
    /// <summary>
    /// Skærmen til kampene: resultattavle, ur, hjælpetekst, et stort resultat (MÅL!) og et kort i midten,
    /// der bruges til at vælge position, vise næste højdepunkt og slutresultatet.
    /// Bygget i kode med uGUI. Al synlig tekst kommer udefra (fra Loc).
    /// </summary>
    public class MatchHud : MonoBehaviour
    {
        public event Action LanguageClicked;

        Font font;
        Text scoreText, clockText, hintText, resultText, languageText;
        GameObject card;
        Text cardTitle, cardBody;
        RectTransform cardButtons;
        readonly List<GameObject> buttons = new List<GameObject>();

        public static MatchHud Create()
        {
            EnsureEventSystem();

            var go = new GameObject("MatchHUD");
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();

            var hud = go.AddComponent<MatchHud>();
            hud.Build();
            return hud;
        }

        void Build()
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            var board = Panel("Scoreboard", transform, new Vector2(0.5f, 1f), new Vector2(0f, -60f), new Vector2(900f, 90f), new Color(0f, 0f, 0f, 0.55f));
            scoreText = MakeText("Score", board, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900f, 90f), 46, FontStyle.Bold);
            clockText = MakeText("Clock", transform, new Vector2(0.5f, 1f), new Vector2(0f, -140f), new Vector2(500f, 60f), 38, FontStyle.Bold);
            hintText = MakeText("Hint", transform, new Vector2(0.5f, 0f), new Vector2(0f, 70f), new Vector2(1700f, 120f), 38, FontStyle.Normal);
            resultText = MakeText("Result", transform, new Vector2(0.5f, 0.62f), Vector2.zero, new Vector2(1500f, 220f), 120, FontStyle.Bold);
            resultText.gameObject.SetActive(false);

            languageText = MakeButton("LanguageButton", transform, new Vector2(0f, 1f), new Vector2(150f, -70f), new Vector2(240f, 100f),
                () => LanguageClicked?.Invoke());

            var cardRt = Panel("Card", transform, new Vector2(0.5f, 0.5f), new Vector2(0f, -20f), new Vector2(1300f, 640f), new Color(0.05f, 0.08f, 0.12f, 0.88f));
            card = cardRt.gameObject;
            cardTitle = MakeText("Title", cardRt, new Vector2(0.5f, 1f), new Vector2(0f, -80f), new Vector2(1200f, 110f), 70, FontStyle.Bold);
            cardBody = MakeText("Body", cardRt, new Vector2(0.5f, 1f), new Vector2(0f, -230f), new Vector2(1150f, 190f), 40, FontStyle.Normal);
            cardButtons = new GameObject("Buttons", typeof(RectTransform)).GetComponent<RectTransform>();
            cardButtons.SetParent(cardRt, false);
            cardButtons.anchorMin = cardButtons.anchorMax = new Vector2(0.5f, 0f);
            cardButtons.anchoredPosition = new Vector2(0f, 150f);
            cardButtons.sizeDelta = new Vector2(1200f, 220f);
            card.SetActive(false);
        }

        // ---------- Faste tekster ----------

        public void SetScore(string text) => scoreText.text = text;
        public void SetClock(string text) => clockText.text = text;
        public void SetHint(string text) => hintText.text = text;
        public void SetLanguageButton(string text) => languageText.text = text;

        public void ShowResult(string text, Color color)
        {
            resultText.text = text;
            resultText.color = color;
            resultText.gameObject.SetActive(true);
        }

        public void HideResult() => resultText.gameObject.SetActive(false);

        // ---------- Kortet i midten ----------

        public struct CardButton
        {
            public string Label;
            public bool Enabled;
            public Action OnClick;
        }

        public bool CardVisible => card.activeSelf;

        /// <summary>Vis kortet med en titel, en tekst og op til fire knapper i en række.</summary>
        public void ShowCard(string title, string body, params CardButton[] cardButtonsSpec)
        {
            cardTitle.text = title;
            cardBody.text = body;
            foreach (var b in buttons) Destroy(b);
            buttons.Clear();

            int n = cardButtonsSpec.Length;
            float width = n <= 1 ? 460f : Mathf.Min(460f, 1180f / n - 20f);
            for (int i = 0; i < n; i++)
            {
                var spec = cardButtonsSpec[i];
                float x = (i - (n - 1) * 0.5f) * (width + 20f);
                var label = MakeButton("CardButton" + i, cardButtons, new Vector2(0.5f, 0.5f), new Vector2(x, 0f), new Vector2(width, 150f), spec.OnClick);
                label.text = spec.Label;
                label.fontSize = 40;
                var button = label.transform.parent.GetComponent<Button>();
                button.interactable = spec.Enabled;
                if (!spec.Enabled) label.color = new Color(1f, 1f, 1f, 0.4f);
                else button.GetComponent<Image>().color = new Color(0.12f, 0.45f, 0.2f, 0.95f);
                buttons.Add(button.gameObject);
            }
            card.SetActive(true);
        }

        public void HideCard() => card.SetActive(false);

        // ---------- Byggeklodser ----------

        RectTransform Panel(string name, Transform parent, Vector2 anchor, Vector2 offset, Vector2 size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = anchor;
            rt.anchoredPosition = offset;
            rt.sizeDelta = size;
            var img = go.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = true;
            return rt;
        }

        Text MakeText(string name, Transform parent, Vector2 anchor, Vector2 offset, Vector2 size, int fontSize, FontStyle style)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = anchor;
            rt.anchoredPosition = offset;
            rt.sizeDelta = size;

            var text = go.AddComponent<Text>();
            text.font = font;
            text.fontSize = fontSize;
            text.fontStyle = style;
            text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.color = Color.white;
            text.raycastTarget = false;
            var outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.7f);
            outline.effectDistance = new Vector2(3f, -3f);
            return text;
        }

        Text MakeButton(string name, Transform parent, Vector2 anchor, Vector2 offset, Vector2 size, Action onClick)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = anchor;
            rt.anchoredPosition = offset;
            rt.sizeDelta = size;

            var image = go.AddComponent<Image>();
            image.color = new Color(0f, 0f, 0f, 0.55f);
            var button = go.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(() => onClick?.Invoke());

            var label = new GameObject("Label", typeof(RectTransform));
            label.transform.SetParent(go.transform, false);
            var lrt = (RectTransform)label.transform;
            lrt.anchorMin = Vector2.zero;
            lrt.anchorMax = Vector2.one;
            lrt.offsetMin = new Vector2(10f, 0f);
            lrt.offsetMax = new Vector2(-10f, 0f);
            var text = label.AddComponent<Text>();
            text.font = font;
            text.fontSize = 36;
            text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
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
