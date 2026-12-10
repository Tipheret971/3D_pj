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

        Shape shape;
        int damage;
        System.Action<int, Vector3> onDamageDealt;   // 흡혈 등 피해를 준 뒤의 처리 (피해량, 적중 위치)
        float length, size, maxDistance, traveled;
        Vector3 direction;
        Quaternion rotation;
        Renderer rend;
        MaterialPropertyBlock mpb;
        readonly HashSet<IDamageable> hitSet = new HashSet<IDamageable>();
        readonly Collider[] overlap = new Collider[32];

        public static void DestroyAll()
        {
            for (int i = Active.Count - 1; i >= 0; i--)
                if (Active[i] != null) Destroy(Active[i].gameObject);
            Active.Clear();
        }

        public static SwordWave Spawn(Vector3 origin, Quaternion camRotation, Shape shape, int level, int damage, System.Action<int, Vector3> onDamageDealt = null)
        {
            int i = Mathf.Clamp(level, 1, AbilityRules.MaxLevel) - 1;
            var go = new GameObject("SwordWave");
            AudioManager.PlaySwordWave();

            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = shape == Shape.Thrust ? VfxAssets.ThrustMesh : VfxAssets.CrescentMesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = VfxAssets.SlashMeshAdditive;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var w = go.AddComponent<SwordWave>();
            w.shape = shape;
            w.damage = damage;
            w.onDamageDealt = onDamageDealt;
            w.direction = camRotation * Vector3.forward;
            w.maxDistance = AbilityRules.WaveDistance[i];
            w.rend = mr;
            w.mpb = new MaterialPropertyBlock();

            if (shape == Shape.Thrust)
            {
                w.size = AbilityRules.WaveThrustSize[i];
                w.rotation = camRotation;
                go.transform.localScale = Vector3.one * w.size;
            }
            else
            {
                // 카메라 기준으로 기울인 입체 초승달 검기. 1타는 오른쪽 아래→왼쪽 위(-), 2타는 왼쪽 아래→오른쪽 위(+)
                float roll = shape == Shape.Slash1 ? -AbilityRules.WaveSlashAngle : AbilityRules.WaveSlashAngle;
                w.length = AbilityRules.WaveLength[i];
                w.rotation = camRotation * Quaternion.Euler(0f, 0f, roll);
                go.transform.localScale = new Vector3(w.length, 1.35f, AbilityRules.WaveThickness * 1.4f);
            }

            go.transform.SetPositionAndRotation(origin, w.rotation);
            w.ApplyColor(1f);
            w.AttachTrailParticles();
            Active.Add(w);
            return w;
        }

        void ApplyColor(float alpha)
        {
            if (rend == null) return;
            // HDR 급 밝기(>1)로 날아가는 초승달이 배경에 묻히지 않고 선명하게 보이도록 강조
            Color baseCol = shape == Shape.Thrust ? CombatVfx.StrikeGold : new Color(0.85f, 0.97f, 1f, 1f);
            Color c = new Color(baseCol.r * 1.6f, baseCol.g * 1.6f, baseCol.b * 1.6f, alpha);
            mpb.SetColor("_BaseColor", c);
            mpb.SetColor("_Color", c);
            rend.SetPropertyBlock(mpb);
        }

        void AttachTrailParticles()
        {
            var pGo = new GameObject("WaveTrail");
            pGo.transform.SetParent(transform, false);
            var ps = pGo.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.16f, 0.28f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.24f);
            main.startColor = shape == Shape.Thrust ? CombatVfx.StrikeGold : CombatVfx.SteelCyan;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 60;

            var em = ps.emission;
            em.rateOverTime = 85f;

            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Box;
            sh.scale = shape == Shape.Thrust ? Vector3.one * 0.25f : new Vector3(0.85f, 0.05f, 0.1f);

            var sz = ps.sizeOverLifetime;
            sz.enabled = true;
            sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0f)));

            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = VfxAssets.GlowAdditive;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ps.Play();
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
                if (blocked) CombatVfx.SpawnWaveImpact(transform.position, -direction);
                Destroy(gameObject);
                return;
            }

            // 끝으로 갈수록 조금 얇고 투명해지며 사거리를 보여 준다
            float t = traveled / maxDistance;
            if (shape == Shape.Thrust) transform.localScale = Vector3.one * size * Mathf.Lerp(1f, 0.65f, t);
            else transform.localScale = new Vector3(length, Mathf.Lerp(1.35f, 0.65f, t), AbilityRules.WaveThickness * Mathf.Lerp(1.4f, 0.7f, t));
            ApplyColor(Mathf.Lerp(1f, 0.35f, t * t));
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
                if (dealt)
                {
                    Vector3 hitPos = overlap[k].ClosestPoint(transform.position);
                    CombatVfx.SpawnWaveImpact(hitPos, -direction);
                    onDamageDealt?.Invoke(damage, hitPos);
                }
            }
        }
    }
}
