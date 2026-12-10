using System.Collections.Generic;
using UnityEngine;

namespace TowerClimb
{
    /// <summary>
    /// 15층 보스 소환사 (04 8.1, 7.10). 직접 공격과 페이즈 전환이 없다. 매우 느리게 움직이며 플레이어와 12~18 m 거리를 유지한다.
    /// - 주기 소환: 30초마다(첫 소환은 3초 뒤) 짧은 시전 뒤 방패병 1·돌격병 1·자폭체 2·투척병 1을 주변 4 m에 부른다.
    ///   필드의 잡몹이 8체 이상이면 그 회차는 건너뛴다.
    /// - 장판: 6초마다 보라 장판 5개(플레이어 발밑 1 + 아레나 무작위 4). 패링 불가.
    /// - HP 80·60·40·20%: 구간마다 한 번 정해진 적을 부른다.
    /// - 그로기: 패링할 공격이 없어 3타·일격으로만 쌓인다. 그로기 동안 소환과 장판이 멈춘다(Think가 멈추고 적의 시계도 멈춤).
    /// 소환사를 처치하면 소환된 적은 모두 사라진다(FloorRunner).
    /// </summary>
    public class Summoner : Boss
    {

        public float moveSpeed = 1.5f;
        [Tooltip("이보다 가까우면 물러난다")] public float preferredMin = 12f;
        [Tooltip("이보다 멀면 다가간다")] public float preferredMax = 18f;

        [Header("주기 소환")]
        [Tooltip("플레이테스트: 20초 → 30초")] public float summonInterval = 30f;
        public float firstSummonDelay = 3f;
        [Tooltip("소환 시전 예고. 끝나면 적이 나타난다")] public float summonCast = 1.0f;
        [Tooltip("필드의 잡몹이 이 수 이상이면 그 회차는 건너뛴다(B7)")] public int minionCap = 8;
        [Tooltip("소환사 주변 이 반지름에 부른다")] public float summonRadius = 4f;
        [Tooltip("불러낸 엘리트의 최대 HP 비율(플레이테스트 2026-12-09: 40% 감소)")] public float summonEliteHpRatio = 0.6f;
        [Tooltip("소환 위치를 아레나 중심에서 이 거리 안으로 제한한다(보스 아레나 반지름 20 m)")] public float arenaLimit = 17f;

        [Header("장판")]
        public float zoneInterval = 6f;
        public float zoneFirstDelay = 5f;
        public int zoneCount = 5;
        public float zoneRadius = 3f;
        public float zoneDelay = 1.2f;
        [Tooltip("무작위 장판이 놓이는 아레나 중심 반지름")] public float zoneSpread = 16f;
        public Material aoeMaterial;

        [Header("HP 구간 소환")]
        public float[] hpThresholds = { 0.8f, 0.6f, 0.4f, 0.2f };

        enum Kind { Charger, Thrower, Bomber, ShieldBearer, Berserker, Mage, Commander }

        static readonly Kind[] PeriodicSet = { Kind.ShieldBearer, Kind.Charger, Kind.Bomber, Kind.Bomber, Kind.Thrower };
        static readonly Kind[][] ThresholdSets =
        {
            // 플레이테스트(2026-12-07): 적이 너무 많아 줄임
            new[] { Kind.Berserker },
            new[] { Kind.Mage },
            new[] { Kind.Berserker, Kind.Mage },
            new[] { Kind.Commander, Kind.Bomber, Kind.Bomber, Kind.Thrower },
        };

        FloorRunner runner;
        float nextSummon, nextZone;
        int thresholdsDone;
        bool casting;
        float strafeDir = 1f, strafeFlipAt;

        public override float[] HpMarkers => hpThresholds;

        protected override void Start()
        {
            base.Start();
            runner = FindAnyObjectByType<FloorRunner>();
            nextSummon = Now + firstSummonDelay;
            nextZone = Now + zoneFirstDelay;
        }

        protected override void OnAttackCancelled()
        {
            // 그로기로 시전이 끊기면 그 회차는 취소된다(다음 주기에 다시 시전)
            casting = false;
        }

        protected override void Think(float dt)
        {
            if (Player == null) return;
            FaceTarget(Player.position);

            // HP 구간 소환: 한 번에 여러 구간을 넘으면 모두 부른다
            while (thresholdsDone < hpThresholds.Length && thresholdsDone < ThresholdSets.Length
                   && Hp <= MaxHp * hpThresholds[thresholdsDone])
            {
                SummonSet(ThresholdSets[thresholdsDone]);
                thresholdsDone++;
            }

            if (casting)
            {
                if (TickTelegraph(dt))
                {
                    casting = false;
                    if (runner == null || runner.CountAlive(EnemyKind.Minion) < minionCap) SummonSet(PeriodicSet);
                }
                return;   // 시전 중에는 움직이지 않는다
            }

            if (Now >= nextSummon)
            {
                nextSummon = Now + summonInterval;
                // 잡몹이 상한 이상이면 시전 없이 이번 회차를 건너뛴다(B7)
                if (runner == null || runner.CountAlive(EnemyKind.Minion) < minionCap)
                {
                    casting = true;
                    SelectAttackAnim(0);   // 3D 모델: 소환 시전 동작(05 12.6)
                    BeginTelegraph(summonCast);   // 공격이 아닌 시전: 몸 색 없음(05 12.9)
                    return;
                }
            }

            if (Now >= nextZone)
            {
                nextZone = Now + zoneInterval;
                CastZones();
            }

            Move(dt);
        }

        void Move(float dt)
        {
            float d = FlatDistanceTo(Player.position);
            float speed = moveSpeed * dt;
            if (Now >= strafeFlipAt)
            {
                strafeDir = -strafeDir;
                strafeFlipAt = Now + 3f;
            }
            // 물러날 때 옆으로 조금 비켜 가서 벽에 등을 대고 멈추지 않게 한다 (지휘관과 같음)
            if (d < preferredMin) MoveBy((-transform.forward + transform.right * (strafeDir * 0.5f)).normalized * speed);
            else if (d > preferredMax) MoveBy(transform.forward * speed);
            else MoveBy(transform.right * (strafeDir * speed * 0.6f));
        }

        void CastZones()
        {
            FlashAttack();
            StrikeFollowAnim(1, 0.8f);   // 3D 모델: 장판은 예고 없이 바로 깔리므로 땅에 손을 뻗는 동작의 타격 순간부터 보여 준다
            AoeZone.Spawn(GroundBelow(Player.position), zoneRadius, zoneDelay, AttackDamage, aoeMaterial);
            for (int i = 1; i < zoneCount; i++)
            {
                Vector2 p = Random.insideUnitCircle * zoneSpread;
                AoeZone.Spawn(new Vector3(p.x, 0f, p.y), zoneRadius, zoneDelay, AttackDamage, aoeMaterial);
            }
        }

        void SummonSet(Kind[] set)
        {
            if (runner == null) return;
            FlashAttack();
            AudioManager.Play("sfx_boss_summoner_cast", 0.9f, 0.04f);
            float start = Random.Range(0f, 360f);
            for (int i = 0; i < set.Length; i++)
            {
                Enemy prefab = PrefabFor(set[i]);
                if (prefab == null) continue;
                Vector3 pos = FindSpot(start + 360f * i / set.Length);
                EnemyVfx.SpawnSummonPortal(pos);
                Enemy e = runner.Summon(prefab, pos, Player.position - pos);
                if (e != null && e.kind == EnemyKind.Elite)
                    e.ApplyScaling(e.HpMultiplier * summonEliteHpRatio, e.AttackMultiplier);
            }
        }

        /// <summary>소환사 주변 summonRadius의 지점. 아레나 밖이거나 기둥과 겹치면 각도를 돌려 다시 찾는다</summary>
        Vector3 FindSpot(float angleDeg)
        {
            Vector3 fallback = Vector3.zero;
            for (int k = 0; k < 8; k++)
            {
                float a = (angleDeg + k * 45f) * Mathf.Deg2Rad;
                Vector3 p = transform.position + new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * summonRadius;
                p.y = 0f;
                if (p.magnitude > arenaLimit) p = p.normalized * arenaLimit;
                if (k == 0) fallback = p;
                if (!Blocked(p)) return p;
            }
            return fallback;
        }

        static readonly Collider[] overlap = new Collider[8];

        static bool Blocked(Vector3 ground)
        {
            int n = Physics.OverlapCapsuleNonAlloc(ground + Vector3.up * 0.6f, ground + Vector3.up * 1.6f, 0.55f, overlap, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
                if (overlap[i].GetComponentInParent<IDamageable>() == null) return true;   // 벽·기둥 (적·플레이어는 비켜 간다)
            return false;
        }

        Enemy PrefabFor(Kind k)
        {
            switch (k)
            {
                case Kind.Charger: return runner.chargerPrefab;
                case Kind.Thrower: return runner.throwerPrefab;
                case Kind.Bomber: return runner.bomberPrefab;
                case Kind.ShieldBearer: return runner.shieldBearerPrefab;
                case Kind.Berserker: return runner.berserkerPrefab;
                case Kind.Mage: return runner.magePrefab;
                case Kind.Commander: return runner.commanderPrefab;
            }
            return null;
        }

        static readonly RaycastHit[] groundHits = new RaycastHit[8];

        /// <summary>플레이어 아래의 바닥 높이 (마법사와 같음)</summary>
        static Vector3 GroundBelow(Vector3 p)
        {
            int n = Physics.RaycastNonAlloc(p + Vector3.up * 0.5f, Vector3.down, groundHits, 30f, ~0, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue;
            Vector3 point = new Vector3(p.x, 0f, p.z);
            for (int i = 0; i < n; i++)
            {
                if (groundHits[i].collider.GetComponentInParent<IDamageable>() != null) continue;
                if (groundHits[i].distance < best)
                {
                    best = groundHits[i].distance;
                    point = groundHits[i].point;
                }
            }
            return point;
        }
    }
}
