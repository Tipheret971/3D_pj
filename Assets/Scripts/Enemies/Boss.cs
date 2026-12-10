using UnityEngine;

namespace TowerClimb
{
    /// <summary>
    /// 보스 공통 (04 3.3, 05 8.4): 그로기 게이지, 페이즈 전환, 화면 위 HUD용 정보.
    /// - 보스는 일반 타격·3타·일격·패링 어느 것으로도 경직되지 않고, 그로기로만 멈춘다.
    /// - 3타·일격·패링 성공이 그로기 게이지를 쌓는다(패링이 가장 많이). 가득 차면 groggyDuration 동안 행동 불능이고
    ///   받는 피해가 groggyDamageTaken배가 된다. 끝나면 게이지는 0으로 돌아간다.
    /// - 게이지는 평소 열려 있고, 강력한 공격 중(AttackLocksGroggy)과 페이즈 전환 중에는 잠겨 변하지 않는다.
    /// - HP가 phase2Threshold 아래로 떨어지면 페이즈 전환: transitionTime 동안 행동하지 않고 받는 피해가 90% 줄며 게이지가 잠긴다.
    /// 종류별 패턴은 Think에서, 공격 정리는 OnAttackCancelled에서 구현한다.
    /// </summary>
    public abstract class Boss : Enemy
    {
        [Header("그로기 (05 8.4, 초안)")]
        [Tooltip("플레이테스트: 패링으로 너무 빨리 차서 100 → 500 (5배)")] public float groggyMax = 500f;
        public float groggyCombo3 = 8f;
        public float groggyStrike = 25f;
        public float groggyParry = 35f;
        public float groggyDuration = 5f;
        [Tooltip("그로기 동안 받는 피해 배율")] public float groggyDamageTaken = 1.5f;

        [Header("페이즈")]
        [Tooltip("HP 비율이 이 값 아래로 떨어지면 2페이즈로 전환한다. 0이면 페이즈 전환 없음")]
        public float phase2Threshold = 0.35f;
        [Tooltip("2페이즈에서 HP 비율이 이 값 아래로 떨어지면 3페이즈로 전환한다(옥상 장검 기사). 0이면 없음")]
        public float phase3Threshold = 0f;
        public float transitionTime = 2.5f;
        [Tooltip("페이즈 전환 중 받는 피해 배율 (90% 감소)")] public float transitionDamageTaken = 0.1f;

        public float Groggy { get; private set; }
        public int Phase { get; private set; } = 1;
        public bool IsGroggy => Time.time < groggyUntil;
        public bool Transitioning => Now < transitionUntil;
        public bool GroggyLocked => Transitioning || AttackLocksGroggy;
        /// <summary>HUD 표시용: 그로기 중에는 남은 시간만큼 줄어드는 게이지</summary>
        public float GroggyDisplay => IsGroggy ? groggyMax * (groggyUntil - Time.time) / Mathf.Max(0.01f, groggyLength) : Groggy;
        /// <summary>false면 그로기 게이지가 없다(패턴 파훼로만 그로기, 20층 고스트 B14). HUD도 게이지를 그리지 않는다</summary>
        public virtual bool UsesGroggyGauge => true;
        /// <summary>HUD 보스 이름 옆에 붙일 상태 문구(그로기·페이즈 전환이 아닐 때)</summary>
        public virtual string StatusText => "";
        public string BossName => Loc.BossOrEnemyName(string.IsNullOrEmpty(displayName) ? name : displayName);

        float groggyUntil = -1f;
        float groggyLength = 1f;
        float transitionUntil = -1f;
        bool groggyActive;

        /// <summary>
        /// 화면 위 HUD에 체력·그로기를 보여 줄 보스. 기본은 자기 자신이고,
        /// 50층 마법사(re)처럼 앞선 보스를 불러내 싸우는 동안에는 그 보스를 돌려준다(04 8.8).
        /// </summary>
        public virtual Boss HudBoss => this;

        /// <summary>HUD 체력 바에 세로선으로 표시할 HP 비율들. 기본은 페이즈 전환 지점</summary>
        public virtual float[] HpMarkers => phase2Threshold <= 0f ? System.Array.Empty<float>()
            : phase3Threshold > 0f ? new[] { phase2Threshold, phase3Threshold } : new[] { phase2Threshold };

        /// <summary>true인 동안 그로기 게이지가 잠긴다(강력한 공격 중)</summary>
        protected virtual bool AttackLocksGroggy => false;
        protected override bool ShowHeadBar => false;

        /// <summary>그로기·페이즈 전환으로 하던 공격이 끊길 때 부른다. 범위 표시 등을 정리한다.</summary>
        protected abstract void OnAttackCancelled();

        /// <summary>페이즈 전환이 시작될 때 부른다.</summary>
        protected virtual void OnPhaseChanged(int phase) { }

        protected override void Update()
        {
            if (groggyActive && !IsGroggy)
            {
                groggyActive = false;
                Groggy = 0f;
            }
            base.Update();
        }

        protected override int ModifyIncomingDamage(in DamageInfo info, int amount)
        {
            if (amount <= 0) return amount;
            float m = 1f;
            if (IsGroggy) m *= groggyDamageTaken;
            if (Transitioning) m *= transitionDamageTaken;
            int result = Mathf.Max(1, Mathf.FloorToInt(amount * m));
            GroggyLog.Damage(this, result, IsGroggy);
            return result;
        }

        protected override void OnDamaged(in DamageInfo info)
        {
            if (Phase == 1 && phase2Threshold > 0f && Hp <= MaxHp * phase2Threshold)
            {
                BeginTransition();
                return;
            }
            if (Phase == 2 && phase3Threshold > 0f && Hp <= MaxHp * phase3Threshold)
            {
                BeginTransition();
                return;
            }

            if (!UsesGroggyGauge) return;
            float add = info.kind == HitKind.Combo3 ? groggyCombo3
                      : info.kind == HitKind.Strike ? groggyStrike
                      : info.kind == HitKind.Parry ? groggyParry : 0f;
            if (add <= 0f) return;
            bool open = !GroggyLocked && !IsGroggy;
            GroggyLog.Gauge(this, info.kind, open);
            if (!open) return;

            Groggy = Mathf.Min(groggyMax, Groggy + add);
            if (Groggy >= groggyMax) EnterGroggy();
        }

        void EnterGroggy() => StartGroggy(groggyDuration, true);

        /// <summary>
        /// 패턴이 직접 그로기 게이지를 올린다(50층 어둠의 구체를 패링해 되돌려 맞혔을 때, 04 8.8).
        /// 잠김·그로기 중에는 오르지 않는다. 가득 차면 그로기.
        /// </summary>
        protected void AddGroggy(float amount)
        {
            if (!UsesGroggyGauge || GroggyLocked || IsGroggy || IsDead || amount <= 0f) return;
            GroggyLog.GaugeOther(this);
            Groggy = Mathf.Min(groggyMax, Groggy + amount);
            if (Groggy >= groggyMax) EnterGroggy();
        }

        /// <summary>그로기를 바로 끝낸다(게이지 0). 50층 마법사(re)가 그로기 중에 사라지며 보스를 불러낼 때</summary>
        protected void EndGroggy()
        {
            groggyActive = false;
            groggyUntil = -1f;
            Groggy = 0f;
            ClearStagger();
            Anim?.OnGroggyEnd();
        }

        /// <summary>HP 기준이 아닌 때에 2페이즈로 넘긴다(50층 마법사(re)는 쌍검 기사(re)를 처치한 뒤, 04 8.8). 전환 동작은 같다.</summary>
        protected void ForcePhase2()
        {
            if (Phase == 1 && !IsDead) BeginTransition();
        }

        /// <summary>
        /// 그로기에 빠뜨린다(행동 불능, 받는 피해 groggyDamageTaken배). 게이지 그로기와 같은 상태이고 시간만 다르다.
        /// 패턴 파훼로 생기는 그로기(04 8.0 "패턴 그로기")에 쓴다.
        /// </summary>
        protected void EnterPatternGroggy(float seconds) => StartGroggy(seconds, false);

        void StartGroggy(float seconds, bool fromGauge)
        {
            GroggyLog.Groggy(this, fromGauge);
            groggyActive = true;
            groggyLength = seconds;
            groggyUntil = Time.time + seconds;
            CancelTelegraph();
            OnAttackCancelled();
            ForceStagger(seconds);
            Anim?.OnGroggy(seconds);   // 그로기 동작(있는 보스만, 장검 기사)
            AudioManager.PlayBossGroggy();
        }

        void BeginTransition()
        {
            Phase++;
            // 그로기 중이었다면 끝내고 바로 전환 동작에 들어간다
            groggyActive = false;
            groggyUntil = -1f;
            Groggy = 0f;
            ClearStagger();
            Anim?.OnGroggyEnd();
            CancelTelegraph();
            OnAttackCancelled();
            transitionUntil = Now + transitionTime;
            EnemyVfx.SpawnPhaseBarrier(this, transitionTime);
            AudioManager.PlayBossPhase();
            OnPhaseChanged(Phase);
        }
    }
}
