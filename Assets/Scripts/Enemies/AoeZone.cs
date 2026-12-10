using System.Collections.Generic;
using UnityEngine;

namespace TowerClimb
{
    /// <summary>
    /// 마법사의 장판. 바닥에 원이 표시되고 안쪽 원이 바깥까지 차오르면 터진다.
    /// 터질 때 원 안, 바닥에서 (점프 높이 + 0.3 m) 안에 있는 플레이어가 맞는다. 한 번 점프로는 못 피하고 2단 점프로 피할 수 있다.
    /// 패링할 수 없고 대시 무적으로도 피할 수 있다. 색은 AttackPalette: 반투명 빨강(대시로 못 피하면 보라), 안쪽 원은 조금 더 진하게 (05 12.9).
    /// </summary>
    public class AoeZone : MonoBehaviour
    {
        static readonly List<AoeZone> Active = new List<AoeZone>();
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        static readonly int LegacyColor = Shader.PropertyToID("_Color");

        /// <summary>점프 최대 높이보다 이만큼 높은 곳까지 맞는다 (04 7.3)</summary>
        public const float HitHeightMargin = 0.3f;

        /// <summary>true면 대시 무적으로도 못 피한다(35층 드래곤 2페이즈 발밑 장판). 원 밖으로 나가거나 2단 점프로만 피한다</summary>
        public bool undodgeable;

        float radius, delay, elapsed;
        int damage;
        bool exploded;
        Transform fill;
        Renderer fillRenderer;

        public static void DestroyAll()
        {
            for (int i = Active.Count - 1; i >= 0; i--)
                if (Active[i] != null) Destroy(Active[i].gameObject);
            Active.Clear();
        }

        /// <summary>장판을 깐다. undodgeable이면 대시 무적으로도 못 피하고 보라로 그린다.</summary>
        public static AoeZone Spawn(Vector3 groundPoint, float radius, float delay, int damage, Material mat, bool undodgeable = false)
        {
            Color ringColor = AttackPalette.Zone(undodgeable), fillColor = AttackPalette.Fill(undodgeable);
            var root = new GameObject("AoeZone");
            root.transform.position = groundPoint;
            var zone = root.AddComponent<AoeZone>();
            zone.radius = radius;
            zone.delay = Mathf.Max(0.05f, delay);
            zone.damage = damage;
            zone.undodgeable = undodgeable;

            MakeDisc(root.transform, "Ring", 0.02f, radius * 2f, mat, ringColor);
            zone.fillRenderer = MakeDisc(root.transform, "Fill", 0.03f, 0.01f, mat, fillColor);
            zone.fill = zone.fillRenderer.transform;
            Active.Add(zone);
            return zone;
        }

        /// <summary>바닥 원(납작한 실린더, 콜라이더 없음). 광전사의 광역 공격 표시도 쓴다.</summary>
        public static Renderer MakeDisc(Transform parent, string name, float y, float diameter, Material mat, Color color)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, y, 0f);
            go.transform.localScale = new Vector3(diameter, 0.005f, diameter);
            var r = go.GetComponent<Renderer>();
            if (mat != null) r.sharedMaterial = mat;
            SetColor(r, color);
            return r;
        }

        static void SetColor(Renderer r, Color c)
        {
            var block = new MaterialPropertyBlock();
            r.GetPropertyBlock(block);
            block.SetColor(BaseColor, c);
            block.SetColor(LegacyColor, c);
            r.SetPropertyBlock(block);
        }

        void OnDestroy() => Active.Remove(this);

        void Update()
        {
            if (exploded) return;
            elapsed += Time.deltaTime * Enemy.TimeScale;   // 시간 감속 중에는 장판도 느리게 차오른다
            float d = Mathf.Lerp(0.05f, radius * 2f, Mathf.Clamp01(elapsed / delay));
            fill.localScale = new Vector3(d, 0.005f, d);
            if (elapsed >= delay) Explode();
        }

        void Explode()
        {
            exploded = true;
            SetColor(fillRenderer, AttackPalette.Burst(undodgeable));
            EnemyVfx.SpawnZoneBurst(transform.position, radius, undodgeable);
            AudioManager.PlayExplosion(0.75f);
            Destroy(gameObject, 0.15f);

            var player = FindAnyObjectByType<PlayerHealth>();
            if (player == null) return;
            Vector3 to = player.transform.position - transform.position;
            var stats = player.GetComponent<PlayerStats>();
            float hitHeight = (stats != null && stats.config != null ? stats.config.jumpHeight : 1.2f) + HitHeightMargin;
            if (to.y > hitHeight || to.y < -0.5f) return;
            to.y = 0f;
            if (to.magnitude > radius) return;

            player.TakeDamage(new DamageInfo
            {
                amount = damage,
                kind = HitKind.Normal,
                sourcePosition = transform.position,
                knockbackDistance = 1.5f,
                unparryable = true,
                undodgeable = undodgeable,
            });
        }
    }
}
