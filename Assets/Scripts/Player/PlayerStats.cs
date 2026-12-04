using UnityEngine;

namespace TowerClimb
{
    /// <summary>능력치 강화 레벨과 그에 따른 배율. 레벨은 저장 데이터(SaveManager)에서 읽는다.</summary>
    public class PlayerStats : MonoBehaviour
    {
        public PlayerConfig config;

        public int maxHpLevel;
        public int attackLevel;
        public int attackSpeedLevel;
        public int moveSpeedLevel;
        public int defenseLevel;

        void Awake()
        {
            maxHpLevel = SaveManager.StatLevel(StatType.MaxHp);
            attackLevel = SaveManager.StatLevel(StatType.Attack);
            attackSpeedLevel = SaveManager.StatLevel(StatType.AttackSpeed);
            moveSpeedLevel = SaveManager.StatLevel(StatType.MoveSpeed);
            defenseLevel = SaveManager.StatLevel(StatType.Defense);
        }

        PlayerTriggers triggers;
        PlayerTriggers Triggers => triggers != null ? triggers : (triggers = GetComponent<PlayerTriggers>());

        public int MaxHp => config.maxHp + config.maxHpBonusPerLevel * maxHpLevel;
        public float MoveSpeed => config.moveSpeed * (1f + config.moveSpeedBonusPerLevel * moveSpeedLevel);

        // 상태 배율(폭주)까지 곱한 값 (05 6.1, 6.2)
        public float AttackMultiplier => (1f + config.attackBonusPerLevel * attackLevel) * (Triggers != null ? Triggers.AttackMultiplier : 1f);
        public float DamageTakenMultiplier => (1f - config.defenseReductionPerLevel * defenseLevel) * (Triggers != null ? Triggers.DamageTakenMultiplier : 1f);
        public float AttackSpeed => Mathf.Max(0.1f, (1f + config.attackSpeedBonusPerLevel * attackSpeedLevel) * (Triggers != null ? Triggers.AttackSpeedMultiplier : 1f));
    }
}
