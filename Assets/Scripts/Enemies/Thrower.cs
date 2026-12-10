using UnityEngine;

namespace TowerClimb
{
    /// <summary>
    /// 투척병(04 3.1): 거리를 유지하며 투사체를 던진다. 던지기 전에 0.5초 예고(붉게 변함)가 있고,
    /// 투사체는 던지는 순간의 플레이어 위치를 향해 날아가므로 움직이면 피할 수 있다.
    /// </summary>
    public class Thrower : Enemy
    {
        public override HitMaterial SoundMaterial => HitMaterial.Bone;
        public float moveSpeed = 3.5f;
        [Tooltip("이보다 가까우면 물러난다")] public float preferredMin = 7f;
        [Tooltip("이보다 멀면 다가간다")] public float preferredMax = 11f;
        public float fireCooldown = 2.5f;
        [Tooltip("05_Combat 8.3: 잡몹 최소 예고 0.4초")] public float telegraphTime = 0.5f;
        public float projectileSpeed = 14f;
        public Material projectileMaterial;
        [Tooltip("화살 3D 외형(+Z 방향으로 누운 프리팹, 05 12.6). 없으면 막대 상자")] public GameObject arrowVisualPrefab;

        float nextFireTime;
        float strafeDir = 1f;
        float strafeFlipAt;

        protected override void Start()
        {
            base.Start();
            // 처음에는 바로 던지지 않고 잠깐 자리를 잡는다. 층 번호별로 같은 결과가 나오도록 무작위를 쓰지 않는다.
            nextFireTime = Now + fireCooldown * 0.6f;
        }

        protected override void Think(float dt)
        {
            if (Player == null) return;

            FaceTarget(Player.position);

            if (Telegraphing)
            {
                if (TickTelegraph(dt)) Fire();
                return;
            }

            float d = FlatDistanceTo(Player.position);
            if (d < preferredMin)
            {
                MoveBy(-transform.forward * (moveSpeed * SpeedMul * dt));
            }
            else if (d > preferredMax)
            {
                MoveBy(transform.forward * (moveSpeed * SpeedMul * dt));
            }
            else
            {
                if (Now >= strafeFlipAt)
                {
                    strafeDir = -strafeDir;
                    strafeFlipAt = Now + 3f;
                }
                MoveBy(transform.right * (strafeDir * moveSpeed * SpeedMul * 0.6f * dt));
            }

            if (Now >= nextFireTime) BeginTelegraph(telegraphTime);
        }

        protected override void OnInterrupted() => nextFireTime = Now + fireCooldown * 0.5f;

        void Fire()
        {
            FlashAttack();
            nextFireTime = Now + fireCooldown;

            Vector3 muzzle = transform.position + Vector3.up * 0.4f + transform.forward * 0.8f;
            Vector3 aim = Player.position + Vector3.up * 1.2f;

            // 해골 궁수의 화살(M6, 04 0.1): 3D 화살 모델, 없으면 길쭉한 막대. 판정은 예전 구슬과 같다(Projectile.radius 0.2)
            var go = new GameObject("Arrow");
            go.transform.position = muzzle;
            if (arrowVisualPrefab != null) Instantiate(arrowVisualPrefab, go.transform);
            else
            {
                var shaft = GameObject.CreatePrimitive(PrimitiveType.Cube);
                shaft.name = "Shaft";
                Destroy(shaft.GetComponent<Collider>());
                shaft.transform.SetParent(go.transform, false);
                shaft.transform.localScale = new Vector3(0.07f, 0.07f, 0.9f);
                if (projectileMaterial != null) shaft.GetComponent<Renderer>().sharedMaterial = projectileMaterial;
            }
            var p = go.AddComponent<Projectile>();
            p.speed = projectileSpeed;
            p.Launch(aim - muzzle, AttackDamage);
        }
    }
}
