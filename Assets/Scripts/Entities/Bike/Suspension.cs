using UnityEngine;
using P = Hopka.BikeParams;

namespace Hopka
{
    /* Jedno zawieszenie, odpowiednik Nape (LineJoint z limitem + DistanceJoint-sprężyna + silnik):
       - WheelJoint2D: koło jeździ po osi, sprężyna 5 Hz bez tłumienia, silnik/hamulec
       - DistanceJoint2D (tylko max): koło nie zjedzie niżej niż koniec skoku
       - odbojnik: kółko na ramie nad osią, zderza się tylko z tym kołem = dobicie zawieszenia */
    sealed class Suspension
    {
        public const int WheelLayer = 9, StopLayer = 8;

        public Rigidbody2D Wheel;
        public CircleCollider2D Collider;
        public WheelJoint2D Joint;     // tu działa silnik i hamulec
        Vector2 attach, dir;
        Rigidbody2D frame;

        public static Suspension Build(Bike bike, string name, Vector2 pos, float dx, float down, float r, float density, float friction)
        {
            var s = new Suspension { frame = bike.Frame, attach = P.Attach(dx), dir = P.Dir(down) };
            var rest = P.WheelRest(dx, down);

            s.Wheel = bike.Body(name, pos + rest);
            s.Wheel.gameObject.layer = WheelLayer;
            s.Collider = s.Wheel.gameObject.AddComponent<CircleCollider2D>();
            s.Collider.radius = P.M(r);
            s.Collider.density = P.Density(density);
            s.Collider.sharedMaterial = new PhysicsMaterial2D(name) { friction = friction, bounciness = 0 };

            // oś + sprężyna: spoczynek (translacja 0) na długości swobodnej sprężyny
            var j = s.Joint = bike.Frame.gameObject.AddComponent<WheelJoint2D>();
            j.connectedBody = s.Wheel;
            j.autoConfigureConnectedAnchor = false;
            j.anchor = rest;
            j.connectedAnchor = Vector2.zero;
            j.suspension = new JointSuspension2D { angle = down + 180, frequency = P.DamperFreq, dampingRatio = P.DamperDamp };
            j.useMotor = false;
            j.enableCollision = true;   // inaczej koło nie zderzy się z odbojnikiem na ramie

            // koniec skoku w dół
            var lim = bike.Frame.gameObject.AddComponent<DistanceJoint2D>();
            lim.connectedBody = s.Wheel;
            lim.autoConfigureConnectedAnchor = false;
            lim.autoConfigureDistance = false;
            lim.anchor = s.attach;
            lim.connectedAnchor = Vector2.zero;
            lim.distance = P.M(P.AxisLen);
            lim.maxDistanceOnly = true;
            lim.enableCollision = true;
            return s;
        }

        /* odbojnik dobicia: dodawany po zignorowaniu kolizji między częściami motoru */
        public void AddBumpStop(Bike bike, Collider2D[] others)
        {
            const float rs = 0.05f;
            var go = new GameObject("BumpStop");
            go.layer = StopLayer;
            go.transform.SetParent(bike.Frame.transform, false);
            var c = go.AddComponent<CircleCollider2D>();
            c.radius = rs;
            // styk z kołem dokładnie wtedy, gdy środek koła dojdzie do punktu mocowania osi
            c.offset = attach - dir * (Collider.radius + rs);
            c.density = 0;
            c.sharedMaterial = new PhysicsMaterial2D("Stop") { friction = 0, bounciness = 0 };
            foreach (var o in others) if (o != Collider) Physics2D.IgnoreCollision(c, o);
        }

        /* ugięcie: 0 = koło najniżej (koniec skoku), AxisLen = dobite [m] */
        public float Travel => P.M(P.AxisLen) - Vector2.Dot(
            (Vector2)frame.transform.InverseTransformPoint(Wheel.position) - attach, dir);

        /* ustawienia warstw: odbojnik koliduje tylko z kołami */
        public static void SetupLayers()
        {
            for (int l = 0; l < 32; l++) Physics2D.IgnoreLayerCollision(StopLayer, l, l != WheelLayer);
        }
    }
}
