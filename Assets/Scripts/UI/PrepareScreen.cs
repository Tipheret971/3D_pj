using UnityEngine;
using UnityEngine.InputSystem;

namespace TowerClimb
{
    /// <summary>
    /// 준비화면 (02_CoreLoop 2.1): 다크판타지 성소 테마 실 UI.
    /// 1920x1080 가상 캔버스를 화면 크기에 맞춰 스케일링하고, 직접 제작한 9-slice 프레임·버튼·아이콘을 사용한다.
    /// </summary>
    public class PrepareScreen : MonoBehaviour
    {
        const float RefW = 1920f;
        const float RefH = 1080f;

        public PlayerConfig config;
        public string titleScene = "Title";
        public string floorScene = "Floor_Tower";
        public string arenaScene = "Proto_Arena";

        int practiceFloor;
        int tab; // 0 능력치, 1 특수 능력
        string notice = "";
        Vector2 abilityScroll;

        bool stylesReady;
        Texture2D texBg, texEssence, texSigil, texDivider;
        Texture2D texPanel, texCard, texCardActive, texBadge;
        Texture2D texBtnPrimN, texBtnPrimH, texBtnPrimA;
        Texture2D texBtnSecN, texBtnSecH, texBtnSecA, texBtnDis;
        Texture2D texTabOn, texTabOff;
        Texture2D texBarBg, texBarGold, texBarBlue;

        GUIStyle stTitle, stSubTitle, stFloorTitle, stSectionTitle, stCardTitle;
        GUIStyle stBody, stSmall, stRightBody, stRightSmall, stTag;
        GUIStyle stPanel, stCard, stCardActive, stBadge;
        GUIStyle stBtnPrimary, stBtnSec, stBtnSecDisabled, stTabOn, stTabOff;
        GUIStyle stScrollV;

        static readonly Color ColGold = new Color(0.92f, 0.78f, 0.45f);
        static readonly Color ColCream = new Color(0.95f, 0.92f, 0.85f);
        static readonly Color ColMuted = new Color(0.68f, 0.67f, 0.70f);
        static readonly Color ColDanger = new Color(1.0f, 0.42f, 0.36f);
        static readonly Color ColWarn = new Color(1.0f, 0.82f, 0.36f);
        static readonly Color ColActiveBlue = new Color(0.45f, 0.78f, 1.0f);
        static readonly Color ColEssence = new Color(0.66f, 0.84f, 1.0f);

        void Start()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            Time.timeScale = 1f;
            GameSession.IsPractice = false;
            practiceFloor = Mathf.Max(1, SaveManager.Data.highestFloor - 1);
            AudioManager.PlayBgm("bgm_prepare", 0.38f);
            AudioManager.StopAmbience();
        }

        void Update()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            // 개발용: F9 재화 지급, F10/F11 도전 층 ±1, F12 저장 삭제
            Keyboard kb = Keyboard.current;
            if (kb == null) return;
            SaveData d = SaveManager.Data;
            if (kb.f9Key.wasPressedThisFrame) { d.upgradeCurrency += 1000; d.unlockCurrency += 20; SaveManager.Save(); }
            if (kb.f10Key.wasPressedThisFrame && d.currentFloor < ProgressionRules.RooftopFloor) { d.currentFloor++; d.highestFloor = Mathf.Max(d.highestFloor, d.currentFloor); d.currentFloorFailCount = 0; SaveManager.Save(); }
            if (kb.f11Key.wasPressedThisFrame && d.currentFloor > 1) { d.currentFloor--; d.currentFloorFailCount = 0; SaveManager.Save(); }
            if (kb.f12Key.wasPressedThisFrame) { SaveManager.DeleteAll(); practiceFloor = 1; }
#endif
        }

        void EnsureAssetsAndStyles()
        {
            if (stylesReady) return;
            stylesReady = true;

            texBg = Resources.Load<Texture2D>("UI/prepare_bg");
            texEssence = Resources.Load<Texture2D>("UI/icon_essence");
            texSigil = Resources.Load<Texture2D>("UI/icon_sigil");
            texDivider = Resources.Load<Texture2D>("UI/divider_ornament");
            texPanel = Resources.Load<Texture2D>("UI/panel_frame");
            texCard = Resources.Load<Texture2D>("UI/card_frame");
            texCardActive = Resources.Load<Texture2D>("UI/card_active_frame");
            texBadge = Resources.Load<Texture2D>("UI/badge_currency");
            texBtnPrimN = Resources.Load<Texture2D>("UI/btn_primary_normal");
            texBtnPrimH = Resources.Load<Texture2D>("UI/btn_primary_hover");
            texBtnPrimA = Resources.Load<Texture2D>("UI/btn_primary_active");
            texBtnSecN = Resources.Load<Texture2D>("UI/btn_secondary_normal");
            texBtnSecH = Resources.Load<Texture2D>("UI/btn_secondary_hover");
            texBtnSecA = Resources.Load<Texture2D>("UI/btn_secondary_active");
            texBtnDis = Resources.Load<Texture2D>("UI/btn_disabled");
            texTabOn = Resources.Load<Texture2D>("UI/tab_active");
            texTabOff = Resources.Load<Texture2D>("UI/tab_inactive");
            texBarBg = Resources.Load<Texture2D>("UI/bar_bg");
            texBarGold = Resources.Load<Texture2D>("UI/bar_fill_gold");
            texBarBlue = Resources.Load<Texture2D>("UI/bar_fill_blue");

            stTitle = MakeLabel(38, TextAnchor.MiddleLeft, FontStyle.Bold, ColCream);
            stSubTitle = MakeLabel(15, TextAnchor.MiddleLeft, FontStyle.Bold, ColGold);
            stFloorTitle = MakeLabel(44, TextAnchor.MiddleLeft, FontStyle.Bold, ColCream);
            stSectionTitle = MakeLabel(24, TextAnchor.MiddleLeft, FontStyle.Bold, ColGold);
            stCardTitle = MakeLabel(22, TextAnchor.MiddleLeft, FontStyle.Bold, ColCream);
            stBody = MakeLabel(20, TextAnchor.MiddleLeft, FontStyle.Normal, ColCream);
            stSmall = MakeLabel(17, TextAnchor.MiddleLeft, FontStyle.Normal, ColMuted);
            stRightBody = MakeLabel(21, TextAnchor.MiddleRight, FontStyle.Bold, ColCream);
            stRightSmall = MakeLabel(16, TextAnchor.MiddleRight, FontStyle.Normal, ColMuted);
            stTag = MakeLabel(15, TextAnchor.MiddleCenter, FontStyle.Bold, ColCream);

            stPanel = MakeBox(texPanel, new RectOffset(28, 28, 28, 28));
            stCard = MakeBox(texCard, new RectOffset(16, 16, 16, 16));
            stCardActive = MakeBox(texCardActive, new RectOffset(16, 16, 16, 16));
            stBadge = MakeBox(texBadge, new RectOffset(18, 18, 18, 18));

            stBtnPrimary = MakeBtn(texBtnPrimN, texBtnPrimH, texBtnPrimA, new RectOffset(24, 24, 24, 24), 28, ColCream);
            stBtnSec = MakeBtn(texBtnSecN, texBtnSecH, texBtnSecA, new RectOffset(16, 16, 16, 16), 19, ColCream);
            stBtnSecDisabled = MakeBtn(texBtnDis, texBtnDis, texBtnDis, new RectOffset(16, 16, 16, 16), 19, new Color(0.45f, 0.45f, 0.48f));
            stTabOn = MakeBtn(texTabOn, texTabOn, texTabOn, new RectOffset(18, 18, 18, 18), 21, ColGold);
            stTabOff = MakeBtn(texTabOff, texTabOn, texTabOff, new RectOffset(18, 18, 18, 18), 20, ColMuted);

            stScrollV = new GUIStyle(GUI.skin.verticalScrollbar) { fixedWidth = 10f };
        }

        static GUIStyle MakeLabel(int size, TextAnchor anchor, FontStyle style, Color col)
        {
            var s = UiFont.Make(size, anchor, style);
            s.normal.textColor = col;
            s.wordWrap = false;
            return s;
        }

        static GUIStyle MakeBox(Texture2D tex, RectOffset border)
        {
            var s = new GUIStyle(GUIStyle.none) { border = border };
            s.normal.background = tex;
            return s;
        }

        static GUIStyle MakeBtn(Texture2D n, Texture2D h, Texture2D a, RectOffset border, int fontSize, Color textCol)
        {
            var s = new GUIStyle(GUI.skin.button)
            {
                border = border,
                fontSize = fontSize,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                margin = new RectOffset(0, 0, 0, 0),
                padding = new RectOffset(8, 8, 4, 4),
            };
            if (UiFont.Korean != null) s.font = UiFont.Korean;
            s.normal.background = n; s.normal.textColor = textCol;
            s.hover.background = h; s.hover.textColor = Color.white;
            s.active.background = a; s.active.textColor = ColGold;
            s.focused.background = n; s.focused.textColor = textCol;
            return s;
        }

        static void ShadowLabel(Rect r, string text, GUIStyle style, Color? overrideCol = null)
        {
            Color prev = style.normal.textColor;
            style.normal.textColor = new Color(0f, 0f, 0f, 0.85f);
            GUI.Label(new Rect(r.x + 1.5f, r.y + 1.8f, r.width, r.height), text, style);
            style.normal.textColor = overrideCol ?? prev;
            GUI.Label(r, text, style);
            style.normal.textColor = prev;
        }

        static void DrawSolid(Rect r, Color c)
        {
            Color old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = old;
        }

        void DrawProgressBar(Rect r, float ratio, bool blue)
        {
            if (texBarBg != null) GUI.DrawTexture(r, texBarBg, ScaleMode.StretchToFill);
            else DrawSolid(r, new Color(0.06f, 0.06f, 0.09f));

            ratio = Mathf.Clamp01(ratio);
            if (ratio <= 0.001f) return;
            Texture2D fill = blue ? texBarBlue : texBarGold;
            Rect fillRect = new Rect(r.x + 2, r.y + 2, Mathf.Max(4f, (r.width - 4f) * ratio), r.height - 4f);
            if (fill != null) GUI.DrawTexture(fillRect, fill, ScaleMode.StretchToFill);
            else DrawSolid(fillRect, blue ? ColActiveBlue : ColGold);
        }

        bool DrawStyledButton(Rect r, string label, GUIStyle style, bool enabled = true)
        {
            bool prev = GUI.enabled;
            GUI.enabled = enabled;
            bool clicked = GUI.Button(r, label, enabled ? style : stBtnSecDisabled);
            GUI.enabled = prev;
            return clicked;
        }

        bool DrawCostButton(Rect r, Texture2D icon, string currencyName, int cost, bool enabled)
        {
            bool prev = GUI.enabled;
            GUI.enabled = enabled;
            bool clicked = GUI.Button(r, GUIContent.none, enabled ? stBtnSec : stBtnSecDisabled);
            GUI.enabled = prev;

            string label = currencyName + " (" + cost + ")";
            float textW = stBtnSec.CalcSize(new GUIContent(label)).x;
            float iconSize = icon != null ? 24f : 0f;
            float gap = icon != null ? 6f : 0f;
            float totalW = iconSize + gap + textW;
            float sx = r.x + (r.width - totalW) * 0.5f;

            Color prevCol = GUI.color;
            if (!enabled) GUI.color = new Color(0.65f, 0.65f, 0.68f, 0.72f);

            if (icon != null)
                GUI.DrawTexture(new Rect(sx, r.y + (r.height - iconSize) * 0.5f, iconSize, iconSize), icon, ScaleMode.ScaleToFit);

            Color textCol = enabled ? ColCream : new Color(0.55f, 0.55f, 0.58f);
            ShadowLabel(new Rect(sx + iconSize + gap, r.y, textW + 4f, r.height), label, stBody, textCol);

            GUI.color = prevCol;
            return clicked;
        }

        void OnGUI()
        {
            EnsureAssetsAndStyles();

            // 1. 전체 화면 배경 (비율 유지 채우기)
            if (texBg != null)
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), texBg, ScaleMode.ScaleAndCrop);
            else
                DrawSolid(new Rect(0, 0, Screen.width, Screen.height), new Color(0.05f, 0.05f, 0.08f));

            // 2. 1920x1080 가상 캔버스 매트릭스
            float scale = Mathf.Min(Screen.width / RefW, Screen.height / RefH);
            float ox = (Screen.width - RefW * scale) * 0.5f;
            float oy = (Screen.height - RefH * scale) * 0.5f;
            Matrix4x4 prevMat = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(new Vector3(ox, oy, 0f), Quaternion.identity, new Vector3(scale, scale, 1f));

            SaveData d = SaveManager.Data;
            bool prevEnabled = GUI.enabled;
            if (SettingsOverlay.IsOpen || CutscenePlayer.IsPlaying || ScreenFader.IsTransitioning) GUI.enabled = false;
            DrawHeader(d);
            DrawLeftColumn(d);
            DrawRightColumn(d);
            DrawFooter();
            GUI.enabled = prevEnabled;

            GUI.matrix = prevMat;

            SettingsOverlay.Draw();
        }

        void DrawHeader(SaveData d)
        {
            ShadowLabel(new Rect(80, 26, 420, 22), Loc.T("REQUIEM", "THE WITCH'S SPIRE"), stSubTitle);
            ShadowLabel(new Rect(78, 48, 480, 48), Loc.T("전투 준비", "Preparation"), stTitle);

            if (DrawStyledButton(new Rect(1042, 38, 148, 48), Loc.T("타이틀로", "Title"), stBtnSec))
            {
                AudioManager.PlayUiClick();
                ScreenFader.LoadScene(titleScene);
            }

            if (DrawStyledButton(new Rect(1204, 38, 144, 48), Loc.T("설정", "Settings"), stBtnSec))
                SettingsOverlay.Open();

            // 정수 배지
            Rect essenceBadge = new Rect(1370, 34, 226, 56);
            GUI.Box(essenceBadge, GUIContent.none, stBadge);
            if (texEssence != null) GUI.DrawTexture(new Rect(essenceBadge.x + 14, essenceBadge.y + 10, 36, 36), texEssence, ScaleMode.ScaleToFit);
            ShadowLabel(new Rect(essenceBadge.x + 56, essenceBadge.y + 12, 70, 32), Loc.T("정수", "Essence"), stSmall, ColEssence);
            ShadowLabel(new Rect(essenceBadge.x + 110, essenceBadge.y + 10, 98, 36), d.upgradeCurrency.ToString("N0"), stRightBody, ColCream);

            // 각인석 배지
            Rect sigilBadge = new Rect(1614, 34, 226, 56);
            GUI.Box(sigilBadge, GUIContent.none, stBadge);
            if (texSigil != null) GUI.DrawTexture(new Rect(sigilBadge.x + 14, sigilBadge.y + 10, 36, 36), texSigil, ScaleMode.ScaleToFit);
            ShadowLabel(new Rect(sigilBadge.x + 56, sigilBadge.y + 12, 80, 32), Loc.T("각인석", "Sigil"), stSmall, ColGold);
            ShadowLabel(new Rect(sigilBadge.x + 120, sigilBadge.y + 10, 88, 36), d.unlockCurrency.ToString("N0"), stRightBody, ColGold);

            if (texDivider != null)
                GUI.DrawTexture(new Rect(80, 102, 1760, 16), texDivider, ScaleMode.StretchToFill);
        }

        void DrawLeftColumn(SaveData d)
        {
            // 상단: 도전 층 카드
            Rect challengeCard = new Rect(80, 134, 620, 600);
            GUI.Box(challengeCard, GUIContent.none, stPanel);

            int floor = d.currentFloor;
            FloorType type = ProgressionRules.TypeOf(floor);
            bool rooftop = ProgressionRules.IsRooftop(floor);

            float cx = challengeCard.x + 36;
            float cw = challengeCard.width - 72;

            // 대형 층 타이틀 + 층 유형 배지
            ShadowLabel(new Rect(cx, challengeCard.y + 40, cw - 130, 56), ProgressionRules.FloorName(floor), stFloorTitle);

            string typeStr = rooftop ? Loc.T("최종 보스", "Final Boss") : ProgressionRules.TypeName(type);
            Color typeCol = type == FloorType.Boss ? ColDanger : (type == FloorType.Elite ? ColActiveBlue : ColMuted);
            Rect typePill = new Rect(cx + cw - 116, challengeCard.y + 52, 116, 32);
            DrawSolid(typePill, new Color(typeCol.r, typeCol.g, typeCol.b, 0.16f));
            ShadowLabel(typePill, typeStr, stTag, typeCol);

            if (texDivider != null)
                GUI.DrawTexture(new Rect(cx, challengeCard.y + 116, cw, 12), texDivider, ScaleMode.StretchToFill);

            // 첫 클리어 보상 박스
            Rect rewardBox = new Rect(cx, challengeCard.y + 148, cw, 96);
            GUI.Box(rewardBox, GUIContent.none, stCard);
            if (rooftop)
            {
                ShadowLabel(new Rect(rewardBox.x + 20, rewardBox.y + 14, rewardBox.width - 40, 28), Loc.T("최종 목표", "Final Objective"), stSmall, ColGold);
                ShadowLabel(new Rect(rewardBox.x + 20, rewardBox.y + 44, rewardBox.width - 40, 32),
                    d.gameCleared ? Loc.T("게임 클리어 달성 완료", "Game Cleared") : Loc.T("옥상 보스를 처치하면 게임 클리어", "Defeat the Rooftop Boss to clear the game"), stBody, ColCream);
            }
            else
            {
                ProgressionRules.Reward(floor, out int essence, out int sigil);
                ShadowLabel(new Rect(rewardBox.x + 20, rewardBox.y + 12, rewardBox.width - 40, 26), Loc.T("첫 클리어 보상", "First Clear Reward"), stSmall, ColGold);
                float rx = rewardBox.x + 20;
                float ry = rewardBox.y + 44;
                if (texEssence != null) GUI.DrawTexture(new Rect(rx, ry, 30, 30), texEssence, ScaleMode.ScaleToFit);
                ShadowLabel(new Rect(rx + 36, ry - 2, 170, 34), Loc.T("정수 +", "Essence +") + essence, stBody, ColEssence);
                if (texSigil != null) GUI.DrawTexture(new Rect(rx + 220, ry, 30, 30), texSigil, ScaleMode.ScaleToFit);
                ShadowLabel(new Rect(rx + 256, ry - 2, 180, 34), Loc.T("각인석 +", "Sigil +") + sigil, stBody, ColGold);
            }

            // 상태 경고 배너 (실패 보정 / 보스 / 추천 능력)
            float wy = challengeCard.y + 264;
            if (d.currentFloorFailCount > 0)
            {
                int pct = 3 * Mathf.Min(d.currentFloorFailCount, 10);
                Rect warn = new Rect(cx, wy, cw, 46);
                DrawSolid(warn, new Color(ColWarn.r, ColWarn.g, ColWarn.b, 0.12f));
                DrawSolid(new Rect(warn.x, warn.y, 4, warn.height), ColWarn);
                ShadowLabel(new Rect(warn.x + 16, warn.y + 8, warn.width - 24, 30),
                    Loc.T("실패 보정 적용 중: 몬스터 능력치 -" + pct + "% (실패 " + d.currentFloorFailCount + "회)",
                          "Mercy Active: Enemy Stats -" + pct + "% (" + d.currentFloorFailCount + " Fails)"), stSmall, ColWarn);
                wy += 56;
            }
            else if (type == FloorType.Boss)
            {
                Rect warn = new Rect(cx, wy, cw, 46);
                DrawSolid(warn, new Color(ColDanger.r, ColDanger.g, ColDanger.b, 0.14f));
                DrawSolid(new Rect(warn.x, warn.y, 4, warn.height), ColDanger);
                ShadowLabel(new Rect(warn.x + 16, warn.y + 8, warn.width - 24, 30),
                    rooftop ? Loc.T("최종 보스가 기다리는 탑의 정상입니다.", "The summit where the final boss awaits.")
                            : Loc.T("강력한 보스가 대기 중인 층입니다.", "A powerful boss guards this floor."), stSmall, ColDanger);
                wy += 56;
            }

            AbilityType? recommended = ProgressionRules.RecommendedAbility(floor);
            if (recommended.HasValue)
            {
                bool owned = SaveManager.AbilityLevel(recommended.Value) > 0;
                Color rc = owned ? ColWarn : ColDanger;
                Rect warn = new Rect(cx, wy, cw, 46);
                DrawSolid(warn, new Color(rc.r, rc.g, rc.b, 0.14f));
                DrawSolid(new Rect(warn.x, warn.y, 4, warn.height), rc);
                ShadowLabel(new Rect(warn.x + 16, warn.y + 8, warn.width - 24, 30),
                    Loc.T("추천 능력: ", "Recommended: ") + AbilityRules.Name(recommended.Value) + (owned ? Loc.T("  (보유 중)", "  (Owned)") : Loc.T("  (미보유 — 필수)", "  (Unowned — Essential)")), stSmall, rc);
            }

            // 도전 시작 CTA 버튼
            if (DrawStyledButton(new Rect(cx, challengeCard.yMax - 122, cw, 86), Loc.T("도전 시작", "Enter Tower"), stBtnPrimary))
                StartFloor(false);

            // 하단: 연습 모드 & 훈련장 카드
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            Rect practiceCard = new Rect(80, 754, 620, 240);
#else
            Rect practiceCard = new Rect(80, 754, 620, 148);
#endif
            GUI.Box(practiceCard, GUIContent.none, stPanel);

            float px = practiceCard.x + 36;
            float pw = practiceCard.width - 72;
            ShadowLabel(new Rect(px, practiceCard.y + 24, pw, 28), Loc.T("연습 모드  (보상 없음)", "Practice Mode  (No Rewards)"), stSectionTitle, ColCream);

            bool hasPractice = d.highestFloor > 1;
            practiceFloor = Mathf.Clamp(practiceFloor, 1, Mathf.Max(1, d.highestFloor - 1));

            float rowY = practiceCard.y + 68;
            if (DrawStyledButton(new Rect(px, rowY, 56, 48), "<", stBtnSec, hasPractice))
            {
                practiceFloor = Mathf.Max(1, practiceFloor - 1);
                AudioManager.PlayUiClick();
            }

            GUI.Box(new Rect(px + 66, rowY, 190, 48), GUIContent.none, stCard);
            ShadowLabel(new Rect(px + 66, rowY + 8, 190, 32), hasPractice ? ProgressionRules.FloorName(practiceFloor) : Loc.T("미개방", "Locked"), stTag, hasPractice ? ColCream : ColMuted);

            if (DrawStyledButton(new Rect(px + 266, rowY, 56, 48), ">", stBtnSec, hasPractice))
            {
                practiceFloor = Mathf.Min(d.highestFloor - 1, practiceFloor + 1);
                AudioManager.PlayUiClick();
            }

            if (DrawStyledButton(new Rect(px + 338, rowY, pw - 338, 48), Loc.T("연습 시작", "Practice"), stBtnSec, hasPractice))
                StartFloor(true);

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (texDivider != null)
                GUI.DrawTexture(new Rect(px, practiceCard.y + 132, pw, 12), texDivider, ScaleMode.StretchToFill);

            if (DrawStyledButton(new Rect(px, practiceCard.y + 156, pw, 52), Loc.T("훈련장 입장", "Training Ground"), stBtnSec))
            {
                AudioManager.PlayUiStart();
                ScreenFader.LoadScene(arenaScene);
            }
#endif
        }

        void DrawRightColumn(SaveData d)
        {
            Rect panel = new Rect(728, 134, 1112, 860);
            GUI.Box(panel, GUIContent.none, stPanel);

            float x = panel.x + 34;
            float w = panel.width - 68;
            float topY = panel.y + 30;

            // 탭 버튼 + 전체 초기화
            if (GUI.Button(new Rect(x, topY, 220, 56), Loc.T("능력치 강화", "Stats"), tab == 0 ? stTabOn : stTabOff) && tab != 0)
            {
                tab = 0;
                notice = "";
                AudioManager.PlayUiClick();
            }
            if (GUI.Button(new Rect(x + 234, topY, 220, 56), Loc.T("특수 능력", "Abilities"), tab == 1 ? stTabOn : stTabOff) && tab != 1)
            {
                tab = 1;
                notice = "";
                AudioManager.PlayUiClick();
            }

            if (DrawStyledButton(new Rect(x + w - 180, topY + 4, 180, 48), Loc.T("전체 초기화", "Reset All"), stBtnSec))
            {
                if (tab == 0)
                {
                    int refund = SaveManager.ResetAllStats();
                    notice = refund > 0 ? Loc.T("모든 능력치를 초기화하여 정수 " + refund + " 환급", "Reset all stats — refunded " + refund + " Essence") : Loc.T("초기화할 능력치가 없습니다.", "No stats to reset.");
                    if (refund > 0) AudioManager.PlayUiReset();
                }
                else
                {
                    int refund = SaveManager.ResetAllAbilities();
                    notice = refund > 0 ? Loc.T("모든 특수 능력을 초기화하여 각인석 " + refund + " 환급", "Reset all abilities — refunded " + refund + " Sigils") : Loc.T("초기화할 특수 능력이 없습니다.", "No abilities to reset.");
                    if (refund > 0) AudioManager.PlayUiReset();
                }
            }

            if (texDivider != null)
                GUI.DrawTexture(new Rect(x, topY + 68, w, 12), texDivider, ScaleMode.StretchToFill);

            float listY = topY + 92;
            float listH = panel.yMax - listY - 58;

            if (tab == 0)
            {
                float cardH = 122f;
                float gap = 14f;
                for (int i = 0; i < ProgressionRules.StatCount; i++)
                {
                    DrawStatCard((StatType)i, new Rect(x, listY + i * (cardH + gap), w, cardH));
                }
            }
            else
            {
                int count = 0;
                foreach (AbilityType t in AbilityRules.DisplayOrder)
                    if (AbilityRules.Implemented(t)) count++;

                float cardH = 104f;
                float gap = 12f;
                float contentH = count * (cardH + gap) - gap;
                Rect viewRect = new Rect(x, listY, w, listH);
                Rect contentRect = new Rect(0, 0, w - 20f, Mathf.Max(listH, contentH));

                abilityScroll = GUI.BeginScrollView(viewRect, abilityScroll, contentRect, GUIStyle.none, stScrollV);
                float cy = 0f;
                foreach (AbilityType t in AbilityRules.DisplayOrder)
                {
                    if (!AbilityRules.Implemented(t)) continue;
                    DrawAbilityCard(t, new Rect(0, cy, contentRect.width, cardH));
                    cy += cardH + gap;
                }
                GUI.EndScrollView();
            }

            // 하단 환급/안내 토스트
            if (!string.IsNullOrEmpty(notice))
                ShadowLabel(new Rect(x, panel.yMax - 46, w, 30), notice, stSmall, ColGold);
        }

        void DrawStatCard(StatType s, Rect r)
        {
            GUI.Box(r, GUIContent.none, stCard);

            int lv = SaveManager.StatLevel(s);
            int max = ProgressionRules.MaxLevel(s);

            ShadowLabel(new Rect(r.x + 24, r.y + 18, 220, 32), ProgressionRules.Name(s), stCardTitle);
            ShadowLabel(new Rect(r.x + 24, r.y + 52, 130, 26), "Lv " + lv + " / " + max, stSmall, lv >= max ? ColGold : ColMuted);
            DrawProgressBar(new Rect(r.x + 152, r.y + 58, 180, 14), (float)lv / max, false);

            string effect = ProgressionRules.Effect(s, lv, config);
            if (lv < max) effect += "  →  " + ProgressionRules.Effect(s, lv + 1, config);
            ShadowLabel(new Rect(r.x + 365, r.y + 42, 320, 34), effect, stBody, lv > 0 ? ColCream : ColMuted);

            float btnY = r.y + 35;
            if (lv >= max)
            {
                ShadowLabel(new Rect(r.xMax - 350, btnY + 8, 192, 36), Loc.T("최대 달성", "MAX"), stTag, ColGold);
            }
            else
            {
                int cost = ProgressionRules.Cost(s, lv + 1);
                if (DrawCostButton(new Rect(r.xMax - 350, btnY, 192, 52), texEssence, Loc.T("정수", "Essence"), cost, SaveManager.CanUpgrade(s)))
                {
                    if (SaveManager.TryUpgrade(s)) AudioManager.PlayUiUpgrade();
                    notice = "";
                }
            }

            if (DrawStyledButton(new Rect(r.xMax - 144, btnY, 120, 52), Loc.T("초기화", "Reset"), stBtnSec, lv > 0))
            {
                int refund = SaveManager.ResetStat(s);
                if (refund > 0) AudioManager.PlayUiReset();
                notice = ProgressionRules.Name(s) + Loc.T(" 초기화 완료 — 정수 " + refund + " 환급", " reset — refunded " + refund + " Essence");
            }
        }

        void DrawAbilityCard(AbilityType t, Rect r)
        {
            bool isActive = AbilityRules.IsActive(t);
            GUI.Box(r, GUIContent.none, isActive ? stCardActive : stCard);

            int lv = SaveManager.AbilityLevel(t);

            // 액티브/패시브 태그
            Rect tagRect = new Rect(r.x + 20, r.y + 16, 78, 26);
            Color tagCol = isActive ? ColActiveBlue : ColMuted;
            DrawSolid(tagRect, new Color(tagCol.r, tagCol.g, tagCol.b, 0.16f));
            ShadowLabel(tagRect, isActive ? Loc.T("액티브", "Active") : Loc.T("패시브", "Passive"), stTag, tagCol);

            ShadowLabel(new Rect(r.x + 110, r.y + 13, 190, 32), AbilityRules.Name(t), stCardTitle);

            // 레벨 피프
            for (int i = 0; i < AbilityRules.MaxLevel; i++)
            {
                Rect pip = new Rect(r.x + 22 + i * 24, r.y + 56, 18, 18);
                DrawSolid(pip, i < lv ? (isActive ? ColActiveBlue : ColGold) : new Color(1f, 1f, 1f, 0.12f));
            }
            ShadowLabel(new Rect(r.x + 102, r.y + 52, 120, 26), lv == 0 ? Loc.T("잠김", "Locked") : "Lv " + lv + " / " + AbilityRules.MaxLevel, stSmall, lv > 0 ? ColGold : ColMuted);

            string effect = AbilityRules.Effect(t, lv);
            if (lv == 0) effect = AbilityRules.Kind(t) + "  |  Lv1: " + AbilityRules.Effect(t, 1);
            else if (lv < AbilityRules.MaxLevel) effect += "  →  " + AbilityRules.Effect(t, lv + 1);
            ShadowLabel(new Rect(r.x + 250, r.y + 34, r.width - 610, 36), effect, stSmall, lv > 0 ? ColCream : ColMuted);

            float btnY = r.y + 26;
            if (lv >= AbilityRules.MaxLevel)
            {
                ShadowLabel(new Rect(r.xMax - 350, btnY + 8, 192, 36), Loc.T("최대 달성", "MAX"), stTag, ColGold);
            }
            else
            {
                int cost = AbilityRules.Cost(lv + 1);
                if (DrawCostButton(new Rect(r.xMax - 350, btnY, 192, 52), texSigil, Loc.T("각인석", "Sigil"), cost, SaveManager.CanUpgradeAbility(t)))
                {
                    if (SaveManager.TryUpgradeAbility(t)) AudioManager.PlayUiUpgrade();
                    notice = "";
                }
            }

            if (DrawStyledButton(new Rect(r.xMax - 144, btnY, 120, 52), Loc.T("초기화", "Reset"), stBtnSec, lv > 0))
            {
                int refund = SaveManager.ResetAbility(t);
                if (refund > 0) AudioManager.PlayUiReset();
                notice = AbilityRules.Name(t) + Loc.T(" 초기화 완료 — 각인석 " + refund + " 환급", " reset — refunded " + refund + " Sigils");
            }
        }

        void DrawFooter()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            ShadowLabel(new Rect(80, 1020, 1760, 32),
                "개발용 단축키:  F9 재화 지급 (+1000 정수 / +20 각인석)   |   F10 · F11 도전 층 ±1   |   F12 저장 초기화",
                stSmall, new Color(0.65f, 0.65f, 0.70f, 0.75f));
#endif
        }

        void StartFloor(bool practice)
        {
            AudioManager.PlayUiStart();
            GameSession.IsPractice = practice;
            GameSession.PracticeFloor = practiceFloor;
            ScreenFader.LoadScene(floorScene);
        }
    }
}
