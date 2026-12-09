using System.Collections.Generic;
using UnityEngine;

namespace TowerClimb
{
    /// <summary>
    /// 25층 마법사 보스의 파동 (04 8.3, 7.12). 보스 발밑에서 바닥을 따라 퍼지는 고리.
    /// 고리가 플레이어를 지나는 순간 플레이어 발이 바닥에서 hitHeight 아래면 맞는다 — 줄넘기하듯 점프로 넘는다.
    /// 패링·대시 무적으로 피할 수 없다. 고리 하나는 한 번만 맞힌다.
    /// </summary>
    public class ShockRing : MonoBehaviour
    {
        static readonly List<ShockRing> Active = new List<ShockRing>();
        const int Segments = 72;

        float speed, maxRadius, thickness, hitHeight, r;
        int damage;
        bool hitDone;
        LineRenderer line;
        ParticleSystem ringPs;
        PlayerHealth player;

        public static void DestroyAll()
        {
            for (int i = Active.Count - 1; i >= 0; i--)
                if (Active[i] != null) Destroy(Active[i].gameObject);
            Active.Clear();
        }

        public static ShockRing Spawn(Vector3 groundCenter, float speed, float maxRadius, float thickness, float hitHeight, int damage,
                                      Material mat, Color color)
        {
            var go = new GameObject("ShockRing");
            go.transform.position = groundCenter;
            var ring = go.AddComponent<ShockRing>();
            ring.speed = speed;
            ring.maxRadius = maxRadius;
            ring.thickness = thickness;
            ring.hitHeight = hitHeight;
            ring.damage = damage;
            ring.r = 0.5f;

            var line = go.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.loop = true;
            line.positionCount = Segments;
            line.widthMultiplier = thickness;
            line.numCornerVertices = 2;
            if (mat != null) line.sharedMaterial = mat;
            line.startColor = line.endColor = color;
            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", color);
            block.SetColor("_Color", color);
            line.SetPropertyBlock(block);
            ring.line = line;
            ring.ringPs = AttachRingSparks(go.transform, color);
            ring.player = FindAnyObjectByType<PlayerHealth>();
            ring.UpdateLine();
            Active.Add(ring);
            return ring;
        }

        void OnDestroy() => Active.Remove(this);

        void Update()
        {
            float before = r;
            r += speed * Time.deltaTime * Enemy.TimeScale;   // 시간 감속 중에는 느리게 퍼진다
            UpdateLine();

            if (!hitDone && player != null)
            {
                Vector3 to = player.transform.position - transform.position;
                float h = to.y;
                to.y = 0f;
                float d = to.magnitude;
                // 이번 프레임에 고리(두께 포함)가 플레이어 위치를 지났나
                float half = thickness * 0.5f;
                if (d >= before - half && d <= r + half && h < hitHeight && h > -0.5f)
                {
                    hitDone = true;
                    player.TakeDamage(new DamageInfo
                    {
                        amount = damage,
                        kind = HitKind.Normal,
                        sourcePosition = transform.position,
                        knockbackDistance = 1f,
                        unparryable = true,
                        undodgeable = true,
                    });
                }
            }

            if (r >= maxRadius) Destroy(gameObject);
        }

        void UpdateLine()
        {
            Vector3 c = transform.position + Vector3.up * 0.15f;
            if (ringPs != null)
            {
                var sh = ringPs.shape;
                sh.radius = r;
                var em = ringPs.emission;
                em.rateOverTime = Mathf.Clamp(r * 10f, 18f, 95f);
            }
            for (int i = 0; i < Segments; i++)
            {
                float a = i * Mathf.PI * 2f / Segments;
                line.SetPosition(i, c + new Vector3(Mathf.Sin(a) * r, 0f, Mathf.Cos(a) * r));
            }
        }

        static ParticleSystem AttachRingSparks(Transform parent, Color color)
        {
            var go = new GameObject("RingSparks");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = Vector3.up * 0.15f;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.18f, 0.34f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 2.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.28f);
            main.startColor = color;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 90;

            var em = ps.emission;
            em.rateOverTime = 24f;

            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Circle;
            sh.radius = 0.5f;
            sh.radiusThickness = 0f; // 테두리에서만 방출
            sh.rotation = new Vector3(-90f, 0f, 0f);

            var sz = ps.sizeOverLifetime;
            sz.enabled = true;
            sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0f)));

            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = VfxAssets.GlowAdditive;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ps.Play();
            return ps;
        }
    }
}
