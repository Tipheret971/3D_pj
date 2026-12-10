using UnityEngine;

namespace TowerClimb
{
    /// <summary>
    /// 방패병(잡몹, 04 8.10): 정면에 방패를 들고 느리게 다가온다. 다른 잡몹과 달리 천천히 돌아서므로 옆·뒤로 돌아가 치면 된다.
    /// 정면 120°에서 받는 피해는 60% 줄이고 경직·넉백도 받지 않는다(일격·검기 포함, 패링 반격은 제외).
    /// 정면 3 m 안에 플레이어가 있으면 0.5초 예고 뒤 3 m 방패 돌진. 닿으면 피해와 2 m 넉백, 패링할 수 있다.
    /// </summary>
    public class ShieldBearer : Enemy
    {
        public override HitMaterial SoundMaterial => HitMaterial.Metal;
        public float moveSpeed = 2.5f;
        [Tooltip("초당 회전 각도. 다른 잡몹은 즉시 돌아선다")] public float turnSpeed = 90f;
        [Tooltip("정면 판정 부채꼴의 절반 각도 (120°의 절반)")] public float frontHalfAngle = 60f;
        [Tooltip("정면에서 받는 피해 감소율")] [Range(0f, 1f)] public float frontReduction = 0.6f;

        [Header("방패 돌진")]
        [Tooltip("플레이어가 이 거리 안, 정면에 있으면 돌진 예고를 시작한다")] public float chargeTrigger = 3f;
        [Tooltip("돌진을 시작할 수 있는 정면 각도(절반)")] public float chargeHalfAngle = 30f;
        [Tooltip("05 8.3 잡몹 최소 예고 0.4초보다 조금 길게")] public float chargeTelegraph = 0.5f;
        public float chargeDistance = 3f;
        public float chargeSpeed = 12f;
        [Tooltip("돌진 중 이 거리 안에 들어온 플레이어를 친다(몸 반지름 포함)")] public float chargeHitRadius = 1.3f;
        public float chargeKnockback = 2f;
        public float chargeRecover = 1.0f;
        public float chargeCooldown = 2.5f;

        float dashLeft;
        bool dashHit;
        float recoverUntil, nextCharge;
        Vector3 dashDir;

        Transform shieldT;
        Vector3 shieldPos;
        Quaternion shieldRot;

        protected override void Awake()
        {
            BuildShieldVisual();
            base.Awake();
            shieldT = transform.Find("Shield");
            if (shieldT != null)
            {
                shieldPos = shieldT.localPosition;
                shieldRot = shieldT.localRotation;
            }
            Died += _ => { if (shieldT != null && isActiveAndEnabled) StartCoroutine(DropShield()); };
        }

        protected override void OnRespawned()
        {
            EndDash();
            if (shieldT == null) return;
            shieldT.localPosition = shieldPos;
            shieldT.localRotation = shieldRot;
        }

        /// <summary>죽으면 방패가 앞으로 넘어진다(몸만 쓰러지고 방패가 서 있으면 어색해서). 아래 모서리를 축으로 0.5초 동안 90° 돈다.</summary>
        System.Collections.IEnumerator DropShield()
        {
            Bounds b = default;
            bool any = false;
            foreach (var r in shieldT.GetComponentsInChildren<Renderer>())
            {
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
            }
            if (!any) yield break;
            Vector3 pivot = new Vector3(b.center.x, b.min.y, b.center.z);   // 아래 모서리(월드)
            Vector3 axis = transform.right;
            float done = 0f;
            const float duration = 0.5f;
            while (done < 90f && shieldT != null)
            {
                float step = Mathf.Min(90f - done, 90f * Time.deltaTime / duration * (0.3f + done / 60f));
                shieldT.RotateAround(pivot, axis, step);
                done += step;
                yield return null;
            }
        }

        /// <summary>방패로 막는 공격인가: 출발점이 정면 부채꼴 안이고 패링 반격이 아니다</summary>
        public bool IsShielded(in DamageInfo info)
        {
            if (info.kind == HitKind.Parry) return false;
            Vector3 to = info.sourcePosition - transform.position;
            to.y = 0f;
            if (to.sqrMagnitude < 0.0001f) return false;
            return Vector3.Angle(transform.forward, to) <= frontHalfAngle;
        }

        protected override int ModifyIncomingDamage(in DamageInfo info, int amount)
            => IsShielded(info) ? Mathf.Max(1, Mathf.RoundToInt(amount * (1f - frontReduction))) : amount;

        // 정면에서 막은 공격으로는 경직되지도 밀려나지도 않는다 (사용자 결정 2026-12-07)
        protected override bool BlocksStagger(in DamageInfo info) => IsShielded(info);

        protected override void Think(float dt)
        {
            if (Player == null) return;

            if (dashLeft > 0f)
            {
                float step = Mathf.Min(dashLeft, chargeSpeed * dt);
                MoveBy(dashDir * step);
                dashLeft -= step;
                if (!dashHit) TryHitPlayer();
                if (dashLeft <= 0f) recoverUntil = Now + chargeRecover;
                return;
            }

            if (Telegraphing)
            {
                if (TickTelegraph(dt)) StartDash();
                return;
            }

            if (Now < recoverUntil) return;

            Vector3 to = Player.position - transform.position;
            to.y = 0f;
            if (to.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(to), turnSpeed * dt);

            float angle = Vector3.Angle(transform.forward, to);
            if (to.magnitude <= chargeTrigger && angle <= chargeHalfAngle && Now >= nextCharge)
            {
                BeginTelegraph(chargeTelegraph);
                return;
            }

            // 플레이어 쪽으로 어느 정도 돌아섰을 때만 걷는다(등 뒤의 플레이어에게서 멀어지지 않게)
            if (to.magnitude > 1.8f && angle < 60f) MoveBy(transform.forward * (moveSpeed * SpeedMul * dt));
        }

        void StartDash()
        {
            FlashAttack();
            dashDir = transform.forward;
            dashLeft = chargeDistance;
            dashHit = false;
            nextCharge = Now + chargeCooldown;
        }

        void TryHitPlayer()
        {
            Vector3 to = Player.position - transform.position;
            to.y = 0f;
            if (to.magnitude > chargeHitRadius * transform.localScale.x) return;
            if (Vector3.Angle(dashDir, to) > 70f) return;
            dashHit = true;
            Player.GetComponent<IDamageable>()?.TakeDamage(new DamageInfo
            {
                amount = AttackDamage,
                kind = HitKind.Normal,
                sourcePosition = transform.position,
                knockbackDistance = chargeKnockback,
                attacker = this,
            });
        }

        protected override void OnStaggered(bool strong) => EndDash();
        protected override void OnInterrupted() => EndDash();

        void EndDash()
        {
            if (dashLeft <= 0f) return;
            dashLeft = 0f;
            recoverUntil = Now + chargeRecover;
        }

        /// <summary>정면에 드는 판자 방패. 3D 모델이 없을 때만 쓴다(모델이 있으면 빌더가 3D 방패 소품 "Shield"를 붙여 두므로 건너뛴다). 몸과 같이 예고 색에 물든다.</summary>
        void BuildShieldVisual()
        {
            if (transform.Find("Shield") != null) return;
            var body = GetComponent<Renderer>();
            var shield = GameObject.CreatePrimitive(PrimitiveType.Cube);
            shield.name = "Shield";
            Destroy(shield.GetComponent<Collider>());
            shield.transform.SetParent(transform, false);
            shield.transform.localPosition = new Vector3(0f, 0.1f, 0.65f);
            shield.transform.localScale = new Vector3(1.1f, 1.4f, 0.12f);
            var r = shield.GetComponent<Renderer>();
            if (body != null)
            {
                r.material = new Material(body.sharedMaterial);
                string prop = r.material.HasProperty("_BaseColor") ? "_BaseColor" : "_Color";
                r.material.SetColor(prop, new Color(0.55f, 0.58f, 0.65f));
            }
        }
    }
}
