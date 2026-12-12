using System.Collections.Generic;
using SoccerGame.Core;
using SoccerGame.Gameplay;
using SoccerGame.Visuals;
using UnityEngine;

namespace SoccerGame.Match
{
    /// <summary>
    /// Et angreb i åbent spil. Du styrer kun din egen spiller:
    /// - Tryk på banen: løb derhen (med bolden, hvis du har den).
    /// - Swipe mod en medspiller: aflever til ham. Han spiller den tilbage, eller skyder selv, hvis han er fri i feltet.
    /// - Swipe mod målet: skyd (samme swipe-skud som straffesparkene: hastighed = kraft, bue = skru).
    /// - Swipe ud i et tomt område: stikning, som den nærmeste medspiller løber efter.
    /// Forsvarerne presser og tager bolden, hvis de når helt hen til den, så man skal træffe valget i tide.
    /// </summary>
    public class AttackHighlight : Highlight
    {
        enum Phase { Play, Shot }

        static readonly Vector3 GoalCenter = new Vector3(0f, 0f, Pitch.GoalZ);
        const float PenaltyAreaDepth = 16.5f;
        const float PenaltyAreaHalfWidth = 20.16f;
        const float OurPickupRange = 1.0f;
        const float TackleGrace = 0.5f;

        readonly bool buildUp;
        readonly Gesture gesture = new Gesture();

        Runner me;
        readonly List<Runner> mates = new List<Runner>();
        readonly List<Runner> defenders = new List<Runner>();
        readonly List<Vector3> mateRunSpots = new List<Vector3>();

        Runner owner;          // hvem har bolden (null = den ruller frit)
        Runner lastKicker;     // den, der lige har spillet bolden, kan ikke tage den igen med det samme
        Runner passReceiver;   // den medspiller, en aflevering er spillet til
        Vector3 passTarget;
        float kickerGrace, ownerSince, mateHoldTimer, time;
        Vector3 ballPos, ballVel;
        Phase phase;
        bool assistShot;
        Vector3 camPos, camLook;

        AttackTuning T => W.AttackTuning;
        ShotTuning S => W.ShotTuning;

        /// <param name="buildUp">Sand for midtbane: man starter længere tilbage og skal spille sig frem.</param>
        public AttackHighlight(MatchWorld world, bool buildUp) : base(world) { this.buildUp = buildUp; }

        public override string HintKey => buildUp ? "hint_buildup" : "hint_attack";
        public override float TimeLeft => phase == Phase.Play ? Mathf.Max(0f, T.timeLimit - time) : -1f;

        // ---------- Opstilling ----------

        public override void Begin()
        {
            W.HideFigures();
            W.Keeper.ResetPose();
            W.Keeper.Speed = S.aiKeeperSpeed;
            W.Keeper.Reach = S.aiKeeperReach;

            mates.Clear();
            defenders.Clear();
            mateRunSpots.Clear();
            me = new Runner(W.Mates[0]);

            if (buildUp)
            {
                me.Place(Jitter(new Vector3(0f, 0f, -34f)));
                AddMate(new Vector3(-14f, 0f, -18f), new Vector3(-11f, 0f, 0f));
                AddMate(new Vector3(13f, 0f, -16f), new Vector3(10f, 0f, -1f));
                AddMate(new Vector3(1f, 0f, -12f), new Vector3(1f, 0f, -3f));
                AddDefender(new Vector3(-2f, 0f, -27f));
                AddDefender(new Vector3(-11f, 0f, -13f));
                AddDefender(new Vector3(11f, 0f, -11f));
                AddDefender(new Vector3(0f, 0f, -6f));
            }
            else
            {
                me.Place(Jitter(new Vector3(-6f, 0f, -13f)));
                AddMate(new Vector3(9f, 0f, -9f), new Vector3(7f, 0f, 1f));
                AddMate(new Vector3(1f, 0f, -22f), new Vector3(-1f, 0f, -6f));
                AddDefender(new Vector3(-3f, 0f, -7f));
                AddDefender(new Vector3(7f, 0f, -5f));
                AddDefender(new Vector3(0f, 0f, -1f));
            }

            me.Speed = T.dribbleSpeed;
            me.Facing = (GoalCenter - me.Pos).normalized;
            W.MeMarker.gameObject.SetActive(true);

            owner = me;
            lastKicker = null;
            passReceiver = null;
            ownerSince = 0f;
            time = 0f;
            phase = Phase.Play;
            assistShot = false;
            gesture.Cancel();
            ballVel = Vector3.zero;
            W.ResetBall(BallAtFeet(me));
            ballPos = Flat(W.Ball.transform.position);

            camPos = me.Pos + new Vector3(0f, 9f, -11f);
            camLook = Vector3.Lerp(me.Pos, GoalCenter, 0.3f);
            UpdateCamera(1f);
        }

        void AddMate(Vector3 start, Vector3 runSpot)
        {
            var r = new Runner(W.Mates[mates.Count + 1]) { Speed = T.mateSpeed };
            r.Place(Jitter(start));
            mates.Add(r);
            mateRunSpots.Add(Jitter(runSpot));
        }

        void AddDefender(Vector3 start)
        {
            var r = new Runner(W.Opponents[defenders.Count]) { Speed = T.markerSpeed };
            r.Place(Jitter(start));
            defenders.Add(r);
        }

        static Vector3 Jitter(Vector3 p) => p + new Vector3(Random.Range(-1.5f, 1.5f), 0f, Random.Range(-1.5f, 1.5f));
        static Vector3 Flat(Vector3 p) => new Vector3(p.x, 0f, p.z);

        // ---------- Hver frame ----------

        public override void Tick(float dt)
        {
            if (Done) return;
            time += dt;
            kickerGrace -= dt;

            if (phase == Phase.Play)
            {
                HandleInput();
                UpdateMates(dt);
                UpdateDefenders();
                if (owner == me) me.Speed = T.dribbleSpeed; else me.Speed = T.runSpeed;

                me.Step(dt);
                foreach (var m in mates) m.Step(dt);
                foreach (var d in defenders) d.Step(dt);

                UpdateBall(dt);
                CheckTackle();

                if (!Done && phase == Phase.Play && time > T.timeLimit) Finish(HighlightResult.Fail, "result_time");
            }
            else
            {
                // Mens skuddet er i luften, løber spillerne lidt videre mod deres mål.
                foreach (var m in mates) m.Step(dt);
                foreach (var d in defenders) d.Step(dt);
                if (time > 4f) Finish(HighlightResult.Fail, "result_miss");
            }

            W.MeMarker.position = me.Pos + Vector3.up * 0.02f;
            UpdateCamera(dt);
        }

        void HandleInput()
        {
            var kind = gesture.Update();
            ShowAimWhileDragging();

            if (kind == Gesture.Kind.Tap)
            {
                if (W.ScreenToGround(gesture.End, out Vector3 p)) me.Target = ClampToPitch(p);
            }
            else if (kind == Gesture.Kind.Swipe)
            {
                if (owner == me) Kick();
                else if (W.ScreenToGround(gesture.End, out Vector3 p)) me.Target = ClampToPitch(p); // uden bold: løb derhen
            }
        }

        void Kick()
        {
            Vector2 start = gesture.Start, end = gesture.End;
            float h = Screen.height;
            float speedNorm = (end - start).magnitude / h / Mathf.Max(gesture.Duration, 0.05f);
            float power01 = Mathf.InverseLerp(S.slowSwipe, S.fastSwipe, speedNorm);
            float passSpeed = Mathf.Lerp(T.minPassSpeed, T.maxPassSpeed, power01);

            // 1. Endte swipet på en medspiller? Så er det en aflevering til ham.
            Runner receiver = null;
            float best = T.passSnap * h;
            foreach (var m in mates)
            {
                Vector3 sp = W.Cam.WorldToScreenPoint(m.Pos + Vector3.up * 0.9f);
                if (sp.z < 0f) continue;
                float d = (new Vector2(sp.x, sp.y) - end).magnitude;
                if (d < best) { best = d; receiver = m; }
            }
            if (receiver != null)
            {
                float travel = Vector3.Distance(ballPos, receiver.Pos) / passSpeed;
                Vector3 lead = ClampToPitch(receiver.Pos + receiver.Velocity * travel);
                Pass(lead, passSpeed, me);
                passReceiver = receiver;
                passTarget = lead;
                return;
            }

            // 2. Mod målet og tæt nok på? Så er det et skud.
            if (IsShotSwipe(end) && SwipeShot.TryCompute(gesture.Path, gesture.Duration, W.Cam, Ball3(ballPos), S, out ShotParams shot))
            {
                Shoot(shot);
                return;
            }

            // 3. Ellers en stikning ud i rummet, hvor swipet endte.
            if (W.ScreenToGround(end, out Vector3 spot)) Pass(ClampToPitch(spot), passSpeed, me);
        }

        bool IsShotSwipe(Vector2 end)
        {
            if ((end.y - gesture.Start.y) / Screen.height < S.minSwipeUp) return false;
            if (Vector3.Distance(ballPos, GoalCenter) > T.maxShotDistance) return false;
            if (!SwipeShot.ScreenToGoalPlane(W.Cam, end, Pitch.GoalZ, out Vector3 p)) return false;
            // Peger swipet ned i græsset foran målet, er det en aflevering, ikke et skud.
            return p.y > -0.3f && Mathf.Abs(p.x) < 9f && p.y < 7f;
        }

        void ShowAimWhileDragging()
        {
            if (!gesture.IsDown || owner != me || gesture.Path.Count < 2 || !IsShotSwipe(gesture.End))
            {
                W.AimMarker.gameObject.SetActive(false);
                return;
            }
            if (SwipeShot.ScreenToGoalPlane(W.Cam, gesture.End, Pitch.GoalZ, out Vector3 p))
            {
                W.AimMarker.gameObject.SetActive(true);
                W.AimMarker.position = SwipeShot.ClampAim(p) + Vector3.back * 0.05f;
            }
        }

        void Pass(Vector3 target, float speed, Runner kicker)
        {
            Vector3 dir = Flat(target - ballPos);
            if (dir.sqrMagnitude < 0.01f) return;
            // Dine egne afleveringer rammer lidt skævt. Hvor meget afhænger af din afleveringsevne.
            if (kicker == me) dir = Quaternion.Euler(0f, Random.Range(-T.passErrorDegrees, T.passErrorDegrees), 0f) * dir;
            // Hård nok til at nå frem, selvom den bremser på vejen.
            float needed = Mathf.Sqrt(2f * T.rollFriction * dir.magnitude) + 1f;
            ballVel = dir.normalized * Mathf.Max(speed, Mathf.Min(needed, T.maxPassSpeed));
            owner = null;
            passReceiver = null;
            lastKicker = kicker;
            kickerGrace = 0.35f;
        }

        void Shoot(ShotParams shot)
        {
            phase = Phase.Shot;
            owner = null;
            W.AimMarker.gameObject.SetActive(false);
            W.ResetBall(Ball3(ballPos));
            W.LaunchBall(shot.Velocity, shot.SideAcceleration);
            KeeperReacts(shot.Velocity);
            time = 0f;
        }

        void KeeperReacts(Vector3 velocity)
        {
            // Keeperen gætter ud fra et lige skud, så skru kan snyde ham. Fra lang afstand har han mere tid.
            Vector2 guess = SwipeShot.PredictStraight(W.Ball.transform.position, velocity, Pitch.KeeperZ);
            W.Keeper.MoveTo(guess, S.aiKeeperReaction);
        }

        // ---------- Medspillere ----------

        void UpdateMates(float dt)
        {
            Runner chaser = owner == null ? Nearest(mates, ballPos) : null;

            for (int i = 0; i < mates.Count; i++)
            {
                var m = mates[i];
                if (m == owner) continue;
                if (owner == null && m == passReceiver) { m.Target = passTarget; continue; }
                if (m == chaser) { m.Target = ballPos + ballVel * 0.25f; continue; }
                // Uden bold løber de frem mod hver deres plads i og omkring feltet.
                m.Target = mateRunSpots[i];
            }

            if (owner == null || owner == me) { mateHoldTimer = 0f; return; }

            // En medspiller har bolden: han stopper op, og spiller så videre.
            owner.Target = owner.Pos;
            mateHoldTimer += dt;
            float pressure = NearestDistance(defenders, owner.Pos);
            if (mateHoldTimer < T.mateHoldTime && pressure > 1.6f) return;

            bool inBox = ballPos.z > Pitch.GoalZ - PenaltyAreaDepth && Mathf.Abs(ballPos.x) < PenaltyAreaHalfWidth - 4f;
            if (T.matesShoot && inBox && pressure > 2f)
            {
                // Fri i feltet: han skyder selv, og du får en assist, hvis den går ind.
                phase = Phase.Shot;
                assistShot = true;
                Vector3 from = Ball3(ballPos);
                owner = null;
                W.ResetBall(from);
                W.AiShot(from, S.aiShotMinSpeed, S.aiShotMaxSpeed + 2f, 0.15f);
                KeeperReacts(W.Ball.Velocity);
                time = 0f;
                return;
            }

            // Ellers spiller han den tilbage foran dig, så du kan løbe på den.
            float speed = 15f;
            float travel = Vector3.Distance(ballPos, me.Pos) / speed;
            Pass(ClampToPitch(me.Pos + me.Velocity * travel * 1.2f), speed, owner);
        }

        // ---------- Modstandere ----------

        void UpdateDefenders()
        {
            // Én går ud mod bolden. De andre dækker hver sin af dine spillere og står mellem ham og målet.
            Runner presser = Nearest(defenders, ballPos);
            var markable = new List<Runner>();
            if (owner != me) markable.Add(me);
            foreach (var m in mates) if (m != owner) markable.Add(m);

            foreach (var d in defenders)
            {
                if (d == presser)
                {
                    d.Speed = T.presserSpeed;
                    d.Target = owner != null ? owner.Pos + owner.Velocity * 0.3f : ballPos + ballVel * 0.3f;
                    continue;
                }

                d.Speed = T.markerSpeed;
                Runner mark = Nearest(markable, d.Pos);
                if (mark != null)
                {
                    markable.Remove(mark);
                    d.Target = mark.Pos + (GoalCenter - mark.Pos).normalized * 1.6f;
                }
                else
                {
                    d.Target = Vector3.Lerp(ballPos, GoalCenter, 0.6f);
                }
            }
        }

        void CheckTackle()
        {
            if (Done || owner == null || time - ownerSince < TackleGrace) return;
            if (NearestDistance(defenders, owner.Pos) < T.tackleRange)
                Finish(HighlightResult.Fail, "result_tackled");
        }

        // ---------- Bolden ----------

        void UpdateBall(float dt)
        {
            if (Done || phase != Phase.Play) return;

            if (owner != null)
            {
                Vector3 prev = ballPos;
                ballPos = Flat(BallAtFeet(owner));
                SetBallVisual(ballPos, (ballPos - prev) / Mathf.Max(dt, 0.0001f), dt);
                return;
            }

            Vector3 from = ballPos;
            float speed = ballVel.magnitude;
            if (speed > 0f)
            {
                float newSpeed = Mathf.Max(0f, speed - T.rollFriction * dt);
                ballVel = ballVel / speed * newSpeed;
            }
            ballPos += ballVel * dt;
            SetBallVisual(ballPos, ballVel, dt);

            if (Mathf.Abs(ballPos.x) > FieldBuilder.HalfWidth || ballPos.z > Pitch.GoalZ || ballPos.z < FieldBuilder.FarLine)
            {
                Finish(HighlightResult.Fail, "result_out");
                return;
            }

            // Hvem når bolden først? Den nærmeste spiller ved boldens vej i denne frame.
            takeFrom = from;
            taker = null;
            takerIsDefender = false;
            takerDistance = float.MaxValue;
            Consider(me, OurPickupRange, false);
            foreach (var m in mates) Consider(m, OurPickupRange, false);
            foreach (var d in defenders) Consider(d, T.interceptRange, true);

            if (taker == null) return;
            if (takerIsDefender)
            {
                Finish(HighlightResult.Fail, ballVel.magnitude > 3f ? "result_intercepted" : "result_lost");
                return;
            }

            owner = taker;
            passReceiver = null;
            ownerSince = time;
            mateHoldTimer = 0f;
            ballVel = Vector3.zero;
            if (taker != me) taker.Target = taker.Pos;
            if (taker == me) me.Target = me.Pos + me.Facing * 0.5f;
        }

        Runner taker;
        bool takerIsDefender;
        float takerDistance;
        Vector3 takeFrom;

        void Consider(Runner r, float range, bool isDefender)
        {
            if (r == lastKicker && kickerGrace > 0f) return;
            float dist = DistanceToSegment(r.Pos, takeFrom, ballPos);
            if (dist < range && dist < takerDistance) { takerDistance = dist; taker = r; takerIsDefender = isDefender; }
        }

        void SetBallVisual(Vector3 groundPos, Vector3 velocity, float dt)
        {
            var t = W.Ball.transform;
            t.position = Ball3(groundPos);
            float v = velocity.magnitude;
            if (v > 0.05f)
                t.Rotate(Vector3.Cross(Vector3.up, velocity / v), v / BallFlight.Radius * Mathf.Rad2Deg * dt, Space.World);
        }

        static Vector3 BallAtFeet(Runner r) => Ball3(r.Pos + r.Facing * 0.55f);
        static Vector3 Ball3(Vector3 ground) => new Vector3(ground.x, BallFlight.Radius, ground.z);

        // ---------- Boldens hændelser fra BallFlight ----------

        public override void OnBallSaved(Vector3 at)
        {
            if (phase == Phase.Shot) Finish(HighlightResult.Fail, "result_saved");
        }

        public override void OnWoodwork()
        {
            if (phase == Phase.Shot) Finish(HighlightResult.Neutral, "result_post");
        }

        public override void OnGoalLine(Vector3 at, bool insideGoal)
        {
            if (phase != Phase.Shot) return;
            if (insideGoal) Finish(HighlightResult.Success, assistShot ? "result_assist" : "result_goal", ourGoal: true);
            else Finish(HighlightResult.Fail, "result_miss");
        }

        // ---------- Kamera ----------

        void UpdateCamera(float dt)
        {
            if (phase == Phase.Play)
            {
                // Bag og over spilleren med bolden, kigger frem mod målet.
                Vector3 focus = owner != null ? owner.Pos : ballPos;
                focus = Vector3.Lerp(focus, me.Pos, 0.35f);
                Vector3 wantPos = focus + new Vector3(0f, 9f, -11f);
                Vector3 wantLook = Vector3.Lerp(focus, GoalCenter, 0.3f) + Vector3.up;
                float k = 1f - Mathf.Exp(-3f * dt);
                camPos = Vector3.Lerp(camPos, wantPos, k);
                camLook = Vector3.Lerp(camLook, wantLook, k);
            }
            W.Cam.transform.position = camPos;
            W.Cam.transform.LookAt(camLook);
        }

        // ---------- Hjælpere ----------

        static Vector3 ClampToPitch(Vector3 p)
        {
            p.x = Mathf.Clamp(p.x, -FieldBuilder.HalfWidth + 1f, FieldBuilder.HalfWidth - 1f);
            p.z = Mathf.Clamp(p.z, FieldBuilder.FarLine + 1f, Pitch.GoalZ - 0.5f);
            p.y = 0f;
            return p;
        }

        static Runner Nearest(List<Runner> runners, Vector3 p)
        {
            Runner best = null;
            float bestD = float.MaxValue;
            foreach (var r in runners)
            {
                float d = (r.Pos - p).sqrMagnitude;
                if (d < bestD) { bestD = d; best = r; }
            }
            return best;
        }

        static float NearestDistance(List<Runner> runners, Vector3 p)
        {
            var r = Nearest(runners, p);
            return r == null ? float.MaxValue : Vector3.Distance(r.Pos, p);
        }

        static float DistanceToSegment(Vector3 p, Vector3 a, Vector3 b)
        {
            Vector3 ab = b - a;
            float len2 = ab.sqrMagnitude;
            float t = len2 < 1e-6f ? 0f : Mathf.Clamp01(Vector3.Dot(p - a, ab) / len2);
            return Vector3.Distance(p, a + ab * t);
        }
    }
}
