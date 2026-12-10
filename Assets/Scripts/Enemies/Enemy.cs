using System;
using UnityEngine;

namespace TowerClimb
{
    public enum EnemyKind { Minion, Elite, Boss }

    /// <summary>
    /// 모든 적의 공통 동작: HP·층 스케일링, 피격 반응(05_Combat 8.2의 경직·넉백 규칙), 히트스톱,
    /// 공격 예고 색 변화, 사망. 종류별 행동은 Think()에서 구현한다.
    /// </summary>
    public abstract class Enemy : MonoBehaviour, IDamageable
    {
        [Header("기본 수치 (1층 기준, 05_Combat 6.3)")]
        public EnemyKind kind = EnemyKind.Minion;
        [Tooltip("머리 위에 보이는 이름. 비우면 분류(Minion/Elite/Boss)를 보여 준다")] public string displayName = "";
        public int baseMaxHp = 30;
        public int baseAttackDamage = 8;
        [Tooltip("0보다 크면 죽은 뒤 이 시간이 지나 같은 자리에서 되살아난다(시험용)")]
        public float respawnDelay = 0f;

        public float HpMultiplier { get; private set; } = 1f;
        public float AttackMultiplier { get; private set; } = 1f;
        public int MaxHp => Mathf.Max(1, Mathf.RoundToInt(baseMaxHp * HpMultiplier));
        public int AttackDamage => Mathf.Max(1, Mathf.RoundToInt(baseAttackDamage * AttackMultiplier * (Commanded ? CommandAttackBonus : 1f)));

        // ---- 지휘관 강화 (04 8.10) ----
        /// <summary>지휘관 강화를 받은 적의 공격력 배율</summary>
        public const float CommandAttackBonus = 1.3f;
        /// <summary>지휘관 강화를 받은 적의 걷기 속도 배율</summary>
        public const float CommandSpeedBonus = 1.2f;
        float commandedUntil;
        /// <summary>지휘관이 매 프레임 갱신한다. 지휘관이 죽거나 멀어지면 곧 풀린다.</summary>
        public bool Commanded => Time.time < commandedUntil;
        public void RefreshCommand(float seconds) => commandedUntil = Mathf.Max(commandedUntil, Time.time + seconds);
        /// <summary>잡몹의 걷기 속도에 곱한다(돌진·넉백에는 쓰지 않는다)</summary>
        protected float SpeedMul => Commanded ? CommandSpeedBonus : 1f;
        public int Hp { get; private set; }

        public Team Team => Team.Enemy;
        public bool IsDead { get; private set; }
        public virtual HitMaterial SoundMaterial => HitMaterial.Flesh;
        public event Action<Enemy> Died;

        protected Transform Player { get; private set; }
        protected bool Telegraphing { get; private set; }
        protected float TelegraphRemaining => telegraphDuration - telegraphElapsed;

        /// <summary>true인 동안은 공격 예고 중처럼 일반 타격·3타로 경직되지 않는다(일격·패링으로만). 광전사의 돌진 등.</summary>
        protected virtual bool ResistsLightStagger => false;

        /// <summary>
        /// 모든 적의 시간 배율. 시간 감속(03 4.3)이 0.5로 낮춘다. 이동·공격 예고·공격 간격·투사체에 적용하고,
        /// 경직·히트스톱·넉백은 실제 시간 그대로 둔다.
        /// </summary>
        public static float TimeScale = 1f;

        /// <summary>적의 행동용 시계. TimeScale을 반영해 흐른다. 종류별 행동의 타이머는 Time.time 대신 이것을 쓴다.</summary>
        protected float Now { get; private set; }

        Renderer[] renderers;
        Material[] tintMaterials;   // 예고 색을 입힐 재질(모든 렌더러의 재질 인스턴스)
        string[] colorProperties;
        Color[] baseColors;
        Collider col;
        CharacterController controller;
        /// <summary>3D 모델이 붙은 적이면 애니메이션 재생기 (M6). 프리미티브 도형 적은 null.</summary>
        protected EnemyAnimator Anim { get; private set; }

        /// <summary>다음 BeginTelegraph에서 틀 공격 동작(EnemyAnimator.SelectAttack). 0 = 기본, 1부터 추가 공격, -1 = 공격 동작 없음.</summary>
        protected void SelectAttackAnim(int index) => Anim?.SelectAttack(index);
        /// <summary>돌진 동작(EnemyAnimator.charge). 끝낼 때 recoil이면 충돌 경직 동작을 seconds초 보여 준다.</summary>
        protected void ChargeAnimStart() => Anim?.OnChargeStart();
        protected void ChargeAnimEnd(bool recoil = false, float seconds = 0f) => Anim?.OnChargeEnd(recoil, seconds);
        protected void RecoilAnim(float seconds) => Anim?.PlayRecoil(seconds);
        protected void StrikeFollowAnim(int index, float seconds, float clipWindow = -1f) => Anim?.PlayStrikeFollowThrough(index, seconds, clipWindow);
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        Vector3 spawnPos;

        float frozenUntil, staggerUntil, flashUntil, attackFlashUntil, respawnAt, knockEnd, activeAt;
        float telegraphDuration, telegraphElapsed;
        AttackKind telegraphKind;
        Vector3 knockVelocity;
        static GUIStyle nameStyle, commandStyle;

        protected virtual void Awake()
        {
            renderers = GetComponentsInChildren<Renderer>();
            col = GetComponent<Collider>();
            controller = GetComponent<CharacterController>();
            Anim = GetComponentInChildren<EnemyAnimator>();
            spawnPos = transform.position;

            var mats = new System.Collections.Generic.List<Material>();
            foreach (Renderer r in renderers) mats.AddRange(r.materials);
            tintMaterials = mats.ToArray();
            colorProperties = new string[tintMaterials.Length];
            baseColors = new Color[tintMaterials.Length];
            for (int i = 0; i < tintMaterials.Length; i++)
            {
                Material m = tintMaterials[i];
                colorProperties[i] = m.HasProperty("_BaseColor") ? "_BaseColor" : "_Color";
                baseColors[i] = m.HasProperty(colorProperties[i]) ? m.GetColor(colorProperties[i]) : Color.white;
                if (m.HasProperty(EmissionId)) { m.EnableKeyword("_EMISSION"); m.SetColor(EmissionId, Color.black); }
            }
            Hp = MaxHp;
        }

        protected virtual void Start()
        {
            var pc = FindAnyObjectByType<PlayerController>();
            if (pc != null) Player = pc.transform;
        }

        /// <summary>층 스케일링을 적용한다. 생성 직후, 첫 행동 전에 부른다 (04 2장).</summary>
        public void ApplyScaling(float hpMultiplier, float attackMultiplier)
        {
            HpMultiplier = hpMultiplier;
            AttackMultiplier = attackMultiplier;
            Hp = MaxHp;
        }

        /// <summary>생성 직후 잠깐 가만히 서 있게 한다.</summary>
        public void BeginAfter(float delay) => activeAt = Time.time + delay;

        protected virtual void Update()
        {
            if (IsDead)
            {
                if (respawnDelay > 0f && Time.time >= respawnAt) Respawn();
                return;
            }

            if (Time.time < frozenUntil) return;   // 히트스톱: 맞은 적만 멈춘다

            float dt = Time.deltaTime;
            if (Time.time < knockEnd) MoveBy(knockVelocity * dt);

            UpdateColor();

            if (Time.time < staggerUntil) return;
            if (Time.time < activeAt) return;

            float scaled = dt * TimeScale;
            Now += scaled;
            Think(scaled);
        }

        /// <summary>경직·생성 대기가 아닐 때 매 프레임 부른다.</summary>
        protected abstract void Think(float dt);

        /// <summary>공격 예고 중 경직으로 끊겼을 때 부른다.</summary>
        protected virtual void OnInterrupted() { }

        protected virtual void OnRespawned() { }

        /// <summary>받는 피해를 바꾼다(보스의 그로기·페이즈 전환 배율).</summary>
        protected virtual int ModifyIncomingDamage(in DamageInfo info, int amount) => amount;

        /// <summary>피해를 받고 아직 살아 있을 때, 경직 처리 전에 부른다.</summary>
        protected virtual void OnDamaged(in DamageInfo info) { }

        protected bool IsStaggered => Time.time < staggerUntil;

        /// <summary>경직 규칙과 관계없이 seconds 동안 멈추게 한다(보스 그로기). 예고 중이면 끊는다.</summary>
        protected void ForceStagger(float seconds)
        {
            staggerUntil = Mathf.Max(staggerUntil, Mathf.Max(Time.time, frozenUntil) + seconds);
            if (Telegraphing)
            {
                Telegraphing = false;
                Anim?.OnInterrupted();
                OnInterrupted();
            }
        }

        protected void ClearStagger() => staggerUntil = 0f;

        /// <summary>하던 예고를 조용히 취소한다(OnInterrupted를 부르지 않음).</summary>
        protected void CancelTelegraph() => Telegraphing = false;

        /// <summary>경직에 걸렸을 때 부른다. strong이면 일격·패링에 의한 경직이다.</summary>
        protected virtual void OnStaggered(bool strong) { }

        /// <summary>스스로 사라진다(자폭체의 폭발). 처치로 친다. vanish면 쓰러지는 동작 없이 바로 사라진다.</summary>
        protected void Kill(bool vanish = false)
        {
            if (IsDead) return;
            Hp = 0;
            Die(vanish);
        }

        /// <summary>
        /// 처치로 치지 않고 바로 없앤다(Died를 부르지 않음). 소환사를 처치하면 남은 소환 적이 사라질 때 쓴다 (04 8.1, B6).
        /// </summary>
        public void Dismiss()
        {
            if (IsDead) return;
            IsDead = true;
            Telegraphing = false;
            col.enabled = false;
            SetVisible(false);
            respawnDelay = 0f;
            Destroy(gameObject, 0.1f);
        }

        /// <summary>
        /// 맵에서 사라지거나(hidden) 다시 나타난다. 사라진 동안은 보이지 않고 콜라이더도 꺼져 맞지 않는다 (쌍검 기사).
        /// </summary>
        protected void SetHidden(bool hidden)
        {
            if (IsDead) return;
            SetVisible(!hidden);
            col.enabled = !hidden;
        }

        /// <summary>CharacterController를 잠깐 꺼서 그 자리로 순간이동한다 (마법사).</summary>
        protected void TeleportTo(Vector3 position)
        {
            bool had = controller != null && controller.enabled;
            if (had) controller.enabled = false;
            transform.position = position;
            if (had) controller.enabled = true;
            knockEnd = 0f;
        }

        // ---- 공격 예고 ----

        /// <summary>
        /// 공격(또는 시전) 예고를 시작한다. 몸 색은 판정으로만 정한다(AttackPalette, 05 12.9):
        /// 패링 가능·공격 아님 = 그대로, 패링 불가 = 처음부터 살짝 붉게, 패링·대시 모두 불가 = 살짝 보라.
        /// </summary>
        protected void BeginTelegraph(float duration, AttackKind kind = AttackKind.Parryable)
        {
            telegraphKind = kind;
            Telegraphing = true;
            telegraphDuration = Mathf.Max(0.01f, duration);
            telegraphElapsed = 0f;
            Anim?.OnTelegraph(telegraphDuration);
        }

        /// <summary>예고 시간이 끝나면 true.</summary>
        protected bool TickTelegraph(float dt)
        {
            telegraphElapsed += dt;
            if (telegraphElapsed < telegraphDuration) return false;
            Telegraphing = false;
            Anim?.OnStrike();
            return true;
        }

        protected void FlashAttack() => attackFlashUntil = Time.time + 0.1f;
        /// <summary>맞은 것처럼 흰색으로 번쩍인다(피해 없이 맞은 연출만 필요할 때)</summary>
        protected void FlashHit() => flashUntil = Time.time + 0.08f;

        /// <summary>HP를 회복한다(최대 HP를 넘지 않음). 실제로 회복한 양을 돌려준다. 25층 마법사 배리어.</summary>
        protected int RestoreHp(int amount)
        {
            if (IsDead || amount <= 0) return 0;
            int before = Hp;
            Hp = Mathf.Min(MaxHp, Hp + amount);
            return Hp - before;
        }

        /// <summary>몸 색의 투명도를 바꾼다(반투명 재질일 때만 보인다). 고스트 분신이 사라질 때 쓴다.</summary>
        protected void SetBaseAlpha(float alpha)
        {
            for (int i = 0; i < baseColors.Length; i++) baseColors[i].a = alpha;
        }

        // ---- 이동 보조 ----

        protected void MoveBy(Vector3 delta)
        {
            if (controller != null && controller.enabled) controller.Move(delta);
            else transform.position += delta;
        }

        protected void FaceTarget(Vector3 point)
        {
            Vector3 d = point - transform.position;
            d.y = 0f;
            if (d.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(d);
        }

        protected float FlatDistanceTo(Vector3 point)
        {
            Vector3 d = point - transform.position;
            d.y = 0f;
            return d.magnitude;
        }

        // ---- 피격 ----

        public bool TakeDamage(in DamageInfo info)
        {
            if (IsDead) return false;

            Hp -= ModifyIncomingDamage(info, info.amount);
            flashUntil = Time.time + 0.08f;
            frozenUntil = Mathf.Max(frozenUntil, Time.time + info.hitStop);

            if (Hp <= 0)
            {
                Hp = 0;
                Die();
                return true;
            }

            OnDamaged(info);
            if (!IsDead) ApplyStagger(info);
            return true;
        }

        // 05_Combat 8.2: 잡몹은 일반 타격·검기에도 경직, 엘리트는 3타, 보스는 일격·패링에만 경직.
        // 엘리트와 보스는 공격 예고 중에 일격·패링으로만 끊긴다.
        static float StrongStagger(in DamageInfo info, float fallback = 0.6f) => info.staggerDuration > 0f ? info.staggerDuration : fallback;

        /// <summary>true를 돌려주면 이 공격으로는 경직·넉백을 받지 않는다 (방패병 정면 방어).</summary>
        protected virtual bool BlocksStagger(in DamageInfo info) => false;

        void ApplyStagger(in DamageInfo info)
        {
            if (BlocksStagger(info)) return;
            bool strong = info.kind == HitKind.Strike || info.kind == HitKind.Parry;
            float stagger = 0f;
            switch (kind)
            {
                case EnemyKind.Minion: stagger = strong ? StrongStagger(info, 0.3f) : 0.3f; break;
                case EnemyKind.Elite: stagger = strong ? StrongStagger(info) : info.kind == HitKind.Combo3 ? 0.4f : 0f; break;
                case EnemyKind.Boss: stagger = 0f; break;   // 보스는 그로기로만 멈춘다 (05 8.4)
            }

            bool interrupts = kind == EnemyKind.Minion || strong;
            if (stagger <= 0f || ((Telegraphing || ResistsLightStagger) && !interrupts)) return;

            float start = Mathf.Max(Time.time, frozenUntil);
            staggerUntil = Mathf.Max(staggerUntil, start + stagger);
            if (Telegraphing)
            {
                Telegraphing = false;
                Anim?.OnInterrupted();
                OnInterrupted();
            }
            Anim?.OnStagger(strong, stagger);
            OnStaggered(strong);

            if (kind == EnemyKind.Minion && info.knockbackDistance > 0f)
            {
                Vector3 dir = transform.position - info.sourcePosition;
                dir.y = 0f;
                if (dir.sqrMagnitude > 0.0001f)
                {
                    knockVelocity = dir.normalized * (info.knockbackDistance / 0.15f);
                    knockEnd = start + 0.15f;
                }
            }
        }

        void Die(bool vanish = false)
        {
            IsDead = true;
            Telegraphing = false;
            col.enabled = false;
            ResetTint();
            // 3D 모델이 있으면 쓰러지는 동작을 보여 준 뒤 사라진다 (M6)
            float deathTime = Anim != null && !vanish ? Anim.OnDeath() : 0f;
            if (deathTime <= 0f) SetVisible(false);
            if (!vanish)
            {
                EnemyVfx.SpawnDeathDissolve(transform.position, kind == EnemyKind.Boss);
                AudioManager.PlayEnemyDeath(kind == EnemyKind.Boss);
            }
            Died?.Invoke(this);

            if (respawnDelay > 0f) respawnAt = Time.time + Mathf.Max(respawnDelay, deathTime + 0.5f);
            else Destroy(gameObject, deathTime > 0f ? deathTime + 0.5f : 0.1f);
        }

        void Respawn()
        {
            transform.position = spawnPos;
            Hp = MaxHp;
            IsDead = false;
            SetVisible(true);
            col.enabled = true;
            staggerUntil = 0f;
            knockEnd = 0f;
            Anim?.OnRespawn();
            OnRespawned();
        }

        void SetVisible(bool visible)
        {
            foreach (Renderer r in renderers) r.enabled = visible;
        }

        // 예고 중에는 몸 색을 예고 색으로 물들이고, 맞은 순간(흰색)·공격 순간(노랑)은 발광으로 번쩍인다.
        // 텍스처를 입힌 3D 모델은 기본 색이 흰색이라 흰색으로 물들여도 보이지 않으므로 발광을 함께 쓴다.
        void UpdateColor()
        {
            Color tint = Telegraphing ? AttackPalette.Body(telegraphKind) : Color.clear;
            float t = tint.a > 0f ? AttackPalette.BodyTint : 0f;
            Color glow = Time.time < flashUntil ? new Color(0.6f, 0.6f, 0.6f)
                       : Time.time < attackFlashUntil ? new Color(0.6f, 0.55f, 0f)
                       : t > 0f ? tint * AttackPalette.BodyGlow : Color.black;
            for (int i = 0; i < tintMaterials.Length; i++)
            {
                Color c = baseColors[i];
                if (t > 0f) { c = Color.Lerp(c, tint, t); c.a = baseColors[i].a; }
                if (Time.time < attackFlashUntil) c = Color.yellow;
                if (Time.time < flashUntil) c = Color.white;
                tintMaterials[i].SetColor(colorProperties[i], c);
                tintMaterials[i].SetColor(EmissionId, glow);
            }
        }

        void ResetTint()
        {
            for (int i = 0; i < tintMaterials.Length; i++)
            {
                tintMaterials[i].SetColor(colorProperties[i], baseColors[i]);
                tintMaterials[i].SetColor(EmissionId, Color.black);
            }
        }

        /// <summary>false면 머리 위 HP 바를 그리지 않는다 (보스는 화면 위 HUD에 그린다)</summary>
        protected virtual bool ShowHeadBar => true;

        void OnGUI()
        {
            if (IsDead || !ShowHeadBar) return;
            Camera cam = Camera.main;
            if (cam == null) return;

            Vector3 head = transform.position + Vector3.up * (1.3f * transform.localScale.y + 0.4f);
            // 엘리트는 3D 모델의 머리 뼈 바로 위에 띄운다(플레이테스트 2026-12-09: 캡슐 기준은 머리에서 너무 떠 있었다)
            if (kind == EnemyKind.Elite && Anim != null && Anim.head != null)
                head = Anim.head.position + Vector3.up * (0.25f * transform.localScale.y + 0.15f);
            Vector3 sp = cam.WorldToScreenPoint(head);
            if (sp.z <= 0f) return;

            float w = kind == EnemyKind.Minion ? 60f : kind == EnemyKind.Elite ? 100f : 160f;
            float x = sp.x - w * 0.5f;
            float y = Screen.height - sp.y;

            Color old = GUI.color;
            if (Commanded)
            {
                // 지휘관 강화 중이면 HP 바 테두리가 주황색이다 (04 8.10)
                GUI.color = new Color(1f, 0.6f, 0.1f);
                GUI.DrawTexture(new Rect(x - 3, y - 3, w + 6, 12), Texture2D.whiteTexture);
            }
            GUI.color = new Color(0f, 0f, 0f, 0.7f);
            GUI.DrawTexture(new Rect(x - 1, y - 1, w + 2, 8), Texture2D.whiteTexture);
            GUI.color = new Color(0.85f, 0.2f, 0.2f);   // 예고 중 노랑으로 바꾸던 것은 없앰(05 12.9: 패링 가능한 공격은 구분 색 없음)
            GUI.DrawTexture(new Rect(x, y, w * Hp / MaxHp, 6), Texture2D.whiteTexture);
            GUI.color = old;
            string label = string.IsNullOrEmpty(displayName) ? kind.ToString() : displayName;
            if (nameStyle == null) nameStyle = UiFont.Make(14, TextAnchor.LowerLeft);
            GUI.Label(new Rect(x, y - 20, w + 80, 20), label + " " + Hp + "/" + MaxHp, nameStyle);
            if (Commanded)
            {
                // 지휘관 강화 표시: HP 바 왼쪽의 주황 삼각형 (04 8.10)
                if (commandStyle == null)
                {
                    commandStyle = UiFont.Make(16, TextAnchor.MiddleRight, FontStyle.Bold);
                    commandStyle.normal.textColor = new Color(1f, 0.6f, 0.1f);
                }
                GUI.Label(new Rect(x - 26, y - 8, 24, 20), "▲", commandStyle);
            }
        }
    }
}
