using System.Collections.Generic;
using UnityEngine;

namespace Hopka
{
    /* Trasa: linia terenu (EdgeCollider2D) z małymi hopkami. Zawsze ta sama (stałe ziarno losowania).
       Wygląd buduje TrackMesh. */
    sealed class Track : MonoBehaviour
    {
        public const float Step = 0.2f;        // gęstość punktów [m]
        public const float Length = 380f;      // od startu do mety
        public float FinishX { get; private set; }
        public List<Vector2> Points { get; } = new();
        public EdgeCollider2D Ground { get; private set; }

        public static Track Create(int seed = 7)
        {
            var go = new GameObject("Track");
            var t = go.AddComponent<Track>();
            t.Generate(seed);
            t.Ground = go.AddComponent<EdgeCollider2D>();
            t.Ground.SetPoints(t.Points);
            t.Ground.sharedMaterial = new PhysicsMaterial2D("Ground") { friction = BikeParams.GroundFriction, bounciness = 0 };
            // ściany na końcach, żeby nie wypaść z mapy
            t.Wall(t.Points[0].x - 0.1f); t.Wall(t.Points[^1].x + 0.1f);
            TrackMesh.Build(t);
            return t;
        }

        void Wall(float x)
        {
            var e = gameObject.AddComponent<EdgeCollider2D>();
            e.SetPoints(new List<Vector2> { new(x, -5), new(x, 40) });
        }

        /* wysokość terenu: suma "elementów" (garby, skocznie) na płaskim podłożu */
        void Generate(int seed)
        {
            var rnd = new System.Random(seed);
            float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            var feats = new List<System.Func<float, float>>();
            float x = 14;                                       // płaski start
            while (x < Length)
            {
                int kind = rnd.Next(10);
                if (kind < 5)                                   // pojedyncza hopka (garb)
                {
                    float w = R(2.5f, 5f), h = R(0.25f, 0.7f), x0 = x;
                    feats.Add(px => Bump(px, x0, w, h));
                    x += w + R(1.5f, 5f);
                }
                else if (kind < 7)                              // seria 2-4 małych garbów jeden za drugim
                {
                    int n = rnd.Next(2, 5);
                    float w = R(1.8f, 2.6f), h = R(0.2f, 0.4f);
                    for (int i = 0; i < n; i++) { float x0 = x + i * w; feats.Add(px => Bump(px, x0, w, h)); }
                    x += n * w + R(2f, 5f);
                }
                else                                            // niska skocznia: najazd i uskok
                {
                    float up = R(2.5f, 3.5f), h = R(0.5f, 0.9f), x0 = x;
                    feats.Add(px => Kicker(px, x0, up, h));
                    x += up + R(6f, 9f);                         // miejsce na lądowanie
                }
            }
            FinishX = Length + 8;
            float end = FinishX + 25;
            for (float px = -6; px <= end; px += Step)
            {
                float y = 0;
                foreach (var f in feats) y += f(px);
                Points.Add(new Vector2(px, y));
            }
        }

        static float Bump(float x, float x0, float w, float h)
        {
            if (x < x0 || x > x0 + w) return 0;
            return h * 0.5f * (1 - Mathf.Cos((x - x0) / w * Mathf.PI * 2));
        }

        static float Kicker(float x, float x0, float up, float h)
        {
            if (x < x0 || x > x0 + up + 0.4f) return 0;
            if (x <= x0 + up) { float t = (x - x0) / up; return h * t * t; }   // wklęsły najazd
            return h * (1 - (x - x0 - up) / 0.4f);                               // stromy uskok
        }

        /* wysokość terenu w danym x (do ustawiania motoru, mety itp.) */
        public float HeightAt(float x)
        {
            int i = Mathf.Clamp(Mathf.FloorToInt((x - Points[0].x) / Step), 0, Points.Count - 2);
            var a = Points[i]; var b = Points[i + 1];
            return Mathf.Lerp(a.y, b.y, Mathf.InverseLerp(a.x, b.x, x));
        }
    }
}
