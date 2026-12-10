using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TowerClimb
{
    /// <summary>타이틀 화면(Title.unity): 이어하기/새로 시작/게임 시작, 설정, 게임 종료.</summary>
    public class TitleScreen : MonoBehaviour
    {
        public string prepareScene = "Prepare";
        bool confirmNewGame;

        void Start()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            Time.timeScale = 1f;
            GameSettings.Load();
            AudioManager.PlayBgm("bgm_prepare", 0.38f);
            AudioManager.StopAmbience();
        }

        void OnGUI()
        {
            if (CutscenePlayer.IsPlaying) return;

            GUI.depth = 0;
            Texture2D bg = HudSkin.Tex("UI/prepare_bg");
            if (bg != null)
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), bg, ScaleMode.ScaleAndCrop);
            else
                HudSkin.Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(0.05f, 0.05f, 0.08f));

            Matrix4x4 prev = HudSkin.Begin();
            float vw = HudSkin.VW, vh = HudSkin.VH;

            HudSkin.Fill(new Rect(0, 0, vw, vh), new Color(0f, 0f, 0f, 0.42f));

            // 중앙 상단 타이틀
            HudSkin.Text(new Rect(0, vh * 0.16f, vw, 34f), "TOWER OF BLACK MAGIC", 20, TextAnchor.MiddleCenter, HudSkin.Gold, FontStyle.Bold);
            HudSkin.Text(new Rect(0, vh * 0.21f, vw, 96f), "흑마법의 탑", 74, TextAnchor.MiddleCenter, HudSkin.Cream, FontStyle.Bold);
            Texture2D div = HudSkin.Tex("UI/divider_ornament");
            if (div != null) GUI.DrawTexture(new Rect(vw * 0.5f - 280f, vh * 0.32f, 560f, 16f), div, ScaleMode.StretchToFill);

            bool prevEnabled = GUI.enabled;
            if (SettingsOverlay.IsOpen || confirmNewGame) GUI.enabled = false;

            bool hasSave = File.Exists(SaveManager.FilePath);
            float bw = 320f, bh = 64f, bx = vw * 0.5f - bw * 0.5f, by = vh * 0.45f;

            if (hasSave)
            {
                if (GUI.Button(new Rect(bx, by, bw, 74f), "이어하기", HudSkin.ButtonPrimary))
                {
                    AudioManager.PlayUiStart();
                    SceneManager.LoadScene(prepareScene);
                }
                by += 92f;
                if (GUI.Button(new Rect(bx, by, bw, bh), "새로 시작", HudSkin.ButtonSecondary))
                {
                    AudioManager.PlayUiClick();
                    confirmNewGame = true;
                }
                by += 78f;
            }
            else
            {
                if (GUI.Button(new Rect(bx, by, bw, 74f), "게임 시작", HudSkin.ButtonPrimary))
                {
                    AudioManager.PlayUiStart();
                    CutscenePlayer.PlayIfUnseen("opening", () => SceneManager.LoadScene(prepareScene));
                }
                by += 92f;
            }

            if (GUI.Button(new Rect(bx, by, bw, bh), "설정", HudSkin.ButtonSecondary))
                SettingsOverlay.Open();
            by += 78f;

            if (GUI.Button(new Rect(bx, by, bw, bh), "게임 종료", HudSkin.ButtonSecondary))
            {
                AudioManager.PlayUiClick();
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#else
                Application.Quit();
#endif
            }

            GUI.enabled = prevEnabled;

            if (confirmNewGame) DrawConfirmNewGame(vw, vh);

            GUI.matrix = prev;

            SettingsOverlay.Draw();
        }

        void DrawConfirmNewGame(float vw, float vh)
        {
            HudSkin.Fill(new Rect(0, 0, vw, vh), new Color(0f, 0f, 0f, 0.65f));
            Rect p = new Rect(vw * 0.5f - 280f, vh * 0.5f - 140f, 560f, 280f);
            HudSkin.Box(p, HudSkin.PanelStyle);

            HudSkin.Text(new Rect(p.x + 24f, p.y + 32f, p.width - 48f, 40f), "새로 시작", 30, TextAnchor.MiddleCenter, HudSkin.Gold, FontStyle.Bold);
            HudSkin.TextWrapped(new Rect(p.x + 36f, p.y + 84f, p.width - 72f, 70f),
                "기존 저장 데이터가 초기화되고 처음부터 시작합니다.\n계속하시겠습니까?", 19, TextAnchor.MiddleCenter, HudSkin.Cream);

            if (GUI.Button(new Rect(p.x + 48f, p.yMax - 82f, 210f, 52f), "취소", HudSkin.ButtonSecondary))
            {
                AudioManager.PlayUiClick();
                confirmNewGame = false;
            }
            if (GUI.Button(new Rect(p.xMax - 258f, p.yMax - 82f, 210f, 52f), "확인", HudSkin.ButtonPrimary))
            {
                AudioManager.PlayUiStart();
                confirmNewGame = false;
                SaveManager.DeleteAll();
                CutscenePlayer.PlayIfUnseen("opening", () => SceneManager.LoadScene(prepareScene));
            }
        }
    }
}
