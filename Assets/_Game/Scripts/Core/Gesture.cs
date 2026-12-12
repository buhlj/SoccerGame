using System.Collections.Generic;
using UnityEngine;

namespace SoccerGame.Core
{
    /// <summary>
    /// Skelner mellem et tryk og et swipe. Kald Update én gang pr. frame.
    /// Når fingeren slippes, returneres Tap eller Swipe, og Path indeholder fingerens vej.
    /// </summary>
    public class Gesture
    {
        public enum Kind { None, Tap, Swipe }

        /// <summary>Hvor langt fingeren må flytte sig (i skærmhøjder), før det er et swipe.</summary>
        public float TapMaxMove = 0.04f;

        public readonly List<Vector2> Path = new List<Vector2>();
        public float Duration { get; private set; }
        public bool IsDown => down && !ignore;
        public Vector2 Start => Path.Count > 0 ? Path[0] : Vector2.zero;
        public Vector2 End => Path.Count > 0 ? Path[Path.Count - 1] : Vector2.zero;

        bool down, ignore;
        float startTime;

        public Kind Update()
        {
            bool pressed = PointerInput.IsPressed(out Vector2 pos);
            if (pressed)
            {
                if (!down)
                {
                    down = true;
                    // Tryk på knapper og den øverste kant tæller ikke som spil-input.
                    ignore = PointerInput.IsOverUI() || pos.y > Screen.height * 0.85f;
                    Path.Clear();
                    Path.Add(pos);
                    startTime = Time.unscaledTime;
                }
                else if ((pos - Path[Path.Count - 1]).sqrMagnitude > 4f)
                {
                    Path.Add(pos);
                }
                return Kind.None;
            }

            if (!down) return Kind.None;
            down = false;
            if (ignore) return Kind.None;

            Duration = Time.unscaledTime - startTime;
            return (End - Start).magnitude < Screen.height * TapMaxMove ? Kind.Tap : Kind.Swipe;
        }

        public void Cancel()
        {
            down = false;
            Path.Clear();
        }
    }
}
