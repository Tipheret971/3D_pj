using UnityEngine;

namespace TowerClimb
{
    public enum Team { Player, Enemy }

    /// <summary>타격 종류. 적마다 경직·넉백 규칙이 다르다 (05_Combat 8.2).</summary>
    public enum HitKind { Normal, Combo3, Strike, Parry }

    public struct DamageInfo
    {
        public int amount;
        public HitKind kind;
        public Vector3 sourcePosition;
        public float knockbackDistance;
        public float hitStop;
    }

    public interface IDamageable
    {
        Team Team { get; }
        bool IsDead { get; }

        /// <summary>피해를 받았으면 true. 무적이거나 이미 죽었으면 false.</summary>
        bool TakeDamage(in DamageInfo info);
    }
}
