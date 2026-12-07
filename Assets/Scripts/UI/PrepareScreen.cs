using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace TowerClimb
{
    /// <summary>
    /// 준비화면 (02_CoreLoop 2.1): 도전 층 표시, 재화, 능력치 강화·초기화, 특수 능력 해금·레벨업·초기화, 도전 시작, 연습 모드.
    /// 지금은 IMGUI로 그린다. 아직 구현되지 않은 특수 능력은 목록에 나오지 않는다(AbilityRules.Implemented).
    /// </summary>
    public class PrepareScreen : MonoBehaviour
    {
        public PlayerConfig config;
        public string floorScene = "Floor_Tower";
        public string arenaScene = "Proto_Arena";

        GUIStyle title, big, mid, small, center, tabBtn;
        int practiceFloor;
        int tab;   // 0 능력치, 1 특수 능력
        string notice = "";

        void Start()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            Time.timeScale = 1f;
            GameSession.IsPractice = false;
            practiceFloor = Mathf.Max(1, SaveManager.Data.highestFloor - 1);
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

        void Fill(Rect r, Color c)
        {
            Color old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = old;
        }

        void OnGUI()
        {
            if (title == null)
            {
                title = UiFont.Make(34, TextAnchor.MiddleLeft, FontStyle.Bold);
                big = UiFont.Make(26, TextAnchor.MiddleLeft, FontStyle.Bold);
                mid = UiFont.Make(20, TextAnchor.MiddleLeft);
                small = UiFont.Make(16, TextAnchor.MiddleLeft);
                center = UiFont.Make(20, TextAnchor.MiddleCenter);
                foreach (var s in new[] { title, big, mid, small, center }) s.normal.textColor = Color.white;
                tabBtn = new GUIStyle(GUI.skin.button) { fontSize = 18, alignment = TextAnchor.MiddleCenter };
                if (UiFont.Korean != null) tabBtn.font = UiFont.Korean;
            }

            SaveData d = SaveManager.Data;
            float w = Screen.width, h = Screen.height;
            Fill(new Rect(0, 0, w, h), new Color(0.07f, 0.08f, 0.11f));

            float left = Mathf.Max(30f, w * 0.5f - 560f);
            float top = 24f;

            GUI.Label(new Rect(left, top, 600, 44), "준비", title);
            GUI.Label(new Rect(left + 700, top, 220, 36), "정수  " + d.upgradeCurrency, big);
            GUI.Label(new Rect(left + 930, top, 220, 36), "각인석  " + d.unlockCurrency, big);

            // 도전 층 정보
            FloorType type = ProgressionRules.TypeOf(d.currentFloor);
            Fill(new Rect(left, top + 60, 1120, 110), new Color(1, 1, 1, 0.06f));
            bool rooftop = ProgressionRules.IsRooftop(d.currentFloor);
            GUI.Label(new Rect(left + 20, top + 66, 500, 40),
                ProgressionRules.FloorName(d.currentFloor) + "  (" + (rooftop ? "최종 보스" : ProgressionRules.TypeName(type)) + ")", big);
            ProgressionRules.Reward(d.currentFloor, out int essence, out int sigil);
            string rewardText = rooftop ? (d.gameCleared ? "게임 클리어 달성" : "클리어하면 게임 클리어") : "첫 클리어 보상: 정수 " + essence + ", 각인석 " + sigil;
            GUI.Label(new Rect(left + 20, top + 106, 760, 30), rewardText + "     최고 도달 층 " + ProgressionRules.FloorName(Mathf.Min(d.highestFloor, ProgressionRules.RooftopFloor)), small);
            if (d.currentFloorFailCount > 0)
            {
                int pct = 3 * Mathf.Min(d.currentFloorFailCount, 10);
                GUI.color = new Color(1f, 0.85f, 0.4f);
                GUI.Label(new Rect(left + 20, top + 134, 700, 30), "몬스터 능력치 -" + pct + "% (실패 " + d.currentFloorFailCount + "회)", small);
                GUI.color = Color.white;
            }
            else if (type == FloorType.Boss)
            {
                GUI.color = new Color(1f, 0.5f, 0.4f);
                GUI.Label(new Rect(left + 20, top + 134, 700, 30), "보스 층입니다", small);
                GUI.color = Color.white;
            }

            // 추천 능력 (04 8.0, B5): 일격으로만 파훼되는 패턴이 있는 보스 층
            AbilityType? recommended = ProgressionRules.RecommendedAbility(d.currentFloor);
            if (recommended.HasValue)
            {
                bool owned = SaveManager.AbilityLevel(recommended.Value) > 0;
                GUI.color = owned ? new Color(1f, 0.85f, 0.4f) : new Color(1f, 0.35f, 0.3f);
                GUI.Label(new Rect(left + 380, top + 134, 440, 30),
                    "추천 능력: " + AbilityRules.Name(recommended.Value) + (owned ? "" : "  (아직 없음 — 필수)"), small);
                GUI.color = Color.white;
            }

            if (GUI.Button(new Rect(left + 840, top + 80, 260, 70), "도전 시작", center))
                StartFloor(false);

            // 연습 모드와 훈련장
            float y = top + 182;
            GUI.Label(new Rect(left, y, 330, 34), "연습 모드 (보상 없음)", mid);
            bool hasPractice = d.highestFloor > 1;
            GUI.enabled = hasPractice;
            practiceFloor = Mathf.Clamp(practiceFloor, 1, Mathf.Max(1, d.highestFloor - 1));
            if (GUI.Button(new Rect(left + 260, y, 40, 34), "<", center)) practiceFloor = Mathf.Max(1, practiceFloor - 1);
            GUI.Label(new Rect(left + 305, y, 110, 34), hasPractice ? ProgressionRules.FloorName(practiceFloor) : "-", center);
            if (GUI.Button(new Rect(left + 420, y, 40, 34), ">", center)) practiceFloor = Mathf.Min(d.highestFloor - 1, practiceFloor + 1);
            if (GUI.Button(new Rect(left + 480, y, 140, 34), "연습 시작", small)) StartFloor(true);
            GUI.enabled = true;
            if (GUI.Button(new Rect(left + 940, y, 180, 34), "훈련장", small)) SceneManager.LoadScene(arenaScene);

            // 탭
            y += 54;
            if (GUI.Toggle(new Rect(left, y, 180, 38), tab == 0, "능력치 강화", tabBtn) && tab != 0) { tab = 0; notice = ""; }
            if (GUI.Toggle(new Rect(left + 190, y, 180, 38), tab == 1, "특수 능력", tabBtn) && tab != 1) { tab = 1; notice = ""; }

            string resetLabel = tab == 0 ? "전체 초기화" : "전체 초기화";
            if (GUI.Button(new Rect(left + 940, y, 180, 38), resetLabel, small))
            {
                if (tab == 0)
                {
                    int refund = SaveManager.ResetAllStats();
                    notice = refund > 0 ? "정수 " + refund + " 환급" : "";
                }
                else
                {
                    int refund = SaveManager.ResetAllAbilities();
                    notice = refund > 0 ? "각인석 " + refund + " 환급" : "";
                }
            }

            y += 48;
            if (tab == 0)
            {
                for (int i = 0; i < ProgressionRules.StatCount; i++)
                {
                    DrawStatRow((StatType)i, left, y);
                    y += 52;
                }
            }
            else
            {
                foreach (AbilityType t in AbilityRules.DisplayOrder)
                {
                    if (!AbilityRules.Implemented(t)) continue;
                    DrawAbilityRow(t, left, y);
                    y += 52;
                }
            }

            if (notice.Length > 0)
                GUI.Label(new Rect(left, y + 6, 700, 30), notice, small);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            GUI.color = new Color(1, 1, 1, 0.45f);
            GUI.Label(new Rect(left, h - 34, 1100, 28), "개발용: F9 재화 지급 / F10·F11 도전 층 ±1 / F12 저장 삭제", small);
            GUI.color = Color.white;
#endif
        }

        void DrawStatRow(StatType s, float x, float y)
        {
            int lv = SaveManager.StatLevel(s);
            int max = ProgressionRules.MaxLevel(s);
            Fill(new Rect(x, y, 1120, 46), new Color(1, 1, 1, 0.05f));
            GUI.Label(new Rect(x + 14, y + 6, 170, 34), ProgressionRules.Name(s), mid);
            GUI.Label(new Rect(x + 190, y + 6, 130, 34), "Lv " + lv + " / " + max, mid);

            string effect = ProgressionRules.Effect(s, lv, config);
            if (lv < max) effect += "  →  " + ProgressionRules.Effect(s, lv + 1, config);
            GUI.Label(new Rect(x + 330, y + 6, 420, 34), effect, small);

            if (lv >= max)
            {
                GUI.Label(new Rect(x + 770, y + 6, 140, 34), "최대", mid);
            }
            else
            {
                int cost = ProgressionRules.Cost(s, lv + 1);
                GUI.enabled = SaveManager.CanUpgrade(s);
                if (GUI.Button(new Rect(x + 760, y + 6, 170, 34), "강화  (" + cost + ")", small))
                {
                    SaveManager.TryUpgrade(s);
                    notice = "";
                }
                GUI.enabled = true;
            }

            GUI.enabled = lv > 0;
            if (GUI.Button(new Rect(x + 950, y + 6, 150, 34), "초기화", small))
            {
                int refund = SaveManager.ResetStat(s);
                notice = "정수 " + refund + " 환급";
            }
            GUI.enabled = true;
        }

        void DrawAbilityRow(AbilityType t, float x, float y)
        {
            int lv = SaveManager.AbilityLevel(t);
            // 액티브(조작이 달라지는 능력)는 푸른 줄, 패시브는 회색 줄로 구분한다
            Fill(new Rect(x, y, 1120, 46), AbilityRules.IsActive(t) ? new Color(0.35f, 0.6f, 1f, 0.10f) : new Color(1, 1, 1, 0.05f));
            Fill(new Rect(x, y, 4, 46), AbilityRules.IsActive(t) ? new Color(0.4f, 0.7f, 1f, 0.9f) : new Color(1, 1, 1, 0.25f));
            GUI.Label(new Rect(x + 14, y + 6, 130, 34), AbilityRules.Name(t), mid);
            GUI.Label(new Rect(x + 150, y + 6, 190, 34), lv == 0 ? "잠김" : "Lv " + lv + " / " + AbilityRules.MaxLevel, mid);

            string effect = AbilityRules.Effect(t, lv);
            if (lv < AbilityRules.MaxLevel) effect += (lv == 0 ? "" : "  →  ") + (lv == 0 ? "" : AbilityRules.Effect(t, lv + 1));
            if (lv == 0) effect = AbilityRules.Kind(t) + "   (Lv1: " + AbilityRules.Effect(t, 1) + ")";
            GUI.Label(new Rect(x + 330, y + 6, 430, 34), effect, small);

            if (lv >= AbilityRules.MaxLevel)
            {
                GUI.Label(new Rect(x + 770, y + 6, 140, 34), "최대", mid);
            }
            else
            {
                int cost = AbilityRules.Cost(lv + 1);
                GUI.enabled = SaveManager.CanUpgradeAbility(t);
                if (GUI.Button(new Rect(x + 760, y + 6, 170, 34), (lv == 0 ? "해금" : "강화") + "  (" + cost + ")", small))
                {
                    SaveManager.TryUpgradeAbility(t);
                    notice = "";
                }
                GUI.enabled = true;
            }

            GUI.enabled = lv > 0;
            if (GUI.Button(new Rect(x + 950, y + 6, 150, 34), "초기화", small))
            {
                int refund = SaveManager.ResetAbility(t);
                notice = "각인석 " + refund + " 환급";
            }
            GUI.enabled = true;
        }

        void StartFloor(bool practice)
        {
            GameSession.IsPractice = practice;
            GameSession.PracticeFloor = practiceFloor;
            SceneManager.LoadScene(floorScene);
        }
    }
}
