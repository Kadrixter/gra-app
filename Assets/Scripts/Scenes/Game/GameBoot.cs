using UnityEngine;

namespace Hopka
{
    /* Start gry: cała scena budowana z kodu (scena Game.unity jest pusta). */
    static class GameBoot
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            SetupPhysics();

            var light = new GameObject("Sun").AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.1f;
            light.shadows = LightShadows.Soft;
            light.transform.rotation = Quaternion.Euler(40, -30, 0);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.55f, 0.6f, 0.68f);

            var cam = FollowCam.Create();
            var track = Track.Create();
            var game = new GameObject("Game");
            var flow = game.AddComponent<GameFlow>();
            flow.Init(track, cam);
            game.AddComponent<Hud>().Flow = flow;
            UpdateService.Create();
        }

        public static void SetupPhysics()
        {
            Physics2D.gravity = new Vector2(0, -BikeParams.GravityPx * BikeParams.Px);
            Time.fixedDeltaTime = BikeParams.FixedStep;
            Physics2D.velocityIterations = 24;
            Physics2D.positionIterations = 12;
            Suspension.SetupLayers();
        }
    }
}
