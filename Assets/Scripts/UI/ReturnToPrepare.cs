using UnityEngine;
using UnityEngine.InputSystem;

namespace TowerClimb
{
    /// <summary>훈련장에서 Backspace로 준비화면으로 돌아간다.</summary>
    public class ReturnToPrepare : MonoBehaviour
    {
        public string prepareScene = "Prepare";

        void Start()
        {
            AudioManager.PlayBgm("bgm_prepare", 0.35f);
            AudioManager.StopAmbience();
        }

        void Update()
        {
            Keyboard kb = Keyboard.current;
            if (kb != null && kb.backspaceKey.wasPressedThisFrame && !ScreenFader.IsTransitioning)
                ScreenFader.LoadScene(prepareScene);
        }

        void OnGUI()
        {
            GUI.depth = 0;
            Matrix4x4 prev = HudSkin.Begin();
            HudSkin.Text(new Rect(HudSkin.VW - 340f, HudSkin.VH - 42f, 300f, 28f), Loc.T("Backspace: 준비화면으로", "Backspace: Return to Prepare"), 16, TextAnchor.LowerRight, HudSkin.Muted);
            GUI.matrix = prev;
        }
    }
}
