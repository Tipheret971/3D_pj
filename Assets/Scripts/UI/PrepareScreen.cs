using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace TowerClimb
{
    /// <summary>
    /// 준비화면 (02_CoreLoop 2.1): 도전 층 표시, 재화, 능력치 강화·초기화, 도전 시작, 연습 모드.
    /// 지금은 IMGUI로 그린다. 특수 능력 해금·레벨업(abilityLevels)은 M4에서 추가한다.
    /// </summary>
    public class PrepareScreen : MonoBehaviour
    {
        public PlayerConfig config;
        public string floorScene = "Floor_Tower";
        public string arenaScene = "Proto_Arena";

        GUIStyle title, big, mid, small, center;
        int practiceFloor;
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
            if (kb.f10Key.wasPressedThisFrame) { d.currentFloor++; d.highestFloor = Mathf.Max(d.highestFloor, d.currentFloor); d.currentFloorFailCount = 0; SaveManager.Save(); }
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
            }

            SaveData d = SaveManager.Data;
            float w = Screen.width, h = Screen.height;
            Fill(new Rect(0, 0, w, h), new Color(0.07f, 0.08f, 0.11f));

            float left = Mathf.Max(30f, w * 0.5f - 560f);
            float top = 24f;

            GUI.Label(new Rect(left, top, 600, 44), "준비", title);
            GUI.Label(new Rect(left + 700, top, 220, 36), "정수  " + d.upgradeCurrency, big);
            GUI.Label(new Rect(left + 930, top, 220, 36), "각인석  " + d.unlockCurrency, big);

            FloorType type = ProgressionRules.TypeOf(d.currentFloor);
            Fill(new Rect(left, top + 60, 1120, 110), new Color(1, 1, 1, 0.06f));
            GUI.Label(new Rect(left + 20, top + 66, 500, 40), d.currentFloor + "층  (" + ProgressionRules.TypeName(type) + ")", big);
            ProgressionRules.Reward(d.currentFloor, out int essence, out int sigil);
            GUI.Label(new Rect(left + 20, top + 106, 760, 30), "첫 클리어 보상: 정수 " + essence + ", 각인석 " + sigil + "     최고 도달 층 " + d.highestFloor, small);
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

            if (GUI.Button(new Rect(left + 840, top + 80, 260, 70), "도전 시작", center))
                StartFloor(false);

            float y = top + 195;
            GUI.Label(new Rect(left, y, 400, 34), "능력치 강화", big);
            if (GUI.Button(new Rect(left + 940, y, 180, 32), "전체 초기화", small))
            {
                int refund = SaveManager.ResetAllStats();
                notice = refund > 0 ? "정수 " + refund + " 환급" : "";
            }
            y += 40;
            for (int i = 0; i < ProgressionRules.StatCount; i++)
            {
                DrawStatRow((StatType)i, left, y);
                y += 52;
            }

            y += 12;
            GUI.Label(new Rect(left, y, 330, 34), "연습 모드 (보상 없음)", big);
            bool hasPractice = d.highestFloor > 1;
            GUI.enabled = hasPractice;
            practiceFloor = Mathf.Clamp(practiceFloor, 1, Mathf.Max(1, d.highestFloor - 1));
            if (GUI.Button(new Rect(left + 340, y, 40, 34), "<", center)) practiceFloor = Mathf.Max(1, practiceFloor - 1);
            GUI.Label(new Rect(left + 385, y, 110, 34), hasPractice ? practiceFloor + "층" : "-", center);
            if (GUI.Button(new Rect(left + 500, y, 40, 34), ">", center)) practiceFloor = Mathf.Min(d.highestFloor - 1, practiceFloor + 1);
            if (GUI.Button(new Rect(left + 560, y, 140, 34), "연습 시작", small)) StartFloor(true);
            GUI.enabled = true;
            if (GUI.Button(new Rect(left + 940, y, 180, 34), "훈련장", small)) SceneManager.LoadScene(arenaScene);

            if (notice.Length > 0)
                GUI.Label(new Rect(left, y + 44, 700, 30), notice, small);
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

        void StartFloor(bool practice)
        {
            GameSession.IsPractice = practice;
            GameSession.PracticeFloor = practiceFloor;
            SceneManager.LoadScene(floorScene);
        }
    }
}
