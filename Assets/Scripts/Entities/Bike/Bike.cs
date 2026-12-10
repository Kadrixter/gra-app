using UnityEngine;
using P = Hopka.BikeParams;

namespace Hopka
{
    /* Motor jako fizyka: rama (z kierowcą na sztywno) + 2 zawieszenia z kołami (Suspension).
       Wygląd jest osobno (BikeLook), sterowanie w BikeDrive, wypadki i salta w BikeTricks. */
    sealed class Bike : MonoBehaviour
    {
        public Rigidbody2D Frame;
        public Suspension Back, Front;
        public Collider2D DriverCol;

        public Rigidbody2D WheelBack => Back.Wheel;
        public Rigidbody2D WheelFront => Front.Wheel;
        public CircleCollider2D WheelBackCol => Back.Collider;
        public CircleCollider2D WheelFrontCol => Front.Collider;

        public static Bike Create(Vector2 pos)
        {
            var go = new GameObject("Bike");
            var b = go.AddComponent<Bike>();
            b.Build(pos);
            go.AddComponent<BikeDrive>();
            go.AddComponent<BikeTricks>();
            go.AddComponent<BikeLook>();
            return b;
        }

        void Build(Vector2 pos)
        {
            // rama + kierowca: jedno ciało, dwa kolidery
            Frame = Body("Frame", pos);
            var box = Frame.gameObject.AddComponent<BoxCollider2D>();
            box.size = new Vector2(P.M(P.BodyW), P.M(P.BodyH));
            box.density = P.Density(P.BodyDensity);
            var drv = Frame.gameObject.AddComponent<BoxCollider2D>();
            drv.size = new Vector2(P.M(P.DriverW), P.M(P.DriverH));
            drv.offset = new Vector2(P.M(P.DriverDx), P.M(P.DriverDy));
            drv.density = P.Density(P.DriverDensity);
            DriverCol = drv;

            Back = Suspension.Build(this, "WheelBack", pos, P.WheelBackDx, P.AxisBackDown, P.WheelBackR, P.WheelBackDensity, P.WheelBackFriction);
            Front = Suspension.Build(this, "WheelFront", pos, P.WheelFrontDx, P.AxisFrontDown, P.WheelFrontR, P.WheelFrontDensity, P.WheelFrontFriction);

            // części motoru nie zderzają się ze sobą
            var all = GetComponentsInChildren<Collider2D>();
            for (int i = 0; i < all.Length; i++)
                for (int j = i + 1; j < all.Length; j++) Physics2D.IgnoreCollision(all[i], all[j]);
            Back.AddBumpStop(this, all);
            Front.AddBumpStop(this, all);
        }

        internal Rigidbody2D Body(string name, Vector2 pos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.position = pos;
            var rb = go.AddComponent<Rigidbody2D>();
            rb.useAutoMass = true;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            return rb;
        }

        /* prędkość postępowa ramy [m/s] */
        public float Speed => Frame.linearVelocity.x;
    }
}
