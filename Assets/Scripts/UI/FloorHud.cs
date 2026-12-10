using UnityEngine;

namespace TowerClimb
{
    /// <summary>층 진행 HUD(M9-2): 타이머 플레이트, 웨이브·남은 적 패널, 보스 체력·그로기 바, 시작 연출, 결과, 일시정지.</summary>
    public class FloorHud : MonoBehaviour
    {
        FloorRunner runner;
        PlayerController playerController;

        Boss lagBoss;
        float bossLag = 1f, bossLagHold, bossLastRatio = 1f;

        void Awake() => runner = GetComponent<FloorRunner>();

        static string Clock(float seconds)
        {
            int s = Mathf.CeilToInt(seconds);
            return (s / 60) + ":" + (s % 60).ToString("00");
        }

        void OnGUI()
        {
            if (CutscenePlayer.IsPlaying || EndingScreen.IsOpen) return;

            GUI.depth = -10;
            Matrix4x4 prev = HudSkin.Begin();
            float vw = HudSkin.VW, vh = HudSkin.VH;
            string floorLabel = ProgressionRules.FloorName(runner.Floor) + (runner.IsPractice ? Loc.T(" (연습)", " (Practice)") : "");

            if (runner.State != FloorState.Intro)
            {
                DrawTimer(vw, floorLabel);
                DrawCounts(vw);

                if (runner.CurrentBoss != null && !runner.CurrentBoss.IsDead) DrawBoss(vw, runner.CurrentBoss.HudBoss);

                // 속박 표시 (04 8.0): 화면 가운데 아래
                if (playerController == null) playerController = FindAnyObjectByType<PlayerController>();
                if (playerController != null && playerController.IsRooted)
                    HudSkin.Text(new Rect(0, vh * 0.62f, vw, 34), Loc.T("속박 — 이동·대시·점프 불가", "Rooted — Cannot Move, Dash, or Jump"), 22, TextAnchor.MiddleCenter, HudSkin.Violet);
            }

            if (runner.State == FloorState.Intro) DrawIntro(vw, vh, floorLabel);
            if (runner.State == FloorState.Result && !runner.WaitingCutscene) DrawResult(vw, vh, floorLabel);
            if (runner.Paused) DrawPause(vw, vh);

            GUI.matrix = prev;

            SettingsOverlay.Draw();
        }

        void DrawTimer(float vw, string floorLabel)
        {
            bool warn = runner.State == FloorState.Combat && runner.TimeRemaining <= 60f;
            bool blink = warn && Mathf.FloorToInt(Time.unscaledTime * 2f) % 2 == 0;
            Color timeColor = warn ? (blink ? HudSkin.Danger : Color.white) : HudSkin.Cream;

            Rect plaque = new Rect(vw * 0.5f - 150f, 20f, 300f, 84f);
            HudSkin.Box(plaque, HudSkin.PlaqueStyle);
            HudSkin.Text(new Rect(plaque.x, plaque.y + 10, plaque.width, 26), floorLabel, 18, TextAnchor.MiddleCenter, HudSkin.Gold);
            HudSkin.Text(new Rect(plaque.x, plaque.y + 34, plaque.width, 44), Clock(runner.TimeRemaining), 34, TextAnchor.MiddleCenter, timeColor, FontStyle.Bold);

            if (warn && runner.TimeRemaining > 0f)
                HudSkin.Text(new Rect(0, 108, vw, 26), Loc.T("남은 시간 1분", "1 Minute Remaining"), 18, TextAnchor.MiddleCenter, HudSkin.Danger);
        }

        void DrawCounts(float vw)
        {
            Rect p = new Rect(vw - 300f, 24f, 260f, 92f);
            HudSkin.Box(p, HudSkin.PanelStyle);
            HudSkin.Text(new Rect(p.x + 28, p.y + 16, 100, 28), Loc.T("웨이브", "Wave"), 16, TextAnchor.MiddleLeft, HudSkin.Muted);
            HudSkin.Text(new Rect(p.x + 120, p.y + 14, p.width - 148, 30), runner.WaveNumber + " / " + runner.WaveCount, 22, TextAnchor.MiddleRight, HudSkin.Cream, FontStyle.Bold);
            HudSkin.Text(new Rect(p.x + 28, p.y + 50, 100, 28), Loc.T("남은 적", "Enemies"), 16, TextAnchor.MiddleLeft, HudSkin.Muted);
            HudSkin.Text(new Rect(p.x + 120, p.y + 48, p.width - 148, 30), runner.EnemiesAlive.ToString(), 22, TextAnchor.MiddleRight, HudSkin.Cream, FontStyle.Bold);
        }

        /// <summary>보스 이름·대형 체력 바·그로기 게이지 (05 11장: 화면 위 가운데, 남은 시간 아래)</summary>
        void DrawBoss(float vw, Boss b)
        {
            float bw = Mathf.Min(900f, vw * 0.55f);
            float x = (vw - bw) * 0.5f;
            float y = 132f;

            float ratio = b.MaxHp > 0 ? Mathf.Clamp01((float)b.Hp / b.MaxHp) : 0f;
            if (lagBoss != b) { lagBoss = b; bossLag = ratio; bossLastRatio = ratio; }
            if (ratio < bossLastRatio - 0.0001f) bossLagHold = Time.unscaledTime + 0.6f;
            bossLastRatio = ratio;
            if (bossLag < ratio) bossLag = ratio;
            else if (Time.unscaledTime >= bossLagHold) bossLag = Mathf.MoveTowards(bossLag, ratio, 0.5f * Time.unscaledDeltaTime);

            string state = b.Transitioning ? Loc.T("페이즈 전환", "Phase Transition") : b.IsGroggy ? Loc.T("그로기!", "Groggy!") : b.StatusText;
            Color stateCol = b.IsGroggy ? new Color(1f, 0.8f, 0.3f) : HudSkin.Gold;
            HudSkin.Text(new Rect(0, y, vw, 30), b.BossName, 24, TextAnchor.MiddleCenter, HudSkin.Cream, FontStyle.Bold);
            if (!string.IsNullOrEmpty(state))
                HudSkin.Text(new Rect(x + bw * 0.5f + HudSkin.TextWidth(b.BossName, 24, FontStyle.Bold) * 0.5f + 16f, y, 300, 30), state, 18, TextAnchor.MiddleLeft, stateCol, FontStyle.Bold);

            HudSkin.Box(new Rect(x - 28, y + 34, bw + 56, 44), HudSkin.BossFrameStyle);
            Rect bar = new Rect(x, y + 46, bw, 20);
            HudSkin.Bar(bar, bossLag, new Color(1f, 1f, 1f, 0.55f));
            HudSkin.Bar(bar, ratio, b.Transitioning ? new Color(0.6f, 0.6f, 0.7f) : HudSkin.HpRed, false);
            foreach (float mark in b.HpMarkers)   // 페이즈 전환·소환 지점 표시
                HudSkin.Fill(new Rect(x + bw * mark - 1, y + 46, 2, 20), new Color(0.92f, 0.78f, 0.45f, 0.9f));
            HudSkin.Text(new Rect(x, y + 78, bw, 20), b.Hp + " / " + b.MaxHp, 14, TextAnchor.MiddleRight, new Color(HudSkin.Muted.r, HudSkin.Muted.g, HudSkin.Muted.b, 0.7f));

            // 그로기 게이지: 잠기면 회색, 그로기 중이면 주황으로 줄어든다. 게이지가 없는 보스(고스트)는 그리지 않는다
            if (!b.UsesGroggyGauge) return;
            Rect gr = new Rect(x + bw * 0.15f, y + 84f, bw * 0.7f, 10f);
            Color gc = b.IsGroggy ? new Color(1f, 0.55f, 0.1f) : b.GroggyLocked ? new Color(0.5f, 0.5f, 0.5f) : new Color(1f, 0.85f, 0.2f);
            HudSkin.Bar(gr, Mathf.Clamp01(b.GroggyDisplay / b.groggyMax), gc);
            if (b.GroggyLocked && !b.IsGroggy)
                HudSkin.Text(new Rect(gr.xMax + 8, gr.y - 8, 80, 22), Loc.T("잠김", "Locked"), 15, TextAnchor.MiddleLeft, new Color(0.75f, 0.75f, 0.75f));
        }

        void DrawIntro(float vw, float vh, string floorLabel)
        {
            float a = Mathf.Clamp01((runner.StateTime < 2.4f) ? 1f : (3f - runner.StateTime) / 0.6f);
            float top = vh * 0.3f - 20f;
            HudSkin.Fill(new Rect(0, top, vw, vh * 0.3f + 40f), new Color(0f, 0f, 0f, 0.6f * a));

            Texture2D div = HudSkin.Tex("UI/divider_ornament");
            Color white = new Color(1f, 1f, 1f, a);
            Color old = GUI.color;
            if (div != null)
            {
                GUI.color = white;
                GUI.DrawTexture(new Rect(vw * 0.5f - 400f, top + 6f, 800f, 16f), div, ScaleMode.StretchToFill);
                GUI.DrawTexture(new Rect(vw * 0.5f - 400f, top + vh * 0.3f + 18f, 800f, 16f), div, ScaleMode.StretchToFill);
                GUI.color = old;
            }

            float y = vh * 0.3f;
            HudSkin.Text(new Rect(0, y, vw, 80), floorLabel, 64, TextAnchor.MiddleCenter, new Color(HudSkin.Cream.r, HudSkin.Cream.g, HudSkin.Cream.b, a), FontStyle.Bold);
            string prefix = string.IsNullOrEmpty(runner.EncounterTitle) ? "" : runner.EncounterTitle + "   ";
            string info = runner.BossPrefab != null
                ? Loc.T("보스   ", "Boss   ") + runner.BossPrefab.BossName + Loc.T("   제한 시간 ", "   Time Limit ") + Clock(runner.TimeRemaining)
                : (runner.Type == FloorType.Elite ? Loc.T("엘리트 층 · ", "Elite Floor · ") : "") + prefix + Loc.T("적 ", "Enemies ") + runner.TotalEnemies + Loc.T("   웨이브 ", "   Waves ") + runner.WaveCount + Loc.T("   제한 시간 ", "   Time Limit ") + Clock(runner.TimeRemaining);
            HudSkin.Text(new Rect(0, y + 86, vw, 34), info, 22, TextAnchor.MiddleCenter, new Color(1f, 1f, 1f, a));
            if (runner.FailCountThisRun > 0)
            {
                int pct = Mathf.RoundToInt((1f - runner.FailMultiplier) * 100f);
                HudSkin.Text(new Rect(0, y + 124, vw, 30),
                    Loc.T("몬스터 능력치 -" + pct + "%  (실패 " + runner.FailCountThisRun + "회)",
                          "Enemy Stats -" + pct + "%  (" + runner.FailCountThisRun + " Fails)"), 20, TextAnchor.MiddleCenter, new Color(HudSkin.Gold.r, HudSkin.Gold.g, HudSkin.Gold.b, a));
            }
        }

        void DrawResult(float vw, float vh, string floorLabel)
        {
            Rect p = new Rect(vw * 0.5f - 420f, vh * 0.22f, 840f, 460f);
            HudSkin.Box(p, HudSkin.PanelStyle);
            float y = p.y + 36f;

            if (runner.Cleared)
            {
                HudSkin.Text(new Rect(p.x, y, p.width, 70), floorLabel + Loc.T(" 클리어", " Cleared"), 56, TextAnchor.MiddleCenter, HudSkin.Gold, FontStyle.Bold);
                DrawDivider(p, y + 78f);
                HudSkin.Text(new Rect(p.x, y + 100, p.width, 34), Loc.T("처치 ", "Kills ") + runner.Kills + Loc.T("   걸린 시간 ", "   Time ") + Clock(runner.ElapsedTime), 22, TextAnchor.MiddleCenter, HudSkin.Cream);
                if (runner.IsPractice)
                    HudSkin.Text(new Rect(p.x, y + 144, p.width, 34), Loc.T("연습 모드: 보상 없음", "Practice Mode: No Rewards"), 22, TextAnchor.MiddleCenter, HudSkin.Gold);
                else
                {
                    DrawReward(p, y + 144f);
                    if (ProgressionRules.IsRooftop(runner.Floor))
                        HudSkin.Text(new Rect(p.x, y + 196, p.width, 34), runner.GameClearedNow ? Loc.T("게임 클리어! 탑의 정상에 올랐습니다", "Game Cleared! You reached the summit.") : Loc.T("게임 클리어", "Game Cleared"), 22, TextAnchor.MiddleCenter, HudSkin.Gold);
                    else
                        HudSkin.Text(new Rect(p.x, y + 196, p.width, 34), Loc.T("다음 도전: ", "Next: ") + ProgressionRules.FloorName(runner.NextFloor), 22, TextAnchor.MiddleCenter, HudSkin.Cream);
                }
            }
            else
            {
                HudSkin.Text(new Rect(p.x, y, p.width, 70), floorLabel + Loc.T(" 실패", " Failed"), 56, TextAnchor.MiddleCenter, HudSkin.Danger, FontStyle.Bold);
                DrawDivider(p, y + 78f);
                HudSkin.Text(new Rect(p.x, y + 100, p.width, 34), runner.FailReason, 22, TextAnchor.MiddleCenter, HudSkin.Cream);
                if (runner.IsPractice)
                    HudSkin.Text(new Rect(p.x, y + 144, p.width, 34), Loc.T("연습 모드: 진행도는 그대로입니다", "Practice Mode: Progress Unchanged"), 22, TextAnchor.MiddleCenter, HudSkin.Gold);
                else if (runner.FailCountAfter > runner.FailCountThisRun)
                {
                    int pct = 3 * Mathf.Min(runner.FailCountAfter, 10);
                    HudSkin.Text(new Rect(p.x, y + 144, p.width, 34),
                        Loc.T("다음 도전: 몬스터 능력치 -" + pct + "%  (실패 " + runner.FailCountAfter + "회)",
                              "Next Attempt: Enemy Stats -" + pct + "%  (" + runner.FailCountAfter + " Fails)"), 22, TextAnchor.MiddleCenter, HudSkin.Gold);
                }
                else
                    HudSkin.Text(new Rect(p.x, y + 144, p.width, 34), Loc.T("실패 횟수에 포함되지 않았습니다", "Not counted toward fail mercy"), 22, TextAnchor.MiddleCenter, HudSkin.Gold);
            }

            if (runner.StateTime >= runner.resultInputDelay)
            {
                bool prevEnabled = GUI.enabled;
                if (ScreenFader.IsTransitioning) GUI.enabled = false;
                if (runner.Cleared && ProgressionRules.IsRooftop(runner.Floor))
                {
                    float cx = p.x + p.width * 0.5f;
                    if (GUI.Button(new Rect(cx - 280f, p.yMax - 92f, 260f, 56f), Loc.T("엔딩 보기", "View Ending"), HudSkin.ButtonSecondary))
                    {
                        AudioManager.PlayUiClick();
                        EndingScreen.Show();
                    }
                    if (GUI.Button(new Rect(cx + 20f, p.yMax - 92f, 260f, 56f), Loc.T("준비화면으로  (Enter)", "Prepare  (Enter)"), HudSkin.ButtonPrimary))
                        runner.ReturnToPrepare();
                }
                else
                {
                    if (GUI.Button(new Rect(p.x + p.width * 0.5f - 170f, p.yMax - 92f, 340f, 56f), Loc.T("준비화면으로  (Enter)", "Prepare  (Enter)"), HudSkin.ButtonPrimary))
                        runner.ReturnToPrepare();
                }
                GUI.enabled = prevEnabled;
            }

            // 그로기 밸런싱 기록 (05 8.4): 에디터·개발 빌드에서만
            if ((Application.isEditor || Debug.isDebugBuild) && GroggyLog.LastSummary.Length > 0)
                GUI.Label(new Rect(20, p.yMax + 8, vw - 40, 120), GroggyLog.LastSummary, HudSkinLabel());
        }

        static GUIStyle debugStyle;
        static GUIStyle HudSkinLabel()
        {
            if (debugStyle == null)
            {
                debugStyle = UiFont.Make(16, TextAnchor.UpperLeft);
                debugStyle.normal.textColor = new Color(1f, 1f, 1f, 0.7f);
            }
            return debugStyle;
        }

        void DrawDivider(Rect p, float y)
        {
            Texture2D div = HudSkin.Tex("UI/divider_ornament");
            if (div != null) GUI.DrawTexture(new Rect(p.x + 120f, y, p.width - 240f, 14f), div, ScaleMode.StretchToFill);
        }

        void DrawReward(Rect p, float y)
        {
            Texture2D ess = HudSkin.Tex("UI/icon_essence");
            Texture2D sig = HudSkin.Tex("UI/icon_sigil");
            float cx = p.x + p.width * 0.5f;
            HudSkin.Icon(new Rect(cx - 250f, y, 34, 34), ess, Color.white);
            HudSkin.Text(new Rect(cx - 208f, y, 190, 34), Loc.T("정수 +", "Essence +") + runner.RewardEssence, 22, TextAnchor.MiddleLeft, new Color(0.66f, 0.84f, 1f), FontStyle.Bold);
            HudSkin.Icon(new Rect(cx + 20f, y, 34, 34), sig, Color.white);
            HudSkin.Text(new Rect(cx + 62f, y, 200, 34), Loc.T("각인석 +", "Sigil +") + runner.RewardSigil, 22, TextAnchor.MiddleLeft, HudSkin.Gold, FontStyle.Bold);
        }

        void DrawPause(float vw, float vh)
        {
            HudSkin.Fill(new Rect(0, 0, vw, vh), new Color(0f, 0f, 0f, 0.65f));
            Rect p = new Rect(vw * 0.5f - 260f, vh * 0.24f, 520f, 444f);
            HudSkin.Box(p, HudSkin.PanelStyle);
            HudSkin.Text(new Rect(p.x, p.y + 30, p.width, 66), Loc.T("일시정지", "Paused"), 48, TextAnchor.MiddleCenter, HudSkin.Cream, FontStyle.Bold);
            DrawDivider(p, p.y + 102f);

            bool prevEnabled = GUI.enabled;
            if (SettingsOverlay.IsOpen) GUI.enabled = false;

            if (GUI.Button(new Rect(p.x + 80, p.y + 132, p.width - 160, 68), Loc.T("계속", "Resume"), HudSkin.ButtonPrimary))
            {
                AudioManager.PlayUiClick();
                runner.SetPaused(false);
            }
            if (GUI.Button(new Rect(p.x + 80, p.y + 214, p.width - 160, 58), Loc.T("설정", "Settings"), HudSkin.ButtonSecondary))
                SettingsOverlay.Open();
            if (GUI.Button(new Rect(p.x + 80, p.y + 286, p.width - 160, 58), Loc.T("포기", "Give Up"), HudSkin.ButtonSecondary))
            {
                AudioManager.PlayUiClick();
                runner.GiveUp();
            }

            GUI.enabled = prevEnabled;
            HudSkin.Text(new Rect(p.x + 20, p.y + 364, p.width - 40, 40), Loc.T("포기는 실패로 처리됩니다 (진입 10초 이내는 실패 횟수 제외)", "Giving up counts as a fail (excluded within 10s of entry)"), 15, TextAnchor.MiddleCenter, HudSkin.Muted);
        }
    }
}
