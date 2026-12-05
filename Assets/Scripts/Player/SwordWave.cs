using System.Collections.Generic;
using UnityEngine;

namespace TowerClimb
{
    /// <summary>
    /// 검기 (03 4.3, 05 7A.2). 검 기본 공격마다 카메라 정면으로 날아가는 판정.
    /// - 1타: 오른쪽 아래 → 왼쪽 위로 이어지는 사선
    /// - 2타: 왼쪽 아래 → 오른쪽 위로 이어지는 사선
    /// - 3타(찌르기): 화면 중앙 한 점(작은 구)
    /// 적은 관통하며 같은 적에게는 한 번만 맞는다. 벽·바닥·기둥에 중심이 닿으면 사라진다.
    /// 지금은 프리미티브 도형으로 그린다 (M6에서 이펙트로 교체).
    /// </summary>
    public class SwordWave : MonoBehaviour
    {
        public enum Shape { Slash1, Slash2, Thrust }

        static readonly List<SwordWave> Active = new List<SwordWave>();
        static Material sharedMaterial;

        Shape shape;
        int damage;
        System.Action<int> onDamageDealt;   // 흡혈 등 피해를 준 뒤의 처리
        float length, size, maxDistance, traveled;
        Vector3 direction;
        Quaternion rotation;
        Renderer rend;
        readonly HashSet<IDamageable> hitSet = new HashSet<IDamageable>();
        readonly Collider[] overlap = new Collider[32];

        public static void DestroyAll()
        {
            for (int i = Active.Count - 1; i >= 0; i--)
                if (Active[i] != null) Destroy(Active[i].gameObject);
            Active.Clear();
        }

        public static SwordWave Spawn(Vector3 origin, Quaternion camRotation, Shape shape, int level, int damage, System.Action<int> onDamageDealt = null)
        {
            int i = Mathf.Clamp(level, 1, AbilityRules.MaxLevel) - 1;
            GameObject go = GameObject.CreatePrimitive(shape == Shape.Thrust ? PrimitiveType.Sphere : PrimitiveType.Cube);
            go.name = "SwordWave";
            Destroy(go.GetComponent<Collider>());

            var w = go.AddComponent<SwordWave>();
            w.shape = shape;
            w.damage = damage;
            w.onDamageDealt = onDamageDealt;
            w.direction = camRotation * Vector3.forward;
            w.maxDistance = AbilityRules.WaveDistance[i];

            if (shape == Shape.Thrust)
            {
                w.size = AbilityRules.WaveThrustSize[i];
                w.rotation = camRotation;
                go.transform.localScale = Vector3.one * w.size;
            }
            else
            {
                // 카메라 기준으로 기울인 가는 막대. 1타는 오른쪽 아래→왼쪽 위(-), 2타는 왼쪽 아래→오른쪽 위(+)
                float roll = shape == Shape.Slash1 ? -AbilityRules.WaveSlashAngle : AbilityRules.WaveSlashAngle;
                w.length = AbilityRules.WaveLength[i];
                w.rotation = camRotation * Quaternion.Euler(0f, 0f, roll);
                go.transform.localScale = new Vector3(w.length, 0.08f, AbilityRules.WaveThickness * 0.5f);
            }

            go.transform.SetPositionAndRotation(origin, w.rotation);
            w.rend = go.GetComponent<Renderer>();
            w.rend.sharedMaterial = GetMaterial();
            w.rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Active.Add(w);
            return w;
        }

        static Material GetMaterial()
        {
            if (sharedMaterial != null) return sharedMaterial;
            Shader s = Shader.Find("Universal Render Pipeline/Unlit");
            if (s == null) s = Shader.Find("Sprites/Default");
            sharedMaterial = new Material(s) { name = "SwordWave (runtime)" };
            Color c = new Color(0.55f, 0.9f, 1f);
            if (sharedMaterial.HasProperty("_BaseColor")) sharedMaterial.SetColor("_BaseColor", c);
            if (sharedMaterial.HasProperty("_Color")) sharedMaterial.SetColor("_Color", c);
            return sharedMaterial;
        }

        void OnDestroy() => Active.Remove(this);

        void Update()
        {
            float step = AbilityRules.WaveSpeed * Time.deltaTime;

            // 중심선이 벽·바닥·기둥에 닿으면 그 지점까지만 가서 사라진다 (적·플레이어는 통과)
            bool blocked = false;
            if (Physics.Raycast(transform.position, direction, out RaycastHit wall, step, ~0, QueryTriggerInteraction.Ignore)
                && wall.collider.GetComponentInParent<IDamageable>() == null)
            {
                step = wall.distance;
                blocked = true;
            }

            transform.position += direction * step;
            traveled += step;
            HitEnemies();

            if (blocked || traveled >= maxDistance)
            {
                Destroy(gameObject);
                return;
            }

            // 끝으로 갈수록 조금 가늘어지게 해서 사거리를 보여 준다
            float t = traveled / maxDistance;
            if (shape == Shape.Thrust) transform.localScale = Vector3.one * size * Mathf.Lerp(1f, 0.6f, t);
            else transform.localScale = new Vector3(length, Mathf.Lerp(0.08f, 0.03f, t), AbilityRules.WaveThickness * 0.5f);
        }

        void HitEnemies()
        {
            int n;
            if (shape == Shape.Thrust)
            {
                n = Physics.OverlapSphereNonAlloc(transform.position, size * 0.5f, overlap, ~0, QueryTriggerInteraction.Ignore);
            }
            else
            {
                var half = new Vector3(length * 0.5f, 0.15f, AbilityRules.WaveThickness * 0.5f);
                n = Physics.OverlapBoxNonAlloc(transform.position, half, overlap, rotation, ~0, QueryTriggerInteraction.Ignore);
            }

            for (int k = 0; k < n; k++)
            {
                IDamageable target = overlap[k].GetComponentInParent<IDamageable>();
                if (target == null || target.Team == Team.Player || target.IsDead || !hitSet.Add(target)) continue;
                bool dealt = target.TakeDamage(new DamageInfo
                {
                    amount = damage,
                    kind = HitKind.Normal,
                    sourcePosition = transform.position - direction,
                });
                if (dealt) onDamageDealt?.Invoke(damage);
            }
        }
    }
}
