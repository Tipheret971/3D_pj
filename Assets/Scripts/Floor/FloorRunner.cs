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
        public int WaveCount => waveCounts.Length;
        public int TotalEnemies { get; private set; }
        public int Kills { get; private set; }
        public int EnemiesAlive { get; private set; }
        public bool Cleared { get; private set; }
        public string FailReason { get; private set; } = "";
        public float StateTime { get; private set; }

        /// <summary>이번 도전의 몬스터 HP·공격력 보정 배율 (02 2.4). 1이면 보정 없음.</summary>
        public float FailMultiplier { get; private set; } = 1f;
        public int FailCountThisRun { get; private set; }

        // 결과 처리 뒤의 값 (결과 화면 표시용)
        public int RewardEssence { get; private set; }
        public int RewardSigil { get; private set; }
        public int FailCountAfter { get; private set; }
        public int NextFloor { get; private set; }

        int[] waveCounts;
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

            // 잡몹 층의 적 수: 6 + N (상한 20), 2~3 웨이브. 엘리트·보스 층은 M5에서 따로 만든다.
            TotalEnemies = Mathf.Min(6 + Floor, 20);
            int waves = TotalEnemies <= 8 ? 2 : 3;
            waveCounts = new int[waves];
            for (int i = 0; i < TotalEnemies; i++) waveCounts[i % waves]++;

            TimeRemaining = TimeLimit;
            NextFloor = d.currentFloor;
            FailCountAfter = FailCountThisRun;
        }

        void Start()
        {
            controller = FindAnyObjectByType<PlayerController>();
            health = FindAnyObjectByType<PlayerHealth>();
            controller.InputBlocked = true;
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
            SpawnWave();
        }

        void UpdateCombat(float dt)
        {
            ElapsedTime += dt;
            TimeRemaining = Mathf.Max(0f, TimeLimit - ElapsedTime);

            if (health.IsDead) { Finish(false, "쓰러짐", true); return; }
            if (TimeRemaining <= 0f) { Finish(false, "시간 초과", true); return; }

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
                SceneManager.LoadScene(prepareScene);
            }
        }

        void SpawnWave()
        {
            waveSpawnAt = -1f;
            WaveNumber = nextWave + 1;
            int count = waveCounts[nextWave];
            int firstIndex = 0;
            for (int w = 0; w < nextWave; w++) firstIndex += waveCounts[w];

            // 층 번호별로 고정된 배치: 플레이어 반대편(북쪽) 부채꼴에 두 줄로 세운다 (F1)
            for (int k = 0; k < count; k++)
            {
                int globalIndex = firstIndex + k;
                bool thrower = Floor >= 2 && globalIndex % 3 == 2;
                Enemy prefab = thrower ? throwerPrefab : chargerPrefab;

                float t = (k + 0.5f) / count;
                float angle = Mathf.Lerp(-80f, 80f, t) * Mathf.Deg2Rad;
                float radius = (k % 2 == 0) ? 11f : 13f;
                Vector3 pos = new Vector3(Mathf.Sin(angle) * radius, 1f, Mathf.Cos(angle) * radius);

                Enemy e = Instantiate(prefab, pos, Quaternion.LookRotation(-pos.normalized));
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
                d.currentFloor = Floor + 1;
                d.highestFloor = Mathf.Max(d.highestFloor, d.currentFloor);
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
