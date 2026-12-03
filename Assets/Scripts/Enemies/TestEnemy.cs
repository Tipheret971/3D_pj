using UnityEngine;

namespace TowerClimb
{
    /// <summary>
    /// 훈련장(Proto_Arena)용 시험 적. 제자리에서 맞아 주고, attackInterval이 0보다 크면
    /// 예고(붉게 변함) 후 주변을 공격해 대시·저스트 회피를 시험할 수 있다.
    /// </summary>
    public class TestEnemy : Enemy
    {
        [Tooltip("0이면 공격하지 않는 허수아비")] public float attackInterval = 0f;
        public float telegraphTime = 0.5f;
        public float attackRadius = 2.5f;

        float attackTimer;
        readonly Collider[] overlap = new Collider[16];

        protected override void Think(float dt)
        {
            if (!Telegraphing && Player != null) FaceTarget(Player.position);
            if (attackInterval <= 0f || Player == null) return;

            if (Telegraphing)
            {
                if (TickTelegraph(dt))
                {
                    DoAttack();
                    attackTimer = 0f;
                }
            }
            else
            {
                attackTimer += dt;
                if (attackTimer >= attackInterval) BeginTelegraph(telegraphTime);
            }
        }

        protected override void OnInterrupted() => attackTimer = 0f;

        protected override void OnRespawned() => attackTimer = 0f;

        void DoAttack()
        {
            FlashAttack();
            int n = Physics.OverlapSphereNonAlloc(transform.position, attackRadius, overlap, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                IDamageable target = overlap[i].GetComponentInParent<IDamageable>();
                if (target == null || target.Team != Team.Player) continue;
                target.TakeDamage(new DamageInfo
                {
                    amount = AttackDamage,
                    kind = HitKind.Normal,
                    sourcePosition = transform.position,
                    knockbackDistance = 0.8f,
                    attacker = this,
                });
                break;
            }
        }
    }
}
