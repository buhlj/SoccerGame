using SoccerGame.Core;
using SoccerGame.Gameplay;
using UnityEngine;

namespace SoccerGame.Match
{
    /// <summary>
    /// Målmand: en angriber er brudt igennem og løber mod dit mål med bolden.
    /// Tryk eller swipe der, hvor du tror, han skyder, så kaster du dig derhen (samme styring som straffe-redningerne).
    /// </summary>
    public class SaveHighlight : Highlight
    {
        enum Phase { RunUp, Shot }

        static readonly Vector3 CamPos = new Vector3(0f, 1.9f, Pitch.GoalZ + 4.6f);

        Runner attacker, chaser;
        Vector3 runStart, shotSpot;
        float runTime, time;
        Phase phase;

        ShotTuning S => W.ShotTuning;

        public SaveHighlight(MatchWorld world) : base(world) { }

        public override string HintKey => "hint_save";

        public override void Begin()
        {
            W.HideFigures();
            W.Keeper.ResetPose();
            W.Keeper.Speed = S.playerKeeperSpeed;
            W.Keeper.Reach = S.playerKeeperReach;

            // Hvor skyder han fra? Et sted i eller lige uden for feltet, ofte fra en vinkel.
            shotSpot = new Vector3(Random.Range(-9f, 9f), 0f, Random.Range(-5f, 2.5f));
            runStart = shotSpot + new Vector3(Random.Range(-4f, 4f), 0f, -Random.Range(10f, 14f));
            runTime = Random.Range(1.3f, 1.9f);

            attacker = new Runner(W.Opponents[0]);
            attacker.Place(runStart);
            // En af dine forsvarere halter bagefter.
            chaser = new Runner(W.Mates[1]) { Speed = 5.5f };
            chaser.Place(runStart + new Vector3(Random.value < 0.5f ? -2f : 2f, 0f, -3f));

            W.ResetBall(BallAt(runStart, (shotSpot - runStart).normalized));
            phase = Phase.RunUp;
            time = 0f;

            W.Cam.transform.position = CamPos;
            W.Cam.transform.LookAt(new Vector3(shotSpot.x * 0.5f, 0.9f, shotSpot.z));
        }

        public override void Tick(float dt)
        {
            if (Done) return;
            time += dt;
            HandleKeeperInput();

            chaser.Target = attacker.Pos;
            chaser.Step(dt);

            if (phase == Phase.RunUp)
            {
                float k = Mathf.Clamp01(time / runTime);
                Vector3 dir = (shotSpot - runStart).normalized;
                attacker.Pos = Vector3.Lerp(runStart, shotSpot, k);
                attacker.T.rotation = Quaternion.LookRotation(dir);
                W.Ball.transform.position = BallAt(attacker.Pos, dir);
                if (k >= 1f)
                {
                    phase = Phase.Shot;
                    time = 0f;
                    W.AiShot(W.Ball.transform.position, S.aiShotMinSpeed, S.aiShotMaxSpeed, S.aiShotMissChance);
                }
            }
            else if (time > 3f)
            {
                Finish(HighlightResult.Neutral, "result_shot_wide");
            }
        }

        void HandleKeeperInput()
        {
            // Både tryk og swipe virker: keeperen kaster sig mod det sted, fingeren er.
            if (!PointerInput.IsPressed(out Vector2 pos) || PointerInput.IsOverUI() || pos.y > Screen.height * 0.85f) return;
            if (SwipeShot.ScreenToGoalPlane(W.Cam, pos, Pitch.KeeperZ, out Vector3 p))
                W.Keeper.MoveTo(new Vector2(p.x, p.y), 0f);
        }

        static Vector3 BallAt(Vector3 ground, Vector3 dir) =>
            new Vector3(ground.x + dir.x * 0.55f, BallFlight.Radius, ground.z + dir.z * 0.55f);

        public override void OnBallSaved(Vector3 at)
        {
            if (phase == Phase.Shot) Finish(HighlightResult.Success, "result_you_saved");
        }

        public override void OnWoodwork()
        {
            if (phase == Phase.Shot) Finish(HighlightResult.Neutral, "result_post");
        }

        public override void OnGoalLine(Vector3 at, bool insideGoal)
        {
            if (phase != Phase.Shot) return;
            if (insideGoal) Finish(HighlightResult.Fail, "result_conceded", theirGoal: true);
            else Finish(HighlightResult.Neutral, "result_shot_wide");
        }
    }
}
