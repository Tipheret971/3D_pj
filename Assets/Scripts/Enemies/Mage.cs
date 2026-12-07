using UnityEngine;

namespace TowerClimb
{
    /// <summary>
    /// 마법사(엘리트, 04 3.2): 거리를 두고 플레이어 발밑에 장판을 깐다. 장판은 표시된 뒤 잠시 후 터지므로 걸어 나가면 피한다.
    /// 4초마다 투척병보다 느리고 큰 마법탄을 쏜다. 플레이어가 가까이 오면 예고 뒤 아레나의 먼 자리로 순간이동한다.
    /// 우선순위: 순간이동 → 장판 → 마법탄. 모든 예고는 일격·패링으로만 끊긴다(05 8.2).
    /// </summary>
    public class Mage : Enemy
    {
        public float moveSpeed = 3f;
        [Tooltip("이보다 가까우면 물러난다")] public float preferredMin = 9f;
        [Tooltip("이보다 멀면 다가간다")] public float preferredMax = 14f;

        [Header("장판")]
        public float castCooldown = 3.5f;
        [Tooltip("시전 예고(05 8.3 엘리트 최소 0.5초). 끝나는 순간 플레이어 위치에 장판이 생긴다")] public float castTelegraph = 0.6f;
        [Tooltip("플레이테스트: 처음 값 2.5 m의 1.4배")] public float aoeRadius = 3.5f;
        [Tooltip("장판이 생기고 터질 때까지")] public float aoeDelay = 1.0f;
        public Material aoeMaterial;

        [Header("마법탄")]
        public float fireCooldown = 4f;
        public float fireTelegraph = 0.5f;
        [Tooltip("투척병 투사체(14 m/s)의 절반")] public float projectileSpeed = 7f;
        [Tooltip("투척병 투사체 지름 0.35 m보다 크다")] public float projectileSize = 0.8f;
        public Material projectileMaterial;

        [Header("순간이동")]
        [Tooltip("플레이어가 이 거리 안이면 순간이동한다")] public float teleportTrigger = 5f;
        [Tooltip("플레이테스트: 5초는 너무 잦아 7초")] public float teleportCooldown = 7f;
        public float teleportTelegraph = 0.5f;
        [Tooltip("아레나 중심에서 이 반지름의 고정 지점 8곳 중 플레이어에게서 가장 먼 곳으로 간다")] public float teleportRadius = 11f;

        enum Action { None, Cast, Fire, Teleport }

        Action action;
        float nextCast, nextFire, nextTeleport;
        float strafeDir = 1f, strafeFlipAt;

        protected override void Start()
        {
            base.Start();
            nextCast = Now + 1.5f;
            nextFire = Now + 3f;
        }

        protected override void Think(float dt)
        {
            if (Player == null) return;
            FaceTarget(Player.position);

            if (action != Action.None)
            {
                if (!Telegraphing) { action = Action.None; return; }
                if (TickTelegraph(dt))
                {
                    if (action == Action.Cast)
                    {
                        FlashAttack();
                        AoeZone.Spawn(GroundBelow(Player.position), aoeRadius, aoeDelay, AttackDamage, aoeMaterial);
                        nextCast = Now + castCooldown;
                    }
                    else if (action == Action.Fire)
                    {
                        FlashAttack();
                        Fire();
                        nextFire = Now + fireCooldown;
                    }
                    else
                    {
                        TeleportTo(FarthestPoint());
                        nextTeleport = Now + teleportCooldown;
                        nextCast = Mathf.Max(nextCast, Now + 1f);
                    }
                    action = Action.None;
                }
                return;
            }

            float d = FlatDistanceTo(Player.position);
            if (d < teleportTrigger && Now >= nextTeleport)
            {
                action = Action.Teleport;
                SelectAttackAnim(2);   // 3D 모델: 순간이동 = 두 손을 모으는 동작(05 12.6)
                BeginTelegraph(teleportTelegraph);
                return;
            }

            if (d < preferredMin) MoveBy(-transform.forward * (moveSpeed * dt));
            else if (d > preferredMax) MoveBy(transform.forward * (moveSpeed * dt));
            else
            {
                if (Now >= strafeFlipAt)
                {
                    strafeDir = -strafeDir;
                    strafeFlipAt = Now + 3f;
                }
                MoveBy(transform.right * (strafeDir * moveSpeed * 0.6f * dt));
            }

            if (Now >= nextCast)
            {
                action = Action.Cast;
                SelectAttackAnim(1);   // 장판 = 땅에 마법을 거는 동작
                BeginTelegraph(castTelegraph);
            }
            else if (Now >= nextFire)
            {
                action = Action.Fire;
                SelectAttackAnim(0);   // 마법탄 = 손바닥을 내미는 동작
                BeginTelegraph(fireTelegraph);
            }
        }

        void Fire()
        {
            float r = transform.localScale.x * 0.5f;
            Vector3 muzzle = transform.position + Vector3.up * 0.4f + transform.forward * (r + projectileSize * 0.5f + 0.2f);
            Vector3 aim = Player.position + Vector3.up * 1.2f;

            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "MageOrb";
            Destroy(go.GetComponent<Collider>());
            go.transform.position = muzzle;
            go.transform.localScale = Vector3.one * projectileSize;
            if (projectileMaterial != null) go.GetComponent<Renderer>().sharedMaterial = projectileMaterial;

            var p = go.AddComponent<Projectile>();
            p.speed = projectileSpeed;
            p.radius = projectileSize * 0.5f;
            p.lifetime = 8f;
            p.Launch(aim - muzzle, AttackDamage);
        }

        protected override void OnInterrupted()
        {
            // 끊긴 패턴만 재사용 대기의 절반을 기다린다. 순간이동은 대기 없이 다시 쓸 수 있다(04 7.3)
            if (action == Action.Fire) nextFire = Now + fireCooldown * 0.5f;
            else if (action == Action.Cast) nextCast = Now + castCooldown * 0.5f;
            action = Action.None;
        }

        Vector3 FarthestPoint()
        {
            Vector3 best = transform.position;
            float bestDist = -1f;
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4f;
                var p = new Vector3(Mathf.Sin(a) * teleportRadius, transform.position.y, Mathf.Cos(a) * teleportRadius);
                Vector3 diff = p - Player.position;
                diff.y = 0f;
                if (diff.sqrMagnitude > bestDist)
                {
                    bestDist = diff.sqrMagnitude;
                    best = p;
                }
            }
            return best;
        }

        static readonly RaycastHit[] groundHits = new RaycastHit[8];

        /// <summary>플레이어 아래의 바닥 높이 (공중에 있어도 바닥에 장판을 깐다)</summary>
        static Vector3 GroundBelow(Vector3 p)
        {
            int n = Physics.RaycastNonAlloc(p + Vector3.up * 0.5f, Vector3.down, groundHits, 30f, ~0, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue;
            Vector3 point = new Vector3(p.x, 0f, p.z);
            for (int i = 0; i < n; i++)
            {
                Collider c = groundHits[i].collider;
                if (c.GetComponentInParent<IDamageable>() != null) continue;
                if (groundHits[i].distance < best)
                {
                    best = groundHits[i].distance;
                    point = groundHits[i].point;
                }
            }
            return point;
        }

        protected override void OnRespawned()
        {
            action = Action.None;
            nextCast = Now + 1.5f;
            nextFire = Now + 3f;
        }
    }
}
