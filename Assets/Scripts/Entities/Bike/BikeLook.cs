using UnityEngine;
using P = Hopka.BikeParams;

namespace Hopka
{
    /* Tymczasowy model 3D z prostych brył (do testów fizyki). Docelowy model: najpierw blueprint.
       Bryły są dziećmi ciał fizyki, więc same za nimi chodzą. */
    [RequireComponent(typeof(Bike))]
    sealed class BikeLook : MonoBehaviour
    {
        static readonly Color Red = new(0.86f, 0.22f, 0.2f), Dark = new(0.12f, 0.12f, 0.14f),
            Metal = new(0.6f, 0.62f, 0.66f), Suit = new(0.16f, 0.3f, 0.62f), Helmet = new(0.95f, 0.95f, 0.95f),
            Visor = new(0.1f, 0.12f, 0.16f);

        void Start() => Build();

        bool built;

        public void Build()
        {
            if (built) return;
            built = true;
            var b = GetComponent<Bike>();
            var f = b.Frame.transform;

            // rama: zbiornik + siedzenie + osłona silnika
            Part(f, PrimitiveType.Cube, Red, new Vector3(0.1f, 0.06f, 0), new Vector3(P.M(P.BodyW) * 0.75f, P.M(P.BodyH), 0.34f));
            Part(f, PrimitiveType.Cube, Dark, new Vector3(-0.42f, 0.2f, 0), new Vector3(0.7f, 0.1f, 0.3f));
            Part(f, PrimitiveType.Cube, Metal, new Vector3(0.05f, -0.2f, 0), new Vector3(0.5f, 0.3f, 0.26f));
            // błotnik przedni i tylny
            Part(f, PrimitiveType.Cube, Red, new Vector3(0.95f, -0.02f, 0), new Vector3(0.5f, 0.05f, 0.18f), -12);
            Part(f, PrimitiveType.Cube, Red, new Vector3(-0.95f, 0.16f, 0), new Vector3(0.55f, 0.05f, 0.18f), 14);

            // widelec przedni po osi zawieszenia, wahacz tylny
            Strut(f, P.WheelRest(P.WheelFrontDx, P.AxisFrontDown), P.AxisFrontDown + 180, 0.9f, Metal);
            Strut(f, P.WheelRest(P.WheelBackDx, P.AxisBackDown), 20, 0.75f, Metal);
            // kierownica
            Part(f, PrimitiveType.Cube, Dark, new Vector3(0.62f, 0.42f, 0), new Vector3(0.06f, 0.06f, 0.6f));

            // kierowca: tułów, noga, ręka, kask z szybką
            Part(f, PrimitiveType.Capsule, Suit, new Vector3(-0.1f, 0.62f, 0), new Vector3(0.36f, 0.34f, 0.36f), -25);
            Part(f, PrimitiveType.Capsule, Suit, new Vector3(0.0f, 0.22f, 0.2f), new Vector3(0.16f, 0.28f, 0.16f), -60);
            Part(f, PrimitiveType.Capsule, Suit, new Vector3(0.32f, 0.62f, 0.18f), new Vector3(0.12f, 0.26f, 0.12f), -70);
            Part(f, PrimitiveType.Sphere, Helmet, new Vector3(0.05f, 1.0f, 0), Vector3.one * 0.36f);
            Part(f, PrimitiveType.Cube, Visor, new Vector3(0.2f, 1.0f, 0), new Vector3(0.08f, 0.12f, 0.28f));

            Wheel(b.WheelBack.transform, P.M(P.WheelBackR));
            Wheel(b.WheelFront.transform, P.M(P.WheelFrontR));
        }

        static void Wheel(Transform t, float r)
        {
            // opona + felga + szprycha (żeby było widać obrót)
            Part(t, PrimitiveType.Cylinder, Dark, Vector3.zero, new Vector3(r * 2, 0.08f, r * 2), 0, 90);
            Part(t, PrimitiveType.Cylinder, Metal, new Vector3(0, 0, -0.01f), new Vector3(r * 1.3f, 0.1f, r * 1.3f), 0, 90);
            Part(t, PrimitiveType.Cube, Dark, new Vector3(0, 0, -0.06f), new Vector3(r * 1.25f, 0.05f, 0.02f));
        }

        static void Strut(Transform parent, Vector2 wheel, float angleDeg, float len, Color c)
        {
            var dir = new Vector2(Mathf.Cos(angleDeg * Mathf.Deg2Rad), Mathf.Sin(angleDeg * Mathf.Deg2Rad));
            var mid = wheel + dir * (len * 0.5f);
            Part(parent, PrimitiveType.Cube, c, new Vector3(mid.x, mid.y, 0.12f), new Vector3(len, 0.06f, 0.05f), angleDeg);
        }

        internal static Transform Part(Transform parent, PrimitiveType type, Color c, Vector3 pos, Vector3 scale, float rotZ = 0, float rotX = 0)
        {
            var go = GameObject.CreatePrimitive(type);
            Util.Kill(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(rotX, 0, rotZ);
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().material.color = c;
            return go.transform;
        }
    }
}
