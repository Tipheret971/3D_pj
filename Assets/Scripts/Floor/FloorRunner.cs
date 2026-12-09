using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace TowerClimb
{
    public enum FloorState { Intro, Combat, Result }

    /// <summary>
    /// 한 층의 진행: 시작 연출 → 웨이브 전투 → 결과 (02_CoreLoop 2.2~2.5, 04 1~2장).
    /// 도전 층·실패 횟수는 저장 데이터(SaveManager)에서 읽고, 결과는 거기에 기록한다.
    /// 연습 모드(GameSession.IsPractice)는 보상·진행도·실패 보정을 건드리지 않는다.
    /// </summary>
    public class FloorRunner : MonoBehaviour
    {
        public Enemy chargerPrefab;
        public Enemy throwerPrefab;
        public Enemy bomberPrefab;
        public Enemy berserkerPrefab;
        public Enemy magePrefab;
        public Enemy shieldBearerPrefab;
        public Enemy commanderPrefab;
        public Boss golemPrefab;
        public Boss knightPrefab;
        public Boss summonerPrefab;
        public Boss ghostPrefab;
        public Boss archmagePrefab;
        public Boss golemRePrefab;
        public Boss dragonPrefab;
        public Boss knightRePrefab;
        public Boss lifeCorePrefab;
        public Boss archmageRePrefab;
        public Boss longswordKnightPrefab;
        [Tooltip("보스 아레나 지름(04 4장). 일반 층 아레나(30 m)를 이 크기로 넓힌다")] public float bossArenaDiameter = 40f;
        public string prepareScene = "Prepare";
        public float introTime = 3f;
        public float waveDelay = 1.5f;
        public float spawnIdleTime = 0.8f;
        public float resultInputDelay = 1.0f;
        [Tooltip("02 2.4: 층 진입 후 이 시간 안의 포기는 실패 횟수에 넣지 않는다")] public float freeGiveUpTime = 10f;

        public int Floor { get; private set; }
        public bool IsPractice { get; private set; }
        public FloorType Type { get; private set; }
        public float TimeLimit { get; private set; }
        public FloorState State { get; private set; }
        public bool Paused { get; private set; }
        public float TimeRemaining { get; private set; }
        public float ElapsedTime { get; private set; }
        public int WaveNumber { get; private set; }
        public int WaveCount => waves.Count;
        public int TotalEnemies { get; private set; }
        public int Kills { get; private set; }
        public int EnemiesAlive { get; private set; }
        public bool Cleared { get; private set; }
        public string FailReason { get; private set; } = "";
        public float StateTime { get; private set; }
        /// <summary>보스 층의 보스 (HUD가 이름·체력·그로기 게이지를 그린다). 없으면 null.</summary>
        public Boss CurrentBoss { get; private set; }
        /// <summary>이번 층의 보스 프리팹 (시작 연출에 이름 표시)</summary>
        public Boss BossPrefab { get; private set; }

        /// <summary>이번 도전의 몬스터 HP·공격력 보정 배율 (02 2.4). 1이면 보정 없음.</summary>
        public float FailMultiplier { get; private set; } = 1f;
        public int FailCountThisRun { get; private set; }

        // 결과 처리 뒤의 값 (결과 화면 표시용)
        public int RewardEssence { get; private set; }
        public int RewardSigil { get; private set; }
        public int FailCountAfter { get; private set; }
        public int NextFloor { get; private set; }
        /// <summary>이번 결과로 게임을 클리어했다(옥상 첫 클리어)</summary>
        public bool GameClearedNow { get; private set; }

        /// <summary>웨이브별로 나올 적 (층 번호로 고정, F1)</summary>
        readonly List<List<Enemy>> waves = new List<List<Enemy>>();
        int nextWave;
        float waveSpawnAt = -1f;
        float hpMul, atkMul;
        float sinceEntry;
        readonly List<Enemy> spawned = new List<Enemy>();

        PlayerController controller;
        PlayerHealth health;

        void Awake()
        {
            SaveData d = SaveManager.Data;
            IsPractice = GameSession.IsPractice;
            Floor = Mathf.Max(1, IsPractice ? GameSession.PracticeFloor : d.currentFloor);
            Type = ProgressionRules.TypeOf(Floor);
            TimeLimit = ProgressionRules.TimeLimit(Floor);

            // 연습 모드는 실패 보정 없는 원래 능력치 (02 2.5)
            FailCountThisRun = IsPractice ? 0 : d.currentFloorFailCount;
            FailMultiplier = 1f - 0.03f * Mathf.Min(FailCountThisRun, 10);
            hpMul = (1f + 0.15f * (Floor - 1)) * FailMultiplier;
            atkMul = (1f + 0.10f * (Floor - 1)) * FailMultiplier;

            BossPrefab = Type == FloorType.Boss ? BossFor(Floor) : null;
            if (BossPrefab != null) waves.Add(new List<Enemy> { BossPrefab });
            else
            {
                if (Type == FloorType.Elite) PlanEliteFloor();
                else PlanMinionFloor();   // 아직 보스를 만들지 않은 보스 층(지금은 모든 보스 층에 보스가 있어 쓰이지 않음)은 잡몹 층으로 처리한다
                AddCommander();
            }
            TotalEnemies = 0;
            foreach (var w in waves) TotalEnemies += w.Count;

            TimeRemaining = TimeLimit;
            NextFloor = d.currentFloor;
            FailCountAfter = FailCountThisRun;
        }

        void Start()
        {
            controller = FindAnyObjectByType<PlayerController>();
            health = FindAnyObjectByType<PlayerHealth>();
            controller.InputBlocked = true;
            if (BossPrefab != null) PrepareBossArena();
            GroggyLog.Begin();
            State = FloorState.Intro;
            Time.timeScale = 1f;
        }

        void OnDestroy() => Time.timeScale = 1f;

        void Update()
        {
            Keyboard kb = Keyboard.current;
            if (State != FloorState.Result && kb != null && kb.escapeKey.wasPressedThisFrame)
                SetPaused(!Paused);
            if (Paused) return;

            float dt = Time.deltaTime;
            StateTime += dt;
            sinceEntry += dt;

            switch (State)
            {
                case FloorState.Intro: UpdateIntro(); break;
                case FloorState.Combat: UpdateCombat(dt); break;
                case FloorState.Result: UpdateResult(); break;
            }
        }

        public void SetPaused(bool paused)
        {
            if (Paused == paused) return;
            Paused = paused;
            Time.timeScale = paused ? 0f : 1f;
            controller.Paused = paused;
            if (paused)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            else controller.RelockCursor();
        }

        /// <summary>일시정지 메뉴의 포기. 진입 후 freeGiveUpTime 이내면 실패 횟수에 넣지 않는다 (02 2.4).</summary>
        public void GiveUp()
        {
            SetPaused(false);
            Finish(false, "포기", countFail: sinceEntry > freeGiveUpTime);
        }

        void UpdateIntro()
        {
            if (StateTime >= introTime) StartCombat();
        }

        void StartCombat()
        {
            State = FloorState.Combat;
            StateTime = 0f;
            controller.InputBlocked = false;
            GroggyLog.Begin();   // 그로기 밸런싱 기록 (05 8.4)
            SpawnWave();
        }

        void UpdateCombat(float dt)
        {
            ElapsedTime += dt;
            TimeRemaining = Mathf.Max(0f, TimeLimit - ElapsedTime);

            if (health.IsDead) { Finish(false, "쓰러짐", true); return; }
            if (TimeRemaining <= 0f) { Finish(false, "시간 초과", true); return; }

            // 보스를 처치하면 남은 적(소환된 적)은 모두 사라지고 클리어한다 (04 8.1, B6)
            if (CurrentBoss != null && CurrentBoss.IsDead)
                foreach (Enemy e in spawned)
                    if (e != null && !e.IsDead) e.Dismiss();

            EnemiesAlive = 0;
            foreach (Enemy e in spawned)
                if (e != null && !e.IsDead) EnemiesAlive++;

            if (waveSpawnAt >= 0f)
            {
                if (Time.time >= waveSpawnAt) SpawnWave();
                return;
            }

            if (EnemiesAlive > 0) return;

            if (nextWave < WaveCount) waveSpawnAt = Time.time + waveDelay;
            else Finish(true, "", false);
        }

        void UpdateResult()
        {
            if (StateTime < resultInputDelay) return;
            Keyboard kb = Keyboard.current;
            if (kb == null) return;
            if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)
            {
                Projectile.DestroyAll();
                SwordWave.DestroyAll();
                AoeZone.DestroyAll();
                Meteor.DestroyAll();
                ShockRing.DestroyAll();
                DarkRift.DestroyAll();
                CrossWave.DestroyAll();
                DarkOrb.DestroyAll();
                CombatVfx.DestroyAll();
                SceneManager.LoadScene(prepareScene);
            }
        }

        /// <summary>층별 보스 (04 3.3). 아직 만들지 않은 층은 null.</summary>
        Boss BossFor(int floor) => floor == 5 ? golemPrefab : floor == 10 ? knightPrefab : floor == 15 ? summonerPrefab : floor == 20 ? ghostPrefab : floor == 25 ? archmagePrefab : floor == 30 ? golemRePrefab : floor == 35 ? dragonPrefab : floor == 40 ? knightRePrefab : floor == 45 ? lifeCorePrefab : floor == 50 ? archmageRePrefab : ProgressionRules.IsRooftop(floor) ? longswordKnightPrefab : null;

        /// <summary>
        /// 싸움 중에 적을 더한다(소환사의 소환, 04 8.1). 이번 층 스케일링을 따르고 처치 수·남은 적에 들어간다.
        /// </summary>
        public Enemy Summon(Enemy prefab, Vector3 position, Vector3 facing)
        {
            if (prefab == null || State != FloorState.Combat) return null;
            position.y = prefab.transform.localScale.y;   // 캡슐 중심 높이 = 크기 배율
            facing.y = 0f;
            Enemy e = Instantiate(prefab, position, Quaternion.LookRotation(facing.sqrMagnitude > 0.01f ? facing : Vector3.back));
            e.ApplyScaling(hpMul, atkMul);
            e.BeginAfter(spawnIdleTime);
            e.Died += _ => Kills++;
            spawned.Add(e);
            TotalEnemies++;
            return e;
        }

        /// <summary>살아 있는 적 중 kind인 것의 수</summary>
        public int CountAlive(EnemyKind kind)
        {
            int n = 0;
            foreach (Enemy e in spawned)
                if (e != null && !e.IsDead && e.kind == kind) n++;
            return n;
        }

        /// <summary>보스 층: 아레나를 지름 40 m로 넓히고 플레이어를 남쪽 끝 가까이 세운다 (04 4장)</summary>
        void PrepareBossArena()
        {
            var arena = GameObject.Find("Arena");
            if (arena != null)
            {
                float s = bossArenaDiameter / 30f;
                arena.transform.localScale = new Vector3(s, 1f, s);   // 가로만 넓힌다 (벽·기둥 높이는 그대로)
            }
            var cc = controller.GetComponent<CharacterController>();
            cc.enabled = false;
            controller.transform.position = new Vector3(0f, 0.1f, -14f);
            cc.enabled = true;
        }

        /// <summary>
        /// 잡몹 종류 순서 (04 7.2): 2층부터 3번째마다 투척병, 6층부터 그 밖의 5번째마다 자폭체,
        /// 11층부터 그 밖의 4번째 중 1번(index % 4 == 1)마다 방패병, 나머지는 돌격병
        /// </summary>
        Enemy MinionAt(int index)
        {
            if (Floor >= 2 && index % 3 == 2) return throwerPrefab;
            if (Floor >= 6 && index % 5 == 4 && bomberPrefab != null) return bomberPrefab;
            if (Floor >= 11 && index % 4 == 1 && shieldBearerPrefab != null) return shieldBearerPrefab;
            return chargerPrefab;
        }

        /// <summary>11층부터 보스 층이 아닌 층은 마지막 웨이브에 지휘관 1체를 더한다 (04 7.2, 7.4)</summary>
        void AddCommander()
        {
            if (Floor >= 11 && commanderPrefab != null && waves.Count > 0)
                waves[waves.Count - 1].Add(commanderPrefab);
        }

        /// <summary>잡몹 층: 적 수 6 + N (상한 20), 8마리 이하면 2웨이브, 많으면 3웨이브 (04 2장, 7.2)</summary>
        void PlanMinionFloor()
        {
            int total = Mathf.Min(6 + Floor, 20);
            int count = total <= 8 ? 2 : 3;
            var sizes = new int[count];
            for (int i = 0; i < total; i++) sizes[i % count]++;

            int index = 0;
            for (int w = 0; w < count; w++)
            {
                var list = new List<Enemy>();
                for (int k = 0; k < sizes[w]; k++) list.Add(MinionAt(index++));
                waves.Add(list);
            }
        }

        /// <summary>
        /// 엘리트 층 (04 7.3, 초안): 구간 2번째 층은 엘리트 2체, 4번째 층은 3체. 광전사·마법사를 번갈아 낸다.
        /// 2웨이브로 나눠 1웨이브에 엘리트 1체 + 잡몹 3, 2웨이브에 나머지 엘리트 + 잡몹 2.
        /// </summary>
        void PlanEliteFloor()
        {
            int eliteCount = Floor % 5 == 2 ? 2 : 3;
            var elites = new List<Enemy>();
            for (int i = 0; i < eliteCount; i++)
                elites.Add(i % 2 == 1 && Floor >= 7 && magePrefab != null ? magePrefab : berserkerPrefab);

            int minion = 0;
            var first = new List<Enemy> { elites[0] };
            for (int k = 0; k < 3; k++) first.Add(MinionAt(minion++));
            var second = new List<Enemy>();
            for (int i = 1; i < eliteCount; i++) second.Add(elites[i]);
            for (int k = 0; k < 2; k++) second.Add(MinionAt(minion++));
            waves.Add(first);
            waves.Add(second);
        }

        void SpawnWave()
        {
            waveSpawnAt = -1f;
            WaveNumber = nextWave + 1;
            List<Enemy> list = waves[nextWave];

            // 층 번호별로 고정된 배치 (F1): 엘리트는 플레이어 반대편(북쪽) 반지름 9 m에, 잡몹은 부채꼴 -80°~80°에 두 줄로 세운다
            int eliteTotal = 0;
            foreach (Enemy p in list) if (p.kind != EnemyKind.Minion) eliteTotal++;
            int minionTotal = list.Count - eliteTotal;
            int eliteIndex = 0, minionIndex = 0;

            foreach (Enemy prefab in list)
            {
                Vector3 pos;
                if (prefab.kind != EnemyKind.Minion)
                {
                    float angle = (eliteTotal == 1 ? 0f : Mathf.Lerp(-30f, 30f, eliteIndex / (float)(eliteTotal - 1))) * Mathf.Deg2Rad;
                    pos = new Vector3(Mathf.Sin(angle) * 9f, 0f, Mathf.Cos(angle) * 9f);
                    eliteIndex++;
                }
                else
                {
                    int k = minionIndex++;
                    float t = (k + 0.5f) / minionTotal;
                    float angle = Mathf.Lerp(-80f, 80f, t) * Mathf.Deg2Rad;
                    float radius = (k % 2 == 0) ? 11f : 13f;
                    pos = new Vector3(Mathf.Sin(angle) * radius, 0f, Mathf.Cos(angle) * radius);
                }
                // 캡슐 중심 높이 = 크기 배율 (바닥 위에 서도록)
                pos.y = prefab.transform.localScale.y;

                Vector3 facing = new Vector3(-pos.x, 0f, -pos.z);
                    if (prefab.kind == EnemyKind.Boss)
                {
                    pos = new Vector3(0f, prefab.transform.localScale.y, 8f);
                    facing = Vector3.back;
                }
                Enemy e = Instantiate(prefab, pos, Quaternion.LookRotation(facing.sqrMagnitude > 0.01f ? facing : Vector3.back));
                if (e is Boss boss) CurrentBoss = boss;
                e.ApplyScaling(hpMul, atkMul);
                e.BeginAfter(spawnIdleTime);
                e.Died += _ => Kills++;
                spawned.Add(e);
            }

            nextWave++;
        }

        void Finish(bool cleared, string reason, bool countFail)
        {
            State = FloorState.Result;
            StateTime = 0f;
            Cleared = cleared;
            FailReason = reason;
            controller.InputBlocked = true;

            foreach (Enemy e in spawned)
                if (e != null) e.enabled = false;
            Projectile.DestroyAll();
            SwordWave.DestroyAll();
            AoeZone.DestroyAll();
            Meteor.DestroyAll();
            ShockRing.DestroyAll();
            DarkRift.DestroyAll();
            CrossWave.DestroyAll();
            DarkOrb.DestroyAll();
            CombatVfx.DestroyAll();
            GroggyLog.Write(Floor, cleared ? "clear" : reason, ElapsedTime, FailCountThisRun);

            // 결과 처리 (02 2.3). 연습 모드는 아무것도 바꾸지 않는다 (02 2.5).
            if (IsPractice) return;

            SaveData d = SaveManager.Data;
            if (cleared)
            {
                ProgressionRules.Reward(Floor, out int essence, out int sigil);
                RewardEssence = essence;
                RewardSigil = sigil;
                d.upgradeCurrency += essence;
                d.unlockCurrency += sigil;
                if (ProgressionRules.IsRooftop(Floor))
                {
                    // 옥상 클리어 = 게임 클리어. 그 위로는 층이 없어 도전 층은 옥상에 머물고, 연습 모드로 옥상까지 고를 수 있게 한다
                    GameClearedNow = !d.gameCleared;
                    d.gameCleared = true;
                    d.currentFloor = Floor;
                    d.highestFloor = Mathf.Max(d.highestFloor, Floor + 1);
                }
                else
                {
                    d.currentFloor = Floor + 1;
                    d.highestFloor = Mathf.Max(d.highestFloor, d.currentFloor);
                }
                d.currentFloorFailCount = 0;
            }
            else if (countFail)
            {
                d.currentFloorFailCount++;
            }

            NextFloor = d.currentFloor;
            FailCountAfter = d.currentFloorFailCount;
            SaveManager.Save();
        }
    }
}
