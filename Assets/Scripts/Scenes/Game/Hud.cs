using UnityEngine;

namespace Hopka
{
    /* Cały interfejs na IMGUI (proste i lekkie): menu, licznik, przyciski dotykowe, meta.
       Wszystko liczone w wirtualnych 720 px wysokości i skalowane do ekranu. */
    sealed class Hud : MonoBehaviour
    {
        public GameFlow Flow;
        static readonly Color Bg = new(0.06f, 0.07f, 0.09f, 0.82f), Accent = new(0.9f, 0.51f, 0.37f),
            Btn = new(1, 1, 1, 0.16f), BtnOn = new(1, 1, 1, 0.38f), Muted = new(0.75f, 0.77f, 0.8f);

        float s, W;           // skala i szerokość w wirtualnych px
        const float H = 720;
        GUIStyle big, mid, small, center;
        string checkMsg; float checkMsgAt = -10;

        void Styles()
        {
            if (big != null) return;
            big = new GUIStyle(GUI.skin.label) { fontSize = 64, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            mid = new GUIStyle(GUI.skin.label) { fontSize = 30, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            small = new GUIStyle(GUI.skin.label) { fontSize = 20, alignment = TextAnchor.MiddleLeft };
            center = new GUIStyle(small) { alignment = TextAnchor.MiddleCenter };
            big.normal.textColor = mid.normal.textColor = small.normal.textColor = center.normal.textColor = Color.white;
        }

        void OnGUI()
        {
            if (!Flow) return;
            Styles();
            var safe = Screen.safeArea;
            s = Screen.height / H;
            W = Screen.width / s;
            GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1));
            float l = safe.xMin / s + 16, r = safe.xMax / s - 16;

            switch (Flow.State)
            {
                case GameFlow.Mode.Menu: Menu(); break;
                case GameFlow.Mode.Play: case GameFlow.Mode.Crash: Play(l, r); break;
                case GameFlow.Mode.Finish: Finish(); break;
            }
            UpdateBar();
        }

        void Menu()
        {
            Box(new Rect(W / 2 - 300, 110, 600, 470), Bg);
            GUI.Label(new Rect(W / 2 - 300, 130, 600, 90), "Hopka", big);
            Text(new Rect(W / 2 - 280, 220, 560, 30), "Dojedź do mety, rób salta, nie ląduj na głowie :]", center, Muted);
            if (Button(new Rect(W / 2 - 150, 280, 300, 84), "Jazda", Accent)) Flow.Play();
            string best = Flow.BestTime > 0 ? Time(Flow.BestTime) : "-";
            Text(new Rect(W / 2 - 280, 380, 560, 30), "Rekord: " + best, center, Color.white);
            Text(new Rect(W / 2 - 280, 420, 560, 60),
                "Gaz / hamulec po prawej, pochylanie po lewej.\nKlawiatura: strzałki albo WASD.", center, Muted);
            string v = "wersja " + Application.version + "  ·  sprawdź aktualizacje";
            if (GUI.Button(new Rect(W / 2 - 220, 510, 440, 40), v, center))
                UpdateService.CheckNow(m => { checkMsg = m; checkMsgAt = UnityEngine.Time.time; });
            if (UnityEngine.Time.time - checkMsgAt < 3) Text(new Rect(W / 2 - 280, 545, 560, 30), checkMsg, center, Accent);
        }

        void Play(float l, float r)
        {
            Text(new Rect(l, 14, 400, 34), $"{Flow.Distance:0} / {Flow.FinishDistance:0} m", small, Color.white);
            Text(new Rect(l, 44, 400, 30), Time(Flow.RunTime) + (Flow.Tricks ? $"   salta: {Flow.Tricks.Flips}" : ""), small, Muted);
            if (Button(new Rect(r - 70, 12, 70, 56), "||", Btn)) Flow.ToMenu();

            float age = UnityEngine.Time.time - Flow.MessageAt;
            if (age < 1.6f && !string.IsNullOrEmpty(Flow.Message))
            {
                var c = Color.white; c.a = Mathf.Clamp01(1.6f - age);
                Text(new Rect(W / 2 - 300, 150, 600, 60), Flow.Message, mid, c);
            }

            // przyciski dotykowe: lewa strona pochylanie, prawa hamulec i gaz
            const float B = 130, Y = H - B - 24;
            var back = new Rect(l, Y, B, B); var fwd = new Rect(l + B + 18, Y, B, B);
            var brake = new Rect(r - 2 * B - 18, Y, B, B); var gas = new Rect(r - B, Y, B, B);
            Pad(back, "<<", Controls.Lean > 0); Pad(fwd, ">>", Controls.Lean < 0);
            Pad(brake, "HAM", Controls.Brake); Pad(gas, "GAZ", Controls.Gas);
            Controls.BackRect = Px(back); Controls.FwdRect = Px(fwd);
            Controls.BrakeRect = Px(brake); Controls.GasRect = Px(gas);
        }

        void Finish()
        {
            Box(new Rect(W / 2 - 280, 140, 560, 400), Bg);
            GUI.Label(new Rect(W / 2 - 280, 160, 560, 80), "Meta!", big);
            Text(new Rect(W / 2 - 280, 250, 560, 40), "Czas: " + Time(Flow.RunTime), mid, Color.white);
            Text(new Rect(W / 2 - 280, 300, 560, 30), $"Rekord: {Time(Flow.BestTime)}   ·   salta: {Flow.Tricks.Flips}", center, Muted);
            if (Button(new Rect(W / 2 - 250, 400, 220, 76), "Menu", Btn)) Flow.ToMenu();
            if (Button(new Rect(W / 2 + 30, 400, 220, 76), "Jeszcze raz", Accent)) Flow.Play();
        }

        /* pasek aktualizacji u góry (tylko gdy jest nowa wersja albo trwa pobieranie) */
        void UpdateBar()
        {
            var u = UpdateService.Info;
            if (u == null) return;
            var rect = new Rect(W / 2 - 360, 10, 720, 64);
            Box(rect, Bg);
            Text(new Rect(rect.x + 20, rect.y, 480, 64), u.Text, small, Color.white);
            if (u.Progress >= 0)
            {
                Box(new Rect(rect.x + 20, rect.yMax - 10, 680, 5), Btn);
                Box(new Rect(rect.x + 20, rect.yMax - 10, 680 * u.Progress, 5), Accent);
            }
            if (u.Button != null && Button(new Rect(rect.xMax - 190, rect.y + 10, 170, 44), u.Button, Accent)) UpdateService.Press();
        }

        // ---------- pomocnicze ----------

        static string Time(float t) => $"{(int)(t / 60)}:{t % 60:00.00}";
        Rect Px(Rect r) => new(r.x * s, r.y * s, r.width * s, r.height * s);

        static void Box(Rect r, Color c) =>
            GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, c, 0, 18);

        static void Text(Rect r, string t, GUIStyle st, Color c)
        {
            var old = st.normal.textColor; st.normal.textColor = c;
            GUI.Label(r, t, st); st.normal.textColor = old;
        }

        bool Button(Rect r, string label, Color c)
        {
            Box(r, c);
            GUI.Label(r, label, mid);
            return GUI.Button(r, GUIContent.none, GUIStyle.none);
        }

        void Pad(Rect r, string label, bool on)
        {
            Box(r, on ? BtnOn : Btn);
            GUI.Label(r, label, mid);
        }
    }
}
