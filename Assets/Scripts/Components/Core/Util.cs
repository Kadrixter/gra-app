using UnityEngine;

namespace Hopka
{
    static class Util
    {
        /* usuwanie obiektu działające i w grze, i w edytorze (testy bez trybu Play) */
        public static void Kill(Object o)
        {
            if (!o) return;
            if (Application.isPlaying) Object.Destroy(o); else Object.DestroyImmediate(o);
        }
    }
}
