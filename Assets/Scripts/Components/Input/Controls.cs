using UnityEngine;

namespace Hopka
{
    /* Stan sterowania: klawiatura (strzałki / WASD / spacja) + przyciski dotykowe (wielodotyk).
       Przyciski rysuje Hud, tu tylko sprawdzamy, czy jakiś palec jest w ich prostokącie. */
    static class Controls
    {
        public static bool Gas, Brake;
        public static float Lean;   // +1 do tyłu, -1 do przodu

        // prostokąty przycisków w pikselach ekranu (y od góry, jak w GUI) - ustawia Hud
        public static Rect GasRect, BrakeRect, BackRect, FwdRect;

        public static void Poll()
        {
            bool gas = Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.W);
            bool brake = Input.GetKey(KeyCode.DownArrow) || Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.Space);
            bool back = Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A);
            bool fwd = Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D);

            for (int i = 0; i < Input.touchCount; i++)
            {
                var t = Input.GetTouch(i);
                if (t.phase is TouchPhase.Ended or TouchPhase.Canceled) continue;
                var p = new Vector2(t.position.x, Screen.height - t.position.y);
                gas |= GasRect.Contains(p);
                brake |= BrakeRect.Contains(p);
                back |= BackRect.Contains(p);
                fwd |= FwdRect.Contains(p);
            }
            if (Input.touchCount == 0 && Input.GetMouseButton(0))   // myszka w edytorze
            {
                var p = new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y);
                gas |= GasRect.Contains(p); brake |= BrakeRect.Contains(p);
                back |= BackRect.Contains(p); fwd |= FwdRect.Contains(p);
            }
            Gas = gas; Brake = brake;
            Lean = (back ? 1 : 0) - (fwd ? 1 : 0);
        }

        public static void Clear() { Gas = Brake = false; Lean = 0; }
    }
}
