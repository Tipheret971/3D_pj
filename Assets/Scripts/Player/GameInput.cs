using UnityEngine;
using UnityEngine.InputSystem;

namespace TowerClimb
{
    /// <summary>키보드·마우스 입력. 키 변경 기능(03 4.1.1)을 넣을 때 InputActionAsset으로 옮긴다.</summary>
    public class GameInput : MonoBehaviour
    {
        InputAction move, look, attack, jump, dash, pause;

        void Awake()
        {
            move = new InputAction("Move", InputActionType.Value, expectedControlType: "Vector2");
            move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");

            look = new InputAction("Look", InputActionType.Value, "<Mouse>/delta", expectedControlType: "Vector2");
            attack = new InputAction("Attack", InputActionType.Button, "<Mouse>/leftButton");
            jump = new InputAction("Jump", InputActionType.Button, "<Keyboard>/space");
            dash = new InputAction("Dash", InputActionType.Button, "<Keyboard>/leftShift");
            pause = new InputAction("Pause", InputActionType.Button, "<Keyboard>/escape");
        }

        void OnEnable()
        {
            move.Enable(); look.Enable(); attack.Enable(); jump.Enable(); dash.Enable(); pause.Enable();
        }

        void OnDisable()
        {
            move.Disable(); look.Disable(); attack.Disable(); jump.Disable(); dash.Disable(); pause.Disable();
        }

        void OnDestroy()
        {
            move.Dispose(); look.Dispose(); attack.Dispose(); jump.Dispose(); dash.Dispose(); pause.Dispose();
        }

        public Vector2 Move => move.ReadValue<Vector2>();
        public Vector2 LookDelta => look.ReadValue<Vector2>();
        public bool AttackPressed => attack.WasPressedThisFrame();
        public bool JumpPressed => jump.WasPressedThisFrame();
        public bool DashPressed => dash.WasPressedThisFrame();
        public bool PausePressed => pause.WasPressedThisFrame();
    }
}
