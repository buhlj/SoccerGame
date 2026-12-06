using System.Collections.Generic;
using SoccerGame.Core;
using SoccerGame.UI;
using UnityEngine;

namespace SoccerGame.Gameplay
{
    /// <summary>
    /// Prototype til trin 2 og 3: skyd på mål ved at swipe, eller stå i mål og red.
    /// Læg komponenten på et tomt GameObject i en scene (eller brug menuen SoccerGame > Opret prototype-scene).
    /// </summary>
    public class PenaltyPrototype : MonoBehaviour
    {
        enum Mode { Shoot, Save }
        enum State { Ready, Dragging, RunUp, Flight, Result }

        [SerializeField] ShotTuning tuning = new ShotTuning();

        static readonly Vector3 BallSpot = new Vector3(0f, BallFlight.Radius, 0f);
        static readonly Color GoodColor = new Color(0.4f, 1f, 0.4f);
        static readonly Color BadColor = new Color(1f, 0.55f, 0.35f);
        static readonly Color NeutralColor = Color.white;

        Camera cam;
        BallFlight ball;
        Keeper keeper;
        Transform shooter;
        Transform aimMarker;
        TrailRenderer trail;
        PrototypeHud hud;

        Mode mode = Mode.Shoot;
        State state;
        float stateTime;
        bool outcomeSet;
        float slowMoUntil;

        readonly List<Vector2> path = new List<Vector2>();
        float dragStartTime;

        int shots, goals, savesFaced, saves;

        void Start()
        {
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;

            SetupCameraAndLight();

            var world = PitchBuilder.Build(new GameObject("Pitch").transform);
            ball = world.Ball;
            keeper = world.Keeper;
            shooter = world.Shooter;
            aimMarker = world.AimMarker;
            trail = ball.GetComponent<TrailRenderer>();

            ball.KeeperCheck = pos => keeper.CanReach(pos);
            ball.Saved += _ => OnOutcome(mode == Mode.Shoot ? Outcome.KeeperSaved : Outcome.PlayerSaved);
            ball.HitWoodwork += () => OnOutcome(Outcome.Woodwork);
            ball.CrossedGoalLine += pos =>
                OnOutcome(Pitch.IsInsideGoal(pos, BallFlight.Radius) ? Outcome.Goal : Outcome.Wide);

            hud = PrototypeHud.Create();
            hud.ModeClicked += ToggleMode;
            hud.LanguageClicked += Loc.NextLanguage;
            Loc.LanguageChanged += RefreshTexts;

            StartRound();
        }

        void OnDestroy()
        {
            Loc.LanguageChanged -= RefreshTexts;
            Time.timeScale = 1f;
        }

        void SetupCameraAndLight()
        {
            cam = Camera.main;
            if (cam == null)
            {
                var camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                cam = camGo.AddComponent<Camera>();
            }
            cam.fieldOfView = 55f;
            cam.nearClipPlane = 0.05f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.55f, 0.75f, 0.95f);

            if (FindAnyObjectByType<Light>() == null)
            {
                var light = new GameObject("Sun").AddComponent<Light>();
                light.type = LightType.Directional;
                light.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
                light.shadows = LightShadows.Soft;
            }
        }

        // ---------- Runder ----------

        void StartRound()
        {
            Time.timeScale = 1f;
            ball.ResetTo(BallSpot);
            if (trail != null) { trail.Clear(); trail.emitting = false; }
            keeper.ResetPose();
            aimMarker.gameObject.SetActive(false);
            hud.HideResult();
            outcomeSet = false;
            path.Clear();

            if (mode == Mode.Shoot)
            {
                keeper.Speed = tuning.aiKeeperSpeed;
                keeper.Reach = tuning.aiKeeperReach;
                shooter.gameObject.SetActive(false);
                cam.transform.position = new Vector3(0f, 1.5f, -3.2f);
                cam.transform.LookAt(new Vector3(0f, 1.1f, Pitch.GoalZ));
                SetState(State.Ready);
            }
            else
            {
                keeper.Speed = tuning.playerKeeperSpeed;
                keeper.Reach = tuning.playerKeeperReach;
                shooter.gameObject.SetActive(true);
                shooter.position = new Vector3(-1.4f, 0.9f, -2.2f);
                cam.transform.position = new Vector3(0f, 1.7f, Pitch.GoalZ + 4.2f);
                cam.transform.LookAt(new Vector3(0f, 0.9f, 0f));
                SetState(State.RunUp);
            }
            RefreshTexts();
        }

        void SetState(State s)
        {
            state = s;
            stateTime = 0f;
        }

        void ToggleMode()
        {
            mode = mode == Mode.Shoot ? Mode.Save : Mode.Shoot;
            StartRound();
        }

        void RefreshTexts()
        {
            if (mode == Mode.Shoot)
            {
                hud.SetScore(Loc.Format("score_shoot", goals, shots));
                hud.SetHint(Loc.Get("hint_shoot"));
                hud.SetModeButton(Loc.Get("btn_to_keeper"));
            }
            else
            {
                hud.SetScore(Loc.Format("score_save", saves, savesFaced));
                hud.SetHint(Loc.Get("hint_save"));
                hud.SetModeButton(Loc.Get("btn_to_shooter"));
            }
            hud.SetLanguageButton(Loc.GetIn(Loc.PeekNextLanguage(), "language_name"));
        }

        // ---------- Løkken ----------

        void Update()
        {
            stateTime += Time.unscaledDeltaTime;
            if (slowMoUntil > 0f && Time.unscaledTime > slowMoUntil) { Time.timeScale = 1f; slowMoUntil = 0f; }

            bool pressed = PointerInput.IsPressed(out Vector2 pos);

            switch (state)
            {
                case State.Ready:
                    if (mode == Mode.Shoot && pressed && !PointerInput.IsOverUI() && pos.y < Screen.height * 0.85f)
                    {
                        path.Clear();
                        path.Add(pos);
                        dragStartTime = Time.unscaledTime;
                        SetState(State.Dragging);
                    }
                    break;

                case State.Dragging:
                    if (pressed)
                    {
                        if ((pos - path[path.Count - 1]).sqrMagnitude > 4f) path.Add(pos);
                        ShowAimMarker(pos);
                    }
                    else
                    {
                        aimMarker.gameObject.SetActive(false);
                        TryShoot();
                    }
                    break;

                case State.RunUp:
                    HandleKeeperInput(pressed, pos);
                    float k = Mathf.Clamp01(stateTime / tuning.aiRunUpTime);
                    shooter.position = Vector3.Lerp(new Vector3(-1.4f, 0.9f, -2.2f), new Vector3(-0.45f, 0.9f, -0.35f), k);
                    if (k >= 1f) AiShoot();
                    break;

                case State.Flight:
                    if (mode == Mode.Save) HandleKeeperInput(pressed, pos);
                    if (stateTime > 3f || (!ball.InFlight && !outcomeSet)) OnOutcome(Outcome.Wide);
                    break;

                case State.Result:
                    if (stateTime > 1.8f) StartRound();
                    break;
            }
        }

        void ShowAimMarker(Vector2 screenPos)
        {
            if (path.Count < 2 || (screenPos.y - path[0].y) / Screen.height < tuning.minSwipeUp)
            {
                aimMarker.gameObject.SetActive(false);
                return;
            }
            if (SwipeShot.ScreenToGoalPlane(cam, screenPos, Pitch.GoalZ, out Vector3 p))
            {
                aimMarker.gameObject.SetActive(true);
                aimMarker.position = SwipeShot.ClampAim(p) + Vector3.back * 0.05f;
            }
        }

        void TryShoot()
        {
            float duration = Time.unscaledTime - dragStartTime;
            if (!SwipeShot.TryCompute(path, duration, cam, ball.transform.position, tuning, out ShotParams shot))
            {
                SetState(State.Ready); // for kort swipe: prøv igen
                return;
            }

            Launch(shot.Velocity, shot.SideAcceleration);
            shots++;

            // Computer-keeperen gætter ud fra et lige skud, så skru kan snyde den.
            Vector2 guess = SwipeShot.PredictStraight(ball.transform.position, shot.Velocity, Pitch.KeeperZ);
            keeper.MoveTo(guess, tuning.aiKeeperReaction);
        }

        void AiShoot()
        {
            Vector3 aim;
            if (Random.value < tuning.aiShotMissChance)
                aim = new Vector3((Random.value < 0.5f ? -1f : 1f) * Random.Range(4f, 5f), Random.Range(0.3f, 2f), Pitch.GoalZ);
            else
                aim = new Vector3(Random.Range(-3.2f, 3.2f), Random.Range(0.2f, 2.1f), Pitch.GoalZ);

            float speed = Random.Range(tuning.aiShotMinSpeed, tuning.aiShotMaxSpeed);
            float side = Random.Range(-3f, 3f);
            Vector3 from = ball.transform.position;
            float t = Vector3.Distance(from, aim) / speed;
            var v = new Vector3(
                (aim.x - from.x - 0.5f * side * t * t) / t,
                (aim.y - from.y + 0.5f * Pitch.Gravity * t * t) / t,
                (aim.z - from.z) / t);

            Launch(v, side);
            savesFaced++;
        }

        void Launch(Vector3 velocity, float side)
        {
            if (trail != null) { trail.Clear(); trail.emitting = true; }
            ball.Launch(velocity, side);
            SetState(State.Flight);
        }

        void HandleKeeperInput(bool pressed, Vector2 pos)
        {
            // Både tryk og swipe virker: keeperen kaster sig mod det sted, fingeren er.
            if (!pressed || PointerInput.IsOverUI() || pos.y > Screen.height * 0.85f) return;
            if (SwipeShot.ScreenToGoalPlane(cam, pos, Pitch.KeeperZ, out Vector3 p))
                keeper.MoveTo(new Vector2(p.x, p.y), 0f);
        }

        // ---------- Udfald ----------

        enum Outcome { Goal, Wide, Woodwork, KeeperSaved, PlayerSaved }

        void OnOutcome(Outcome outcome)
        {
            if (outcomeSet) return;
            outcomeSet = true;

            string key;
            Color color;
            if (mode == Mode.Shoot)
            {
                switch (outcome)
                {
                    case Outcome.Goal: key = "result_goal"; color = GoodColor; goals++; SlowMotion(); break;
                    case Outcome.KeeperSaved: key = "result_saved"; color = BadColor; break;
                    case Outcome.Woodwork: key = "result_post"; color = NeutralColor; break;
                    default: key = "result_miss"; color = NeutralColor; break;
                }
            }
            else
            {
                switch (outcome)
                {
                    case Outcome.PlayerSaved: key = "result_you_saved"; color = GoodColor; saves++; SlowMotion(); break;
                    case Outcome.Goal: key = "result_conceded"; color = BadColor; break;
                    case Outcome.Woodwork: key = "result_post"; color = NeutralColor; break;
                    default: key = "result_shot_wide"; color = NeutralColor; break;
                }
            }

            hud.ShowResult(Loc.Get(key), color);
            RefreshTexts();
            SetState(State.Result);
        }

        void SlowMotion()
        {
            Time.timeScale = 0.35f;
            slowMoUntil = Time.unscaledTime + 0.9f;
        }
    }
}
