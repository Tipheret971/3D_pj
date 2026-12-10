using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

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
        public bool WaitingCutscene { get; private set; }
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

        /// <summary>이번 비보스 층의 조우 이름(시작 연출 표시용)</summary>
        public string EncounterTitle { get; private set; } = "";

        struct PlannedWave
        {
            public SpawnFormation formation;
            public List<Enemy> enemies;
        }

        /// <summary>웨이브별로 나올 적 (층 번호로 고정, F1)</summary>
        readonly List<PlannedWave> waves = new List<PlannedWave>();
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
            hpMul = (1f + 0.14f * (Floor - 1)) * FailMultiplier;
            atkMul = (1f + 0.10f * (Floor - 1)) * FailMultiplier;

            BossPrefab = Type == FloorType.Boss ? BossFor(Floor) : null;
            if (BossPrefab != null)
            {
                waves.Add(new PlannedWave { formation = SpawnFormation.FrontArc, enemies = new List<Enemy> { BossPrefab } });
            }
            else
            {
                FloorEncounter enc = FloorEncounterTable.Get(Floor);
                EncounterTitle = enc.title ?? "";
                if (enc.waves != null && enc.waves.Length > 0)
                {
                    foreach (WaveDef wd in enc.waves)
                    {
                        var list = new List<Enemy>(wd.enemies.Length);
                        foreach (EnemySlot slot in wd.enemies) list.Add(PrefabFor(slot));
                        waves.Add(new PlannedWave { formation = wd.formation, enemies = list });
                    }
                }
                else
                {
                    if (Type == FloorType.Elite) PlanEliteFloor();
                    else PlanMinionFloor();
                    AddCommander();
                }
            }
            TotalEnemies = 0;
            foreach (var w in waves) TotalEnemies += w.enemies.Count;

            TimeRemaining = TimeLimit;
            NextFloor = d.currentFloor;
            FailCountAfter = FailCountThisRun;
        }

        void Start()
        {
            controller = FindAnyObjectByType<PlayerController>();
            health = FindAnyObjectByType<PlayerHealth>();
            controller.InputBlocked = true;
            PrepareArena();
            GroggyLog.Begin();
            State = FloorState.Intro;
            Time.timeScale = 1f;

            string introCutscene = !IsPractice ? IntroCutsceneFor(Floor) : null;
            if (!string.IsNullOrEmpty(introCutscene) && !SaveManager.HasSeenCutscene(introCutscene))
            {
                WaitingCutscene = true;
                controller.ReleaseCursor();
                CutscenePlayer.PlayIfUnseen(introCutscene, () =>
                {
                    WaitingCutscene = false;
                    StateTime = 0f;
                    controller.RelockCursor();
                });
            }
        }

        void OnDestroy() => Time.timeScale = 1f;

        void Update()
        {
            if (WaitingCutscene || CutscenePlayer.IsPlaying || EndingScreen.IsOpen) return;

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
            Finish(false, Loc.T("포기", "Gave Up"), countFail: sinceEntry > freeGiveUpTime);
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

            if (health.IsDead) { Finish(false, Loc.T("쓰러짐", "Defeated"), true); return; }
            if (TimeRemaining <= 0f) { Finish(false, Loc.T("시간 초과", "Time Up"), true); return; }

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
            if (kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame))
                ReturnToPrepare();
        }

        public void ReturnToPrepare()
        {
            if (State != FloorState.Result || StateTime < resultInputDelay || ScreenFader.IsTransitioning) return;
            AudioManager.PlayUiClick();
            ScreenFader.LoadScene(prepareScene, beforeLoad: () =>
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
            });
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

        /// <summary>층 테마에 맞는 아레나를 생성하고, 보스 층이면 지름 40 m + 플레이어를 남쪽 끝 가까이 세운다 (04 4장)</summary>
        void PrepareArena()
        {
            bool isBoss = BossPrefab != null;
            float diameter = isBoss ? bossArenaDiameter : 30f;
            ArenaBuilder.Build(Floor, isBoss, diameter);
            if (isBoss)
            {
                var cc = controller.GetComponent<CharacterController>();
                cc.enabled = false;
                controller.transform.position = new Vector3(0f, 0.1f, -14f);
                cc.enabled = true;
            }
            if (ProgressionRules.IsRooftop(Floor))
            {
                AudioManager.PlayBgm("bgm_rooftop", 0.48f);
                AudioManager.PlayAmbience("amb_rooftop_rain", 0.38f);
            }
            else if (isBoss)
            {
                AudioManager.PlayBgm("bgm_boss", 0.46f);
                AudioManager.StopAmbience();
            }
            else
            {
                AudioManager.PlayBgm("bgm_battle", 0.40f);
                AudioManager.StopAmbience();
            }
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

        Enemy PrefabFor(EnemySlot slot)
        {
            switch (slot)
            {
                case EnemySlot.Thrower: return throwerPrefab != null ? throwerPrefab : chargerPrefab;
                case EnemySlot.Bomber: return bomberPrefab != null ? bomberPrefab : chargerPrefab;
                case EnemySlot.ShieldBearer: return shieldBearerPrefab != null ? shieldBearerPrefab : chargerPrefab;
                case EnemySlot.Berserker: return berserkerPrefab != null ? berserkerPrefab : chargerPrefab;
                case EnemySlot.Mage: return magePrefab != null ? magePrefab : chargerPrefab;
                case EnemySlot.Commander: return commanderPrefab != null ? commanderPrefab : chargerPrefab;
                default: return chargerPrefab;
            }
        }

        /// <summary>11층부터 보스 층이 아닌 층은 마지막 웨이브에 지휘관 1체를 더한다 (04 7.2, 7.4)</summary>
        void AddCommander()
        {
            if (Floor >= 11 && commanderPrefab != null && waves.Count > 0)
                waves[waves.Count - 1].enemies.Add(commanderPrefab);
        }

        /// <summary>폴백용 잡몹 층: 적 수 6 + N (상한 20), 8마리 이하면 2웨이브, 많으면 3웨이브 (04 2장, 7.2)</summary>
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
                waves.Add(new PlannedWave { formation = SpawnFormation.FrontArc, enemies = list });
            }
        }

        /// <summary>
        /// 폴백용 엘리트 층 (04 7.3): 구간 2번째 층은 엘리트 2체, 4번째 층은 3체.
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
            waves.Add(new PlannedWave { formation = SpawnFormation.FrontArc, enemies = first });
            waves.Add(new PlannedWave { formation = SpawnFormation.FrontArc, enemies = second });
        }

        void SpawnWave()
        {
            waveSpawnAt = -1f;
            WaveNumber = nextWave + 1;
            PlannedWave wave = waves[nextWave];
            List<Enemy> list = wave.enemies;

            Vector3[] positions = ComputeFormationPositions(wave.formation, list);
            for (int i = 0; i < list.Count; i++)
            {
                Enemy prefab = list[i];
                Vector3 pos = positions[i];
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

        static bool IsBackline(Enemy prefab)
            => prefab != null && (prefab.name.Contains("Thrower") || prefab.name.Contains("Mage") || prefab.name.Contains("Commander"));

        static Vector3[] ComputeFormationPositions(SpawnFormation formation, List<Enemy> list)
        {
            var result = new Vector3[list.Count];
            int eliteTotal = 0;
            foreach (Enemy p in list) if (p.kind != EnemyKind.Minion) eliteTotal++;
            int minionTotal = list.Count - eliteTotal;

            switch (formation)
            {
                case SpawnFormation.Phalanx:
                {
                    // 전열(방패·돌격·광전사·자폭) 10.0 m + 후열(투척·마법사·지휘관) 13.2 m 2열 방진
                    int frontTotal = 0, backTotal = 0;
                    foreach (Enemy p in list)
                        if (IsBackline(p)) backTotal++; else frontTotal++;
                    int fi = 0, bi = 0;
                    for (int i = 0; i < list.Count; i++)
                    {
                        bool back = IsBackline(list[i]);
                        int idx = back ? bi++ : fi++;
                        int tot = back ? backTotal : frontTotal;
                        float span = back ? 55f : 48f;
                        float t = tot <= 1 ? 0.5f : (idx + 0.5f) / tot;
                        float angle = Mathf.Lerp(-span, span, t) * Mathf.Deg2Rad;
                        float radius = back ? 13.2f : 10.0f;
                        result[i] = new Vector3(Mathf.Sin(angle) * radius, 0f, Mathf.Cos(angle) * radius);
                    }
                    break;
                }

                case SpawnFormation.FlankPincer:
                {
                    // 동(+62°~+118°)·서(-62°~-118°) 양측 협공
                    int eastTotal = (list.Count + 1) / 2;
                    int westTotal = list.Count / 2;
                    int ei = 0, wi = 0;
                    for (int i = 0; i < list.Count; i++)
                    {
                        bool east = (i % 2 == 0);
                        int idx = east ? ei++ : wi++;
                        int tot = east ? eastTotal : westTotal;
                        float t = tot <= 1 ? 0.5f : (idx + 0.5f) / tot;
                        float deg = Mathf.Lerp(62f, 118f, t) * (east ? 1f : -1f);
                        float angle = deg * Mathf.Deg2Rad;
                        float radius = list[i].kind != EnemyKind.Minion ? 10.5f : (idx % 2 == 0 ? 11.5f : 13.2f);
                        result[i] = new Vector3(Mathf.Sin(angle) * radius, 0f, Mathf.Cos(angle) * radius);
                    }
                    break;
                }

                case SpawnFormation.Surround:
                {
                    // 플레이어 바로 뒤(-160°~160° 밖)를 비운 320° 포위 진형
                    for (int i = 0; i < list.Count; i++)
                    {
                        float t = list.Count <= 1 ? 0.5f : (i + 0.5f) / list.Count;
                        float angle = Mathf.Lerp(-155f, 155f, t) * Mathf.Deg2Rad;
                        float radius = list[i].kind != EnemyKind.Minion ? 11.8f : (i % 2 == 0 ? 12.6f : 13.5f);
                        result[i] = new Vector3(Mathf.Sin(angle) * radius, 0f, Mathf.Cos(angle) * radius);
                    }
                    break;
                }

                default: // FrontArc
                {
                    int eliteIndex = 0, minionIndex = 0;
                    for (int i = 0; i < list.Count; i++)
                    {
                        if (list[i].kind != EnemyKind.Minion)
                        {
                            float angle = (eliteTotal <= 1 ? 0f : Mathf.Lerp(-30f, 30f, eliteIndex / (float)(eliteTotal - 1))) * Mathf.Deg2Rad;
                            result[i] = new Vector3(Mathf.Sin(angle) * 9.5f, 0f, Mathf.Cos(angle) * 9.5f);
                            eliteIndex++;
                        }
                        else
                        {
                            int k = minionIndex++;
                            float t = minionTotal <= 1 ? 0.5f : (k + 0.5f) / minionTotal;
                            float angle = Mathf.Lerp(-75f, 75f, t) * Mathf.Deg2Rad;
                            float radius = (k % 2 == 0) ? 11f : 13f;
                            result[i] = new Vector3(Mathf.Sin(angle) * radius, 0f, Mathf.Cos(angle) * radius);
                        }
                    }
                    break;
                }
            }

            return result;
        }

        void Finish(bool cleared, string reason, bool countFail)
        {
            State = FloorState.Result;
            StateTime = 0f;
            Cleared = cleared;
            FailReason = reason;
            controller.InputBlocked = true;
            controller.ReleaseCursor();
            AudioManager.PlayUiResult(cleared);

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

            if (cleared)
            {
                string clearCutscene = ClearCutsceneFor(Floor);
                if (!string.IsNullOrEmpty(clearCutscene) && !SaveManager.HasSeenCutscene(clearCutscene))
                {
                    WaitingCutscene = true;
                    CutscenePlayer.PlayIfUnseen(clearCutscene, () =>
                    {
                        if (ProgressionRules.IsRooftop(Floor))
                        {
                            EndingScreen.Show(() =>
                            {
                                WaitingCutscene = false;
                                StateTime = 0f;
                                controller.ReleaseCursor();
                            });
                        }
                        else
                        {
                            WaitingCutscene = false;
                            StateTime = 0f;
                            controller.ReleaseCursor();
                        }
                    });
                }
                else if (ProgressionRules.IsRooftop(Floor))
                {
                    WaitingCutscene = true;
                    EndingScreen.Show(() =>
                    {
                        WaitingCutscene = false;
                        StateTime = 0f;
                        controller.ReleaseCursor();
                    });
                }
            }
        }

        static string IntroCutsceneFor(int floor) =>
            floor == 50 ? "floor50_intro" :
            floor == ProgressionRules.RooftopFloor ? "floor51_intro" : null;

        static string ClearCutsceneFor(int floor) =>
            floor == 10 ? "floor10_clear" :
            floor == 25 ? "floor25_clear" :
            floor == 40 ? "floor40_clear" :
            floor == 50 ? "floor50_clear" :
            floor == ProgressionRules.RooftopFloor ? "floor51_clear" : null;
    }
}
