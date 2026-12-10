using System.Collections.Generic;
using UnityEngine;

namespace TowerClimb
{
    /// <summary>
    /// 전투 HUD 공용 스킨(M9-2). 1080 높이 기준 가상 캔버스, 9-slice 프레임·아이콘·게이지·그림자 글자를 제공한다.
    /// 텍스처는 Resources/UI/Hud 와 Resources/UI 에서 지연 로드하며, 없으면 흰 사각형으로 대체한다.
    /// </summary>
    public static class HudSkin
    {
        public static readonly Color Gold = new Color(0.92f, 0.78f, 0.45f);
        public static readonly Color Cream = new Color(0.95f, 0.92f, 0.85f);
        public static readonly Color Muted = new Color(0.68f, 0.67f, 0.70f);
        public static readonly Color Danger = new Color(1f, 0.42f, 0.36f);
        public static readonly Color HpRed = new Color(0.78f, 0.12f, 0.14f);
        public static readonly Color Sky = new Color(0.45f, 0.85f, 1f);
        public static readonly Color Violet = new Color(0.72f, 0.5f, 1f);

        public const float VH = 1080f;
        public static float Scale => Screen.height / VH;
        public static float VW => Screen.width / Scale;

        static readonly Dictionary<string, Texture2D> texCache = new Dictionary<string, Texture2D>();
        static readonly Dictionary<long, GUIStyle> textStyles = new Dictionary<long, GUIStyle>();
        static GUIStyle slot, slotActive, keycap, hpFrame, bossFrame, plaque, panel;
        static GUIStyle btnPrimary, btnSecondary;

        public static Texture2D Tex(string path)
        {
            if (texCache.TryGetValue(path, out Texture2D t)) return t;
            t = Resources.Load<Texture2D>(path);
            texCache[path] = t;
            return t;
        }

        public static Texture2D Skill(string name) => Tex("UI/Hud/" + name);

        /// <summary>HUD 가상 캔버스로 GUI.matrix를 바꾸고 이전 행렬을 돌려준다. 끝나면 GUI.matrix = 반환값.</summary>
        public static Matrix4x4 Begin()
        {
            Matrix4x4 prev = GUI.matrix;
            float s = Scale;
            GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));
            return prev;
        }

        static GUIStyle Box9(string texPath, int l, int r, int t, int b)
        {
            var s = new GUIStyle(GUIStyle.none) { border = new RectOffset(l, r, t, b) };
            s.normal.background = Tex(texPath);
            return s;
        }

        public static GUIStyle SlotStyle => slot ?? (slot = Box9("UI/Hud/hud_slot", 22, 22, 22, 22));
        public static GUIStyle SlotActiveStyle => slotActive ?? (slotActive = Box9("UI/Hud/hud_slot_active", 22, 22, 22, 22));
        public static GUIStyle KeycapStyle => keycap ?? (keycap = Box9("UI/Hud/hud_keycap", 10, 10, 10, 10));
        public static GUIStyle HpFrameStyle => hpFrame ?? (hpFrame = Box9("UI/Hud/hud_hp_frame", 28, 20, 20, 20));
        public static GUIStyle BossFrameStyle => bossFrame ?? (bossFrame = Box9("UI/Hud/hud_boss_frame", 48, 48, 20, 20));
        public static GUIStyle PlaqueStyle => plaque ?? (plaque = Box9("UI/Hud/hud_plaque", 32, 32, 32, 32));
        public static GUIStyle PanelStyle => panel ?? (panel = Box9("UI/panel_frame", 28, 28, 28, 28));

        static GUIStyle MakeBtn(string n, string h, string a, int border, int fontSize)
        {
            var s = new GUIStyle(GUI.skin.button)
            {
                border = new RectOffset(border, border, border, border),
                fontSize = fontSize,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                margin = new RectOffset(0, 0, 0, 0),
            };
            if (UiFont.Korean != null) s.font = UiFont.Korean;
            s.normal.background = Tex(n); s.normal.textColor = Cream;
            s.hover.background = Tex(h); s.hover.textColor = Color.white;
            s.active.background = Tex(a); s.active.textColor = Gold;
            s.focused.background = Tex(n); s.focused.textColor = Cream;
            return s;
        }

        public static GUIStyle ButtonPrimary => btnPrimary ?? (btnPrimary = MakeBtn("UI/btn_primary_normal", "UI/btn_primary_hover", "UI/btn_primary_active", 24, 24));
        public static GUIStyle ButtonSecondary => btnSecondary ?? (btnSecondary = MakeBtn("UI/btn_secondary_normal", "UI/btn_secondary_hover", "UI/btn_secondary_active", 16, 22));

        public static void Box(Rect r, GUIStyle style)
        {
            if (style.normal.background == null) { Fill(r, new Color(0f, 0f, 0f, 0.6f)); return; }
            GUI.Box(r, GUIContent.none, style);
        }

        public static void Fill(Rect r, Color c)
        {
            Color old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = old;
        }

        public static void Icon(Rect r, Texture2D tex, Color tint)
        {
            if (tex == null) return;
            Color old = GUI.color;
            GUI.color = tint;
            GUI.DrawTexture(r, tex, ScaleMode.ScaleToFit);
            GUI.color = old;
        }

        /// <summary>게이지. 배경 위에 흰 바를 fill 색으로 칠해 ratio만큼 그린다. 매트릭스와 무관하게 주어진 Rect 그대로 그린다.</summary>
        public static void Bar(Rect r, float ratio, Color fill, bool drawBg = true)
        {
            Texture2D bg = Tex("UI/Hud/hud_bar_bg");
            Texture2D bar = Tex("UI/Hud/hud_bar_white");
            if (drawBg)
            {
                if (bg != null) GUI.DrawTexture(r, bg, ScaleMode.StretchToFill); else Fill(r, new Color(0f, 0f, 0f, 0.7f));
            }
            ratio = Mathf.Clamp01(ratio);
            if (ratio <= 0.001f) return;
            float pad = Mathf.Min(2f, r.height * 0.15f);
            Rect fr = new Rect(r.x + pad, r.y + pad, Mathf.Max(r.height - pad * 2f, (r.width - pad * 2f) * ratio), r.height - pad * 2f);
            Color old = GUI.color;
            GUI.color = fill;
            if (bar != null) GUI.DrawTexture(fr, bar, ScaleMode.StretchToFill); else GUI.DrawTexture(fr, Texture2D.whiteTexture);
            GUI.color = old;
        }

        public static void BarRaw(Rect r, float ratio, Color fill) => Bar(r, ratio, fill);

        static GUIStyle TextStyle(int size, TextAnchor anchor, FontStyle style)
        {
            long key = ((long)size << 16) | ((long)(int)anchor << 8) | (long)(int)style;
            if (!textStyles.TryGetValue(key, out GUIStyle s))
            {
                s = UiFont.Make(size, anchor, style);
                s.wordWrap = false;
                textStyles[key] = s;
            }
            return s;
        }

        public static void Text(Rect r, string text, int size, TextAnchor anchor, Color c, FontStyle style = FontStyle.Normal)
        {
            GUIStyle s = TextStyle(size, anchor, style);
            s.wordWrap = false;
            Color prev = s.normal.textColor;
            s.normal.textColor = new Color(0f, 0f, 0f, 0.85f * c.a);
            GUI.Label(new Rect(r.x + 1.5f, r.y + 1.8f, r.width, r.height), text, s);
            s.normal.textColor = c;
            GUI.Label(r, text, s);
            s.normal.textColor = prev;
        }

        public static void TextWrapped(Rect r, string text, int size, TextAnchor anchor, Color c, FontStyle style = FontStyle.Normal)
        {
            GUIStyle s = TextStyle(size, anchor, style);
            s.wordWrap = true;
            Color prev = s.normal.textColor;
            s.normal.textColor = new Color(0f, 0f, 0f, 0.85f * c.a);
            GUI.Label(new Rect(r.x + 1.5f, r.y + 1.8f, r.width, r.height), text, s);
            s.normal.textColor = c;
            GUI.Label(r, text, s);
            s.normal.textColor = prev;
            s.wordWrap = false;
        }

        public static float TextWidth(string text, int size, FontStyle style = FontStyle.Normal)
            => TextStyle(size, TextAnchor.MiddleLeft, style).CalcSize(new GUIContent(text)).x;

        /// <summary>화면 가장자리 비네트. 가상 캔버스(Begin 이후)에서 호출한다.</summary>
        public static void Vignette(Color c)
        {
            Texture2D v = Tex("UI/Hud/hud_vignette");
            if (v == null || c.a <= 0.001f) return;
            Color old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(new Rect(0, 0, VW, VH), v, ScaleMode.StretchToFill);
            GUI.color = old;
        }
    }
}
