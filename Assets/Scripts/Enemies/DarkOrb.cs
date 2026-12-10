using UnityEngine;

namespace TowerClimb
{
    /// <summary>
    /// 50층 마법사(re)의 어둠의 구체 (04 8.8, 7.17).
    /// 보스 주위를 돌다가, 보스가 Launch를 부르면 플레이어를 천천히 쫓는다(orbLife초 동안). 닿으면 피해를 주고 사라진다.
    /// 패링하면 보스에게 되돌아가 맞히고 보스의 그로기 게이지를 올린다(Archmage.OnOrbReturned).
    /// 투사체로 친다: 패링 판정은 PlayerParry.LastSuccessTime이 그 프레임인지로 본다(던진 칼과 같은 방식).
    /// 시간 감속(Enemy.TimeScale)을 따른다.
    /// </summary>
    public class DarkOrb : MonoBehaviour
    {
        enum Mode { Orbit, Chase, Return }

        const float Diameter = 0.7f;
        const float HitRadius = 0.6f;
        const float ReturnSpeed = 14f;
        const float OrbitSpeed = 90f;      // 도/초
        const float OrbitHeight = 1.2f;    // 보스 중심 기준

        Archmage owner;
        Mode mode;
        float angle, orbitRadius, speed, life, lifeLeft;
        int damage;
        Transform target;
        PlayerHealth player;
        PlayerParry parry;
        EnemyVfx.DarkFlameOrbFx orbFx;

        /// <summary>쫓거나 되돌아가는 중이면 true (보스는 이때 다음 구체를 보내지 않는다)</summary>
        public bool Busy => mode != Mode.Orbit;

        static readonly System.Collections.Generic.List<DarkOrb> all = new System.Collections.Generic.List<DarkOrb>();

        /// <summary>층이 끝날 때 남은 구체를 모두 지운다(FloorRunner.Finish)</summary>
        public static void DestroyAll()
        {
            foreach (DarkOrb o in all.ToArray()) if (o != null) Destroy(o.gameObject);
            all.Clear();
        }

        void OnEnable() => all.Add(this);
        void OnDisable() => all.Remove(this);

        public static DarkOrb Spawn(Archmage owner, float startAngle, float orbitRadius, float speed, float life, int damage, Material material)
        {
            // 판정만 남기고 메시/머터리얼 없이 흑마법 그 자체가 타오르는 순수 이펙트 구체로 구현
            var go = new GameObject("DarkOrb");
            var o = go.AddComponent<DarkOrb>();
            o.owner = owner;
            o.angle = startAngle;
            o.orbitRadius = orbitRadius;
            o.speed = speed;
            o.life = life;
            o.damage = damage;
            o.player = FindAnyObjectByType<PlayerHealth>();
            if (o.player != null) o.parry = o.player.GetComponent<PlayerParry>();
            o.transform.position = o.OrbitPoint();
            o.orbFx = EnemyVfx.AttachDarkFlameOrb(go.transform, Diameter * 1.15f, EnemyVfx.DarkPurple, EnemyVfx.DarkMagenta);
            return o;
        }

        public void Launch(Transform player)
        {
            if (mode != Mode.Orbit) return;
            target = player;
            mode = Mode.Chase;
            lifeLeft = life;
        }

        Vector3 OrbitPoint()
        {
            Vector3 c = owner != null ? owner.transform.position : transform.position;
            float r = orbitRadius;
            float a = angle * Mathf.Deg2Rad;
            return c + new Vector3(Mathf.Sin(a) * r, OrbitHeight, Mathf.Cos(a) * r);
        }

        void Update()
        {
            if (owner == null || owner.IsDead) { Destroy(gameObject); return; }
            float dt = Time.deltaTime * Enemy.TimeScale;

            switch (mode)
            {
                case Mode.Orbit:
                    angle += OrbitSpeed * dt;
                    transform.position = OrbitPoint();
                    break;

                case Mode.Chase:
                    lifeLeft -= dt;
                    if (lifeLeft <= 0f || target == null || player == null || player.IsDead) { Destroy(gameObject); return; }
                    Vector3 aim = target.position + Vector3.up * 0.9f;
                    transform.position = Vector3.MoveTowards(transform.position, aim, speed * dt);
                    TryHitPlayer(aim);
                    break;

                case Mode.Return:
                    Vector3 home = owner.transform.position + Vector3.up * 0.5f;
                    transform.position = Vector3.MoveTowards(transform.position, home, ReturnSpeed * dt);
                    if ((transform.position - home).magnitude <= owner.transform.localScale.x * 0.5f + 0.2f)
                    {
                        EnemyVfx.SpawnMagicImpact(transform.position, CombatVfx.ParryCyan, 1.5f);
                        owner.OnOrbReturned();
                        Destroy(gameObject);
                    }
                    break;
            }
        }

        void TryHitPlayer(Vector3 playerCenter)
        {
            Vector3 to = playerCenter - transform.position;
            if (Mathf.Abs(to.y) > 1.2f) return;
            to.y = 0f;
            if (to.magnitude > HitRadius) return;

            player.TakeDamage(new DamageInfo
            {
                amount = damage,
                kind = HitKind.Normal,
                sourcePosition = transform.position - (playerCenter - transform.position).normalized,
                knockbackDistance = 0.5f,
                attacker = null,       // 구체 자체는 그로기를 쌓지 않는다. 되돌아가 맞혀야 쌓인다
                projectile = true,
                hitMaterial = HitMaterial.Ether,
                hasHitMaterial = true,
            });

            if (parry != null && Mathf.Approximately(parry.LastSuccessTime, Time.time))
            {
                mode = Mode.Return;
                if (orbFx != null) orbFx.SetColor(CombatVfx.ParryCyan, CombatVfx.StrikeGold, true);
            }
            else
            {
                EnemyVfx.SpawnMagicImpact(transform.position, EnemyVfx.DarkPurple, 1.1f);
                Destroy(gameObject);
            }
        }
    }
}
