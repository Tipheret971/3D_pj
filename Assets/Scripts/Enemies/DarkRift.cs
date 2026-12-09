using System.Collections.Generic;
using UnityEngine;

namespace TowerClimb
{
    /// <summary>
    /// 30층 골렘(re)의 어둠의 균열 (04 8.4, 7.13). 바닥에 lifetime 동안 남는 장판.
    /// 안에 있으면 tick마다 피해를 받는다(패링 불가, 바닥에서 1 m 넘게 떠 있으면 안 맞음). 시간 감속 중에는 느리게 흐른다.
    /// </summary>
    public class DarkRift : MonoBehaviour
    {
        static readonly List<DarkRift> Active = new List<DarkRift>();

        float radius, lifetime, tick, nextTick;
        int damage;
        PlayerHealth player;

        public static void DestroyAll()
        {
            for (int i = Active.Count - 1; i >= 0; i--)
                if (Active[i] != null) Destroy(Active[i].gameObject);
            Active.Clear();
        }

        public static DarkRift Spawn(Vector3 groundPoint, float radius, float lifetime, float tick, int damage, Material mat)
        {
            var root = new GameObject("DarkRift");
            root.transform.position = groundPoint;
            var r = root.AddComponent<DarkRift>();
            r.radius = radius;
            r.lifetime = lifetime;
            r.tick = tick;
            r.nextTick = 0f;
            r.damage = damage;
            r.player = FindAnyObjectByType<PlayerHealth>();
            // 회피·패링 불가 장판 = 반투명 보라(05 12.9). 터지지 않고 머무르는 장판이라 안쪽 원은 없다
            AoeZone.MakeDisc(root.transform, "Rift", 0.025f, radius * 2f, mat, AttackPalette.Zone(true));
            EnemyVfx.AttachDarkRiftParticles(root.transform, radius);
            Active.Add(r);
            return r;
        }

        void OnDestroy() => Active.Remove(this);

        void Update()
        {
            float dt = Time.deltaTime * Enemy.TimeScale;
            lifetime -= dt;
            if (lifetime <= 0f) { Destroy(gameObject); return; }

            nextTick -= dt;
            if (nextTick > 0f || player == null) return;
            Vector3 to = player.transform.position - transform.position;
            if (to.y > 1f || to.y < -0.5f) return;
            to.y = 0f;
            if (to.magnitude > radius) return;

            nextTick = tick;
            player.TakeDamage(new DamageInfo
            {
                amount = damage,
                kind = HitKind.Normal,
                sourcePosition = transform.position,
                unparryable = true,
                noStun = true,   // 지속 피해는 경직·넉백 없이 피해만 (빠져나갈 수 있게)
            });
        }
    }
}
