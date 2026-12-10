using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TowerClimb
{
    /// <summary>타이틀·준비·일시정지 화면 공용 설정 모달(볼륨, 마우스 감도, 키 설정).</summary>
    public static class SettingsOverlay
    {
        public static bool IsOpen { get; private set; }
        static int rebindIndex = -1; // 0: 공격, 1: 점프, 2: 대시, 3: 패링, 4: 일격

        public static void Open()
        {
            GameSettings.Load();
            rebindIndex = -1;
            IsOpen = true;
            AudioManager.PlayUiClick();
        }

        public static void Close()
        {
            if (!IsOpen) return;
            rebindIndex = -1;
            IsOpen = false;
            GameSettings.Save();
            GameSettings.Apply();
            AudioManager.PlayUiClick();
        }

        public static void Draw()
        {
            if (!IsOpen) return;

            if (rebindIndex >= 0) PollRebind();

            GUI.depth = -20;
            Matrix4x4 prev = HudSkin.Begin();
            float vw = HudSkin.VW, vh = HudSkin.VH;

            HudSkin.Fill(new Rect(0, 0, vw, vh), new Color(0f, 0f, 0f, 0.72f));

            Rect p = new Rect(vw * 0.5f - 360f, vh * 0.5f - 360f, 720f, 720f);
            HudSkin.Box(p, HudSkin.PanelStyle);

            float x = p.x + 44f;
            float w = p.width - 88f;
            HudSkin.Text(new Rect(x, p.y + 26f, w, 46f), Loc.T("설정", "Settings"), 34, TextAnchor.MiddleCenter, HudSkin.Gold, FontStyle.Bold);

            Texture2D div = HudSkin.Tex("UI/divider_ornament");
            if (div != null) GUI.DrawTexture(new Rect(x + 60f, p.y + 78f, w - 120f, 12f), div, ScaleMode.StretchToFill);

            var d = GameSettings.Data;
            float y = p.y + 108f;

            // 1. 사운드 & 감도 슬라이더
            bool changed = false;
            changed |= DrawSliderRow(x, y, w, Loc.T("배경음 (BGM)", "BGM Volume"), ref d.bgmVolume, 0f, 1f, v => Mathf.RoundToInt(v * 100f) + "%");
            y += 56f;
            changed |= DrawSliderRow(x, y, w, Loc.T("효과음 (SFX)", "SFX Volume"), ref d.sfxVolume, 0f, 1f, v => Mathf.RoundToInt(v * 100f) + "%");
            y += 56f;
            changed |= DrawSliderRow(x, y, w, Loc.T("마우스 감도", "Mouse Sensitivity"), ref d.mouseSensitivity, 0.2f, 3.0f, v => v.ToString("0.00") + "x");
            if (changed) GameSettings.ApplyAudioOnly();

            y += 56f;
            HudSkin.Text(new Rect(x, y, 200f, 36f), Loc.T("화면 모드", "Display Mode"), 20, TextAnchor.MiddleLeft, HudSkin.Cream);
            float btnW = (w - 220f) * 0.5f;
            if (GUI.Button(new Rect(x + 210f, y, btnW, 38f), Loc.T("전체화면", "Fullscreen"), d.fullscreen ? HudSkin.ButtonPrimary : HudSkin.ButtonSecondary))
            {
                d.fullscreen = true;
                GameSettings.ApplyDisplay();
                GameSettings.Save();
                AudioManager.PlayUiClick();
            }
            if (GUI.Button(new Rect(x + 220f + btnW, y, btnW, 38f), Loc.T("창모드", "Windowed"), !d.fullscreen ? HudSkin.ButtonPrimary : HudSkin.ButtonSecondary))
            {
                d.fullscreen = false;
                GameSettings.ApplyDisplay();
                GameSettings.Save();
                AudioManager.PlayUiClick();
            }

            y += 64f;
            if (div != null) GUI.DrawTexture(new Rect(x + 60f, y - 10f, w - 120f, 10f), div, ScaleMode.StretchToFill);

            // 2. 조작 키 설정
            HudSkin.Text(new Rect(x, y + 6f, w, 28f), Loc.T("조작 키 설정  (클릭 후 새 키 또는 마우스 버튼 입력, ESC 취소)", "Key Bindings  (Click and press a key or mouse button, ESC to cancel)"), 16, TextAnchor.MiddleLeft, HudSkin.Gold, FontStyle.Bold);
            y += 42f;

            y = DrawBindRow(x, y, w, 0, Loc.T("기본 공격", "Basic Attack"), d.attackBinding);
            y = DrawBindRow(x, y, w, 1, Loc.T("점프 / 2단 점프", "Jump / Double Jump"), d.jumpBinding);
            y = DrawBindRow(x, y, w, 2, Loc.T("대시", "Dash"), d.dashBinding);
            y = DrawBindRow(x, y, w, 3, Loc.T("패링", "Parry"), d.parryBinding);
            y = DrawBindRow(x, y, w, 4, Loc.T("일격", "Heavy Strike"), d.strikeBinding);

            // 3. 하단 버튼
            float by = p.yMax - 82f;
            if (GUI.Button(new Rect(x, by, 210f, 52f), Loc.T("기본값 복원", "Reset Defaults"), HudSkin.ButtonSecondary))
            {
                rebindIndex = -1;
                GameSettings.ResetDefaults();
                AudioManager.PlayUiReset();
            }
            if (GUI.Button(new Rect(p.xMax - 44f - 220f, by, 220f, 52f), Loc.T("저장 및 닫기", "Save & Close"), HudSkin.ButtonPrimary))
            {
                Close();
            }

            GUI.matrix = prev;
        }

        static bool DrawSliderRow(float x, float y, float w, string label, ref float val, float min, float max, Func<float, string> fmt)
        {
            HudSkin.Text(new Rect(x, y, 200f, 36f), label, 20, TextAnchor.MiddleLeft, HudSkin.Cream);
            Rect bar = new Rect(x + 210f, y + 11f, w - 310f, 14f);
            float ratio = Mathf.InverseLerp(min, max, val);
            HudSkin.Bar(bar, ratio, HudSkin.Gold);

            float next = GUI.HorizontalSlider(new Rect(bar.x - 4f, y + 8f, bar.width + 8f, 24f), val, min, max, GUIStyle.none, GUIStyle.none);
            // 드래그·클릭 직접 처리
            Event e = Event.current;
            if ((e.type == EventType.MouseDown || e.type == EventType.MouseDrag) && e.button == 0)
            {
                Rect hit = new Rect(bar.x - 6f, y, bar.width + 12f, 36f);
                if (hit.Contains(e.mousePosition))
                {
                    next = Mathf.Lerp(min, max, Mathf.Clamp01((e.mousePosition.x - bar.x) / bar.width));
                    e.Use();
                }
            }

            HudSkin.Text(new Rect(x + w - 90f, y, 90f, 36f), fmt(next), 19, TextAnchor.MiddleRight, HudSkin.Gold, FontStyle.Bold);
            if (!Mathf.Approximately(next, val))
            {
                val = next;
                return true;
            }
            return false;
        }

        static float DrawBindRow(float x, float y, float w, int idx, string label, string currentBinding)
        {
            HudSkin.Text(new Rect(x + 8f, y, 260f, 40f), label, 19, TextAnchor.MiddleLeft, HudSkin.Cream);
            bool waiting = rebindIndex == idx;
            string btnText = waiting ? Loc.T("입력 대기 중...", "Press any key...") : GameSettings.DisplayName(currentBinding);
            GUIStyle st = waiting ? HudSkin.ButtonPrimary : HudSkin.ButtonSecondary;
            if (GUI.Button(new Rect(x + w - 210f, y + 2f, 210f, 38f), btnText, st))
            {
                rebindIndex = waiting ? -1 : idx;
                AudioManager.PlayUiClick();
            }
            return y + 48f;
        }

        static void PollRebind()
        {
            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.escapeKey.wasPressedThisFrame) { rebindIndex = -1; return; }
                foreach (var k in kb.allKeys)
                {
                    if (k != null && k.wasPressedThisFrame)
                    {
                        ApplyBinding(rebindIndex, "<Keyboard>/" + k.name);
                        return;
                    }
                }
            }

            Mouse m = Mouse.current;
            if (m != null)
            {
                if (m.leftButton.wasPressedThisFrame) { ApplyBinding(rebindIndex, "<Mouse>/leftButton"); return; }
                if (m.rightButton.wasPressedThisFrame) { ApplyBinding(rebindIndex, "<Mouse>/rightButton"); return; }
                if (m.middleButton.wasPressedThisFrame) { ApplyBinding(rebindIndex, "<Mouse>/middleButton"); return; }
            }
        }

        static void ApplyBinding(int idx, string path)
        {
            var d = GameSettings.Data;
            switch (idx)
            {
                case 0: d.attackBinding = path; break;
                case 1: d.jumpBinding = path; break;
                case 2: d.dashBinding = path; break;
                case 3: d.parryBinding = path; break;
                case 4: d.strikeBinding = path; break;
            }
            rebindIndex = -1;
            GameSettings.Save();
            GameSettings.Apply();
            AudioManager.PlayUiUpgrade();
        }
    }
}
