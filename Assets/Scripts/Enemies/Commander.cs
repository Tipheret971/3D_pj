using UnityEngine;

namespace TowerClimb
{
    /// <summary>
    /// 지휘관(엘리트, 04 8.10): 공격하지 않는다. 느리게 움직이며 플레이어와 10~15 m 거리를 유지하고,
    /// 반경 13 m 안의 잡몹을 강화한다(공격력 +30%, 걷기 속도 +20%, Enemy.CommandAttackBonus·CommandSpeedBonus).
    /// 강화는 짧게 계속 갱신하는 방식이라 지휘관이 죽거나 멀어지면 곧 풀린다. 강화받은 적은 HP 바에 주황 표시가 붙는다.
    /// </summary>
    public class Commander : Enemy
    {
        public override HitMaterial SoundMaterial => HitMaterial.Bone;
        [Tooltip("플레이테스트: 2 → 1 m/s")] public float moveSpeed = 1f;
        [Tooltip("이보다 가까우면 물러난다")] public float preferredMin = 10f;
        [Tooltip("이보다 멀면 다가간다")] public float preferredMax = 15f;
        [Tooltip("강화 반경")] public float buffRadius = 13f;
        [Tooltip("강화 대상 목록을 다시 찾는 간격(초)")] public float scanInterval = 0.25f;

        Enemy[] cached = new Enemy[0];
        float nextScan;
        float strafeDir = 1f, strafeFlipAt;
        ParticleSystem auraPs;
        readonly System.Collections.Generic.List<LineRenderer> tethers = new System.Collections.Generic.List<LineRenderer>();
        const int TetherPoints = 8;

        protected override void Awake()
        {
            if (transform.Find("Model") == null) BuildBannerVisual();   // 3D 모델이 있으면 깃발 대신 모델의 등불(05 12.6)
            base.Awake();
            auraPs = EnemyVfx.AttachCommanderAura(transform);
            Died += _ =>
            {
                if (auraPs != null) auraPs.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                HideTethers();
            };
        }

        protected override void OnRespawned()
        {
            if (auraPs != null && !auraPs.isPlaying) auraPs.Play();
        }

        void OnDisable() => HideTethers();

        void HideTethers()
        {
            for (int i = 0; i < tethers.Count; i++)
                if (tethers[i] != null) tethers[i].enabled = false;
        }

        LineRenderer GetTether(int index)
        {
            while (tethers.Count <= index)
            {
                var go = new GameObject("BuffTether_" + tethers.Count);
                go.transform.SetParent(transform, false);
                var lr = go.AddComponent<LineRenderer>();
                lr.useWorldSpace = true;
                lr.positionCount = TetherPoints;
                lr.widthCurve = new AnimationCurve(
                    new Keyframe(0f, 0.10f), new Keyframe(0.5f, 0.055f), new Keyframe(1f, 0.10f));
                lr.sharedMaterial = VfxAssets.TrailAdditive;
                lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var g = new Gradient();
                g.SetKeys(
                    new[] { new GradientColorKey(EnemyVfx.CommandAmber, 0f), new GradientColorKey(CombatVfx.StrikeGold, 0.5f), new GradientColorKey(EnemyVfx.CommandAmber, 1f) },
                    new[] { new GradientAlphaKey(0.85f, 0f), new GradientAlphaKey(0.55f, 0.5f), new GradientAlphaKey(0.85f, 1f) });
                lr.colorGradient = g;
                tethers.Add(lr);
            }
            return tethers[index];
        }

        protected override void Update()
        {
            base.Update();
            // 강화는 경직 중에도 유지한다(Think는 경직 중 불리지 않으므로 여기서 갱신)
            if (!IsDead) RefreshBuffs();
        }

        void RefreshBuffs()
        {
            if (Time.time >= nextScan)
            {
                cached = FindObjectsByType<Enemy>(FindObjectsSortMode.None);
                nextScan = Time.time + scanInterval;
            }
            float r2 = buffRadius * buffRadius;
            Vector3 from = transform.position + Vector3.up * 1.35f;
            int activeTethers = 0;
            foreach (Enemy e in cached)
            {
                if (e == null || e == this || e.IsDead || e.kind != EnemyKind.Minion) continue;
                Vector3 d = e.transform.position - transform.position;
                d.y = 0f;
                if (d.sqrMagnitude <= r2)
                {
                    e.RefreshCommand(scanInterval + 0.1f);
                    // 지휘관과 강화 중인 잡몹 사이를 빛나는 주황 끈으로 연결
                    var lr = GetTether(activeTethers++);
                    lr.enabled = true;
                    Vector3 to = e.transform.position + Vector3.up * 1.0f;
                    for (int p = 0; p < TetherPoints; p++)
                    {
                        float t = p / (float)(TetherPoints - 1);
                        Vector3 pos = Vector3.Lerp(from, to, t);
                        float sag = Mathf.Sin(t * Mathf.PI);
                        pos.y += sag * (0.28f + 0.08f * Mathf.Sin(Time.time * 6f + activeTethers + t * 4f));
                        lr.SetPosition(p, pos);
                    }
                }
            }
            for (int i = activeTethers; i < tethers.Count; i++)
                if (tethers[i] != null) tethers[i].enabled = false;
        }

        protected override void Think(float dt)
        {
            if (Player == null) return;
            FaceTarget(Player.position);

            float d = FlatDistanceTo(Player.position);
            float speed = moveSpeed * dt;
            if (Now >= strafeFlipAt)
            {
                strafeDir = -strafeDir;
                strafeFlipAt = Now + 3f;
            }
            // 물러날 때도 옆으로 조금 비켜 가서 벽에 등을 대고 멈추지 않게 한다
            if (d < preferredMin) MoveBy((-transform.forward + transform.right * (strafeDir * 0.5f)).normalized * speed);
            else if (d > preferredMax) MoveBy(transform.forward * speed);
            else MoveBy(transform.right * (strafeDir * speed * 0.6f));
        }

        /// <summary>등에 꽂은 깃발 (3D 모델이 생기기 전 임시 외형)</summary>
        void BuildBannerVisual()
        {
            if (transform.Find("Banner") != null) return;
            var body = GetComponent<Renderer>();
            var root = new GameObject("Banner").transform;
            root.SetParent(transform, false);

            var pole = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(pole.GetComponent<Collider>());
            pole.transform.SetParent(root, false);
            pole.transform.localPosition = new Vector3(0f, 1.3f, -0.45f);
            pole.transform.localScale = new Vector3(0.06f, 1.8f, 0.06f);

            var flag = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(flag.GetComponent<Collider>());
            flag.transform.SetParent(root, false);
            flag.transform.localPosition = new Vector3(0.3f, 1.9f, -0.45f);
            flag.transform.localScale = new Vector3(0.6f, 0.45f, 0.03f);

            if (body != null)
            {
                pole.GetComponent<Renderer>().sharedMaterial = body.sharedMaterial;
                var m = new Material(body.sharedMaterial);
                m.SetColor(m.HasProperty("_BaseColor") ? "_BaseColor" : "_Color", new Color(1f, 0.6f, 0.1f));
                flag.GetComponent<Renderer>().material = m;
            }
        }
    }
}
