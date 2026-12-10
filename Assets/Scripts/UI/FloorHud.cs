using UnityEngine;

namespace TowerClimb
{
    /// <summary>층 진행 표시(남은 시간, 웨이브, 시작 연출, 일시정지 메뉴, 결과). 임시 IMGUI이며 한글은 UiFont(맑은 고딕)로 그린다.</summary>
    public class FloorHud : MonoBehaviour
    {
        FloorRunner runner;
        PlayerController playerController;
        GUIStyle big, mid, small, right, center;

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
                big = UiFont.Make(56, TextAnchor.MiddleCenter, FontStyle.Bold);
                mid = UiFont.Make(22, TextAnchor.MiddleCenter);
                small = UiFont.Make(18, TextAnchor.MiddleCenter);
                right = UiFont.Make(18, TextAnchor.MiddleRight);
                center = UiFont.Make(22, TextAnchor.MiddleCenter);
            }

            float w = Screen.width, h = Screen.height;
            string floorLabel = ProgressionRules.FloorName(runner.Floor) + (runner.IsPractice ? " (연습)" : "");

            // 상단: 층·남은 시간
            if (runner.State != FloorState.Intro)
            {
                bool warn = runner.State == FloorState.Combat && runner.TimeRemaining <= 60f;
                bool blink = warn && Mathf.FloorToInt(Time.unscaledTime * 2f) % 2 == 0;
                Color timeColor = warn ? (blink ? new Color(1f, 0.3f, 0.3f) : Color.white) : Color.white;
                Text(new Rect(0, 12, w, 30), floorLabel, mid, Color.white);
                Text(new Rect(0, 40, w, 30), Clock(runner.TimeRemaining), mid, timeColor);
                if (warn && runner.TimeRemaining > 0f)
                    Text(new Rect(0, 70, w, 30), "남은 시간 1분", mid, new Color(1f, 0.4f, 0.3f));

                Text(new Rect(w - 280, 56, 260, 30), "웨이브 " + runner.WaveNumber + " / " + runner.WaveCount, right, Color.white);
                Text(new Rect(w - 280, 80, 260, 30), "남은 적 " + runner.EnemiesAlive, right, Color.white);

                if (runner.CurrentBoss != null && !runner.CurrentBoss.IsDead) DrawBoss(w, runner.CurrentBoss.HudBoss);

                // 속박 표시 (04 8.0): 화면 가운데 아래
                if (playerController == null) playerController = FindAnyObjectByType<PlayerController>();
                if (playerController != null && playerController.IsRooted)
                    Text(new Rect(0, h * 0.62f, w, 30), "속박 — 이동·대시·점프 불가", mid, new Color(0.8f, 0.5f, 1f));
            }

            if (runner.State == FloorState.Intro) DrawIntro(w, h, floorLabel);
            if (runner.State == FloorState.Result) DrawResult(w, h, floorLabel);
            if (runner.Paused) DrawPause(w, h);
        }

        /// <summary>보스 이름·대형 체력 바·그로기 게이지 (05 11장: 화면 위 가운데, 남은 시간 아래)</summary>
        void DrawBoss(float w, Boss b)
        {
            float bw = Mathf.Min(640f, w * 0.5f);
            float x = (w - bw) * 0.5f;
            float y = 100f;

            string state = b.Transitioning ? "   페이즈 전환" : b.IsGroggy ? "   그로기!" : string.IsNullOrEmpty(b.StatusText) ? "" : "   " + b.StatusText;
            Text(new Rect(0, y, w, 26), b.BossName + "   " + b.Hp + " / " + b.MaxHp + state, small,
                 b.IsGroggy ? new Color(1f, 0.8f, 0.3f) : Color.white);

            // 체력 바
            Fill(x - 2, y + 28, bw + 4, 18, new Color(0f, 0f, 0f, 0.75f));
            Fill(x, y + 30, bw * b.Hp / b.MaxHp, 14, b.Transitioning ? new Color(0.6f, 0.6f, 0.7f) : new Color(0.8f, 0.15f, 0.15f));
            foreach (float mark in b.HpMarkers)   // 페이즈 전환·소환 지점 표시
                Fill(x + bw * mark - 1, y + 28, 2, 18, new Color(1f, 1f, 1f, 0.8f));

            // 그로기 게이지: 잠기면 회색, 그로기 중이면 주황으로 줄어든다. 게이지가 없는 보스(고스트)는 그리지 않는다
            if (!b.UsesGroggyGauge) return;
            float gy = y + 50;
            Fill(x - 2, gy - 2, bw + 4, 10, new Color(0f, 0f, 0f, 0.75f));
            Color gc = b.IsGroggy ? new Color(1f, 0.55f, 0.1f) : b.GroggyLocked ? new Color(0.5f, 0.5f, 0.5f) : new Color(1f, 0.85f, 0.2f);
            Fill(x, gy, bw * Mathf.Clamp01(b.GroggyDisplay / b.groggyMax), 6, gc);
            if (b.GroggyLocked && !b.IsGroggy)
                Text(new Rect(x + bw + 8, gy - 8, 80, 22), "잠김", small, new Color(0.75f, 0.75f, 0.75f));
        }

        void DrawIntro(float w, float h, string floorLabel)
        {
            float a = Mathf.Clamp01((runner.StateTime < 2.4f) ? 1f : (3f - runner.StateTime) / 0.6f);
            Fill(0, h * 0.3f - 10, w, h * 0.3f + 20, new Color(0, 0, 0, 0.55f * a));
            Text(new Rect(0, h * 0.3f - 4, w, 24), ArenaBuilder.ZoneName(runner.Floor), small, new Color(0.95f, 0.85f, 0.55f, a));
            Text(new Rect(0, h * 0.3f + 16, w, 76), floorLabel, big, new Color(1, 1, 1, a));
            string prefix = string.IsNullOrEmpty(runner.EncounterTitle) ? "" : runner.EncounterTitle + "   ";
            string info = runner.BossPrefab != null
                ? "보스   " + runner.BossPrefab.BossName + "   제한 시간 " + Clock(runner.TimeRemaining)
                : (runner.Type == FloorType.Elite ? "엘리트 층 · " : "") + prefix + "적 " + runner.TotalEnemies + "   웨이브 " + runner.WaveCount + "   제한 시간 " + Clock(runner.TimeRemaining);
            Text(new Rect(0, h * 0.3f + 90, w, 30), info, mid, new Color(1, 1, 1, a));
            if (runner.FailCountThisRun > 0)
            {
                int pct = Mathf.RoundToInt((1f - runner.FailMultiplier) * 100f);
                Text(new Rect(0, h * 0.3f + 124, w, 30),
                    "몬스터 능력치 -" + pct + "%  (실패 " + runner.FailCountThisRun + "회)", mid, new Color(1f, 0.85f, 0.4f, a));
            }
        }

        void DrawResult(float w, float h, string floorLabel)
        {
            Fill(0, h * 0.25f, w, h * 0.45f, new Color(0, 0, 0, 0.65f));
            float y = h * 0.25f;
            if (runner.Cleared)
            {
                Text(new Rect(0, y + 10, w, 80), floorLabel + " 클리어", big, new Color(0.5f, 1f, 0.6f));
                Text(new Rect(0, y + 100, w, 30),
                    "처치 " + runner.Kills + "   걸린 시간 " + Clock(runner.ElapsedTime), mid, Color.white);
                if (runner.IsPractice)
                    Text(new Rect(0, y + 134, w, 30), "연습 모드: 보상 없음", mid, new Color(1f, 0.85f, 0.4f));
                else
                {
                    Text(new Rect(0, y + 134, w, 30),
                        "획득  정수 +" + runner.RewardEssence + "   각인석 +" + runner.RewardSigil, mid, new Color(0.6f, 0.9f, 1f));
                    if (ProgressionRules.IsRooftop(runner.Floor))
                        Text(new Rect(0, y + 168, w, 30), runner.GameClearedNow ? "게임 클리어! 탑의 정상에 올랐습니다" : "게임 클리어", mid, new Color(1f, 0.85f, 0.4f));
                    else
                        Text(new Rect(0, y + 168, w, 30), "다음 도전: " + ProgressionRules.FloorName(runner.NextFloor), mid, Color.white);
                }
            }
            else
            {
                Text(new Rect(0, y + 10, w, 80), floorLabel + " 실패", big, new Color(1f, 0.4f, 0.4f));
                Text(new Rect(0, y + 100, w, 30), runner.FailReason, mid, Color.white);
                if (runner.IsPractice)
                    Text(new Rect(0, y + 134, w, 30), "연습 모드: 진행도는 그대로입니다", mid, new Color(1f, 0.85f, 0.4f));
                else if (runner.FailCountAfter > runner.FailCountThisRun)
                {
                    int pct = 3 * Mathf.Min(runner.FailCountAfter, 10);
                    Text(new Rect(0, y + 134, w, 30),
                        "다음 도전: 몬스터 능력치 -" + pct + "%  (실패 " + runner.FailCountAfter + "회)", mid, new Color(1f, 0.85f, 0.4f));
                }
                else
                    Text(new Rect(0, y + 134, w, 30), "실패 횟수에 포함되지 않았습니다", mid, new Color(1f, 0.85f, 0.4f));
            }

            if (runner.StateTime >= runner.resultInputDelay)
                Text(new Rect(0, y + 220, w, 30), "Enter: 준비화면으로", mid, Color.white);

            // 그로기 밸런싱 기록 (05 8.4): 에디터·개발 빌드에서만
            if ((Application.isEditor || Debug.isDebugBuild) && GroggyLog.LastSummary.Length > 0)
                GUI.Label(new Rect(20, y + h * 0.45f + 8, w - 40, 120), GroggyLog.LastSummary, small);
        }

        void DrawPause(float w, float h)
        {
            Fill(0, 0, w, h, new Color(0, 0, 0, 0.6f));
            Text(new Rect(0, h * 0.28f, w, 60), "일시정지", big, Color.white);

            float bx = w * 0.5f - 140f;
            if (GUI.Button(new Rect(bx, h * 0.28f + 100, 280, 56), "계속", center)) runner.SetPaused(false);
            if (GUI.Button(new Rect(bx, h * 0.28f + 172, 280, 56), "포기", center)) runner.GiveUp();
            Text(new Rect(0, h * 0.28f + 240, w, 30), "포기는 실패로 처리됩니다 (진입 10초 이내는 실패 횟수 제외)", small, new Color(1, 1, 1, 0.7f));
        }
    }
}
