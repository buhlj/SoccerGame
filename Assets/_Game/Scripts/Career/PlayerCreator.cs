using System;
using System.Collections.Generic;
using SoccerGame.Core;
using SoccerGame.Gameplay;
using SoccerGame.Visuals;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SoccerGame.Career
{
    /// <summary>
    /// Introen til karrieren: lav din egen spiller trin for trin.
    /// Velkommen → Navn → Position → Udseende → Trøje → Jubel → Klar til karrieren!
    ///
    /// Spilleren står midt på banen i stadionet og opdateres, mens man vælger.
    /// Swipe hen over ham for at dreje ham rundt. Læg komponenten på et tomt GameObject
    /// (eller brug menuen SoccerGame > 4. Opret spiller-intro-scene).
    /// </summary>
    public class PlayerCreator : MonoBehaviour
    {
        [Tooltip("Scene der skal startes, når spilleren er gemt (tom = bliv her).")]
        [SerializeField] string nextScene = "";

        /// <summary>Kaldes, når spilleren er gemt.</summary>
        public event Action<PlayerProfile> Finished;

        enum Step { Welcome, Name, Position, Looks, Kit, Celebration, Summary }
        const int StepCount = 7;

        // Farver til knapper og paneler
        static readonly Color PanelColor = new Color(0.03f, 0.06f, 0.12f, 0.62f);
        static readonly Color ButtonColor = new Color(0.13f, 0.22f, 0.4f, 0.95f);
        static readonly Color SelectedColor = new Color(0.99f, 0.8f, 0.15f, 1f);
        static readonly Color SelectedTextColor = new Color(0.1f, 0.1f, 0.15f);
        static readonly Color NextColor = new Color(0.16f, 0.62f, 0.28f, 0.97f);
        static readonly Color BackColor = new Color(0.25f, 0.27f, 0.32f, 0.92f);
        static readonly Color ErrorColor = new Color(1f, 0.62f, 0.4f);

        // Verden
        Camera cam;
        Crowd crowd;
        Transform figureSpot;
        PlayerFigure figure;
        PlayerProfile profile;
        bool hadProfile;

        // Drej spilleren med swipe
        float yaw, targetYaw;
        bool dragging, wasPressed;
        float lastPointerX;
        float camDistance = 4.8f;

        // Flow
        Step step;
        bool saved;

        // UI
        Font font;
        Transform canvas;
        RectTransform panel;
        RectTransform content;
        Text titleText, stepText, hintText, languageLabel, nextLabel, backLabel;
        Button nextButton, backButton;
        Text messageText; // fejl- og statustekst inde i panelet (fx "skriv et navn")
        readonly List<Action> refreshers = new List<Action>();

        // ---------- Start ----------

        void Start()
        {
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Time.timeScale = 1f;

            hadProfile = PlayerProfile.HasProfile;
            profile = PlayerProfile.Load();

            SetupCamera();
            BuildWorld();
            BuildUi();

            Loc.LanguageChanged += OnLanguageChanged;
            ShowStep(Step.Welcome);
        }

        void OnDestroy()
        {
            Loc.LanguageChanged -= OnLanguageChanged;
        }

        void SetupCamera()
        {
            cam = Camera.main;
            if (cam == null)
            {
                var camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                cam = camGo.AddComponent<Camera>();
            }
            cam.fieldOfView = 40f;
            cam.nearClipPlane = 0.05f;
            Atmosphere.Setup(cam);
            PlaceCamera(1f);
        }

        void BuildWorld()
        {
            // Samme bane og stadion som i kampene. Spilleren står på straffesparkspletten foran målet.
            var root = new GameObject("Pitch").transform;
            FieldBuilder.Build(root);
            crowd = StadiumBuilder.Build(root);
            GoalNet.Build(root, Pitch.GoalZ, 1f);
            GoalNet.Build(root, FieldBuilder.FarLine, -1f);

            figureSpot = new GameObject("PlayerSpot").transform;
            figureSpot.position = Vector3.zero;
            figure = PlayerFigure.Build(figureSpot, profile);
            ApplyYaw();
        }

        // ---------- Løkken ----------

        void Update()
        {
            HandleSwipeRotation();
            if (!dragging)
                yaw = Mathf.LerpAngle(yaw, targetYaw, 1f - Mathf.Exp(-5f * Time.deltaTime));
            ApplyYaw();
        }

        void LateUpdate()
        {
            PlaceCamera(1f - Mathf.Exp(-3f * Time.deltaTime));
        }

        void HandleSwipeRotation()
        {
            bool pressed = PointerInput.IsPressed(out Vector2 pos);
            if (pressed && !wasPressed)
            {
                // Kun swipes, der starter uden for knapper og paneler, drejer spilleren
                dragging = !PointerInput.IsOverUI();
                lastPointerX = pos.x;
            }
            if (pressed && dragging)
            {
                float dx = pos.x - lastPointerX;
                lastPointerX = pos.x;
                yaw -= dx / Mathf.Max(1f, Screen.width) * 400f;
                targetYaw = yaw;
            }
            if (!pressed) dragging = false;
            wasPressed = pressed;
        }

        void ApplyYaw()
        {
            // Figuren kigger mod +z, kameraet står i -z: 180 grader vender ham mod kameraet.
            figureSpot.rotation = Quaternion.Euler(0f, 180f + yaw, 0f);
        }

        void PlaceCamera(float blend)
        {
            float wanted = step == Step.Celebration || step == Step.Summary ? 6.2f : 4.8f;
            camDistance = Mathf.Lerp(camDistance, wanted, blend);
            float lookY = step == Step.Celebration || step == Step.Summary ? 1.2f : 0.95f;
            // Flyt kameraet lidt til venstre, så spilleren står en anelse til højre for midten
            // og ikke gemmer sig bag panelet (vigtigt på skærme i 4:3).
            float camX = -0.1f * camDistance * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * cam.aspect;
            cam.transform.position = new Vector3(camX, 1.25f, -camDistance);
            cam.transform.LookAt(new Vector3(camX, lookY, 0f));
        }

        /// <summary>Drej spilleren, så han kigger på kameraet (0) eller viser ryggen (180).</summary>
        void FaceCamera(float angle)
        {
            targetYaw = angle;
            // Find den korteste vej, så han ikke snurrer flere gange rundt
            yaw = targetYaw + Mathf.DeltaAngle(targetYaw, yaw);
        }

        void RefreshFigure()
        {
            figure.Apply(profile);
            foreach (var r in refreshers) r();
        }

        void PlayCelebration(bool cheer)
        {
            FaceCamera(0f);
            yaw = 0f;
            ApplyYaw();
            if (cheer && crowd != null) crowd.Cheer(3.5f);
            Celebrations.Play(figure, profile.celebration, null);
        }

        // ---------- Trin ----------

        void ShowStep(Step s)
        {
            step = s;
            Celebrations.Stop(figure);
            refreshers.Clear();

            if (content != null)
            {
                content.gameObject.SetActive(false);
                Destroy(content.gameObject);
            }
            content = MakeContent();
            messageText = null;

            switch (s)
            {
                case Step.Welcome: BuildWelcome(); break;
                case Step.Name: BuildName(); break;
                case Step.Position: BuildPosition(); break;
                case Step.Looks: BuildLooks(); break;
                case Step.Kit: BuildKit(); break;
                case Step.Celebration: BuildCelebration(); break;
                case Step.Summary: BuildSummary(); break;
            }
            RefreshFixedTexts();
        }

        void RefreshFixedTexts()
        {
            string[] titles =
            {
                "pc_title_welcome", "pc_title_name", "pc_title_position", "pc_title_looks",
                "pc_title_kit", "pc_title_celebration", "pc_title_summary",
            };
            titleText.text = Loc.Get(titles[(int)step]);
            stepText.text = Loc.Format("pc_step", (int)step + 1, StepCount);
            languageLabel.text = Loc.GetIn(Loc.PeekNextLanguage(), "language_name");
            backLabel.text = Loc.Get("pc_btn_back");
            backButton.gameObject.SetActive(step != Step.Welcome);

            bool showRotateHint = step == Step.Position || step == Step.Looks || step == Step.Kit;
            hintText.text = showRotateHint ? Loc.Get("pc_rotate_hint") : "";

            if (step == Step.Welcome) nextLabel.text = Loc.Get("pc_btn_start");
            else if (step == Step.Summary) nextLabel.text = Loc.Get("pc_btn_save");
            else nextLabel.text = Loc.Get("pc_btn_next");
            nextButton.gameObject.SetActive(!(step == Step.Summary && saved));

            foreach (var r in refreshers) r();
        }

        void OnLanguageChanged()
        {
            // Byg indholdet om, så alle tekster kommer på det nye sprog
            ShowStep(step);
        }

        void OnNext()
        {
            if (step == Step.Name && string.IsNullOrWhiteSpace(profile.name))
            {
                if (messageText != null)
                {
                    messageText.text = Loc.Get("pc_name_missing");
                    messageText.color = ErrorColor;
                }
                return;
            }
            if (step == Step.Summary)
            {
                SavePlayer();
                return;
            }
            ShowStep(step + 1);
        }

        void OnBack()
        {
            if (step == Step.Welcome) return;
            saved = false;
            ShowStep(step - 1);
        }

        void SavePlayer()
        {
            profile.Save();
            hadProfile = true;
            saved = true;
            if (messageText != null)
            {
                messageText.text = Loc.Get("pc_saved");
                messageText.color = SelectedColor;
            }
            RefreshFixedTexts();

            FaceCamera(0f);
            crowd.Cheer(4f);
            Celebrations.Play(figure, profile.celebration, () =>
            {
                Finished?.Invoke(profile);
                if (!string.IsNullOrEmpty(nextScene)) SceneManager.LoadScene(nextScene);
            });
        }

        // ---------- Velkommen ----------

        void BuildWelcome()
        {
            AddText(Loc.Get("pc_welcome_body"), 42, 330, FontStyle.Normal, TextAnchor.UpperLeft);
            if (hadProfile && !string.IsNullOrEmpty(profile.name))
                AddText(Loc.Format("pc_welcome_back", profile.name), 36, 180, FontStyle.Italic, TextAnchor.UpperLeft).color = SelectedColor;
            FaceCamera(0f);
            Celebrations.Play(figure, 4, null); // en lille dans til at starte med
        }

        // ---------- Navn ----------

        void BuildName()
        {
            AddSpace(20);
            var input = AddInputField(profile.name);
            input.onValueChanged.AddListener(v =>
            {
                profile.name = v;
                if (messageText != null && !string.IsNullOrWhiteSpace(v))
                {
                    messageText.text = Loc.Get("pc_name_hint");
                    messageText.color = Color.white;
                }
            });
            messageText = AddText(Loc.Get("pc_name_hint"), 36, 160, FontStyle.Normal, TextAnchor.UpperLeft);
            FaceCamera(0f);
        }

        // ---------- Position ----------

        void BuildPosition()
        {
            var buttons = new List<(Image image, Text label)>();
            for (int i = 0; i < PlayerProfile.PositionCount; i++)
            {
                int idx = i;
                var b = AddChoiceButton(Loc.Get(PlayerProfile.PositionKeys[i]), 96, () =>
                {
                    profile.position = idx;
                    RefreshFigure(); // målmanden får handsker
                });
                buttons.Add(b);
            }
            var description = AddText("", 34, 200, FontStyle.Normal, TextAnchor.UpperLeft);

            refreshers.Add(() =>
            {
                for (int i = 0; i < buttons.Count; i++) SetSelected(buttons[i].image, buttons[i].label, i == profile.position);
                description.text = Loc.Get(PlayerProfile.PositionDescriptionKeys[profile.position]);
            });
            FaceCamera(0f);
        }

        // ---------- Udseende ----------

        void BuildLooks()
        {
            AddOptionRow("pc_skin", d => profile.skinTone += d, null, () => profile.SkinColor);
            AddOptionRow("pc_hair_style", d => profile.hairStyle += d,
                () => Loc.Get(PlayerProfile.HairStyleKeys[profile.hairStyle]), null);
            AddOptionRow("pc_hair_color", d => profile.hairColor += d, null, () => profile.HairColorValue);
            AddOptionRow("pc_height", d => profile.height = PlayerProfile.Wrap(profile.height + d, PlayerProfile.HeightCount),
                () => Loc.Get(PlayerProfile.HeightKeys[profile.height]), null);
            FaceCamera(0f);
        }

        // ---------- Trøje ----------

        void BuildKit()
        {
            AddOptionRow("pc_shirt_color", d => { profile.shirtPrimary += d; FaceCamera(0f); }, null, () => profile.ShirtPrimaryColor);
            AddOptionRow("pc_shirt_color2", d => { profile.shirtSecondary += d; FaceCamera(0f); }, null, () => profile.ShirtSecondaryColor);
            AddOptionRow("pc_pattern", d => { profile.shirtPattern += d; FaceCamera(0f); },
                () => Loc.Get(PlayerProfile.PatternKeys[profile.shirtPattern]), null);
            AddOptionRow("pc_number", d =>
                {
                    int n = profile.shirtNumber + d;
                    if (n > PlayerProfile.MaxNumber) n = PlayerProfile.MinNumber;
                    if (n < PlayerProfile.MinNumber) n = PlayerProfile.MaxNumber;
                    profile.shirtNumber = n;
                    FaceCamera(180f); // vis ryggen, så man kan se nummeret
                },
                () => profile.shirtNumber.ToString(), null);
            AddOptionRow("pc_shorts", d => { profile.shortsColor += d; FaceCamera(0f); }, null, () => profile.ShortsColorValue);
            AddOptionRow("pc_socks", d => { profile.socksColor += d; FaceCamera(0f); }, null, () => profile.SocksColorValue);
            FaceCamera(0f);
        }

        // ---------- Jubel ----------

        void BuildCelebration()
        {
            var grid = MakeRect("Grid", content);
            AddLayout(grid.gameObject, 3 * 104 + 2 * 14);
            var g = grid.gameObject.AddComponent<GridLayoutGroup>();
            g.cellSize = new Vector2(300f, 104f);
            g.spacing = new Vector2(14f, 14f);
            g.childAlignment = TextAnchor.UpperCenter;
            g.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            g.constraintCount = 2;

            var buttons = new List<(Image image, Text label)>();
            for (int i = 0; i < Celebrations.Count; i++)
            {
                int idx = i;
                var b = MakeButton(grid, Celebrations.GetName(i), ButtonColor, 34, () =>
                {
                    profile.celebration = idx;
                    foreach (var r in refreshers) r();
                    PlayCelebration(true);
                });
                b.label.resizeTextForBestFit = true;
                b.label.resizeTextMinSize = 22;
                b.label.resizeTextMaxSize = 34;
                buttons.Add(b);
            }
            AddSpace(10);
            AddChoiceButton(Loc.Get("pc_replay"), 96, () => PlayCelebration(true));

            refreshers.Add(() =>
            {
                for (int i = 0; i < buttons.Count; i++) SetSelected(buttons[i].image, buttons[i].label, i == profile.celebration);
            });
            PlayCelebration(true);
        }

        // ---------- Klar til karrieren ----------

        void BuildSummary()
        {
            AddText(profile.name, 64, 90, FontStyle.Bold, TextAnchor.MiddleLeft).color = SelectedColor;
            AddText(Loc.Format("pc_summary_position", Loc.Get(PlayerProfile.PositionKeys[profile.position])), 40, 62, FontStyle.Normal, TextAnchor.MiddleLeft);
            AddText(Loc.Format("pc_summary_number", profile.shirtNumber), 40, 62, FontStyle.Normal, TextAnchor.MiddleLeft);
            AddText(Loc.Format("pc_summary_celebration", Celebrations.GetName(profile.celebration)), 40, 62, FontStyle.Normal, TextAnchor.MiddleLeft);
            AddSpace(20);
            messageText = AddText(saved ? Loc.Get("pc_saved") : Loc.Get("pc_summary_body"), 36, 180, FontStyle.Normal, TextAnchor.UpperLeft);
            if (saved) messageText.color = SelectedColor;
            PlayCelebration(true);
        }

        // ---------- UI: fast ramme ----------

        void BuildUi()
        {
            EnsureEventSystem();
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            var go = new GameObject("PlayerCreatorUI");
            var c = go.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = 10;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            canvas = go.transform;

            stepText = MakeFixedText("Step", new Vector2(0.5f, 1f), new Vector2(0f, -38f), new Vector2(800f, 50f), 30, FontStyle.Normal);
            titleText = MakeFixedText("Title", new Vector2(0.5f, 1f), new Vector2(0f, -100f), new Vector2(1300f, 90f), 60, FontStyle.Bold);
            titleText.resizeTextForBestFit = true;
            titleText.resizeTextMinSize = 36;
            titleText.resizeTextMaxSize = 60;
            hintText = MakeFixedText("Hint", new Vector2(0.5f, 0f), new Vector2(0f, 80f), new Vector2(1000f, 90f), 32, FontStyle.Normal);

            // Panelet til venstre med valgene for hvert trin
            panel = MakeRect("Panel", canvas);
            panel.anchorMin = panel.anchorMax = new Vector2(0f, 0.5f);
            panel.pivot = new Vector2(0f, 0.5f);
            panel.anchoredPosition = new Vector2(30f, -5f);
            panel.sizeDelta = new Vector2(680f, 760f);
            var panelImage = panel.gameObject.AddComponent<Image>();
            panelImage.color = PanelColor;

            var lang = MakeButton(canvas, "", new Color(0f, 0f, 0f, 0.55f), 36, () => Loc.NextLanguage());
            Place(lang.image.rectTransform, new Vector2(0f, 1f), new Vector2(150f, -70f), new Vector2(240f, 100f));
            languageLabel = lang.label;

            var back = MakeButton(canvas, "", BackColor, 48, OnBack);
            Place(back.image.rectTransform, new Vector2(0f, 0f), new Vector2(210f, 85f), new Vector2(360f, 130f));
            backButton = back.image.GetComponent<Button>();
            backLabel = back.label;

            var next = MakeButton(canvas, "", NextColor, 52, OnNext);
            Place(next.image.rectTransform, new Vector2(1f, 0f), new Vector2(-210f, 85f), new Vector2(360f, 130f));
            nextButton = next.image.GetComponent<Button>();
            nextLabel = next.label;
            nextLabel.fontStyle = FontStyle.Bold;
        }

        RectTransform MakeContent()
        {
            var rt = MakeRect("Content", panel);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            var v = rt.gameObject.AddComponent<VerticalLayoutGroup>();
            v.padding = new RectOffset(28, 28, 28, 28);
            v.spacing = 14f;
            v.childAlignment = TextAnchor.UpperCenter;
            v.childControlWidth = true;
            v.childControlHeight = true;
            v.childForceExpandWidth = true;
            v.childForceExpandHeight = false;
            return rt;
        }

        // ---------- UI: byggeklodser til panelet ----------

        Text AddText(string text, int size, float height, FontStyle style, TextAnchor align)
        {
            var rt = MakeRect("Text", content);
            AddLayout(rt.gameObject, height);
            var t = rt.gameObject.AddComponent<Text>();
            SetupText(t, size, style, align);
            t.text = text;
            return t;
        }

        void AddSpace(float height)
        {
            var rt = MakeRect("Space", content);
            AddLayout(rt.gameObject, height);
        }

        (Image image, Text label) AddChoiceButton(string text, float height, Action onClick)
        {
            var b = MakeButton(content, text, ButtonColor, 40, onClick);
            AddLayout(b.image.gameObject, height);
            return b;
        }

        static void SetSelected(Image image, Text label, bool selected)
        {
            image.color = selected ? SelectedColor : ButtonColor;
            label.color = selected ? SelectedTextColor : Color.white;
        }

        InputField AddInputField(string value)
        {
            var rt = MakeRect("NameInput", content);
            AddLayout(rt.gameObject, 130);
            var bg = rt.gameObject.AddComponent<Image>();
            bg.color = new Color(1f, 1f, 1f, 0.95f);

            var textRt = MakeRect("Text", rt);
            Stretch(textRt, 24f, 8f);
            var text = textRt.gameObject.AddComponent<Text>();
            SetupText(text, 60, FontStyle.Bold, TextAnchor.MiddleLeft);
            text.color = new Color(0.1f, 0.1f, 0.15f);
            text.supportRichText = false;

            var phRt = MakeRect("Placeholder", rt);
            Stretch(phRt, 24f, 8f);
            var placeholder = phRt.gameObject.AddComponent<Text>();
            SetupText(placeholder, 48, FontStyle.Italic, TextAnchor.MiddleLeft);
            placeholder.color = new Color(0.4f, 0.4f, 0.45f);
            placeholder.text = Loc.Get("pc_name_placeholder");

            var input = rt.gameObject.AddComponent<InputField>();
            input.targetGraphic = bg;
            input.textComponent = text;
            input.placeholder = placeholder;
            input.characterLimit = 16;
            input.lineType = InputField.LineType.SingleLine;
            input.contentType = InputField.ContentType.Name; // stort forbogstav på telefonens tastatur
            input.caretWidth = 4;
            input.text = value ?? "";
            return input;
        }

        /// <summary>
        /// En række med overskrift og pile: "Hårfarve  [&lt;] (farve) [&gt;]".
        /// Vis enten en tekst (valueText) eller en farve (swatch).
        /// </summary>
        void AddOptionRow(string labelKey, Action<int> change, Func<string> valueText, Func<Color> swatch)
        {
            var row = MakeRect("Row", content);
            AddLayout(row.gameObject, 98);
            var h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = 10f;
            h.childAlignment = TextAnchor.MiddleLeft;
            h.childControlWidth = true;
            h.childControlHeight = true;
            h.childForceExpandWidth = false;
            h.childForceExpandHeight = true;

            var labelRt = MakeRect("Label", row);
            var le = labelRt.gameObject.AddComponent<LayoutElement>();
            le.minWidth = 160f;
            le.preferredWidth = 160f;
            le.flexibleWidth = 1f;
            var label = labelRt.gameObject.AddComponent<Text>();
            SetupText(label, 36, FontStyle.Bold, TextAnchor.MiddleLeft);
            label.text = Loc.Get(labelKey);
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 24;
            label.resizeTextMaxSize = 36;

            Action onChanged = () =>
            {
                profile.Validate();
                RefreshFigure();
            };

            var left = MakeButton(row, "<", ButtonColor, 56, () => { change(-1); onChanged(); });
            SetWidth(left.image.gameObject, 100f);
            left.label.fontStyle = FontStyle.Bold;

            // Feltet i midten: farveprøve eller tekst
            var valueBox = MakeRect("Value", row);
            SetWidth(valueBox.gameObject, 190f);
            var valueBg = valueBox.gameObject.AddComponent<Image>();
            valueBg.color = new Color(0f, 0f, 0f, 0.35f);

            Text value = null;
            Image swatchImage = null;
            if (swatch != null)
            {
                var sw = MakeRect("Swatch", valueBox);
                Stretch(sw, 14f, 14f);
                swatchImage = sw.gameObject.AddComponent<Image>();
                swatchImage.raycastTarget = false;
                var outline = sw.gameObject.AddComponent<Outline>();
                outline.effectColor = new Color(1f, 1f, 1f, 0.8f);
                outline.effectDistance = new Vector2(3f, -3f);
            }
            else
            {
                var vt = MakeRect("ValueText", valueBox);
                Stretch(vt, 6f, 4f);
                value = vt.gameObject.AddComponent<Text>();
                SetupText(value, 36, FontStyle.Normal, TextAnchor.MiddleCenter);
                value.resizeTextForBestFit = true;
                value.resizeTextMinSize = 22;
                value.resizeTextMaxSize = 40;
            }

            var right = MakeButton(row, ">", ButtonColor, 56, () => { change(1); onChanged(); });
            SetWidth(right.image.gameObject, 100f);
            right.label.fontStyle = FontStyle.Bold;

            refreshers.Add(() =>
            {
                if (swatchImage != null) swatchImage.color = swatch();
                if (value != null && valueText != null) value.text = valueText();
            });
        }

        // ---------- UI: hjælpere ----------

        RectTransform MakeRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        static void AddLayout(GameObject go, float height)
        {
            var le = go.GetComponent<LayoutElement>();
            if (le == null) le = go.AddComponent<LayoutElement>();
            le.minHeight = height;
            le.preferredHeight = height;
        }

        static void SetWidth(GameObject go, float width)
        {
            var le = go.GetComponent<LayoutElement>();
            if (le == null) le = go.AddComponent<LayoutElement>();
            le.minWidth = width;
            le.preferredWidth = width;
        }

        static void Stretch(RectTransform rt, float padX, float padY)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(padX, padY);
            rt.offsetMax = new Vector2(-padX, -padY);
        }

        static void Place(RectTransform rt, Vector2 anchor, Vector2 offset, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = offset;
            rt.sizeDelta = size;
        }

        void SetupText(Text t, int size, FontStyle style, TextAnchor align)
        {
            t.font = font;
            t.fontSize = size;
            t.fontStyle = style;
            t.alignment = align;
            t.color = Color.white;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
        }

        Text MakeFixedText(string name, Vector2 anchor, Vector2 offset, Vector2 size, int fontSize, FontStyle style)
        {
            var rt = MakeRect(name, canvas);
            Place(rt, anchor, offset, size);
            var t = rt.gameObject.AddComponent<Text>();
            SetupText(t, fontSize, style, TextAnchor.MiddleCenter);
            var outline = rt.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.7f);
            outline.effectDistance = new Vector2(3f, -3f);
            return t;
        }

        (Image image, Text label) MakeButton(Transform parent, string text, Color color, int fontSize, Action onClick)
        {
            var rt = MakeRect("Button", parent);
            var image = rt.gameObject.AddComponent<Image>();
            image.color = color;
            var button = rt.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(() => onClick());

            var labelRt = MakeRect("Label", rt);
            Stretch(labelRt, 10f, 6f);
            var label = labelRt.gameObject.AddComponent<Text>();
            SetupText(label, fontSize, FontStyle.Bold, TextAnchor.MiddleCenter);
            label.text = text;
            return (image, label);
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
