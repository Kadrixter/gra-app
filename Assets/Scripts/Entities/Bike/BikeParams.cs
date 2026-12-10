using UnityEngine;

namespace Hopka
{
    /* Parametry motoru. Liczby wzięte z Moto X3M (BaseBike0, silnik Nape, jednostki: piksele),
       fizyka jest nasza (Unity Physics2D = Box2D), tu tylko przeliczamy jednostki:
       - 50 px = 1 m
       - masa Nape = pole [px^2] * gęstość / 1000 [kg]  ->  gęstość kolidera Unity = gęstość * 2.5
       - moment [kg*px^2/s^2] -> [N*m] = * (1/50)^2
       Szczegóły: notatka Obsidian "Unity — wyciąganie fizyki z buildu (Moto X3M)". */
    static class BikeParams
    {
        public const float Px = 1f / 50f;
        public static float M(float px) => px * Px;
        public static float Density(float napeDensity) => napeDensity / 1000f / (Px * Px);
        public static float Torque(float napeTorque) => napeTorque * Px * Px;

        // świat (grawitacji nie ma w danych, tylko w kodzie gry - dobrana na wyczucie, do strojenia)
        public const float GravityPx = 900f;
        public const float FixedStep = 1f / 120f;  // X3M liczy co 1/30 s, my gęściej (stabilniejsze jointy)

        // napęd (bikeDynamics)
        public const float MaxSpeedPx = 700f;      // prędkość obwodowa koła przy pełnym gazie [px/s]
        public const float TorquePx = 400000f;     // moment silnika
        public const float MaxTorquePx = 600000f;  // moment hamulca
        public const float FlipTorquePx = 200000f; // moment obrotu (pochylanie)
        public const float MaxFlipSpeed = 0.2f;    // [rad na krok 1/30 s] -> 6 rad/s

        // rama i kierowca (bodiesParams)
        public const float BodyW = 96, BodyH = 24, BodyDensity = 1;
        public const float DriverW = 32, DriverH = 32, DriverDensity = 1;
        public const float DriverDx = -3, DriverDy = 28;  // środek kierowcy względem środka ramy [px, y w górę]

        // koła
        public const float WheelBackR = 19, WheelBackDensity = 1, WheelBackFriction = 6;
        public const float WheelFrontR = 19, WheelFrontDensity = 3, WheelFrontFriction = 5;
        public const float WheelBackDx = -34, WheelFrontDx = 45;   // punkt mocowania osi (x względem środka ramy)

        // zawieszenie jak w Nape: LineJoint (oś z limitem skoku) + DistanceJoint (sprężyna)
        public const float AxisY = 13, AxisLen = 14;                // mocowanie osi 13 px pod środkiem, skok 0..14 px
        public const float DamperY = 12, DamperLen = 12;            // sprężyna od 12 px pod środkiem, długość swobodna 12 px
        public const float AxisBackDown = -90, AxisFrontDown = -63; // kierunek osi w dół (tył pionowo, przód po widelcu)
        public const float DamperFreq = 5, DamperDamp = 0;

        public static Vector2 Dir(float deg) => new(Mathf.Cos(deg * Mathf.Deg2Rad), Mathf.Sin(deg * Mathf.Deg2Rad));
        /* punkt mocowania osi [m] */
        public static Vector2 Attach(float dx) => new(M(dx), -M(AxisY));
        /* położenie koła w spoczynku (na długości sprężyny) [m] */
        public static Vector2 WheelRest(float dx, float down) => Attach(dx) + Dir(down) * M(DamperLen);

        public const float GroundFriction = 1;
    }
}
