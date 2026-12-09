using UnityEngine;

namespace TowerClimb
{
    /// <summary>
    /// 조건을 채우면 알아서 발동하는 패시브 특수 능력 4종 (03 4.3, 05 7A.1~7A.4). 키 입력이 없다.
    /// - 폭주: HP 40% 이하가 되면 일정 시간 공격력·공격 속도 증가, 받는 피해 +20%. 재발동 대기 25초.
    /// - 검기: 검 기본 공격(1·2·3타, 공중 공격 포함)마다 정면으로 검기를 날린다 (SwordWave).
    /// - 시간 감속: 저스트 회피에 성공하면 일정 시간 적의 속도가 50%가 된다 (Enemy.TimeScale).
    /// - 처형: 기준 HP 이하인 적을 검으로 치면 즉시 처치. 보스는 대신 그 공격 피해 ×1.5.
    /// </summary>
    public class PlayerTriggers : MonoBehaviour
    {
        PlayerHealth health;
        PlayerController controller;
        CameraShake shake;

        int frenzyLevel, waveLevel, slowLevel, executionLevel;

        float frenzyUntil = -1f, frenzyReadyAt;
        float slowUntil = -1f, slowReadyAt;
        float seenJustDodge = -999f;

        public int FrenzyLevel => frenzyLevel;
        public int WaveLevel => waveLevel;
        public int SlowLevel => slowLevel;
        public int ExecutionLevel => executionLevel;

        public bool FrenzyActive => frenzyLevel > 0 && Time.time < frenzyUntil;
        public float FrenzyRemaining => Mathf.Max(0f, frenzyUntil - Time.time);
        public float FrenzyRearmRemaining => Mathf.Max(0f, frenzyReadyAt - Time.time);
        public bool SlowActive => slowLevel > 0 && Time.time < slowUntil;
        public float SlowRemaining => Mathf.Max(0f, slowUntil - Time.time);
        public float SlowRearmRemaining => Mathf.Max(0f, slowReadyAt - Time.time);

        /// <summary>가장 최근에 발동한 능력 이름과 시각. HUD가 짧은 문구로 알린다 (효과음은 M6).</summary>
        public string LastTriggerName { get; private set; } = "";
        public float LastTriggerTime { get; private set; } = -999f;

        // PlayerStats가 곱하는 상태 배율 (05 6.1, 6.2)
        public float AttackMultiplier => FrenzyActive ? 1f + AbilityRules.FrenzyAttackBonus[frenzyLevel - 1] : 1f;
        public float AttackSpeedMultiplier => FrenzyActive ? 1f + AbilityRules.FrenzyAttackSpeedBonus[frenzyLevel - 1] : 1f;
        public float DamageTakenMultiplier => FrenzyActive ? AbilityRules.FrenzyDamageTaken : 1f;

        void Awake()
        {
            health = GetComponent<PlayerHealth>();
            controller = GetComponent<PlayerController>();
            shake = GetComponentInChildren<CameraShake>();
            frenzyLevel = SaveManager.AbilityLevel(AbilityType.Frenzy);
            waveLevel = SaveManager.AbilityLevel(AbilityType.Shockwave);
            slowLevel = SaveManager.AbilityLevel(AbilityType.TimeSlow);
            executionLevel = SaveManager.AbilityLevel(AbilityType.Execution);
        }

        void OnDisable() => Enemy.TimeScale = 1f;

        void Update()
        {
            if (health.IsDead)
            {
                frenzyUntil = -1f;
                EndSlow();
                return;
            }

            // 폭주: HP 40% 이하이고 재발동 대기가 끝났으면 발동
            if (frenzyLevel > 0 && !FrenzyActive && Time.time >= frenzyReadyAt
                && health.Current <= health.Max * AbilityRules.FrenzyHpThreshold)
            {
                frenzyUntil = Time.time + AbilityRules.FrenzyDuration[frenzyLevel - 1];
                frenzyReadyAt = Time.time + AbilityRules.FrenzyRearm;
                Announce("폭주!");
                CombatVfx.SpawnFrenzyBurst(transform.position + Vector3.up * 0.9f);
            }

            // 시간 감속: 새 저스트 회피가 생겼으면 발동
            if (health.LastJustDodgeTime > seenJustDodge)
            {
                seenJustDodge = health.LastJustDodgeTime;
                if (slowLevel > 0 && Time.time >= slowReadyAt)
                {
                    slowUntil = Time.time + AbilityRules.TimeSlowDuration[slowLevel - 1];
                    slowReadyAt = Time.time + AbilityRules.TimeSlowRearm[slowLevel - 1];
                    Announce("시간 감속!");
                    CombatVfx.SpawnTimeSlowBurst(transform.position + Vector3.up * 0.5f);
                }
            }

            if (SlowActive) Enemy.TimeScale = AbilityRules.TimeSlowScale;
            else EndSlow();
        }

        void EndSlow()
        {
            if (slowUntil > 0f && Time.time >= slowUntil) slowUntil = -1f;
            Enemy.TimeScale = 1f;
        }

        void Announce(string name)
        {
            LastTriggerName = name;
            LastTriggerTime = Time.time;
            if (shake != null) shake.Shake(0.8f);
        }

        /// <summary>
        /// 검으로 치기 직전에 PlayerCombat이 부른다(콤보·공중 공격·일격). 처형 조건이면 피해량을 바꾼다.
        /// 기준 HP 이하인 잡몹·엘리트는 남은 HP만큼 피해를 줘 즉시 처치하고, 보스는 피해 ×1.5.
        /// </summary>
        public int ApplyExecution(IDamageable target, int amount, out bool executed)
        {
            executed = false;
            if (executionLevel <= 0 || !(target is Enemy e) || e.IsDead) return amount;
            if (e.Hp > e.MaxHp * AbilityRules.ExecutionThreshold[executionLevel - 1]) return amount;

            executed = true;
            if (e.kind == EnemyKind.Boss)
                return Mathf.Max(1, Mathf.FloorToInt(amount * AbilityRules.ExecutionBossMultiplier));

            Announce("처형!");
            return Mathf.Max(amount, e.Hp);
        }

        /// <summary>검 공격의 판정이 시작될 때 PlayerCombat이 부른다. 검기를 정면으로 날린다.</summary>
        public void FireWave(int stepIndex, int stepDamage)
        {
            if (waveLevel <= 0 || controller.cameraPivot == null) return;
            int i = waveLevel - 1;
            int damage = Mathf.Max(1, Mathf.FloorToInt(stepDamage * AbilityRules.WaveDamageRatio[i]));

            Transform cam = controller.cameraPivot;
            Vector3 origin = cam.position + cam.forward * 0.6f;
            SwordWave.Shape shape = stepIndex == 0 ? SwordWave.Shape.Slash1
                                  : stepIndex == 1 ? SwordWave.Shape.Slash2
                                  : SwordWave.Shape.Thrust;
            var passives = GetComponent<PlayerPassives>();
            System.Action<int, Vector3> onHit = passives != null ? (dmg, pos) => passives.OnDamageDealt(dmg, pos) : null;
            SwordWave.Spawn(origin, cam.rotation, shape, waveLevel, damage, onHit);
        }
    }
}
