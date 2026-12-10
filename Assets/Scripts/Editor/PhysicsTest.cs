using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Hopka
{
    /* Test fizyki bez trybu Play (batchmode): ręcznie liczymy kroki Physics2D i wołamy sterowanie.
       Wynik: Builds/test/physics.txt + zrzuty ekranu. Uruchomienie:
       Unity -batchmode -quit -projectPath ... -executeMethod Hopka.PhysicsTest.Run */
    static class PhysicsTest
    {
        const string Dir = "Builds/test";
        static StringBuilder log;

        [MenuItem("Hopka/Test fizyki")]
        public static void Run()
        {
            Directory.CreateDirectory(Dir);
            log = new StringBuilder();
            GameBoot.SetupPhysics();
            Physics2D.simulationMode = SimulationMode2D.Script;
            var track = Track.Create();

            // 1. postój: czy motor stoi stabilnie i nie "wybucha"
            Scenario(track, "postoj", 3, (_, _) => { });
            // 2. sam gaz przez 30 s
            Scenario(track, "gaz", 30, (_, _) => Controls.Gas = true, shots: new[] { 1f, 6f, 12f });
            // 3. gaz + pochylanie do tyłu w powietrzu (salta)
            Scenario(track, "salto", 40, (b, tr) =>
            {
                Controls.Gas = true;
                float ang = Mathf.DeltaAngle(0, b.Frame.rotation);
                if (!tr.Grounded && tr.AirTime > 0.1f && tr.Spin < 270) Controls.Lean = 1;   // kręć do tyłu
                else Controls.Lean = ang > 12 ? -1 : ang < -12 ? 1 : 0;                       // potem wyrównaj
            });
            // 4. gaz z przerwami, pochylenie do przodu przy lądowaniu (rozsądna jazda)
            Scenario(track, "rozsadnie", 40, (b, tr) =>
            {
                Controls.Gas = true;
                float ang = Mathf.DeltaAngle(0, b.Frame.rotation);
                Controls.Lean = ang > 12 ? -1 : ang < -12 ? 1 : 0;   // trzymaj poziom
            });

            Physics2D.simulationMode = SimulationMode2D.FixedUpdate;
            File.WriteAllText(Path.Combine(Dir, "physics.txt"), log.ToString());
            Debug.Log("[Hopka] Test fizyki:\n" + log);
        }

        static void Scenario(Track track, string name, float seconds, System.Action<Bike, BikeTricks> input, float[] shots = null)
        {
            var bike = Bike.Create(new Vector2(2, track.HeightAt(2) + 1));
            var drive = bike.GetComponent<BikeDrive>();
            var tricks = bike.GetComponent<BikeTricks>();
            string crash = "brak";
            tricks.Crashed += () => crash = $"po {t:0.0} s na {bike.Frame.position.x:0.0} m";
            float maxV = 0, maxAir = 0, minA = 0, maxA = 0, maxStretch = 0, minTravel = 9, maxTravel = -9;
            int shot = 0;
            float dt = Time.fixedDeltaTime;
            for (t = 0; t < seconds; t += dt)
            {
                Controls.Clear();
                input(bike, tricks);
                drive.Tick();
                Physics2D.Simulate(dt);
                tricks.Tick();
                maxV = Mathf.Max(maxV, bike.Frame.linearVelocity.magnitude);
                maxAir = Mathf.Max(maxAir, tricks.AirTime);
                float a = Mathf.DeltaAngle(0, bike.Frame.rotation);
                minA = Mathf.Min(minA, a); maxA = Mathf.Max(maxA, a);
                maxStretch = Mathf.Max(maxStretch, Stretch(bike, bike.Back), Stretch(bike, bike.Front));
                minTravel = Mathf.Min(minTravel, bike.Back.Travel, bike.Front.Travel);
                maxTravel = Mathf.Max(maxTravel, bike.Back.Travel, bike.Front.Travel);
                if (shots != null && shot < shots.Length && t >= shots[shot]) Shot(bike, $"{name}_{shot++}");
                if (tricks.IsCrashed && t > 0.5f && crash != "brak") break;
            }
            log.AppendLine($"[{name}] {seconds} s: dystans {bike.Frame.position.x - 2:0.0} m, max prędkość {maxV:0.0} m/s ({maxV * 3.6f:0} km/h), " +
                           $"najdłuższy lot {maxAir:0.00} s, salta {tricks.Flips}, kąt ramy {minA:0}..{maxA:0} st., " +
                           $"ugięcie {minTravel:0.00}..{maxTravel:0.00} m, zejście z osi {maxStretch:0.000} m, wypadek: {crash}");
            Util.Kill(bike.gameObject);
            Controls.Clear();
        }

        static float t;

        /* jak daleko koło zeszło z osi zawieszenia w bok (powinno być ~0) */
        static float Stretch(Bike b, Suspension s)
        {
            var j = s.Joint;
            Vector2 local = b.Frame.transform.InverseTransformPoint(s.Wheel.position);
            var axis = BikeParams.Dir(j.suspension.angle);
            var d = local - j.anchor;
            return Mathf.Abs(d.x * axis.y - d.y * axis.x);
        }

        static void Shot(Bike bike, string name)
        {
            bike.GetComponent<BikeLook>().Build();
            var cam = Object.FindAnyObjectByType<FollowCam>() ?? FollowCam.Create();
            if (!Object.FindAnyObjectByType<Light>())
            {
                var l = new GameObject("Sun").AddComponent<Light>();
                l.type = LightType.Directional; l.transform.rotation = Quaternion.Euler(40, -30, 0);
                RenderSettings.ambientLight = new Color(0.55f, 0.6f, 0.68f);
            }
            cam.Target = bike.Frame;
            cam.Snap();
            var c = cam.GetComponent<Camera>();
            var rt = new RenderTexture(1280, 720, 24) { antiAliasing = 4 };
            c.targetTexture = rt; c.Render(); c.targetTexture = null;
            RenderTexture.active = rt;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
            RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(Dir, name + ".png"), tex.EncodeToPNG());
            Util.Kill(tex); rt.Release(); Util.Kill(rt);
        }
    }
}
