using UnityEngine;

namespace TowerClimb
{
    /// <summary>공격의 판정 종류. 표시 색은 이것으로만 정한다 (05 12.9).</summary>
    public enum AttackKind
    {
        /// <summary>패링할 수 있다(대시·이동으로도 피함). 몸 색·바닥 표시 없음</summary>
        Parryable,
        /// <summary>패링할 수 없고 대시 무적으로 피한다. 몸이 살짝 붉어지고, 장판은 반투명 빨강</summary>
        Unparryable,
        /// <summary>패링도 대시 무적도 안 된다(범위 밖으로 나가거나 점프). 몸이 살짝 보라, 장판은 반투명 보라</summary>
        Unavoidable,
    }

    /// <summary>
    /// 공격 표시 색을 한곳에 모은다 (05 12.9, 사용자 결정 2026-12-09).
    /// - 근접·투사체·돌진: 바닥 표시 없음. 몸 색만 판정에 따라(패링 가능 = 그대로, 불가 = 살짝 빨강, 회피도 불가 = 살짝 보라).
    /// - 장판(바닥에 깔리는 범위): 기본 반투명 빨강, 대시로도 못 피하면 반투명 보라. 터지는 시간을 보여 주는 안쪽 원은 같은 색으로 조금 더 진하게.
    /// - 점프로만 피하는 장판은 장판 면이 반투명하게 연달아 위로 솟아오르며 희미해진다(2단 점프만 = 보라, 점프 한 번 = 빨강, JumpPlanes).
    /// - 예외: 패링되는 장판(10층 순간이동 연쇄 낙하)은 희미한 노랑.
    /// - 돌진 경로는 표시하지 않는다.
    /// </summary>
    public static class AttackPalette
    {
        static readonly Color Red = new Color(1f, 0.15f, 0.1f);
        static readonly Color Purple = new Color(0.6f, 0.2f, 1f);

        /// <summary>예고 중 몸을 물들이는 정도(살짝)</summary>
        public const float BodyTint = 0.5f;
        /// <summary>예고 중 몸 발광 세기(텍스처 모델은 기본 색이 흰색이라 물들임만으로는 약하다)</summary>
        public const float BodyGlow = 0.25f;

        public const float ZoneAlpha = 0.22f;
        public const float FillAlpha = 0.42f;

        public static AttackKind Kind(bool parryable, bool dodgeable)
            => parryable ? AttackKind.Parryable : dodgeable ? AttackKind.Unparryable : AttackKind.Unavoidable;

        /// <summary>몸 예고 색. 패링 가능하면 물들이지 않는다(a = 0)</summary>
        public static Color Body(AttackKind kind)
            => kind == AttackKind.Parryable ? Color.clear : kind == AttackKind.Unavoidable ? Purple : Red;

        static Color Hue(bool undodgeable) => undodgeable ? Purple : Red;

        /// <summary>장판 바깥 범위 색(반투명)</summary>
        public static Color Zone(bool undodgeable) { Color c = Hue(undodgeable); c.a = ZoneAlpha; return c; }

        /// <summary>장판 안쪽 차오르는 원 색(바깥보다 조금 진하게, 불투명하지 않게)</summary>
        public static Color Fill(bool undodgeable) { Color c = Hue(undodgeable); c.a = FillAlpha; return c; }

        static readonly Color Yellow = new Color(1f, 0.9f, 0.3f);

        /// <summary>예외: 패링되는 장판(10층 순간이동 연쇄 낙하) 바깥 범위 = 희미한 노랑</summary>
        public static Color ParryZone() { Color c = Yellow; c.a = 0.16f; return c; }

        /// <summary>패링되는 장판의 안쪽 차오르는 원(조금 더 진하게)</summary>
        public static Color ParryFill() { Color c = Yellow; c.a = 0.32f; return c; }

        /// <summary>점프로만 피하는 장판에서 솟아오르는 면 색. 2단 점프로만 피하면 보라, 점프 한 번이면 빨강 (JumpPlanes)</summary>
        public static Color JumpPlane(bool doubleJump) { Color c = Hue(doubleJump); c.a = 0.3f; return c; }

        /// <summary>장판이 터지는 순간의 번쩍임(같은 색을 밝게)</summary>
        public static Color Burst(bool undodgeable) { Color c = Color.Lerp(Hue(undodgeable), Color.white, 0.6f); c.a = 0.7f; return c; }
    }
}
