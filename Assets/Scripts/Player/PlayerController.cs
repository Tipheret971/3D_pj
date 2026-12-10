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
        PlayerPassives passives;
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
        bool doubleJumpUsed;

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
        public float DoubleJumpTime { get; private set; } = -999f;
        /// <summary>이중 도약을 해금했고, 지금 공중에서 아직 쓰지 않았으면 true (HUD 표시용)</summary>
        public bool DoubleJumpReady => Passives != null && Passives.HasDoubleJump && !doubleJumpUsed;

        // PlayerCombat.Awake가 붙일 수 있어 처음 쓸 때 찾는다
        PlayerPassives Passives => passives != null ? passives : (passives = GetComponent<PlayerPassives>());

        /// <summary>커서를 잡고 있을 때만 조작을 받는다. 다시 잡은 프레임의 클릭은 공격으로 치지 않는다.</summary>
        public bool InputEnabled => cursorLocked && !InputBlocked && Time.frameCount != cursorLockedFrame;

        /// <summary>층 시작 연출·결과 화면 동안 이동·공격·대시·점프를 막는다. 시점 회전은 계속 된다.</summary>
        public bool InputBlocked { get; set; }
        public bool CursorLocked => cursorLocked;
        /// <summary>일시정지 중에는 커서·입력 처리를 모두 멈춘다 (FloorRunner가 켠다)</summary>
        public bool Paused { get; set; }
        public void RelockCursor() { SetCursor(true); cursorLockedFrame = Time.frameCount; }
        public void ReleaseCursor() => SetCursor(false);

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
                doubleJumpUsed = false;
                hoverUsedThisAirtime = false;
                if (verticalVelocity < 0f) verticalVelocity = -2f;
            }

            bool enabledInput = InputEnabled && !health.IsDead;
            bool rooted = IsRooted;
            Vector2 mv = enabledInput && !rooted ? input.Move : Vector2.zero;
            Vector3 wishDir = transform.right * mv.x + transform.forward * mv.y;
            if (wishDir.sqrMagnitude > 1f) wishDir.Normalize();

            if (enabledInput && !rooted && input.DashPressed && CanDash()) StartDash(wishDir);

            Vector3 motion;
            if (IsDashing)
            {
                verticalVelocity = 0f;
                motion = dashVelocity * dt;
            }
            else
            {
                if (enabledInput && !rooted && input.JumpPressed && !IsStunned)
                {
                    if (IsGrounded)
                    {
                        verticalVelocity = Mathf.Sqrt(2f * Config.gravity * Config.jumpHeight);
                    }
                    else if (Passives != null && Passives.HasDoubleJump && !doubleJumpUsed)
                    {
                        // 이중 도약 (05 7.3): 공중에서 한 번 더, 같은 높이로 뛴다. 착지하면 다시 쓸 수 있다.
                        doubleJumpUsed = true;
                        hoverUntil = 0f;
                        // 공중 공격 1회 제한과 낙하 정지를 한 번 다시 채운다 → 점프-공격-2단 점프-공격 가능 (05 3.2)
                        hoverUsedThisAirtime = false;
                        combat.ResetAirAttack();
                        verticalVelocity = Mathf.Sqrt(2f * Config.gravity * Config.jumpHeight);
                        DoubleJumpTime = Time.time;
                        CombatVfx.SpawnDoubleJumpRing(transform.position);
                    }
                }

                float baseSpeed = stats.MoveSpeed;
                float speed = baseSpeed * combat.MoveMultiplier * (strike != null ? strike.MoveMultiplier : 1f) * (IsGrounded ? 1f : Config.airControl);
                Vector3 target = IsStunned ? Vector3.zero : wishDir * speed;
                planarVelocity = Vector3.MoveTowards(planarVelocity, target, baseSpeed / Config.accelTime * dt);

                if (Time.time < hoverUntil) verticalVelocity = 0f;
                else
                {
                    // 이중 도약 Lv2: 내려갈 때만 중력과 최대 낙하 속도가 30% 줄어든다 (올라갈 때는 그대로)
                    float fall = verticalVelocity < 0f && Passives != null ? Passives.FallMultiplier : 1f;
                    verticalVelocity = Mathf.Max(verticalVelocity - Config.gravity * fall * dt, -40f * fall);
                }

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
            else if (!InputBlocked && input.AttackPressed)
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
            Vector2 d = input.LookDelta * (Config.lookSensitivity * GameSettings.Data.mouseSensitivity);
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
            AudioManager.PlayDash();
            if (!IsGrounded) airDashUsed = true;
            planarVelocity = Vector3.zero;
            pushEndTime = 0f;
            combat.CancelAttack();
        }

        /// <summary>히트스톱. 이동과 공격 타이머가 잠깐 멈춘다.</summary>
        public void Freeze(float seconds) => freezeUntil = Mathf.Max(freezeUntil, Time.time + seconds);

        public void Stun(float seconds) => stunUntil = Mathf.Max(stunUntil, Time.time + seconds);

        // ---- 속박 (04 8.0, B2): 이동·대시·점프 불가. 시점 회전·검 공격·패링·일격은 가능 ----
        float rootUntil = -1f;
        public bool IsRooted => Time.time < rootUntil;
        /// <summary>seconds 동안 속박한다. 이미 걸려 있으면 더 긴 쪽으로</summary>
        public void Root(float seconds) => rootUntil = Mathf.Max(rootUntil, Time.time + seconds);
        public void Unroot() => rootUntil = -1f;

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
