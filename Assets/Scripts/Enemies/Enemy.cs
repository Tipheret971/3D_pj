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
        public int AttackDamage => Mathf.Max(1, Mathf.RoundToInt(baseAttackDamage * AttackMultiplier));
        public int Hp { get; private set; }

        public Team Team => Team.Enemy;
        public bool IsDead { get; private set; }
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

        Renderer body;
        Renderer[] renderers;
        Collider col;
        CharacterController controller;
        string colorProperty;
        Color baseColor;
        Vector3 spawnPos;

        float frozenUntil, staggerUntil, flashUntil, attackFlashUntil, respawnAt, knockEnd, activeAt;
        float telegraphDuration, telegraphElapsed;
        Color telegraphColor = Color.red;
        bool telegraphInstant;
        Vector3 knockVelocity;
        static GUIStyle nameStyle;

        protected virtual void Awake()
        {
            renderers = GetComponentsInChildren<Renderer>();
            body = renderers[0];
            col = GetComponent<Collider>();
            controller = GetComponent<CharacterController>();
            spawnPos = transform.position;

            Material m = body.sharedMaterial;
            colorProperty = m.HasProperty("_BaseColor") ? "_BaseColor" : "_Color";
            baseColor = m.GetColor(colorProperty);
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
                OnInterrupted();
            }
        }

        protected void ClearStagger() => staggerUntil = 0f;

        /// <summary>하던 예고를 조용히 취소한다(OnInterrupted를 부르지 않음).</summary>
        protected void CancelTelegraph() => Telegraphing = false;

        /// <summary>경직에 걸렸을 때 부른다. strong이면 일격·패링에 의한 경직이다.</summary>
        protected virtual void OnStaggered(bool strong) { }

        /// <summary>스스로 사라진다(자폭체의 폭발). 처치로 친다.</summary>
        protected void Kill()
        {
            if (IsDead) return;
            Hp = 0;
            Die();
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
        /// 공격 예고를 시작한다. 몸 색이 color로 점점 바뀐다(instant면 처음부터 그 색).
        /// 보스는 패링 불가 공격에만 빨강을 쓰고 그 밖의 예고는 주황을 쓴다 (04 3.3).
        /// </summary>
        protected void BeginTelegraph(float duration, Color color, bool instant = false)
        {
            BeginTelegraph(duration);
            telegraphColor = color;
            telegraphInstant = instant;
        }

        protected void BeginTelegraph(float duration)
        {
            telegraphColor = Color.red;
            telegraphInstant = false;
            Telegraphing = true;
            telegraphDuration = Mathf.Max(0.01f, duration);
            telegraphElapsed = 0f;
        }

        /// <summary>예고 시간이 끝나면 true.</summary>
        protected bool TickTelegraph(float dt)
        {
            telegraphElapsed += dt;
            if (telegraphElapsed < telegraphDuration) return false;
            Telegraphing = false;
            return true;
        }

        protected void FlashAttack() => attackFlashUntil = Time.time + 0.1f;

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

        void ApplyStagger(in DamageInfo info)
        {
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
                OnInterrupted();
            }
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

        void Die()
        {
            IsDead = true;
            Telegraphing = false;
            SetVisible(false);
            col.enabled = false;
            Died?.Invoke(this);

            if (respawnDelay > 0f) respawnAt = Time.time + respawnDelay;
            else Destroy(gameObject, 0.1f);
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
            OnRespawned();
        }

        void SetVisible(bool visible)
        {
            foreach (Renderer r in renderers) r.enabled = visible;
        }

        void UpdateColor()
        {
            Color c = baseColor;
            if (Telegraphing) c = telegraphInstant ? telegraphColor : Color.Lerp(baseColor, telegraphColor, telegraphElapsed / telegraphDuration);
            if (Time.time < attackFlashUntil) c = Color.yellow;
            if (Time.time < flashUntil) c = Color.white;
            body.material.SetColor(colorProperty, c);
        }

        /// <summary>false면 머리 위 HP 바를 그리지 않는다 (보스는 화면 위 HUD에 그린다)</summary>
        protected virtual bool ShowHeadBar => true;

        void OnGUI()
        {
            if (IsDead || !ShowHeadBar) return;
            Camera cam = Camera.main;
            if (cam == null) return;

            Vector3 head = transform.position + Vector3.up * (1.3f * transform.localScale.y + 0.4f);
            Vector3 sp = cam.WorldToScreenPoint(head);
            if (sp.z <= 0f) return;

            float w = kind == EnemyKind.Minion ? 60f : kind == EnemyKind.Elite ? 100f : 160f;
            float x = sp.x - w * 0.5f;
            float y = Screen.height - sp.y;

            Color old = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.7f);
            GUI.DrawTexture(new Rect(x - 1, y - 1, w + 2, 8), Texture2D.whiteTexture);
            GUI.color = Telegraphing ? Color.yellow : new Color(0.85f, 0.2f, 0.2f);
            GUI.DrawTexture(new Rect(x, y, w * Hp / MaxHp, 6), Texture2D.whiteTexture);
            GUI.color = old;
            string label = string.IsNullOrEmpty(displayName) ? kind.ToString() : displayName;
            if (nameStyle == null) nameStyle = UiFont.Make(14, TextAnchor.LowerLeft);
            GUI.Label(new Rect(x, y - 20, w + 80, 20), label + " " + Hp + "/" + MaxHp, nameStyle);
        }
    }
}
