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
        /// <summary>공격한 적. 패링 성공 시 경직·반격 대상이다.</summary>
        public Enemy attacker;
        /// <summary>투사체 공격이면 true (패링하면 투사체만 사라진다)</summary>
        public bool projectile;
        /// <summary>보스의 붉게 빛나는 공격 등 패링할 수 없는 공격</summary>
        public bool unparryable;
        /// <summary>0보다 크면 강한 타격(일격·패링)의 경직 시간을 이 값으로 대신한다</summary>
        public float staggerDuration;
        /// <summary>엘리트·보스의 강공격. 맞고 경직되면 플레이어의 콤보가 1타부터 다시 시작된다 (05 4.1)</summary>
        public bool heavy;
        /// <summary>대시 무적으로 피할 수 없는 공격 (골렘의 땅 내려찍기 등). 2단 점프처럼 범위를 벗어나야 피한다</summary>
        public bool undodgeable;
        /// <summary>지속 피해(장판 틱)처럼 피해만 주고 경직·넉백·공격 취소를 일으키지 않는다</summary>
        public bool noStun;
        /// <summary>투사체 등 공격자 참조가 없을 때 패링음 재질 구분용</summary>
        public HitMaterial hitMaterial;
        public bool hasHitMaterial;
    }

    public interface IDamageable
    {
        Team Team { get; }
        bool IsDead { get; }

        /// <summary>피해를 받았으면 true. 무적이거나 이미 죽었으면 false.</summary>
        bool TakeDamage(in DamageInfo info);
    }
}
