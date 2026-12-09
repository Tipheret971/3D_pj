using UnityEngine;

namespace TowerClimb
{
    /// <summary>
    /// 45층 보스 라이프코어 (04 8.7, 7.16). 맵 중앙에 고정된 흑마법의 심장. 움직이지 않는다.
    /// 모든 공격이 패링·회피 불가라 자리 잡기로만 피한다(높이와 상관없이 맞는다). 패턴 사이에 2초 쉰다.
    /// 1. 빛 기둥: 8방향 선 전조 1초 → 0.5초 뒤 같은 자리 레이저.
    /// 2. 거리 구역: 근·중·원거리 중 1구역이 0.8초 전조 뒤 터진다 ×5.
    /// 3. 각도 구역: 36° 부채꼴 10개 중 6개가 0.8초 전조 뒤 터진다 ×5.
    /// 4. 낙하 레이저: 반지름 2 m 원 8개, 0.8초 전조 ×3.
    /// 5. 푸른 배리어: 4초 동안 피해 대신 맞은 횟수를 센다. 5번 맞으면 맵 전체 폭발.
    /// 2페이즈(HP 25%)는 2·3이 합쳐져 30구역 중 18구역, 모든 공격력 ×2.
    /// 그로기될 때마다 공격 속도와 공격력이 10%씩 누적해서 오른다.
    /// </summary>
    public class LifeCore : Boss
    {
        static readonly Color WarnColor = AttackPalette.Zone(true);   // 모든 공격이 패링·회피 불가 = 반투명 보라(05 12.9)
        static readonly Color BurstColor = AttackPalette.Burst(true);
        static readonly Color BarrierColor = new Color(0.3f, 0.6f, 1f, 0.45f);

        [Tooltip("구역·레이저·배리어 표시용 반투명 재질")] public Material effectMaterial;

        [Header("공통")]
        [Tooltip("패턴 사이 쉬는 시간")] public float patternPause = 2f;
        [Tooltip("싸움 시작 뒤 첫 패턴까지")] public float firstDelay = 2f;
        public float arenaRadius = 20f;
        [Tooltip("그로기될 때마다 공격 속도·공격력 증가 (누적, 상한 없음)")] public float groggyBuff = 0.1f;
        [Tooltip("2페이즈 모든 패턴 공격력 배율")] public float phase2DamageMultiplier = 2f;
        public float hitKnockback = 1.5f;

        [Header("1. 빛 기둥")]
        public int pillarCount = 8;
        public float pillarWidth = 2f;
        public float pillarWarn = 1f;
        [Tooltip("전조가 사라지고 레이저까지")] public float pillarGap = 0.5f;
        public float pillarDamageMultiplier = 1f;

        [Header("2·3. 거리·각도 구역")]
        public float nearRadius = 6f;
        public float midRadius = 13f;
        public int sectorCount = 10;
        [Tooltip("각도 구역에서 동시에 터지는 부채꼴 수")] public int sectorBurst = 6;
        [Tooltip("2페이즈 30구역 중 동시에 터지는 수")] public int cellBurst = 18;
        public float zoneWarn = 0.8f;
        public int zoneRepeats = 5;
        [Tooltip("터진 뒤 다음 전조까지")] public float zoneGap = 0.3f;
        public float zoneDamageMultiplier = 0.8f;

        [Header("4. 낙하 레이저")]
        public int fallCount = 8;
        public int fallWaves = 3;
        public float fallRadius = 2f;
        public float fallWarn = 0.8f;
        public float fallGap = 0.4f;
        public float fallDamageMultiplier = 0.8f;

        [Header("5. 푸른 배리어")]
        public float barrierDuration = 4f;
        public int barrierMaxHits = 5;
        public float blastDamageMultiplier = 3f;

        enum Pattern { None, Pillar, Distance, Angle, Combined, Falling, Barrier }

        Pattern pattern, lastPattern;
        int step, repeat;
        float stepAt, patternAt;
        int groggyCount, barrierHits;
        bool wasGroggy;

        Transform fx;
        GameObject[] rings, sectors, pillars, falls;
        GameObject[,] cells;
        Renderer barrier, blastDisc;
        Collider keepOut;   // 접근 제한 벽(씬 빌더가 만든 KeepOut, 05 12.6)
        readonly bool[] picked = new bool[30];
        float pillarYaw;

        float Buff => 1f + groggyBuff * groggyCount;
        float Speed => Buff;   // 공격 속도: 전조·쉬는 시간을 나눈다
        int Dmg(float mul) => Mathf.Max(1, Mathf.RoundToInt(AttackDamage * mul * Buff * (Phase >= 2 ? phase2DamageMultiplier : 1f)));
        float Far => arenaRadius;
        bool BarrierUp => pattern == Pattern.Barrier;

        protected override bool AttackLocksGroggy => BarrierUp;
        public override string StatusText => BarrierUp
            ? $"배리어 {barrierHits}/{barrierMaxHits} — 공격하면 폭발"
            : groggyCount > 0 ? $"강화 ×{Buff:0.0}" : "";

        protected override void Start()
        {
            base.Start();
            TeleportTo(new Vector3(0f, transform.localScale.y, 0f));   // 맵 중앙에 고정
            var k = transform.Find("KeepOut");
            if (k != null)
            {
                keepOut = k.GetComponent<Collider>();
                var own = GetComponent<CharacterController>();
                if (keepOut != null && own != null) Physics.IgnoreCollision(own, keepOut);
            }
            BuildFx();
            patternAt = Now + firstDelay;
        }

        protected override void Update()
        {
            // 그로기에 들어갈 때마다 강해진다 (04 8.7)
            bool g = IsGroggy;
            if (g && !wasGroggy) groggyCount++;
            wasGroggy = g;
            if (keepOut != null) keepOut.enabled = !IsDead;   // 쓰러지면 벽도 없앤다
            base.Update();
        }

        protected override int ModifyIncomingDamage(in DamageInfo info, int amount)
        {
            if (!BarrierUp) return base.ModifyIncomingDamage(info, amount);
            // 배리어 동안은 피해 대신 횟수를 센다. 패시브 피해를 포함한 모든 피해 (B18)
            barrierHits++;
            if (barrierHits >= barrierMaxHits) Blast();
            return 0;
        }

        protected override void Think(float dt)
        {
            if (Player == null) return;
            if (FlatDistanceTo(Vector3.zero) > 0.05f) TeleportTo(new Vector3(0f, transform.localScale.y, 0f));
            if (Transitioning) return;

            switch (pattern)
            {
                case Pattern.None:
                    if (Now >= patternAt) StartPattern();
                    break;
                case Pattern.Pillar: UpdatePillar(); break;
                case Pattern.Distance:
                case Pattern.Angle:
                case Pattern.Combined: UpdateZones(); break;
                case Pattern.Falling: UpdateFalling(); break;
                case Pattern.Barrier:
                    if (Now >= stepAt) EndPattern();
                    break;
            }
        }

        void StartPattern()
        {
            // 직전 패턴과 다른 것을 무작위로. 2페이즈는 거리·각도 대신 합친 패턴
            Pattern p;
            do
            {
                int r = Random.Range(0, 5);
                p = r == 0 ? Pattern.Pillar : r == 1 ? Pattern.Distance : r == 2 ? Pattern.Angle : r == 3 ? Pattern.Falling : Pattern.Barrier;
                if (Phase >= 2 && (p == Pattern.Distance || p == Pattern.Angle)) p = Pattern.Combined;
            } while (p == lastPattern);

            pattern = lastPattern = p;
            step = 0;
            repeat = 0;
            switch (p)
            {
                case Pattern.Pillar: ShowPillars(); break;
                case Pattern.Distance:
                case Pattern.Angle:
                case Pattern.Combined: ShowZones(); break;
                case Pattern.Falling: ShowFalls(); break;
                case Pattern.Barrier:
                    barrierHits = 0;
                    barrier.gameObject.SetActive(true);
                    stepAt = Now + barrierDuration;
                    break;
            }
        }

        void EndPattern()
        {
            HideAll();
            pattern = Pattern.None;
            patternAt = Now + patternPause / Speed;
        }

        // ---- 1. 빛 기둥 ----

        void ShowPillars()
        {
            pillarYaw = Random.Range(0f, 360f / pillarCount);
            for (int i = 0; i < pillars.Length; i++)
            {
                float yaw = pillarYaw + i * 360f / pillarCount;
                Vector3 dir = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
                pillars[i].transform.SetPositionAndRotation(dir * (Far * 0.5f) + Vector3.up * 0.05f, Quaternion.LookRotation(dir));
                pillars[i].transform.localScale = new Vector3(pillarWidth, 0.02f, Far);
                SetColor(pillars[i], WarnColor);
                pillars[i].SetActive(true);
            }
            stepAt = Now + pillarWarn / Speed;
        }

        void UpdatePillar()
        {
            if (Now < stepAt) return;
            switch (step)
            {
                case 0:   // 전조가 사라지고 잠깐 뒤 같은 자리에 레이저
                    foreach (var p in pillars) p.SetActive(false);
                    step = 1;
                    stepAt = Now + pillarGap / Speed;
                    break;
                case 1:
                    FlashAttack();
                    foreach (var p in pillars)
                    {
                        p.transform.localScale = new Vector3(pillarWidth, 6f, Far);   // 세운 빛 기둥
                        p.transform.position = new Vector3(p.transform.position.x, 3f, p.transform.position.z);
                        SetColor(p, BurstColor);
                        p.SetActive(true);
                    }
                    if (PlayerInPillar()) HitPlayer(pillarDamageMultiplier);
                    step = 2;
                    stepAt = Now + 0.25f;
                    break;
                default:
                    EndPattern();
                    break;
            }
        }

        bool PlayerInPillar()
        {
            Vector3 p = PlayerFlat;
            for (int i = 0; i < pillarCount; i++)
            {
                Vector3 dir = Quaternion.Euler(0f, pillarYaw + i * 360f / pillarCount, 0f) * Vector3.forward;
                float along = Vector3.Dot(p, dir);
                if (along < 0f) continue;
                float side = (p - dir * along).magnitude;
                if (side <= pillarWidth * 0.5f + 0.35f) return true;
            }
            return false;
        }

        // ---- 2·3. 거리·각도 구역 (2페이즈는 합쳐서 30구역) ----

        void ShowZones()
        {
            System.Array.Clear(picked, 0, picked.Length);
            switch (pattern)
            {
                case Pattern.Distance:
                    picked[Random.Range(0, 3)] = true;   // 1구역 (B19)
                    for (int i = 0; i < 3; i++) Show(rings[i], picked[i]);
                    break;
                case Pattern.Angle:
                    PickRandom(sectorCount, sectorBurst);
                    for (int i = 0; i < sectorCount; i++) Show(sectors[i], picked[i]);
                    break;
                case Pattern.Combined:
                    PickRandom(30, cellBurst);
                    for (int r = 0; r < 3; r++)
                        for (int s = 0; s < sectorCount; s++) Show(cells[r, s], picked[r * sectorCount + s]);
                    break;
            }
            step = 0;
            stepAt = Now + zoneWarn / Speed;
        }

        void PickRandom(int total, int count)
        {
            for (int n = 0; n < count; n++)
            {
                int k = Random.Range(0, total - n);
                for (int i = 0; i < total; i++)
                {
                    if (picked[i]) continue;
                    if (k-- == 0) { picked[i] = true; break; }
                }
            }
        }

        // step 0: 전조 → 1: 터짐(0.2초 번쩍임) → 2: 짧게 쉬고 다음 전조
        void UpdateZones()
        {
            if (Now < stepAt) return;
            switch (step)
            {
                case 0:
                    FlashAttack();
                    ForEachShownZone(z => SetColor(z, BurstColor));
                    if (PlayerInPickedZone()) HitPlayer(zoneDamageMultiplier);
                    step = 1;
                    stepAt = Now + 0.2f;
                    break;
                case 1:
                    HideZones();
                    if (++repeat >= zoneRepeats) { EndPattern(); return; }
                    step = 2;
                    stepAt = Now + zoneGap / Speed;
                    break;
                default:
                    ShowZones();
                    break;
            }
        }

        void ForEachShownZone(System.Action<GameObject> act)
        {
            foreach (var z in rings) if (z.activeSelf) act(z);
            foreach (var z in sectors) if (z.activeSelf) act(z);
            foreach (var z in cells) if (z.activeSelf) act(z);
        }

        bool PlayerInPickedZone()
        {
            Vector3 p = PlayerFlat;
            float d = p.magnitude;
            int ring = d < nearRadius ? 0 : d < midRadius ? 1 : 2;
            float angle = Mathf.Atan2(p.x, p.z) * Mathf.Rad2Deg;
            if (angle < 0f) angle += 360f;
            int sector = Mathf.Clamp(Mathf.FloorToInt(angle / (360f / sectorCount)), 0, sectorCount - 1);
            switch (pattern)
            {
                case Pattern.Distance: return picked[ring];
                case Pattern.Angle: return picked[sector];
                case Pattern.Combined: return picked[ring * sectorCount + sector];
            }
            return false;
        }

        void HideZones()
        {
            foreach (var z in rings) z.SetActive(false);
            foreach (var z in sectors) z.SetActive(false);
            foreach (var z in cells) z.SetActive(false);
        }

        void Show(GameObject z, bool on)
        {
            z.SetActive(on);
            if (on) SetColor(z, WarnColor);
        }

        // ---- 4. 낙하 레이저 ----

        readonly Vector3[] fallPoints = new Vector3[16];

        void ShowFalls()
        {
            for (int i = 0; i < falls.Length; i++)
            {
                // 맵 곳곳: 코어 몸 밖, 아레나 안 무작위 (첫 개는 플레이어 발밑)
                Vector3 pt;
                if (i == 0) pt = PlayerFlat;
                else
                {
                    Vector2 o = Random.insideUnitCircle * (Far - fallRadius);
                    pt = new Vector3(o.x, 0f, o.y);
                    if (pt.magnitude < 3f) pt = pt.normalized * 3f + Vector3.forward * 0.01f;
                }
                fallPoints[i] = pt;
                falls[i].transform.position = pt + Vector3.up * 0.04f;
                falls[i].transform.localScale = new Vector3(fallRadius * 2f, 0.005f, fallRadius * 2f);
                SetColor(falls[i], WarnColor);
                falls[i].SetActive(true);
            }
            step = 0;
            stepAt = Now + fallWarn / Speed;
        }

        // step 0: 전조 → 1: 레이저(0.2초) → 2: 쉬고 다음 묶음
        void UpdateFalling()
        {
            if (Now < stepAt) return;
            if (step == 1)
            {
                foreach (var f in falls) f.SetActive(false);
                if (++repeat >= fallWaves) { EndPattern(); return; }
                step = 2;
                stepAt = Now + fallGap / Speed;
                return;
            }
            if (step == 2) { ShowFalls(); return; }
            {
                FlashAttack();
                bool hit = false;
                for (int i = 0; i < falls.Length; i++)
                {
                    // 하늘에서 내리꽂는 레이저 기둥
                    falls[i].transform.position = fallPoints[i] + Vector3.up * 6f;
                    falls[i].transform.localScale = new Vector3(fallRadius * 2f, 6f, fallRadius * 2f);
                    SetColor(falls[i], BurstColor);
                    BossVfx.SpawnLaserStrike(fallPoints[i], fallRadius);
                    Vector3 to = PlayerFlat - fallPoints[i];
                    if (to.magnitude <= fallRadius + 0.35f) hit = true;
                }
                if (hit) HitPlayer(fallDamageMultiplier);
                step = 1;
                stepAt = Now + 0.2f;
            }
        }

        // ---- 5. 푸른 배리어 ----

        void Blast()
        {
            // 맵 전체 폭발 (회피·패링 불가)
            barrier.gameObject.SetActive(false);
            FlashAttack();
            BossVfx.SpawnArenaMagicBlast(transform.position, Far);
            blastDisc.gameObject.SetActive(true);
            CancelInvoke(nameof(HideBlast));
            Invoke(nameof(HideBlast), 0.3f);
            HitPlayer(blastDamageMultiplier);
            pattern = Pattern.None;
            patternAt = Now + patternPause / Speed;
        }

        void HideBlast() { if (blastDisc != null) blastDisc.gameObject.SetActive(false); }

        // ---- 공통 ----

        Vector3 PlayerFlat => new Vector3(Player.position.x, 0f, Player.position.z);

        void HitPlayer(float mul)
        {
            Player.GetComponent<IDamageable>()?.TakeDamage(new DamageInfo
            {
                amount = Dmg(mul),
                kind = HitKind.Normal,
                sourcePosition = transform.position,
                knockbackDistance = hitKnockback,
                unparryable = true,
                undodgeable = true,
            });
        }

        void HideAll()
        {
            if (fx == null) return;
            HideZones();
            foreach (var p in pillars) p.SetActive(false);
            foreach (var f in falls) f.SetActive(false);
            barrier.gameObject.SetActive(false);
        }

        protected override void OnAttackCancelled()
        {
            HideAll();
            pattern = Pattern.None;
            patternAt = Now + patternPause / Speed;
        }

        protected override void OnPhaseChanged(int phase)
        {
            patternAt = Now + transitionTime + 1f;
        }

        // ---- 표시 만들기 ----

        void BuildFx()
        {
            fx = new GameObject("LifeCoreFx").transform;
            rings = new GameObject[3];
            sectors = new GameObject[sectorCount];
            cells = new GameObject[3, sectorCount];
            float[] inner = { 0f, nearRadius, midRadius };
            float[] outer = { nearRadius, midRadius, Far };
            float width = 360f / sectorCount;
            for (int r = 0; r < 3; r++)
            {
                rings[r] = MakeZone($"Ring{r}", inner[r], outer[r], 0f, 360f);
                for (int s = 0; s < sectorCount; s++)
                    cells[r, s] = MakeZone($"Cell{r}_{s}", inner[r], outer[r], s * width, (s + 1) * width);
            }
            for (int s = 0; s < sectorCount; s++) sectors[s] = MakeZone($"Sector{s}", 0f, Far, s * width, (s + 1) * width);

            pillars = new GameObject[pillarCount];
            for (int i = 0; i < pillarCount; i++) pillars[i] = MakeBox($"Pillar{i}", PrimitiveType.Cube);
            falls = new GameObject[Mathf.Min(fallCount, fallPoints.Length)];
            for (int i = 0; i < falls.Length; i++) falls[i] = MakeBox($"Fall{i}", PrimitiveType.Cylinder);

            var b = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            b.name = "Barrier";
            Destroy(b.GetComponent<Collider>());
            b.transform.SetParent(transform, false);
            b.transform.localScale = new Vector3(1.6f, 2.4f, 1.6f);   // 캡슐(지름 1 × 높이 2)을 감싼다. 크기 배율이 곱해진다
            if (transform.Find("Model") != null)
            {
                // 3D 모델: 세운 붉은 정육면체(한 변 1.32, 반대각선 1.14)가 가운데보다 0.3 높고 ±0.08 흔들려 그만큼 올려서 감싼다
                b.transform.localPosition = new Vector3(0f, 0.3f, 0f);
                b.transform.localScale = Vector3.one * 2.5f;
            }
            barrier = b.GetComponent<Renderer>();
            if (effectMaterial != null) barrier.sharedMaterial = effectMaterial;
            SetColor(b, BarrierColor);
            BossVfx.AttachBarrierSwirl(b.transform, 0.56f, EnemyVfx.DarkPurple);
            b.SetActive(false);

            blastDisc = AoeZone.MakeDisc(fx, "Blast", 0.06f, Far * 2f, effectMaterial, BurstColor);
            blastDisc.gameObject.SetActive(false);
            HideAll();
        }

        GameObject MakeBox(string boxName, PrimitiveType type)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = boxName;
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(fx, false);
            var r = go.GetComponent<Renderer>();
            if (effectMaterial != null) r.sharedMaterial = effectMaterial;
            return go;
        }

        /// <summary>바닥 도넛 부채꼴(안쪽 반지름~바깥 반지름, 시작~끝 각도, +z에서 시계 방향). 양면</summary>
        GameObject MakeZone(string zoneName, float inner, float outer, float a0, float a1)
        {
            int segs = Mathf.Max(2, Mathf.CeilToInt((a1 - a0) / 6f));
            var verts = new Vector3[(segs + 1) * 2];
            for (int i = 0; i <= segs; i++)
            {
                float a = Mathf.Deg2Rad * Mathf.Lerp(a0, a1, i / (float)segs);
                Vector3 dir = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                verts[i * 2] = dir * Mathf.Max(0.01f, inner);
                verts[i * 2 + 1] = dir * outer;
            }
            var tris = new int[segs * 12];
            for (int i = 0; i < segs; i++)
            {
                int a = i * 2, b = a + 1, c = a + 2, d = a + 3;
                int t = i * 12;
                tris[t] = a; tris[t + 1] = b; tris[t + 2] = c;
                tris[t + 3] = c; tris[t + 4] = b; tris[t + 5] = d;
                tris[t + 6] = a; tris[t + 7] = c; tris[t + 8] = b;
                tris[t + 9] = c; tris[t + 10] = d; tris[t + 11] = b;
            }
            var mesh = new Mesh { name = zoneName, vertices = verts, triangles = tris };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            var go = new GameObject(zoneName);
            go.transform.SetParent(fx, false);
            go.transform.localPosition = Vector3.up * 0.04f;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            if (effectMaterial != null) r.sharedMaterial = effectMaterial;
            return go;
        }

        static void SetColor(GameObject g, Color c) => SetColor(g.GetComponent<Renderer>(), c);

        static void SetColor(Renderer r, Color c)
        {
            if (r == null) return;
            var block = new MaterialPropertyBlock();
            r.GetPropertyBlock(block);
            block.SetColor("_BaseColor", c);
            block.SetColor("_Color", c);
            r.SetPropertyBlock(block);
        }

        void OnDisable() { if (fx != null) fx.gameObject.SetActive(false); }
        void OnEnable() { if (fx != null) fx.gameObject.SetActive(true); }

        void OnDestroy()
        {
            if (fx == null) return;
            // 직접 만든 구역 메시만 지운다 (기둥·원판은 Unity 기본 메시라 지우면 안 된다)
            foreach (var z in rings) Destroy(z.GetComponent<MeshFilter>().sharedMesh);
            foreach (var z in sectors) Destroy(z.GetComponent<MeshFilter>().sharedMesh);
            foreach (var z in cells) Destroy(z.GetComponent<MeshFilter>().sharedMesh);
            Destroy(fx.gameObject);
        }
    }
}
