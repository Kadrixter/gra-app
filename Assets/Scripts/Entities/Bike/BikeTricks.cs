using System;
using UnityEngine;

namespace Hopka
{
    /* Wypadek (kierowca dotknął ziemi) i liczenie salt w powietrzu. */
    [RequireComponent(typeof(Bike))]
    sealed class BikeTricks : MonoBehaviour
    {
        public event Action Crashed;
        public event Action<string> Trick;     // tekst do pokazania na ekranie
        public bool IsCrashed { get; private set; }
        public int Flips { get; private set; }
        public float AirTime { get; private set; }
        public float Spin => spin;   // obrót w bieżącym locie [st.], + do tyłu

        Bike bike;
        float spin;          // obrót zebrany w powietrzu [st.]
        float lastAngle;
        int flipsThisJump;
        bool started;


        public void Crash()
        {
            if (IsCrashed) return;
            IsCrashed = true;
            GetComponent<BikeDrive>().Enabled = false;
            Crashed?.Invoke();
        }

        public bool Grounded
        {
            get { if (!bike) bike = GetComponent<Bike>(); return bike.WheelBackCol.IsTouchingLayers() || bike.WheelFrontCol.IsTouchingLayers(); }
        }

        void FixedUpdate() => Tick();

        public void Tick()
        {
            if (!bike) bike = GetComponent<Bike>();
            if (!started) { started = true; lastAngle = bike.Frame.rotation; }
            // kierowca ignoruje części motoru, więc dotyka tylko terenu = wypadek
            if (!IsCrashed && bike.DriverCol.IsTouchingLayers()) Crash();
            float a = bike.Frame.rotation;
            float d = Mathf.DeltaAngle(lastAngle, a);
            lastAngle = a;
            if (IsCrashed) return;

            if (Grounded)
            {
                if (AirTime > 0.6f && flipsThisJump == 0) Trick?.Invoke($"Lot {AirTime:0.0} s");
                spin = 0; AirTime = 0; flipsThisJump = 0;
                return;
            }
            AirTime += Time.fixedDeltaTime;
            spin += d;
            while (Mathf.Abs(spin) >= 340f)   // trochę luzu, jak w grach tego typu
            {
                bool back = spin > 0;
                spin -= Mathf.Sign(spin) * 360f;
                Flips++; flipsThisJump++;
                string kind = back ? "Salto do tyłu" : "Salto do przodu";
                Trick?.Invoke(flipsThisJump > 1 ? $"{kind} x{flipsThisJump}" : kind);
            }
        }
    }
}
