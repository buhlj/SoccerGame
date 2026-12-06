using UnityEngine;

namespace SoccerGame.Gameplay
{
    /// <summary>
    /// En simpel keeper. "Hænderne" bevæger sig mod et mål-punkt på keeperens linje,
    /// og kroppen lægger sig ned, når den dykker. Redning = bolden er inden for rækkevidde af hænderne.
    /// </summary>
    public class Keeper : MonoBehaviour
    {
        static readonly Vector2 Home = new Vector2(0f, 1.0f);

        public float Speed = 6f;
        public float Reach = 0.7f;

        Vector2 hands;
        Vector2 target;
        float delay;
        Transform body;

        public Vector2 Hands => hands;

        public void Init(Transform bodyTransform)
        {
            body = bodyTransform;
            ResetPose();
        }

        public void ResetPose()
        {
            hands = target = Home;
            delay = 0f;
            UpdateVisual();
        }

        /// <summary>Bevæg mod et punkt (x, y) på keeperens linje efter en reaktionstid.</summary>
        public void MoveTo(Vector2 point, float reactionDelay)
        {
            target = new Vector2(
                Mathf.Clamp(point.x, -Pitch.GoalHalfWidth, Pitch.GoalHalfWidth),
                Mathf.Clamp(point.y, 0.25f, Pitch.GoalHeight));
            delay = reactionDelay;
        }

        public bool CanReach(Vector3 ballPosition)
        {
            return Vector2.Distance(new Vector2(ballPosition.x, ballPosition.y), hands) <= Reach + BallFlight.Radius;
        }

        void Update()
        {
            if (delay > 0f) { delay -= Time.deltaTime; return; }
            hands = Vector2.MoveTowards(hands, target, Speed * Time.deltaTime);
            UpdateVisual();
        }

        void UpdateVisual()
        {
            if (body == null) return;
            float offset = hands.x - Home.x;
            float diveAmount = Mathf.Clamp01((Mathf.Abs(offset) - 0.3f) / 1.5f);
            float angle = -Mathf.Sign(offset) * diveAmount * 80f;
            float bodyY = Mathf.Lerp(0.95f, Mathf.Clamp(hands.y, 0.35f, 1.6f), diveAmount);
            if (hands.y > 1.6f) bodyY = Mathf.Lerp(0.95f, hands.y - 0.5f, 1f - diveAmount * 0.5f);
            body.position = new Vector3(hands.x - Mathf.Sign(offset) * diveAmount * 0.3f, bodyY, Pitch.KeeperZ);
            body.rotation = Quaternion.Euler(0f, 0f, angle);
        }
    }
}
