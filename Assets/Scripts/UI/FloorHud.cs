using UnityEngine;

namespace TowerClimb
{
    /// <summary>층 진행 표시(남은 시간, 웨이브, 시작 연출, 결과). 임시 IMGUI이며 M3에서 실제 UI로 바꾼다.</summary>
    public class FloorHud : MonoBehaviour
    {
        FloorRunner runner;
        GUIStyle big, mid, small;

        void Awake() => runner = GetComponent<FloorRunner>();

        void Fill(float x, float y, float w, float h, Color c)
        {
            Color old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture);
            GUI.color = old;
        }

        static string Clock(float seconds)
        {
            int s = Mathf.CeilToInt(seconds);
            return (s / 60) + ":" + (s % 60).ToString("00");
        }

        void Text(Rect r, string s, GUIStyle style, Color c)
        {
            Color old = style.normal.textColor;
            style.normal.textColor = Color.black;
            GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), s, style);
            style.normal.textColor = c;
            GUI.Label(r, s, style);
            style.normal.textColor = old;
        }

        void OnGUI()
        {
            if (big == null)
            {
                big = new GUIStyle(GUI.skin.label) { fontSize = 56, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
                mid = new GUIStyle(GUI.skin.label) { fontSize = 22, alignment = TextAnchor.MiddleCenter };
                small = new GUIStyle(GUI.skin.label) { fontSize = 18, alignment = TextAnchor.MiddleRight };
            }

            float w = Screen.width, h = Screen.height;

            // 상단: 층·남은 시간
            if (runner.State != FloorState.Intro)
            {
                bool warn = runner.State == FloorState.Combat && runner.TimeRemaining <= 60f;
                bool blink = warn && Mathf.FloorToInt(Time.time * 2f) % 2 == 0;
                Color timeColor = warn ? (blink ? new Color(1f, 0.3f, 0.3f) : Color.white) : Color.white;
                Text(new Rect(0, 12, w, 30), "FLOOR " + runner.Floor, mid, Color.white);
                Text(new Rect(0, 40, w, 30), Clock(runner.TimeRemaining), mid, timeColor);
                if (warn && runner.TimeRemaining > 0f)
                    Text(new Rect(0, 70, w, 30), "1 MINUTE LEFT", mid, new Color(1f, 0.4f, 0.3f));

                Text(new Rect(w - 280, 56, 260, 30), "WAVE " + runner.WaveNumber + " / " + runner.WaveCount, small, Color.white);
                Text(new Rect(w - 280, 80, 260, 30), "ENEMIES " + runner.EnemiesAlive, small, Color.white);
            }

            if (runner.State == FloorState.Intro) DrawIntro(w, h);
            if (runner.State == FloorState.Result) DrawResult(w, h);
        }

        void DrawIntro(float w, float h)
        {
            float a = Mathf.Clamp01((runner.StateTime < 2.4f) ? 1f : (3f - runner.StateTime) / 0.6f);
            Fill(0, h * 0.3f, w, h * 0.3f, new Color(0, 0, 0, 0.55f * a));
            Text(new Rect(0, h * 0.3f + 10, w, 80), "FLOOR " + runner.Floor, big, new Color(1, 1, 1, a));
            string info = "Enemies " + runner.TotalEnemies + "   Waves " + runner.WaveCount + "   Time limit " + Clock(runner.TimeRemaining);
            Text(new Rect(0, h * 0.3f + 90, w, 30), info, mid, new Color(1, 1, 1, a));
            if (runner.FailCountThisRun > 0)
            {
                int pct = Mathf.RoundToInt((1f - runner.FailMultiplier) * 100f);
                Text(new Rect(0, h * 0.3f + 124, w, 30),
                    "Monsters -" + pct + "%  (fails: " + runner.FailCountThisRun + ")", mid, new Color(1f, 0.85f, 0.4f, a));
            }
            Text(new Rect(0, h * 0.3f + 160, w, 30), "[ / ] : change floor (dev)", mid,new Color(1, 1, 1, 0.5f * a));
        }

        void DrawResult(float w, float h)
        {
            Fill(0, h * 0.25f, w, h * 0.4f, new Color(0, 0, 0, 0.65f));
            if (runner.Cleared)
            {
                Text(new Rect(0, h * 0.25f + 10, w, 80), "FLOOR " + runner.Floor + " CLEAR", big, new Color(0.5f, 1f, 0.6f));
                Text(new Rect(0, h * 0.25f + 100, w, 30),
                    "Kills " + runner.Kills + "   Time " + Clock(runner.ElapsedTime), mid, Color.white);
                Text(new Rect(0, h * 0.25f + 134, w, 30), "Next: floor " + FloorRunner.NextFloor, mid, Color.white);
            }
            else
            {
                Text(new Rect(0, h * 0.25f + 10, w, 80), "FLOOR " + runner.Floor + " FAILED", big, new Color(1f, 0.4f, 0.4f));
                Text(new Rect(0, h * 0.25f + 100, w, 30), runner.FailReason, mid, Color.white);
                int pct = Mathf.RoundToInt(3f * Mathf.Min(FloorRunner.FailCount, 10));
                Text(new Rect(0, h * 0.25f + 134, w, 30),
                    "Next try: monsters -" + pct + "%  (fails: " + FloorRunner.FailCount + ")", mid, new Color(1f, 0.85f, 0.4f));
            }

            if (runner.StateTime >= runner.resultInputDelay)
                Text(new Rect(0, h * 0.25f + 190, w, 30), "Press Enter", mid, Color.white);
        }
    }
}
