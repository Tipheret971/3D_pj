using UnityEngine;

namespace TowerClimb
{
    /// <summary>
    /// 쌍검 기사가 던지는 칼 (04 7.7). 수평으로 maxDistance만큼 날아가 바닥에 멈춘다(벽·기둥에 닿으면 그 자리에서 멈춤).
    /// 날아가는 동안 플레이어에게 한 번 닿으면 약한 피해를 주고 계속 날아간다. 대시로 피할 수 있다.
    /// 패링하면 그 자리에서 사라진다(Parried). 칼 패링은 기사의 그로기 게이지를 올리지 않는다. 기사는 멈춘 칼(Landed)로 돌진해 회수한다.
    /// </summary>
    public class ThrownSword : MonoBehaviour
    {
        public bool Landed { get; private set; }
        public bool Parried { get; private set; }

        Enemy owner;
        Vector3 direction;
        float speed, remaining, hitRadius;
        float landY = 0.5f;
        int damage;
        bool hitDone;
        PlayerHealth player;
        PlayerParry parry;

        public static ThrownSword Spawn(Enemy owner, Vector3 from, Vector3 direction, float distance, float speed,
                                        int damage, float hitRadius, Material mat, GameObject visualPrefab = null)
        {
            GameObject go;
            if (visualPrefab != null)
            {
                go = Instantiate(visualPrefab);
                go.name = "ThrownSword";
            }
            else
            {
                go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = "ThrownSword";
                Destroy(go.GetComponent<Collider>());
                go.transform.localScale = new Vector3(0.15f, 0.15f, 1.4f);
                if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
            }
            direction.y = 0f;
            direction = direction.sqrMagnitude > 0.0001f ? direction.normalized : owner.transform.forward;
            go.transform.position = from;
            go.transform.rotation = Quaternion.LookRotation(direction);

            var s = go.AddComponent<ThrownSword>();
            s.owner = owner;
            s.direction = direction;
            s.remaining = distance;
            s.speed = speed;
            s.damage = damage;
            s.hitRadius = hitRadius;
            s.landY = visualPrefab != null ? 0.25f : 0.5f;
            s.player = FindAnyObjectByType<PlayerHealth>();
            if (s.player != null) s.parry = s.player.GetComponent<PlayerParry>();
            return s;
        }

        void Update()
        {
            if (Landed || Parried) return;

            float step = Mathf.Min(remaining, speed * Time.deltaTime * Enemy.TimeScale);
            // 벽·기둥에 막히면 그 앞에서 멈춘다 (플레이어·적은 무시)
            if (Physics.Raycast(transform.position, direction, out RaycastHit wall, step + 0.7f, ~0, QueryTriggerInteraction.Ignore)
                && wall.collider.GetComponentInParent<IDamageable>() == null)
            {
                transform.position += direction * Mathf.Max(0f, wall.distance - 0.7f);
                Land();
                return;
            }

            transform.position += direction * step;
            remaining -= step;
            if (!hitDone) TryHitPlayer();
            if (!Parried && remaining <= 0.001f) Land();
        }

        void TryHitPlayer()
        {
            if (player == null || player.IsDead) return;
            Vector3 center = player.transform.position + Vector3.up * 0.9f;
            Vector3 to = center - transform.position;
            if (Mathf.Abs(to.y) > 1.2f) return;
            to.y = 0f;
            if (to.magnitude > hitRadius) return;

            hitDone = true;
            player.TakeDamage(new DamageInfo
            {
                amount = damage,
                kind = HitKind.Normal,
                sourcePosition = transform.position - direction,
                knockbackDistance = 0.8f,
                attacker = null,       // 패링해도 기사의 그로기 게이지는 오르지 않는다 (플레이테스트)
                projectile = true,
                hitMaterial = HitMaterial.Metal,
                hasHitMaterial = true,
            });

            if (parry != null && Mathf.Approximately(parry.LastSuccessTime, Time.time))
            {
                Parried = true;
                Destroy(gameObject);
            }
        }

        void Land()
        {
            Landed = true;
            // 바닥에 꽂힌 모양으로 비스듬히 세운다
            Vector3 p = transform.position;
            p.y = landY;
            transform.position = p;
            transform.rotation = Quaternion.LookRotation(direction) * Quaternion.Euler(60f, 0f, 0f);
        }
    }
}
