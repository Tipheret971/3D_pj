using System.Collections.Generic;
using UnityEngine;

namespace TowerClimb
{
    /// <summary>투척병이 던지는 투사체. 플레이어에게 닿으면 피해를 주고, 벽·바닥·기둥에 닿으면 사라진다. 다른 적은 통과한다.</summary>
    public class Projectile : MonoBehaviour
    {
        static readonly List<Projectile> Active = new List<Projectile>();

        public int damage = 6;
        public float speed = 14f;
        public float radius = 0.2f;
        public float lifetime = 5f;

        [Tooltip("0보다 크면 이 시간 동안 날아간 뒤 returnPause만큼 멈췄다가, 그때 플레이어 위치로 returnSpeed로 다시 날아간다(25층 2페이즈 마법 화살)")]
        public float returnDelay;
        public float returnPause;
        public float returnSpeed;

        /// <summary>땅·벽·플레이어에 부딪혀 사라질 때(수명이 다해 사라질 때는 아님) 부딪힌 지점과 플레이어 적중 여부로 불린다. 부서지는 이펙트용(05 12.10)</summary>
        public System.Action<Vector3, bool> onImpact;

        Vector3 direction;
        float age;
        bool returned;
        readonly RaycastHit[] hits = new RaycastHit[16];

        public static void DestroyAll()
        {
            for (int i = Active.Count - 1; i >= 0; i--)
                if (Active[i] != null) Destroy(Active[i].gameObject);
            Active.Clear();
        }

        public void Launch(Vector3 dir, int dmg)
        {
            direction = dir.normalized;
            damage = dmg;
            if (direction.sqrMagnitude > 0f) transform.rotation = Quaternion.LookRotation(direction);   // 화살처럼 긴 모양은 날아가는 방향을 본다
            Active.Add(this);
        }

        void OnDestroy() => Active.Remove(this);

        void Update()
        {
            float dt = Time.deltaTime * Enemy.TimeScale;   // 시간 감속 중에는 투사체도 느려진다
            lifetime -= dt;
            if (lifetime <= 0f)
            {
                Destroy(gameObject);
                return;
            }

            age += dt;
            if (returnDelay > 0f && !returned && age >= returnDelay)
            {
                if (age < returnDelay + returnPause) return;   // 공중에 멈춰 방향을 고른다
                returned = true;
                var player = FindAnyObjectByType<PlayerHealth>();
                if (player != null)
                {
                    Vector3 to = player.transform.position + Vector3.up * 0.9f - transform.position;   // 몸 가운데
                    if (to.sqrMagnitude > 0.01f) direction = to.normalized;
                    transform.rotation = Quaternion.LookRotation(direction);
                }
                speed = returnSpeed;
            }

            float step = speed * dt;
            int n = Physics.SphereCastNonAlloc(transform.position, radius, direction, hits, step, ~0, QueryTriggerInteraction.Ignore);

            float nearest = float.MaxValue;
            int index = -1;
            for (int i = 0; i < n; i++)
            {
                if (hits[i].collider.GetComponentInParent<Enemy>() != null) continue;
                if (hits[i].distance < nearest)
                {
                    nearest = hits[i].distance;
                    index = i;
                }
            }

            if (index < 0)
            {
                transform.position += direction * step;
                return;
            }

            IDamageable target = hits[index].collider.GetComponentInParent<IDamageable>();
            bool hitPlayer = target != null && target.Team == Team.Player;
            onImpact?.Invoke(transform.position + direction * hits[index].distance, hitPlayer);
            if (hitPlayer)
            {
                target.TakeDamage(new DamageInfo
                {
                    amount = damage,
                    kind = HitKind.Normal,
                    sourcePosition = transform.position - direction,
                    knockbackDistance = 0.5f,
                    projectile = true,
                    hitMaterial = blastRadius > 0f ? HitMaterial.Stone : HitMaterial.Bone,
                    hasHitMaterial = true,
                });
            }
            else if (blastRadius > 0f)
            {
                // 땅·벽에 닿으면 폭발한다 (30층 골렘의 흑마법 돌). 플레이어에게 직접 맞거나 패링되면 폭발하지 않는다
                Blast(hits[index].point);
            }
            Destroy(gameObject);
        }

        [Tooltip("0보다 크면 땅·벽에 닿을 때 이 반지름으로 폭발한다")] public float blastRadius;
        public int blastDamage;
        public Material blastMaterial;

        void Blast(Vector3 point)
        {
            // 장판 색 규칙 통일(05 12.9): 패링 불가·대시 무적 가능 = 빨강(AttackPalette.Burst(false))
            var flash = AoeZone.MakeDisc(null, "RockBlast", 0f, blastRadius * 2f, blastMaterial, AttackPalette.Burst(false));
            Vector3 ground = new Vector3(point.x, 0.05f, point.z);
            flash.transform.position = ground;
            Destroy(flash.gameObject, 0.3f);
            EnemyVfx.SpawnDarkRockBlast(ground, blastRadius);
            AudioManager.PlayExplosion(0.9f);

            var player = FindAnyObjectByType<PlayerHealth>();
            if (player == null) return;
            Vector3 to = player.transform.position + Vector3.up * 0.9f - point;   // 몸 가운데 기준
            if (to.magnitude > blastRadius + 0.5f) return;
            player.TakeDamage(new DamageInfo
            {
                amount = blastDamage,
                kind = HitKind.Normal,
                sourcePosition = point,
                knockbackDistance = 1.5f,
                unparryable = true,
            });
        }
    }
}
