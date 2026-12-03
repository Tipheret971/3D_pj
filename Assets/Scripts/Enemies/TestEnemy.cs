using UnityEngine;

namespace TowerClimb
{
    public enum EnemyKind { Minion, Elite, Boss }

    /// <summary>
    /// 프로토타입용 시험 적. 맞으면 05_Combat 8.2의 경직·넉백 규칙대로 반응하고,
    /// attackInterval이 0보다 크면 예고(붉게 변함) 후 주변을 공격해 대시·저스트 회피를 시험할 수 있다.
    /// 실제 적 AI는 M2에서 만든다.
    /// </summary>
    public class TestEnemy : MonoBehaviour, IDamageable
    {
        public EnemyKind kind = EnemyKind.Minion;
        public int maxHp = 30;
        [Tooltip("0이면 공격하지 않는 허수아비")] public float attackInterval = 0f;
        public float telegraphTime = 0.5f;
        public int attackDamage = 8;
        public float attackRadius = 2.5f;
        public float respawnDelay = 1.5f;

        public Team Team => Team.Enemy;
        public bool IsDead { get; private set; }
        public int Hp { get; private set; }

        Renderer rend;
        Collider col;
        Transform player;
        string colorProperty;
        Color baseColor;
        Vector3 spawnPos;

        float frozenUntil, staggerUntil, flashUntil, attackFlashUntil, respawnAt, knockEnd;
        float attackTimer, telegraphElapsed;
        bool telegraphing;
        Vector3 knockVelocity;
        readonly Collider[] overlap = new Collider[16];

        void Awake()
        {
            rend = GetComponentInChildren<Renderer>();
            col = GetComponent<Collider>();
            spawnPos = transform.position;
            Material m = rend.sharedMaterial;
            colorProperty = m.HasProperty("_BaseColor") ? "_BaseColor" : "_Color";
            baseColor = m.GetColor(colorProperty);
            Hp = maxHp;
        }

        void Start()
        {
            var pc = FindAnyObjectByType<PlayerController>();
            if (pc != null) player = pc.transform;
        }

        void Update()
        {
            if (IsDead)
            {
                if (Time.time >= respawnAt) Respawn();
                return;
            }

            if (Time.time < frozenUntil) return;   // 히트스톱: 맞은 적만 멈춘다

            float dt = Time.deltaTime;
            if (Time.time < knockEnd) transform.position += knockVelocity * dt;

            UpdateColor();

            if (Time.time < staggerUntil)
            {
                telegraphing = false;
                return;
            }

            if (!telegraphing) FacePlayer();

            if (attackInterval <= 0f || player == null) return;

            if (telegraphing)
            {
                telegraphElapsed += dt;
                if (telegraphElapsed >= telegraphTime)
                {
                    DoAttack();
                    telegraphing = false;
                    attackTimer = 0f;
                }
            }
            else
            {
                attackTimer += dt;
                if (attackTimer >= attackInterval)
                {
                    telegraphing = true;
                    telegraphElapsed = 0f;
                }
            }
        }

        void FacePlayer()
        {
            if (player == null) return;
            Vector3 d = player.position - transform.position;
            d.y = 0f;
            if (d.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(d);
        }

        void DoAttack()
        {
            attackFlashUntil = Time.time + 0.1f;
            int n = Physics.OverlapSphereNonAlloc(transform.position, attackRadius, overlap, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                IDamageable target = overlap[i].GetComponentInParent<IDamageable>();
                if (target == null || target.Team != Team.Player) continue;
                target.TakeDamage(new DamageInfo
                {
                    amount = attackDamage,
                    kind = HitKind.Normal,
                    sourcePosition = transform.position,
                    knockbackDistance = 0.8f,
                });
                break;
            }
        }

        public bool TakeDamage(in DamageInfo info)
        {
            if (IsDead) return false;

            Hp -= info.amount;
            flashUntil = Time.time + 0.08f;
            frozenUntil = Mathf.Max(frozenUntil, Time.time + info.hitStop);

            if (Hp <= 0)
            {
                Hp = 0;
                IsDead = true;
                rend.enabled = false;
                col.enabled = false;
                respawnAt = Time.time + respawnDelay;
                return true;
            }

            ApplyStagger(info);
            return true;
        }

        // 05_Combat 8.2: 잡몹은 일반 타격에도 경직, 엘리트는 3타·충격파, 보스는 일격·패링에만 경직.
        // 엘리트와 보스는 공격 예고 중에 일격·패링으로만 끊긴다.
        void ApplyStagger(in DamageInfo info)
        {
            bool strong = info.kind == HitKind.Strike || info.kind == HitKind.Parry;
            float stagger = 0f;
            switch (kind)
            {
                case EnemyKind.Minion: stagger = 0.3f; break;
                case EnemyKind.Elite: stagger = strong ? 0.6f : info.kind == HitKind.Combo3 ? 0.4f : 0f; break;
                case EnemyKind.Boss: stagger = strong ? 0.6f : 0f; break;
            }

            bool interrupts = kind == EnemyKind.Minion || strong;
            if (stagger <= 0f || (telegraphing && !interrupts)) return;

            float start = Mathf.Max(Time.time, frozenUntil);
            staggerUntil = Mathf.Max(staggerUntil, start + stagger);
            telegraphing = false;
            attackTimer = 0f;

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

        void UpdateColor()
        {
            Color c = baseColor;
            if (telegraphing) c = Color.Lerp(baseColor, Color.red, telegraphElapsed / telegraphTime);
            if (Time.time < attackFlashUntil) c = Color.yellow;
            if (Time.time < flashUntil) c = Color.white;
            rend.material.SetColor(colorProperty, c);
        }

        void Respawn()
        {
            transform.position = spawnPos;
            Hp = maxHp;
            IsDead = false;
            rend.enabled = true;
            col.enabled = true;
            telegraphing = false;
            attackTimer = 0f;
            staggerUntil = 0f;
            knockEnd = 0f;
        }

        void OnGUI()
        {
            if (IsDead) return;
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
            GUI.color = telegraphing ? Color.yellow : new Color(0.85f, 0.2f, 0.2f);
            GUI.DrawTexture(new Rect(x, y, w * Hp / maxHp, 6), Texture2D.whiteTexture);
            GUI.color = old;
            GUI.Label(new Rect(x, y - 20, w + 80, 20), kind + " " + Hp + "/" + maxHp);
        }
    }
}
