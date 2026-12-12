using System.Collections.Generic;
using SoccerGame.Career;
using SoccerGame.Gameplay;
using SoccerGame.Visuals;
using UnityEngine;

namespace SoccerGame.Match
{
    public enum HighlightResult { Success, Neutral, Fail }

    public struct HighlightOutcome
    {
        public HighlightResult Result;
        public bool OurGoal;
        public bool TheirGoal;
        /// <summary>Tekst-nøgle i strings.csv, der vises stort på skærmen.</summary>
        public string Key;
    }

    /// <summary>Alt det, højdepunkterne deler: kamera, bold, keeper, net, publikum og spillerfigurer.</summary>
    public class MatchWorld
    {
        public Camera Cam;
        public BallFlight Ball;
        public TrailRenderer Trail;
        public Keeper Keeper;
        public GoalNet Net;
        public Crowd Crowd;
        public Transform AimMarker;
        /// <summary>Ring under din egen spiller, så man altid kan se, hvem man er.</summary>
        public Transform MeMarker;
        public readonly List<Transform> Mates = new List<Transform>();
        public readonly List<Transform> Opponents = new List<Transform>();
        public ShotTuning ShotTuning;
        public AttackTuning AttackTuning;

        public void HideFigures()
        {
            foreach (var t in Mates) t.gameObject.SetActive(false);
            foreach (var t in Opponents) t.gameObject.SetActive(false);
            MeMarker.gameObject.SetActive(false);
            AimMarker.gameObject.SetActive(false);
        }

        public void ResetBall(Vector3 position)
        {
            Ball.ResetTo(position);
            if (Trail != null) { Trail.Clear(); Trail.emitting = false; }
        }

        public void LaunchBall(Vector3 velocity, float side)
        {
            if (Trail != null) { Trail.Clear(); Trail.emitting = true; }
            Ball.Launch(velocity, side);
        }

        /// <summary>Punktet på græsset, som et skærmpunkt peger på.</summary>
        public bool ScreenToGround(Vector2 screen, out Vector3 point)
        {
            var ray = Cam.ScreenPointToRay(screen);
            point = default;
            if (ray.direction.y > -0.01f) return false;
            float t = -ray.origin.y / ray.direction.y;
            point = ray.origin + ray.direction * t;
            point.y = 0f;
            return true;
        }

        /// <summary>
        /// Et computer-skud fra 'from' mod et tilfældigt sted i målet (eller forbi).
        /// Samme regnestykke som straffesparkene: bolden rammer sigtet trods tyngdekraft og skru.
        /// </summary>
        public void AiShot(Vector3 from, float minSpeed, float maxSpeed, float missChance)
        {
            Vector3 aim;
            if (Random.value < missChance)
                aim = new Vector3((Random.value < 0.5f ? -1f : 1f) * Random.Range(4f, 5f), Random.Range(0.3f, 2f), Pitch.GoalZ);
            else
                aim = new Vector3(Random.Range(-3.2f, 3.2f), Random.Range(0.2f, 2.1f), Pitch.GoalZ);

            float speed = Random.Range(minSpeed, maxSpeed);
            float side = Random.Range(-3f, 3f);
            float t = Vector3.Distance(from, aim) / speed;
            var v = new Vector3(
                (aim.x - from.x - 0.5f * side * t * t) / t,
                (aim.y - from.y + 0.5f * Pitch.Gravity * t * t) / t,
                (aim.z - from.z) / t);
            LaunchBall(v, side);
        }
    }

    /// <summary>
    /// Ét spilbart øjeblik i kampen. MatchSession kalder Begin, så Tick hver frame, indtil Done er sand.
    /// Boldens hændelser (redning, stolpe, mållinje) sendes videre hertil.
    /// </summary>
    public abstract class Highlight
    {
        protected readonly MatchWorld W;

        public bool Done { get; private set; }
        public HighlightOutcome Outcome { get; private set; }

        /// <summary>Tekst-nøgle til hjælpeteksten nederst på skærmen, mens man spiller.</summary>
        public abstract string HintKey { get; }

        /// <summary>Sekunder tilbage at spille i, eller negativ hvis der ikke er et ur.</summary>
        public virtual float TimeLeft => -1f;

        protected Highlight(MatchWorld world) { W = world; }

        public abstract void Begin();
        public abstract void Tick(float dt);

        public virtual void OnBallSaved(Vector3 at) { }
        public virtual void OnWoodwork() { }
        public virtual void OnGoalLine(Vector3 at, bool insideGoal) { }

        protected void Finish(HighlightResult result, string key, bool ourGoal = false, bool theirGoal = false)
        {
            if (Done) return;
            Done = true;
            Outcome = new HighlightOutcome { Result = result, Key = key, OurGoal = ourGoal, TheirGoal = theirGoal };
        }
    }

    /// <summary>En spillerfigur, der løber mod et punkt på banen.</summary>
    public class Runner
    {
        public readonly Transform T;
        public Vector3 Target;
        public float Speed;
        public Vector3 Velocity { get; private set; }
        public Vector3 Facing = Vector3.forward;

        // Rigtige spillerfigurer står med fødderne i y = 0 og får løbebevægelser. Gamle kapsler står i y = 0,9.
        readonly PlayerFigure figure;
        readonly float baseY;
        float runPhase;

        public Runner(Transform t)
        {
            T = t;
            figure = t.GetComponent<PlayerFigure>();
            baseY = figure != null ? 0f : 0.9f;
        }

        public Vector3 Pos
        {
            get { var p = T.position; return new Vector3(p.x, 0f, p.z); }
            set { T.position = new Vector3(value.x, baseY, value.z); }
        }

        public void Place(Vector3 p)
        {
            Pos = p;
            Target = new Vector3(p.x, 0f, p.z);
            Velocity = Vector3.zero;
            T.gameObject.SetActive(true);
        }

        public void Step(float dt)
        {
            Vector3 d = Target - Pos;
            d.y = 0f;
            float dist = d.magnitude;
            if (dist < 0.05f || dt <= 0f) { Velocity = Vector3.zero; Animate(0f, dt); return; }
            Vector3 dir = d / dist;
            float s = Mathf.Min(Speed * dt, dist);
            Pos += dir * s;
            Velocity = dir * (s / dt);
            Facing = dir;
            T.rotation = Quaternion.LookRotation(dir);
            Animate(Velocity.magnitude, dt);
        }

        /// <summary>Simpelt løb: benene og armene svinger i takt med farten, og kroppen hopper lidt.</summary>
        void Animate(float speed, float dt)
        {
            if (figure == null || figure.Hips == null) return;
            if (speed < 0.2f) { figure.ResetPose(); runPhase = 0f; return; }
            float k = Mathf.Clamp01(speed / 6f);
            runPhase += dt * (5f + speed * 1.3f);
            float swing = Mathf.Sin(runPhase) * 42f * k;
            figure.SetLegs(swing, -swing);
            figure.SetArms(-swing * 0.9f, 10f, swing * 0.9f, 10f);
            figure.SetBody(new Vector3(0f, Mathf.Abs(Mathf.Sin(runPhase)) * 0.06f * k, 0f), new Vector3(12f * k, 0f, 0f));
        }
    }
}
