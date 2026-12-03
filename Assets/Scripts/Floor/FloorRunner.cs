using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace TowerClimb
{
    public enum FloorState { Intro, Combat, Result }

    /// <summary>
    /// 한 층의 진행: 시작 연출 → 웨이브 전투 → 결과 (02_CoreLoop 2.2~2.4, 04 1~2장).
    /// M2 단계라 층 번호와 실패 횟수는 정적 변수에 둔다. 저장 데이터와 준비화면은 M3에서 붙인다.
    /// </summary>
    public class FloorRunner : MonoBehaviour
    {
        // 다음에 도전할 층과 그 층의 실패 횟수 (M3에서 저장 데이터 currentFloor, currentFloorFailCount로 옮긴다)
        public static int NextFloor = 1;
        public static int FailCount = 0;

        public Enemy chargerPrefab;
        public Enemy throwerPrefab;
        public float introTime = 3f;
        [Tooltip("일반 층 5분 (04 1.1)")] public float timeLimit = 300f;
        public float waveDelay = 1.5f;
        public float spawnIdleTime = 0.8f;
        public float resultInputDelay = 1.0f;

        public int Floor { get; private set; }
        public FloorState State { get; private set; }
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

        int[] waveCounts;
        int nextWave;
        float waveSpawnAt = -1f;
        float hpMul, atkMul;
        readonly List<Enemy> spawned = new List<Enemy>();

        PlayerController controller;
        PlayerHealth health;

        void Awake()
        {
            Floor = Mathf.Max(1, NextFloor);
            FailCountThisRun = FailCount;
            FailMultiplier = 1f - 0.03f * Mathf.Min(FailCountThisRun, 10);
            hpMul = (1f + 0.15f * (Floor - 1)) * FailMultiplier;
            atkMul = (1f + 0.10f * (Floor - 1)) * FailMultiplier;

            // 잡몹 층의 적 수: 6 + N (상한 20), 2~3 웨이브
            TotalEnemies = Mathf.Min(6 + Floor, 20);
            int waves = TotalEnemies <= 8 ? 2 : 3;
            waveCounts = new int[waves];
            for (int i = 0; i < TotalEnemies; i++) waveCounts[i % waves]++;

            TimeRemaining = timeLimit;
        }

        void Start()
        {
            controller = FindAnyObjectByType<PlayerController>();
            health = FindAnyObjectByType<PlayerHealth>();
            controller.InputBlocked = true;
            State = FloorState.Intro;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            StateTime += dt;

            switch (State)
            {
                case FloorState.Intro: UpdateIntro(); break;
                case FloorState.Combat: UpdateCombat(dt); break;
                case FloorState.Result: UpdateResult(); break;
            }
        }

        void UpdateIntro()
        {
            // 개발용: [ ] 키로 층을 바꿔 시험한다
            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.rightBracketKey.wasPressedThisFrame) Reload(Floor + 1, 0);
                else if (kb.leftBracketKey.wasPressedThisFrame && Floor > 1) Reload(Floor - 1, 0);
            }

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
            TimeRemaining = Mathf.Max(0f, timeLimit - ElapsedTime);

            if (health.IsDead) { Finish(false, "DOWN"); return; }
            if (TimeRemaining <= 0f) { Finish(false, "TIME UP"); return; }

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
            else Finish(true, "");
        }

        void UpdateResult()
        {
            if (StateTime < resultInputDelay) return;
            Keyboard kb = Keyboard.current;
            if (kb == null) return;
            if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)
                Reload(NextFloor, FailCount);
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

        void Finish(bool cleared, string reason)
        {
            State = FloorState.Result;
            StateTime = 0f;
            Cleared = cleared;
            FailReason = reason;
            controller.InputBlocked = true;

            foreach (Enemy e in spawned)
                if (e != null) e.enabled = false;
            Projectile.DestroyAll();

            if (cleared)
            {
                FailCount = 0;
                NextFloor = Floor + 1;
            }
            else
            {
                FailCount = FailCountThisRun + 1;
                NextFloor = Floor;
            }
        }

        void Reload(int floor, int failCount)
        {
            NextFloor = floor;
            FailCount = failCount;
            Projectile.DestroyAll();
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}
