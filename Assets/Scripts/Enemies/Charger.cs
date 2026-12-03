using UnityEngine;

namespace TowerClimb
{
    /// <summary>
    /// 돌격병(04 3.1): 플레이어에게 직진해 근접 공격한다. 공격 전에 멈춰서 붉게 변하는 예고(0.4초)가 있고,
    /// 예고가 시작된 뒤에는 방향을 바꾸지 않아 옆으로 피할 수 있고, 공격 직후 0.4초는 그 자세 그대로 서 있는다.
    /// </summary>
    public class Charger : Enemy
    {
        public float moveSpeed = 4.5f;
        [Tooltip("이 거리 안으로 들어오면 공격 예고를 시작한다")] public float attackStartRange = 2f;
        [Tooltip("공격이 닿는 거리")] public float attackReach = 2.6f;
        [Tooltip("공격이 닿는 부채꼴의 절반 각도")] public float attackHalfAngle = 60f;
        [Tooltip("05_Combat 8.3: 잡몹 최소 예고 0.4초")] public float telegraphTime = 0.4f;
        [Tooltip("공격 후 움직이지 못하고 쉬는 시간")] public float recoverTime = 0.8f;
        [Tooltip("공격 직후 이 시간 동안은 방향도 바꾸지 않고 그대로 서 있는다")] public float holdFacingTime = 0.4f;

        float recoverUntil;
        float faceLockUntil;

        protected override void Think(float dt)
        {
            if (Player == null) return;

            if (Telegraphing)
            {
                if (TickTelegraph(dt))
                {
                    Strike();
                    recoverUntil = Time.time + recoverTime;
                    faceLockUntil = Time.time + holdFacingTime;
                }
                return;
            }

            if (Time.time >= faceLockUntil) FaceTarget(Player.position);
            if (Time.time < recoverUntil) return;

            if (FlatDistanceTo(Player.position) <= attackStartRange)
                BeginTelegraph(telegraphTime);
            else
                MoveBy(transform.forward * (moveSpeed * dt));
        }

        void Strike()
        {
            FlashAttack();
            Vector3 to = Player.position - transform.position;
            to.y = 0f;
            if (to.magnitude > attackReach) return;
            if (Vector3.Angle(transform.forward, to) > attackHalfAngle) return;

            IDamageable target = Player.GetComponent<IDamageable>();
            target?.TakeDamage(new DamageInfo
            {
                amount = AttackDamage,
                kind = HitKind.Normal,
                sourcePosition = transform.position,
                knockbackDistance = 0.8f,
                attacker = this,
            });
        }
    }
}
