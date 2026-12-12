using System;
using System.Collections.Generic;
using SoccerGame.Core;
using SoccerGame.Gameplay;
using SoccerGame.UI;
using SoccerGame.Visuals;
using UnityEngine;

namespace SoccerGame.Match
{
    /// <summary>
    /// En hel kamp spillet som højdepunkter. Man vælger sin position, og kampen består så af fire øjeblikke,
    /// der passer til den position (angriber: chancer, midtbane: opbygning, målmand: redninger).
    /// Mellem højdepunkterne spilles resten af kampen "uden for skærmen", og til sidst får man en karakter.
    /// Læg komponenten på et tomt GameObject (eller brug menuen SoccerGame > 3. Opret kamp-scene).
    /// </summary>
    public class MatchSession : MonoBehaviour
    {
        enum State { Picking, Card, Playing, Result, FullTime }

        [SerializeField] ShotTuning shotTuning = new ShotTuning();
        [SerializeField] AttackTuning attackTuning = new AttackTuning();
        [Tooltip("0 = ungdomsklub, 0,5 = tallene ovenfor uændret, 1 = landsholdet. Karrieren sætter den senere.")]
        [SerializeField, Range(0f, 1f)] float difficulty = 0.5f;
        [Tooltip("Din spillers evner. Karrieren hæver dem senere.")]
        [SerializeField] PlayerSkills skills = new PlayerSkills();

        /// <summary>Din spillers evner, som bruges fra næste kamp. Bruges af karrieren.</summary>
        public PlayerSkills Skills { get => skills; set => skills = value ?? new PlayerSkills(); }

        /// <summary>Sæt sværhedsgraden (0-1) før næste kamp. Bruges af karrieren.</summary>
        public float Difficulty { get => difficulty; set => difficulty = Mathf.Clamp01(value); }

        // Kun opfundne klubnavne: rigtige klubber, ligaer og logoer er varemærker.
        static readonly string[] OpponentNames = { "Bølgeby BK", "Granholm IF", "Ravnsø United", "Stjerneby FC", "Lyngdal Lynene", "Fyrtårnets BK" };
        static readonly Color MateColor = new Color(0.85f, 0.17f, 0.15f);
        static readonly Color OpponentColor = new Color(0.15f, 0.32f, 0.85f);
        static readonly Color GoodColor = new Color(0.4f, 1f, 0.4f);
        static readonly Color BadColor = new Color(1f, 0.55f, 0.35f);
        const string PositionPref = "career_position";

        MatchWorld world;
        MatchHud hud;
        State state;
        float stateTime, slowMoUntil;
        Action refreshCard;

        PlayerPosition position;
        List<HighlightSpec> plan;
        int index, ours, theirs, successes, neutrals, fails;
        string opponent;
        Highlight current;

        // ---------- Opstart ----------

        void Start()
        {
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;

            var cam = Camera.main;
            if (cam == null)
            {
                var camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                cam = camGo.AddComponent<Camera>();
            }
            cam.fieldOfView = 55f;
            cam.nearClipPlane = 0.05f;
            Atmosphere.Setup(cam);

            var root = new GameObject("Pitch").transform;
            var built = PitchBuilder.Build(root);
            built.Shooter.gameObject.SetActive(false);

            world = new MatchWorld
            {
                Cam = cam,
                Ball = built.Ball,
                Trail = built.Ball.GetComponent<TrailRenderer>(),
                Keeper = built.Keeper,
                Net = built.Net,
                Crowd = built.Crowd,
                AimMarker = built.AimMarker,
                MeMarker = PitchBuilder.MakeRing("MeMarker", root, new Color(1f, 0.9f, 0.1f), 1.2f),
                ShotTuning = shotTuning,
                AttackTuning = attackTuning,
            };
            // Mates[0] er dig selv. Holdene har nok figurer til alle højdepunkter.
            for (int i = 0; i < 4; i++) world.Mates.Add(PitchBuilder.MakeFigure(i == 0 ? "Me" : "Mate" + i, root, MateColor));
            for (int i = 0; i < 5; i++) world.Opponents.Add(PitchBuilder.MakeFigure("Opponent" + i, root, OpponentColor));

            var ball = world.Ball;
            ball.KeeperCheck = p => world.Keeper.CanReach(p);
            ball.Saved += p => { if (state == State.Playing) current?.OnBallSaved(p); };
            ball.HitWoodwork += () => { if (state == State.Playing) current?.OnWoodwork(); };
            ball.CrossedGoalLine += p =>
            {
                bool inside = Pitch.IsInsideGoal(p, BallFlight.Radius);
                if (inside) world.Net.Hit(p);
                if (state == State.Playing) current?.OnGoalLine(p, inside);
            };

            hud = MatchHud.Create();
            hud.LanguageClicked += Loc.NextLanguage;
            Loc.LanguageChanged += OnLanguageChanged;

            ShowPicker();
        }

        void OnDestroy()
        {
            Loc.LanguageChanged -= OnLanguageChanged;
            Time.timeScale = 1f;
        }

        void OnLanguageChanged()
        {
            refreshCard?.Invoke();
            RefreshTexts();
        }

        void SetState(State s)
        {
            state = s;
            stateTime = 0f;
        }

        // ---------- Vælg position ----------

        void ShowPicker()
        {
            SetState(State.Picking);
            current = null;
            world.HideFigures();
            world.ResetBall(new Vector3(0f, BallFlight.Radius, 0f));
            world.Keeper.ResetPose();
            OverviewCamera();

            refreshCard = () =>
            {
                var buttons = new MatchHud.CardButton[4];
                for (int i = 0; i < 4; i++)
                {
                    var pos = (PlayerPosition)i;
                    bool playable = MatchPlan.IsPlayable(pos);
                    buttons[i] = new MatchHud.CardButton
                    {
                        Label = Loc.Get(PositionKey(pos)) + (playable ? "" : "\n" + Loc.Get("coming_soon")),
                        Enabled = playable,
                        OnClick = () => OnPositionPicked(pos),
                    };
                }
                hud.ShowCard(Loc.Get("pick_title"), Loc.Get("pick_body"), buttons);
            };
            refreshCard();
            RefreshTexts();
        }

        void OnPositionPicked(PlayerPosition pos)
        {
            position = pos;
            PlayerPrefs.SetInt(PositionPref, (int)pos);
            PlayerPrefs.Save();
            StartMatch();
        }

        static string PositionKey(PlayerPosition p)
        {
            switch (p)
            {
                case PlayerPosition.Forward: return "pos_forward";
                case PlayerPosition.Midfielder: return "pos_midfielder";
                case PlayerPosition.Defender: return "pos_defender";
                default: return "pos_goalkeeper";
            }
        }

        // ---------- Kampen ----------

        void StartMatch()
        {
            plan = MatchPlan.Create(position, UnityEngine.Random.Range(0, int.MaxValue));
            opponent = OpponentNames[UnityEngine.Random.Range(0, OpponentNames.Length)];
            // Sværhedsgraden lægges oven på tallene fra Inspector ved hver kamps start.
            world.ShotTuning = MatchDifficulty.Apply(shotTuning, difficulty);
            world.AttackTuning = MatchDifficulty.Apply(attackTuning, difficulty);
            // Og dine egne evner oven på det: bedre skud, afleveringer, fart og redninger.
            skills.ApplyTo(world.ShotTuning);
            skills.ApplyTo(world.AttackTuning);
            index = -1;
            ours = theirs = successes = neutrals = fails = 0;
            NextHighlight();
        }

        void NextHighlight()
        {
            Time.timeScale = 1f;
            hud.HideResult();
            index++;
            if (index >= plan.Count) { ShowFullTime(); return; }

            var spec = plan[index];
            ours += spec.OffscreenOurGoals;
            theirs += spec.OffscreenTheirGoals;

            SetState(State.Card);
            refreshCard = () =>
            {
                string body = Loc.Get(IntroKey(spec.Kind));
                string offscreen = OffscreenText(spec);
                if (offscreen.Length > 0) body = offscreen + "\n" + body;
                string situation = SituationText(spec.Minute);
                if (situation.Length > 0) body += "\n" + situation;

                hud.ShowCard(Loc.Format("card_minute", spec.Minute), body,
                    new MatchHud.CardButton { Label = Loc.Get("btn_play"), Enabled = true, OnClick = BeginHighlight });
                hud.SetClock(spec.Minute + "'");
            };
            refreshCard();
            hud.SetHint("");
            RefreshTexts();
        }

        static string IntroKey(HighlightKind kind)
        {
            switch (kind)
            {
                case HighlightKind.BuildUp: return "intro_buildup";
                case HighlightKind.KeeperSave: return "intro_save";
                case HighlightKind.Tackle: return "intro_tackle";
                default: return "intro_attack";
            }
        }

        string OffscreenText(HighlightSpec spec)
        {
            if (spec.OffscreenOurGoals > 0 && spec.OffscreenTheirGoals > 0) return Loc.Format("off_both", opponent);
            if (spec.OffscreenOurGoals > 0) return Loc.Get("off_ours");
            if (spec.OffscreenTheirGoals > 0) return Loc.Format("off_theirs", opponent);
            return "";
        }

        string SituationText(int minute)
        {
            if (ours < theirs) return Loc.Get("sit_behind");
            if (ours == theirs && minute >= 70) return Loc.Get("sit_level_late");
            if (ours > theirs && minute >= 80) return Loc.Get("sit_ahead_late");
            return "";
        }

        void BeginHighlight()
        {
            refreshCard = null;
            hud.HideCard();
            current = Create(plan[index].Kind);
            current.Begin();
            SetState(State.Playing);
            RefreshTexts();
        }

        Highlight Create(HighlightKind kind)
        {
            switch (kind)
            {
                case HighlightKind.BuildUp: return new AttackHighlight(world, true);
                case HighlightKind.KeeperSave: return new SaveHighlight(world);
                // Tacklinger (med gule og røde kort) kommer senere. Indtil da: et angreb.
                default: return new AttackHighlight(world, false);
            }
        }

        void OnHighlightDone()
        {
            var o = current.Outcome;
            if (o.OurGoal) ours++;
            if (o.TheirGoal) theirs++;

            Color color = Color.white;
            switch (o.Result)
            {
                case HighlightResult.Success: successes++; color = GoodColor; break;
                case HighlightResult.Neutral: neutrals++; break;
                default: fails++; color = BadColor; break;
            }

            if (o.Result == HighlightResult.Success)
            {
                world.Crowd.Cheer();
                Time.timeScale = 0.35f;
                slowMoUntil = Time.unscaledTime + 0.9f;
            }
            else if (o.TheirGoal)
            {
                world.Crowd.Cheer(1.5f);
            }

            world.AimMarker.gameObject.SetActive(false);
            hud.ShowResult(Loc.Get(o.Key), color);
            hud.SetClock("");
            hud.SetHint("");
            SetState(State.Result);
            RefreshTexts();
        }

        void ShowFullTime()
        {
            SetState(State.FullTime);
            current = null;
            world.HideFigures();
            OverviewCamera();
            world.Crowd.Cheer(ours > theirs ? 4f : 1f);

            refreshCard = () =>
            {
                string resultKey = ours > theirs ? "ft_win" : ours == theirs ? "ft_draw" : "ft_loss";
                string rating = MatchPlan.Rating(successes, neutrals, fails).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);
                if (Loc.Current == "da") rating = rating.Replace('.', ',');
                string body = Loc.Format("ft_body", Loc.Get(resultKey), ours, theirs, opponent) + "\n" +
                              Loc.Format("ft_rating", rating, successes, plan.Count);
                hud.ShowCard(Loc.Get("ft_title"), body,
                    new MatchHud.CardButton { Label = Loc.Get("btn_new_match"), Enabled = true, OnClick = StartMatch },
                    new MatchHud.CardButton { Label = Loc.Get("btn_change_position"), Enabled = true, OnClick = ShowPicker });
                hud.SetClock("90'");
            };
            refreshCard();
            hud.SetHint("");
            RefreshTexts();
        }

        // ---------- Løkken ----------

        void Update()
        {
            stateTime += Time.unscaledDeltaTime;
            if (slowMoUntil > 0f && Time.unscaledTime > slowMoUntil) { Time.timeScale = 1f; slowMoUntil = 0f; }

            switch (state)
            {
                case State.Playing:
                    current.Tick(Time.deltaTime);
                    float left = current.TimeLeft;
                    hud.SetClock(left >= 0f ? Loc.Format("clock_left", Mathf.CeilToInt(left)) : "");
                    if (current.Done) OnHighlightDone();
                    break;

                case State.Result:
                    current?.Tick(Time.deltaTime); // lad bolden og spillerne bevæge sig færdig
                    if (stateTime > 2.2f) NextHighlight();
                    break;

                case State.Picking:
                case State.FullTime:
                    // Langsom kørsel rundt om banen bag kortet.
                    float a = Time.unscaledTime * 0.05f;
                    world.Cam.transform.position = new Vector3(Mathf.Sin(a) * 30f, 16f, Mathf.Cos(a) * 30f - 20f);
                    world.Cam.transform.LookAt(new Vector3(0f, 0f, -15f));
                    break;
            }
        }

        void OverviewCamera()
        {
            world.Cam.transform.position = new Vector3(0f, 16f, 10f);
            world.Cam.transform.LookAt(new Vector3(0f, 0f, -15f));
        }

        void RefreshTexts()
        {
            hud.SetLanguageButton(Loc.GetIn(Loc.PeekNextLanguage(), "language_name"));
            bool inMatch = state != State.Picking && plan != null;
            hud.SetScore(inMatch ? Loc.Get("team_us") + "  " + ours + " - " + theirs + "  " + opponent : Loc.Get("match_title"));
            if (state == State.Playing && current != null) hud.SetHint(Loc.Get(current.HintKey));
        }
    }
}
