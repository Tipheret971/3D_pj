using UnityEngine;
using UnityEngine.InputSystem;

namespace TowerClimb
{
    /// <summary>키보드·마우스 입력. GameSettings의 키 바인딩을 읽어 런타임에 반영한다(03 4.1.1).</summary>
    public class GameInput : MonoBehaviour
    {
        InputAction move, look, attack, jump, dash, pause, parry, strike;

        void Awake()
        {
            move = new InputAction("Move", InputActionType.Value, expectedControlType: "Vector2");
            move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");

            var s = GameSettings.Data;
            look = new InputAction("Look", InputActionType.Value, "<Mouse>/delta", expectedControlType: "Vector2");
            attack = new InputAction("Attack", InputActionType.Button, s.attackBinding);
            jump = new InputAction("Jump", InputActionType.Button, s.jumpBinding);
            dash = new InputAction("Dash", InputActionType.Button, s.dashBinding);
            pause = new InputAction("Pause", InputActionType.Button, "<Keyboard>/escape");
            parry = new InputAction("Parry", InputActionType.Button, s.parryBinding);
            strike = new InputAction("Strike", InputActionType.Button, s.strikeBinding);
        }

        public void RefreshBindings()
        {
            var s = GameSettings.Data;
            if (attack != null) attack.ApplyBindingOverride(0, s.attackBinding);
            if (jump != null) jump.ApplyBindingOverride(0, s.jumpBinding);
            if (dash != null) dash.ApplyBindingOverride(0, s.dashBinding);
            if (parry != null) parry.ApplyBindingOverride(0, s.parryBinding);
            if (strike != null) strike.ApplyBindingOverride(0, s.strikeBinding);
        }

        void OnEnable()
        {
            move.Enable(); look.Enable(); attack.Enable(); jump.Enable(); dash.Enable(); pause.Enable(); parry.Enable(); strike.Enable();
        }

        void OnDisable()
        {
            move.Disable(); look.Disable(); attack.Disable(); jump.Disable(); dash.Disable(); pause.Disable(); parry.Disable(); strike.Disable();
        }

        void OnDestroy()
        {
            move.Dispose(); look.Dispose(); attack.Dispose(); jump.Dispose(); dash.Dispose(); pause.Dispose(); parry.Dispose(); strike.Dispose();
        }

        public Vector2 Move => move.ReadValue<Vector2>();
        public Vector2 LookDelta => look.ReadValue<Vector2>();
        public bool AttackPressed => attack.WasPressedThisFrame();
        public bool JumpPressed => jump.WasPressedThisFrame();
        public bool DashPressed => dash.WasPressedThisFrame();
        public bool PausePressed => pause.WasPressedThisFrame();
        public bool ParryPressed => parry.WasPressedThisFrame();
        public bool StrikePressed => strike.WasPressedThisFrame();
        public bool StrikeHeld => strike.IsPressed();
    }
}
