using UnityEngine;

namespace TowerClimb
{
    /// <summary>능력치 강화 레벨과 그에 따른 배율. 레벨은 M4에서 저장 데이터와 연결한다.</summary>
    public class PlayerStats : MonoBehaviour
    {
        public PlayerConfig config;

        public int attackLevel;
        public int defenseLevel;
        public int moveSpeedLevel;
        public float attackSpeedMultiplier = 1f;

        public int MaxHp => config.maxHp;
        public float MoveSpeed => config.moveSpeed * (1f + config.moveSpeedBonusPerLevel * moveSpeedLevel);
        public float AttackMultiplier => 1f + config.attackBonusPerLevel * attackLevel;
        public float DamageTakenMultiplier => 1f - config.defenseReductionPerLevel * defenseLevel;
        public float AttackSpeed => Mathf.Max(0.1f, attackSpeedMultiplier);
    }
}
