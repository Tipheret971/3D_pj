using UnityEngine;

namespace TowerClimb
{
    /// <summary>
    /// 20층 고스트의 유령 손·분신 (04 8.2, 7.11). 스스로 움직이지 않고 고스트(Ghost)가 위치를 정한다.
    /// 맞은 공격은 모두 고스트에게 넘기고(Ghost.OnPartHit) 자기 HP는 줄지 않는다. 패링 반격도 여기로 들어와 고스트가 처리한다.
    /// FloorRunner가 관리하는 적이 아니므로 남은 적·처치 수에 들어가지 않는다.
    /// </summary>
    public class GhostPart : Enemy
    {
        public override HitMaterial SoundMaterial => HitMaterial.Ether;
        public Ghost owner;
        public bool isClone;

        float fadeTime, fadeLeft = -1f;

        protected override bool ShowHeadBar => false;

        protected override void Think(float dt)
        {
            if (Telegraphing) TickTelegraph(dt);   // 예고 색이 차오르게 한다
        }

        /// <summary>돌진 예고 색을 입힌다 (분신 돌진)</summary>
        public void Warn(float seconds) => BeginTelegraph(seconds);   // 분신 돌진은 패링 가능해 보이는 함정이라 몸 색 없음(05 12.9)

        public void StopWarn() => CancelTelegraph();

        /// <summary>분신 돌진 동작을 켜고 끈다 (3D 모델이 있을 때만 보인다, 05 12.6)</summary>
        public void DashAnim(bool on)
        {
            if (on) ChargeAnimStart();
            else ChargeAnimEnd();
        }

        protected override int ModifyIncomingDamage(in DamageInfo info, int amount)
        {
            if (owner != null) owner.OnPartHit(this, info, amount);
            return 0;
        }

        /// <summary>seconds 동안 빠르게 투명해진 뒤 사라진다 (B13)</summary>
        public void FadeOut(float seconds)
        {
            if (fadeLeft >= 0f) return;
            fadeTime = Mathf.Max(0.05f, seconds);
            fadeLeft = fadeTime;
            CancelTelegraph();
        }

        protected override void Update()
        {
            base.Update();
            if (fadeLeft < 0f) return;
            fadeLeft -= Time.deltaTime;
            SetBaseAlpha(Mathf.Clamp01(fadeLeft / fadeTime) * 0.6f);
            if (fadeLeft <= 0f) Destroy(gameObject);
        }
    }
}
