using UnityEngine;

namespace Hopka
{
    /* Przebieg gry: menu -> jazda -> wypadek (sam restart) / meta. */
    sealed class GameFlow : MonoBehaviour
    {
        public enum Mode { Menu, Play, Crash, Finish }
        public Mode State { get; private set; } = Mode.Menu;
        public float RunTime { get; private set; }
        public float Distance => bike ? Mathf.Max(0, bike.Frame.position.x - startX) : 0;
        public float FinishDistance => track.FinishX - startX;
        public BikeTricks Tricks { get; private set; }
        public float BestTime { get; private set; }

        public string Message { get; private set; }
        public float MessageAt { get; private set; } = -10;

        Track track;
        Bike bike;
        FollowCam cam;
        float startX = 2, crashAt, checkX;
        const float CheckEvery = 60;

        public void Init(Track t, FollowCam c)
        {
            track = t; cam = c;
            BestTime = PlayerPrefs.GetFloat("best", 0);
            Spawn();
        }

        void Spawn(bool fromCheckpoint = false)
        {
            if (!fromCheckpoint) checkX = startX;
            if (bike) Util.Kill(bike.gameObject);
            var pos = new Vector2(checkX, track.HeightAt(checkX) + 1.0f);
            bike = Bike.Create(pos);
            Tricks = bike.GetComponent<BikeTricks>();
            Tricks.Crashed += () => { State = Mode.Crash; crashAt = Time.time; Say("Wypadek!"); };
            Tricks.Trick += Say;
            cam.Target = bike.Frame;
            cam.Snap();
            if (!fromCheckpoint) RunTime = 0;
        }

        public void Play()
        {
            if (State != Mode.Menu) Spawn();
            State = Mode.Play;
            RunTime = 0;
        }

        public void ToMenu() { Spawn(); State = Mode.Menu; }

        void Say(string s) { Message = s; MessageAt = Time.time; }

        void Update()
        {
            if (State == Mode.Play) Controls.Poll(); else Controls.Clear();
            if (State == Mode.Play)
            {
                RunTime += Time.deltaTime;
                float x = bike.Frame.position.x;
                if (x >= track.FinishX) Finish();
                else if (x >= checkX + CheckEvery) { checkX += CheckEvery; Say("Punkt kontrolny"); }
            }
            if (State == Mode.Crash && Time.time - crashAt > 1.4f) { Spawn(true); State = Mode.Play; }
        }

        void Finish()
        {
            State = Mode.Finish;
            bike.GetComponent<BikeDrive>().Enabled = false;
            if (BestTime <= 0 || RunTime < BestTime) { BestTime = RunTime; PlayerPrefs.SetFloat("best", BestTime); PlayerPrefs.Save(); }
            Say("Meta!");
        }
    }
}
