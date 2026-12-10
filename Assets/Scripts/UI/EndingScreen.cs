using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TowerClimb
{
    /// <summary>
    /// 51층(옥상) 클리어 후 표시되는 간단한 엔딩 및 크레딧 화면.
    /// 타이틀 화면으로 이동하거나 결과 화면(준비화면)으로 계속할 수 있다.
    /// </summary>
    public class EndingScreen : MonoBehaviour
    {
        static EndingScreen instance;

        public static bool IsOpen => instance != null && instance.open;

        bool open;
        float elapsed;
        Action onClose;
        string titleScene = "Title";

        static EndingScreen Ensure()
        {
            if (instance != null) return instance;
            var go = new GameObject("EndingScreen");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<EndingScreen>();
            return instance;
        }

        public static void Show(Action onClose = null, string titleScene = "Title")
        {
            EndingScreen scr = Ensure();
            scr.open = true;
            scr.elapsed = 0f;
            scr.onClose = onClose;
            scr.titleScene = string.IsNullOrEmpty(titleScene) ? "Title" : titleScene;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        void Update()
        {
            if (!open) return;
            elapsed += Mathf.Min(Time.unscaledDeltaTime, 0.05f);

            Keyboard kb = Keyboard.current;
            if (elapsed >= 0.6f && kb != null && kb.escapeKey.wasPressedThisFrame && !ScreenFader.IsTransitioning)
            {
                AudioManager.PlayUiClick();
                CloseContinue();
            }
        }

        void CloseContinue()
        {
            if (!open) return;
            open = false;
            Action cb = onClose;
            onClose = null;
            cb?.Invoke();
        }

        void CloseAndGoTitle()
        {
            if (!open || ScreenFader.IsTransitioning) return;
            string scene = titleScene;
            onClose = null;
            ScreenFader.LoadScene(scene, beforeLoad: () =>
            {
                open = false;
                Projectile.DestroyAll();
                SwordWave.DestroyAll();
                AoeZone.DestroyAll();
                Meteor.DestroyAll();
                ShockRing.DestroyAll();
                DarkRift.DestroyAll();
                CrossWave.DestroyAll();
                DarkOrb.DestroyAll();
                CombatVfx.DestroyAll();
            });
        }

        void OnGUI()
        {
            if (!open) return;

            GUI.depth = -45;
            Matrix4x4 prev = HudSkin.Begin();
            float vw = HudSkin.VW, vh = HudSkin.VH;
            float fade = Mathf.Clamp01(elapsed / 0.8f);

            Texture2D bg = HudSkin.Tex("UI/prepare_bg");
            if (bg != null)
            {
                Color old = GUI.color;
                GUI.color = new Color(0.28f, 0.28f, 0.34f, fade);
                GUI.DrawTexture(new Rect(0, 0, vw, vh), bg, ScaleMode.ScaleAndCrop);
                GUI.color = old;
            }
            HudSkin.Fill(new Rect(0, 0, vw, vh), new Color(0f, 0f, 0f, 0.78f * fade));

            Color goldA = new Color(HudSkin.Gold.r, HudSkin.Gold.g, HudSkin.Gold.b, fade);
            Color creamA = new Color(HudSkin.Cream.r, HudSkin.Cream.g, HudSkin.Cream.b, fade);
            Color mutedA = new Color(HudSkin.Muted.r, HudSkin.Muted.g, HudSkin.Muted.b, fade);

            // 상단 타이틀
            HudSkin.Text(new Rect(0, 110f, vw, 30f), Loc.T("REQUIEM", "THE WITCH'S SPIRE"), 20, TextAnchor.MiddleCenter, goldA, FontStyle.Bold);
            HudSkin.Text(new Rect(0, 144f, vw, 82f), Loc.T("레퀴엠", "REQUIEM"), 64, TextAnchor.MiddleCenter, creamA, FontStyle.Bold);

            Texture2D div = HudSkin.Tex("UI/divider_ornament");
            if (div != null)
            {
                Color old = GUI.color;
                GUI.color = new Color(1f, 1f, 1f, fade);
                GUI.DrawTexture(new Rect(vw * 0.5f - 280f, 240f, 560f, 14f), div, ScaleMode.StretchToFill);
                GUI.color = old;
            }

            // 중앙 에필로그 & 크레딧 패널
            Rect box = new Rect(vw * 0.5f - 460f, 286f, 920f, 500f);
            HudSkin.Box(box, HudSkin.PanelStyle);

            HudSkin.TextWrapped(new Rect(box.x + 60f, box.y + 42f, box.width - 120f, 70f),
                Loc.T("검은 안개가 걷히고, 탑은 조용히 사라졌다.", "The dark mist cleared, and the tower quietly faded away."),
                24, TextAnchor.MiddleCenter, goldA, FontStyle.Bold);

            if (div != null)
                GUI.DrawTexture(new Rect(box.x + 180f, box.y + 126f, box.width - 360f, 12f), div, ScaleMode.StretchToFill);

            float y = box.y + 162f;
            DrawCreditRow(box, y, Loc.T("기획 · 개발", "Design & Development"), "Tiphereth971", mutedA, creamA);
            y += 66f;
            DrawCreditRow(box, y, Loc.T("게임 엔진", "Game Engine"), "Unity", mutedA, creamA);
            y += 66f;
            DrawCreditRow(box, y, Loc.T("3D 모델 · 사운드", "3D Assets & Sound"), "VARCO 3D · VARCO Sound", mutedA, creamA);
            y += 66f;
            DrawCreditRow(box, y, Loc.T("스토리 컷신", "Story Cutscenes"), "Google Flow", mutedA, creamA);

            HudSkin.Text(new Rect(box.x + 40f, box.yMax - 74f, box.width - 80f, 40f),
                Loc.T("플레이해 주셔서 감사합니다.", "Thank you for playing."),
                24, TextAnchor.MiddleCenter, goldA, FontStyle.Bold);

            // 하단 버튼 (1.2초 후 활성)
            if (elapsed >= 1.2f)
            {
                bool prevEnabled = GUI.enabled;
                if (ScreenFader.IsTransitioning) GUI.enabled = false;

                float bw = 260f, bh = 56f, gap = 28f;
                float bx = vw * 0.5f - bw - gap * 0.5f;
                float by = box.yMax + 42f;

                if (GUI.Button(new Rect(bx, by, bw, bh), Loc.T("타이틀로", "Return to Title"), HudSkin.ButtonSecondary))
                {
                    AudioManager.PlayUiClick();
                    CloseAndGoTitle();
                }
                if (GUI.Button(new Rect(bx + bw + gap, by, bw, bh), Loc.T("계속하기", "Continue"), HudSkin.ButtonPrimary))
                {
                    AudioManager.PlayUiClick();
                    CloseContinue();
                }

                GUI.enabled = prevEnabled;
            }

            GUI.matrix = prev;
        }

        static void DrawCreditRow(Rect box, float y, string role, string credit, Color roleCol, Color creditCol)
        {
            HudSkin.Text(new Rect(box.x + 80f, y, 320f, 38f), role, 20, TextAnchor.MiddleRight, roleCol);
            HudSkin.Text(new Rect(box.x + 430f, y, 410f, 38f), credit, 22, TextAnchor.MiddleLeft, creditCol, FontStyle.Bold);
        }
    }
}
