using UnityEngine;
using P = Hopka.BikeParams;

namespace Hopka
{
    /* Gaz, hamulec i pochylanie. Silnik i hamulec to motor tylnego WheelJoint2D
       (reakcja na ramę daje naturalne wheelie), pochylanie to moment na ramie z limitem prędkości obrotu. */
    [RequireComponent(typeof(Bike))]
    sealed class BikeDrive : MonoBehaviour
    {
        public bool Enabled = true;

        Bike bike;
        float wheelMaxDeg, torque, brakeTorque, flipTorque, maxFlip;

        void Init()
        {
            bike = GetComponent<Bike>();
            wheelMaxDeg = P.MaxSpeedPx / P.WheelBackR * Mathf.Rad2Deg;   // prędkość kątowa koła przy maxSpeed
            torque = P.Torque(P.TorquePx);
            brakeTorque = P.Torque(P.MaxTorquePx);
            flipTorque = P.Torque(P.FlipTorquePx);
            maxFlip = P.MaxFlipSpeed * 30f;                               // rad/krok przy 30 Hz -> rad/s
        }

        void FixedUpdate() => Tick();

        /* jeden krok fizyki (publiczne, żeby test w edytorze mógł wołać bez trybu Play) */
        public void Tick()
        {
            if (!bike) Init();
            bool gas = Enabled && Controls.Gas, brake = Enabled && Controls.Brake;
            float lean = Enabled ? Controls.Lean : 0;   // +1 do tyłu (przód w górę), -1 do przodu

            var j = bike.Back.Joint;
            if (gas)
            {
                // koło do przodu = obrót zgodnie z ruchem wskazówek = ujemny kąt
                j.motor = new JointMotor2D { motorSpeed = -wheelMaxDeg, maxMotorTorque = torque };
                j.useMotor = true;
            }
            else if (brake)
            {
                // hamulec; na postoju wsteczny
                bool reverse = bike.Speed < 0.3f;
                j.motor = reverse
                    ? new JointMotor2D { motorSpeed = wheelMaxDeg * 0.3f, maxMotorTorque = torque * 0.5f }
                    : new JointMotor2D { motorSpeed = 0, maxMotorTorque = brakeTorque };
                j.useMotor = true;
            }
            else j.useMotor = false;

            if (lean != 0)
            {
                float w = bike.Frame.angularVelocity * Mathf.Deg2Rad;
                // dokręcamy tylko, dopóki nie przekroczymy limitu obrotu w tę stronę
                if (lean * w < maxFlip) bike.Frame.AddTorque(lean * flipTorque);
            }
        }
    }
}
