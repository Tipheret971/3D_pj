using System;
using UnityEngine;

namespace TowerClimb
{
    /// <summary>검 공격 한 타의 수치 (05_Combat 4.1).</summary>
    [Serializable]
    public class AttackStep
    {
        public string name = "1타";
        public float damageMultiplier = 1f;
        [Tooltip("동작 시간(초)")] public float duration = 0.35f;
        [Tooltip("판정 시작(초)")] public float hitStart = 0.10f;
        [Tooltip("판정이 유지되는 시간(초). 기획서에 없는 임시 값")] public float hitWindow = 0.10f;
        public float hitStop = 0.04f;
        [Tooltip("카메라 흔들림 세기(도)")] public float shakeDegrees = 0.6f;
        public HitKind hitKind = HitKind.Normal;
        [Tooltip("적을 밀어내는 거리(m)")] public float knockbackDistance = 0f;
        [Tooltip("공격 시작 때 앞으로 내딛는 거리(m). 판정 시작까지 이동한다")] public float forwardStep = 0f;
    }

    /// <summary>플레이어 기본 조작·전투 수치. 05_Combat의 초안 값이며 플레이테스트로 조정한다 (C5).</summary>
    [CreateAssetMenu(menuName = "TowerClimb/Player Config", fileName = "PlayerConfig")]
    public class PlayerConfig : ScriptableObject
    {
        [Header("체력·피격 (05_Combat 8.1)")]
        public int maxHp = 100;
        public float hitInvulnTime = 0.5f;
        public float hitStunTime = 0.2f;
        public float hitKnockbackDistance = 0.5f;

        [Header("이동 (3.1)")]
        public float moveSpeed = 6f;
        [Tooltip("최고 속도 도달/정지까지 걸리는 시간")] public float accelTime = 0.1f;
        [Range(0f, 1f)] public float attackMoveMultiplier = 0.5f;
        [Range(0f, 1f)] public float airControl = 0.7f;
        [Tooltip("마우스 감도(픽셀당 도)")] public float lookSensitivity = 0.1f;

        [Header("점프 (3.2)")]
        public float jumpHeight = 1.2f;
        public float gravity = 25f;
        public float airAttackHoverTime = 0.2f;

        [Header("대시 (5장)")]
        public float dashDistance = 4f;
        public float dashDuration = 0.25f;
        public float dashInvulnTime = 0.2f;
        public float dashCooldown = 0.6f;
        public float justDodgeWindow = 0.15f;

        [Header("검 공격 (4장)")]
        public float baseDamage = 10f;
        public float comboResetTime = 0.5f;
        public float inputBufferTime = 0.2f;
        public float attackRange = 2.5f;
        [Tooltip("전방 부채꼴 각도(도)")] public float attackArc = 100f;
        [Tooltip("카메라 높이 기준 위아래 허용 범위(m)")] public float attackHalfHeight = 1f;

        public AttackStep[] steps =
        {
            new AttackStep { name = "1타", damageMultiplier = 1f, duration = 0.35f, hitStart = 0.10f, hitStop = 0.04f, shakeDegrees = 0.6f },
            new AttackStep { name = "2타", damageMultiplier = 1f, duration = 0.35f, hitStart = 0.10f, hitStop = 0.04f, shakeDegrees = 0.6f },
            new AttackStep { name = "3타", damageMultiplier = 1.5f, duration = 0.55f, hitStart = 0.20f, hitStop = 0.07f, shakeDegrees = 1.2f, hitKind = HitKind.Combo3, knockbackDistance = 1f, forwardStep = 1f },
        };

        [Header("능력치 레벨당 증가 (6장)")]
        public float attackBonusPerLevel = 0.05f;
        public float defenseReductionPerLevel = 0.02f;
        public float moveSpeedBonusPerLevel = 0.03f;
        public float attackSpeedBonusPerLevel = 0.03f;
        public int maxHpBonusPerLevel = 10;
    }
}
