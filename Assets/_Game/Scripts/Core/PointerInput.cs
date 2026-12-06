using UnityEngine;
using UnityEngine.EventSystems;

namespace SoccerGame.Core
{
    /// <summary>
    /// Én finger eller mus. Virker både med det nye Input System og den gamle Input Manager,
    /// så projektet kører uanset hvilken der er slået til i Player Settings.
    /// </summary>
    public static class PointerInput
    {
        public static bool IsPressed(out Vector2 screenPosition)
        {
#if ENABLE_INPUT_SYSTEM
            var pointer = UnityEngine.InputSystem.Pointer.current;
            if (pointer == null) { screenPosition = Vector2.zero; return false; }
            screenPosition = pointer.position.ReadValue();
            return pointer.press.isPressed;
#else
            if (Input.touchCount > 0)
            {
                var t = Input.GetTouch(0);
                screenPosition = t.position;
                return t.phase != TouchPhase.Ended && t.phase != TouchPhase.Canceled;
            }
            screenPosition = Input.mousePosition;
            return Input.GetMouseButton(0);
#endif
        }

        /// <summary>Sand hvis fingeren/musen er over en knap eller andet UI.</summary>
        public static bool IsOverUI()
        {
            var es = EventSystem.current;
            if (es == null) return false;
#if !ENABLE_INPUT_SYSTEM
            if (Input.touchCount > 0) return es.IsPointerOverGameObject(Input.GetTouch(0).fingerId);
#endif
            return es.IsPointerOverGameObject();
        }
    }
}
