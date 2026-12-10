using UnityEngine;

namespace TowerClimb
{
    /// <summary>IMGUI에서 한글을 그리기 위한 OS 글꼴. Windows의 맑은 고딕을 쓰고, 없으면 기본 글꼴로 되돌린다.</summary>
    public static class UiFont
    {
        static Font font;
        static bool tried;

        public static Font Korean
        {
            get
            {
                if (!tried)
                {
                    tried = true;
                    font = Resources.Load<Font>("Fonts/GameFont");
                    if (font == null)
                    {
                        try { font = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "Arial" }, 20); }
                        catch { font = null; }
                    }
                }
                return font;
            }
        }

        public static GUIStyle Make(int size, TextAnchor anchor, FontStyle style = FontStyle.Normal)
        {
            var s = new GUIStyle(GUI.skin.label) { fontSize = size, alignment = anchor, fontStyle = style };
            if (Korean != null) s.font = Korean;
            return s;
        }
    }
}
