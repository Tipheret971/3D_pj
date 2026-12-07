using UnityEngine;

namespace TowerClimb
{
    /// <summary>
    /// 자폭체(잡몹, 04 3.1): 빠르게 다가와 멈춘 뒤 짧은 예고(붉어짐) 끝에 터진다. 터지면 스스로 사라지며 처치로 친다.
    /// 잡몹이라 예고 중에 일반 타격을 맞으면 폭발이 끊기고 다시 쫓아온다. 터지기 전에 처치하면 폭발하지 않는다.
    /// </summary>
    public class Bomber : Enemy
    {
        public float moveSpeed = 5.5f;
        [Tooltip("이 거리 안으로 들어오면 멈추고 폭발 예고를 시작한다")] public float triggerRange = 2f;
        [Tooltip("05_Combat 8.3: 잡몹 최소 예고 0.4초")] public float telegraphTime = 0.6f;
        public float blastRadius = 3f;
        public float knockback = 3f;
        [Tooltip("폭발 구체의 재질. 비우면 몸 재질을 쓴다")] public Material blastMaterial;
        [Tooltip("3D 모델일 때 폭발 예고 동안 몸이 이 배율까지 부풀어 오른다")] public float swellScale = 1.3f;
        Vector3 modelScale;
        bool modelScaleSaved;

        protected override void Think(float dt)
        {
            if (Player == null) return;

            if (Telegraphing)
            {
                if (TickTelegraph(dt)) Explode();
                else Swell(1f - TelegraphRemaining / Mathf.Max(0.01f, telegraphTime));
                return;
            }
            Swell(0f);

            FaceTarget(Player.position);
            if (FlatDistanceTo(Player.position) <= triggerRange) BeginTelegraph(telegraphTime);
            else MoveBy(transform.forward * (moveSpeed * SpeedMul * dt));
        }

        // 터지기 직전 몸이 부풀어 오르며 떨린다(3D 모델일 때)
        void Swell(float t)
        {
            if (Anim == null) return;
            Transform m = Anim.transform;
            if (!modelScaleSaved) { modelScale = m.localScale; modelScaleSaved = true; }
            float k = t <= 0f ? 1f : Mathf.Lerp(1f, swellScale, t) * (1f + 0.04f * Mathf.Sin(Time.time * 60f) * t);
            m.localScale = modelScale * k;
        }

        protected override void OnInterrupted() => Swell(0f);

        void Explode()
        {
            FlashAttack();
            SpawnBlast();

            Vector3 to = Player.position - transform.position;
            if (Mathf.Abs(to.y) <= 2f)
            {
                to.y = 0f;
                if (to.magnitude <= blastRadius)
                {
                    Player.GetComponent<IDamageable>()?.TakeDamage(new DamageInfo
                    {
                        amount = AttackDamage,
                        kind = HitKind.Normal,
                        sourcePosition = transform.position,
                        knockbackDistance = knockback,
                        attacker = this,
                    });
                }
            }
            Kill(vanish: true);
        }

        void SpawnBlast()
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "Blast";
            Destroy(go.GetComponent<Collider>());
            go.transform.position = transform.position;
            go.transform.localScale = Vector3.one * (blastRadius * 2f);
            var r = GetComponentInChildren<Renderer>();
            Material m = blastMaterial != null ? blastMaterial : r != null ? r.sharedMaterial : null;
            if (m != null) go.GetComponent<Renderer>().sharedMaterial = m;
            Destroy(go, 0.15f);
        }
    }
}
