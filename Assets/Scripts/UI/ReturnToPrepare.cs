using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace TowerClimb
{
    /// <summary>훈련장에서 Backspace로 준비화면으로 돌아간다.</summary>
    public class ReturnToPrepare : MonoBehaviour
    {
        public string prepareScene = "Prepare";

        void Update()
        {
            Keyboard kb = Keyboard.current;
            if (kb != null && kb.backspaceKey.wasPressedThisFrame) SceneManager.LoadScene(prepareScene);
        }

        void OnGUI()
        {
            var s = UiFont.Make(14, TextAnchor.LowerRight);
            s.normal.textColor = new Color(1, 1, 1, 0.6f);
            GUI.Label(new Rect(Screen.width - 330, Screen.height - 30, 320, 24), "Backspace: 준비화면으로", s);
        }
    }
}
