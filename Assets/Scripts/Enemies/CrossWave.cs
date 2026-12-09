using System.Collections.Generic;
using UnityEngine;

namespace TowerClimb
{
    /// <summary>
    /// 40층 쌍검 기사(re)의 흑염 X자 검기 (04 8.6, 7.15). 세로로 선 X자가 수평으로 날아간다.
    /// 플레이어 몸(발~머리)이 X의 두 팔 중 하나에 닿으면 피해. X의 가운데(교차점)는 가슴 높이라 정면은 맞고,
    /// 양옆의 빈 쐐기(X자 사이)로 비켜서면 맞지 않는다. 패링하면 사라지고(투사체, 게이지 없음) 대시 무적으로도 피한다.
    /// </summary>
    public class CrossWave : MonoBehaviour
    {
        static readonly List<CrossWave> Active = new List<CrossWave>();

        Vector3 direction;
        float speed, remaining, halfWidth, centerHeight, slope;
        int damage;
        bool done;
        PlayerHealth player;
        PlayerParry parry;

        const float ArmThickness = 0.3f;
        const float BodyRadius = 0.35f;

        public static void DestroyAll()
        {
            for (int i = Active.Count - 1; i >= 0; i--)
                if (Active[i] != null) Destroy(Active[i].gameObject);
            Active.Clear();
        }

        /// <param name="groundFrom">출발점(바닥 높이)</param>
        /// <param name="width">X 전체 폭</param>
        /// <param name="armAngle">팔이 수평과 이루는 각도. 클수록 양옆 빈 곳이 넓다</param>
        public static CrossWave Spawn(Vector3 groundFrom, Vector3 direction, float width, float speed, float distance,
                                      int damage, float centerHeight, float armAngle, Material mat)
        {
            direction.y = 0f;
            direction = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector3.forward;
            var root = new GameObject("CrossWave");
            root.transform.SetPositionAndRotation(new Vector3(groundFrom.x, centerHeight, groundFrom.z), Quaternion.LookRotation(direction));

            var w = root.AddComponent<CrossWave>();
            w.direction = direction;
            w.speed = speed;
            w.remaining = distance;
            w.damage = damage;
            w.halfWidth = width * 0.5f;
            w.centerHeight = centerHeight;
            w.slope = Mathf.Tan(armAngle * Mathf.Deg2Rad);
            w.player = FindAnyObjectByType<PlayerHealth>();
            if (w.player != null) w.parry = w.player.GetComponent<PlayerParry>();

            // 두 팔: 폭 width, 각도 ±armAngle의 입체 초승달 흑염 검광 (바닥 아래로 들어간 부분은 바닥에 가려진다)
            float armLength = width / Mathf.Cos(armAngle * Mathf.Deg2Rad);
            var mpb = new MaterialPropertyBlock();
            Color darkFlame = new Color(EnemyVfx.DarkPurple.r * 1.6f, EnemyVfx.DarkPurple.g * 1.4f, EnemyVfx.DarkPurple.b * 1.6f, 0.95f);
            mpb.SetColor("_BaseColor", darkFlame);
            mpb.SetColor("_Color", darkFlame);
            for (int side = -1; side <= 1; side += 2)
            {
                var arm = new GameObject("Arm");
                arm.transform.SetParent(root.transform, false);
                arm.transform.localRotation = Quaternion.Euler(0f, 0f, side * armAngle);
                arm.transform.localScale = new Vector3(armLength, 1.5f, 0.95f);
                var mf = arm.AddComponent<MeshFilter>();
                mf.sharedMesh = VfxAssets.CrescentMesh;
                var mr = arm.AddComponent<MeshRenderer>();
                mr.sharedMaterial = VfxAssets.SlashMeshAdditive;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.SetPropertyBlock(mpb);
            }
            EnemyVfx.AttachOrbTrail(root.transform, EnemyVfx.DarkPurple, 0.5f);
            Active.Add(w);
            return w;
        }

        void OnDestroy() => Active.Remove(this);

        void Update()
        {
            float step = Mathf.Min(remaining, speed * Time.deltaTime * Enemy.TimeScale);
            // 벽·기둥에 닿으면 사라진다 (플레이어·적은 무시)
            if (Physics.Raycast(transform.position, direction, out RaycastHit wall, step + 0.2f, ~0, QueryTriggerInteraction.Ignore)
                && wall.collider.GetComponentInParent<IDamageable>() == null)
            {
                EnemyVfx.SpawnMagicImpact(transform.position, EnemyVfx.DarkPurple, 1.3f);
                Destroy(gameObject);
                return;
            }
            Vector3 before = transform.position;
            transform.position += direction * step;
            remaining -= step;
            if (!done) TryHit(before);
            if (remaining <= 0.001f) Destroy(gameObject);
        }

        void TryHit(Vector3 before)
        {
            if (player == null || player.IsDead) return;
            Vector3 p = player.transform.position;
            // 이번 프레임에 X가 지나간 판 사이에 플레이어가 있었나 (진행 방향 거리)
            float along = Vector3.Dot(p - before, direction);
            float travelled = Vector3.Dot(transform.position - before, direction);
            if (along < -BodyRadius || along > travelled + BodyRadius) return;

            // X 판 위의 좌표: x = 옆, y = 높이(가운데 기준)
            Vector3 right = Vector3.Cross(Vector3.up, direction);
            float x = Vector3.Dot(p - transform.position, right);
            if (Mathf.Abs(x) > halfWidth + BodyRadius) return;

            bool touch = false;
            float norm = Mathf.Sqrt(1f + slope * slope);
            for (int i = 0; i < 3 && !touch; i++)
            {
                float y = p.y + 0.2f + i * 0.7f - centerHeight;   // 발목·허리·머리
                float d1 = Mathf.Abs(y - slope * x) / norm;
                float d2 = Mathf.Abs(y + slope * x) / norm;
                if (Mathf.Min(d1, d2) <= ArmThickness * 0.5f + BodyRadius) touch = true;
            }
            if (!touch) return;

            done = true;
            player.TakeDamage(new DamageInfo
            {
                amount = damage,
                kind = HitKind.Normal,
                sourcePosition = transform.position - direction,
                knockbackDistance = 1.5f,
                attacker = null,     // 투사체 패링은 그로기 게이지가 없다 (05 8.4)
                projectile = true,
            });
            if (parry != null && Mathf.Approximately(parry.LastSuccessTime, Time.time))
            {
                EnemyVfx.SpawnMagicImpact(transform.position, CombatVfx.ParryCyan, 1.4f);
                Destroy(gameObject);
            }
        }
    }
}
