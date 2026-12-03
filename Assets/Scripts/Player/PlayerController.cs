using System;
using UnityEngine;

namespace TowerClimb
{
    /// <summary>1인칭 이동·점프·대시 (05_Combat 3, 5장). CharacterController로 움직인다.</summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        public Transform cameraPivot;

        PlayerStats stats;
        PlayerCombat combat;
        PlayerParry parry;
        PlayerStrike strike;
        PlayerHealth health;
        CharacterController cc;
        GameInput input;

        float pitch;
        Vector3 planarVelocity;
        float verticalVelocity;
        bool cursorLocked = true;
        int cursorLockedFrame = -1;

        float dashStartTime = -999f;
        float dashEndTime = -999f;
        Vector3 dashVelocity;
        bool airDashUsed;

        float freezeUntil;
        float stunUntil;
        float hoverUntil;
        bool hoverUsedThisAirtime;
        Vector3 pushVelocity;
        float pushEndTime;

        PlayerConfig Config => stats.config;

        public bool IsGrounded { get; private set; }
        public bool IsDashing => Time.time < dashEndTime;
        public bool IsDashInvulnerable => Time.time < dashStartTime + Config.dashInvulnTime;
        public float TimeSinceDashStart => Time.time - dashStartTime;
        public float DashStartTime => dashStartTime;
        public float DashCooldownRemaining => Mathf.Max(0f, dashStartTime + Config.dashCooldown - Time.time);
        public bool IsFrozen => Time.time < freezeUntil;
        public bool IsStunned => Time.time < stunUntil;

        /// <summary>커서를 잡고 있을 때만 조작을 받는다. 다시 잡은 프레임의 클릭은 공격으로 치지 않는다.</summary>
        public bool InputEnabled => cursorLocked && !InputBlocked && Time.frameCount != cursorLockedFrame;

        /// <summary>층 시작 연출·결과 화면 동안 이동·공격·대시·점프를 막는다. 시점 회전은 계속 된다.</summary>
        public bool InputBlocked { get; set; }
        public bool CursorLocked => cursorLocked;
        /// <summary>일시정지 중에는 커서·입력 처리를 모두 멈춘다 (FloorRunner가 켠다)</summary>
        public bool Paused { get; set; }
        public void RelockCursor() { SetCursor(true); cursorLockedFrame = Time.frameCount; }

        void Awake()
        {
            cc = GetComponent<CharacterController>();
            stats = GetComponent<PlayerStats>();
            combat = GetComponent<PlayerCombat>();
            parry = GetComponent<PlayerParry>();
            strike = GetComponent<PlayerStrike>();
            health = GetComponent<PlayerHealth>();
            input = GetComponent<GameInput>();
            SetCursor(true);
        }

        void Update()
        {
            if (Paused) return;
            HandleCursor();
            if (cursorLocked) HandleLook();

            if (Time.time < freezeUntil) return;

            float dt = Time.deltaTime;
            // cc.isGrounded는 프레임 시간이 짧으면 접지를 놓치는 일이 있어 짧은 레이캐스트를 함께 쓴다
            IsGrounded = cc.isGrounded
                         || (verticalVelocity <= 0.1f
                             && Physics.Raycast(transform.position + Vector3.up * 0.1f, Vector3.down, 0.25f, ~0, QueryTriggerInteraction.Ignore));
            if (IsGrounded)
            {
                airDashUsed = false;
                hoverUsedThisAirtime = false;
                if (verticalVelocity < 0f) verticalVelocity = -2f;
            }

            bool enabledInput = InputEnabled && !health.IsDead;
            Vector2 mv = enabledInput ? input.Move : Vector2.zero;
            Vector3 wishDir = transform.right * mv.x + transform.forward * mv.y;
            if (wishDir.sqrMagnitude > 1f) wishDir.Normalize();

            if (enabledInput && input.DashPressed && CanDash()) StartDash(wishDir);

            Vector3 motion;
            if (IsDashing)
            {
                verticalVelocity = 0f;
                motion = dashVelocity * dt;
            }
            else
            {
                if (enabledInput && input.JumpPressed && IsGrounded && !IsStunned)
                    verticalVelocity = Mathf.Sqrt(2f * Config.gravity * Config.jumpHeight);

                float baseSpeed = stats.MoveSpeed;
                float speed = baseSpeed * combat.MoveMultiplier * (strike != null ? strike.MoveMultiplier : 1f) * (IsGrounded ? 1f : Config.airControl);
                Vector3 target = IsStunned ? Vector3.zero : wishDir * speed;
                planarVelocity = Vector3.MoveTowards(planarVelocity, target, baseSpeed / Config.accelTime * dt);

                if (Time.time < hoverUntil) verticalVelocity = 0f;
                else verticalVelocity = Mathf.Max(verticalVelocity - Config.gravity * dt, -40f);

                motion = (planarVelocity + Vector3.up * verticalVelocity) * dt;
            }

            if (Time.time < pushEndTime) motion += pushVelocity * dt;
            cc.Move(motion);
        }

        void HandleCursor()
        {
            if (cursorLocked)
            {
                if (input.PausePressed) SetCursor(false);
            }
            else if (input.AttackPressed)
            {
                SetCursor(true);
                cursorLockedFrame = Time.frameCount;
            }
        }

        void SetCursor(bool locked)
        {
            cursorLocked = locked;
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        void HandleLook()
        {
            Vector2 d = input.LookDelta * Config.lookSensitivity;
            transform.Rotate(0f, d.x, 0f);
            pitch = Mathf.Clamp(pitch - d.y, -85f, 85f);
            if (cameraPivot != null) cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        bool CanDash()
        {
            if (Time.time < dashStartTime + Config.dashCooldown) return false;
            if (parry != null && parry.IsBusy) return false;   // 패링 판정·실패 경직 중에는 대시 불가
            return IsGrounded || !airDashUsed;
        }

        void StartDash(Vector3 wishDir)
        {
            Vector3 dir = wishDir.sqrMagnitude > 0.01f ? wishDir.normalized : -transform.forward;
            dashVelocity = dir * (Config.dashDistance / Config.dashDuration);
            dashStartTime = Time.time;
            dashEndTime = Time.time + Config.dashDuration;
            if (!IsGrounded) airDashUsed = true;
            planarVelocity = Vector3.zero;
            pushEndTime = 0f;
            combat.CancelAttack();
        }

        /// <summary>히트스톱. 이동과 공격 타이머가 잠깐 멈춘다.</summary>
        public void Freeze(float seconds) => freezeUntil = Mathf.Max(freezeUntil, Time.time + seconds);

        public void Stun(float seconds) => stunUntil = Mathf.Max(stunUntil, Time.time + seconds);

        public void PushOver(Vector3 delta, float time)
        {
            time = Mathf.Max(time, 0.02f);
            pushVelocity = delta / time;
            pushEndTime = Time.time + time;
        }

        public void Knockback(Vector3 direction, float distance)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.0001f) return;
            PushOver(direction.normalized * distance, 0.15f);
        }

        /// <summary>공중 공격 중 낙하를 잠깐 멈춘다. 한 번 공중에 뜬 동안 한 번만 쓸 수 있다.</summary>
        public bool TryHover(float seconds)
        {
            if (IsGrounded || hoverUsedThisAirtime) return false;
            hoverUsedThisAirtime = true;
            hoverUntil = Time.time + seconds;
            return true;
        }
    }
}
