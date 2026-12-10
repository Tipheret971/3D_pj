using UnityEngine;

namespace TowerClimb
{
    /// <summary>
    /// 전투 HUD 1부(M9-2): 조준점, 체력 패널, 피격 비네트, 저스트 회피·쓰러짐·커서 안내. 능력 슬롯은 AbilityHud, 층 진행은 FloorHud.
    /// </summary>
    public class PrototypeHud : MonoBehaviour
    {
        struct HitIndicator { public Vector3 sourcePos; public float time; }

        const int MaxHitArcs = 4;
        const float HitArcDuration = 0.75f;

        PlayerStats stats;
        PlayerController controller;
        PlayerHealth health;
        bool isTraining;
        float lagRatio = 1f;
        float lagHoldUntil;
        float lastRatio = 1f;
        readonly HitIndicator[] hitArcs = new HitIndicator[MaxHitArcs];
        int nextHitArc;

        void Awake()
        {
            stats = GetComponent<PlayerStats>();
            controller = GetComponent<PlayerController>();
            health = GetComponent<PlayerHealth>();
        }

        void OnEnable()
        {
            if (health != null) health.Damaged += OnDamaged;
        }

        void OnDisable()
        {
            if (health != null) health.Damaged -= OnDamaged;
        }

        void OnDamaged(Vector3 sourcePos)
        {
            hitArcs[nextHitArc] = new HitIndicator { sourcePos = sourcePos, time = Time.time };
            nextHitArc = (nextHitArc + 1) % MaxHitArcs;
        }

        void Start() => isTraining = FindAnyObjectByType<FloorRunner>() == null;

        void OnGUI()
        {
            if (CutscenePlayer.IsPlaying || EndingScreen.IsOpen) return;

            GUI.depth = 0;
            Matrix4x4 prev = HudSkin.Begin();
            float vw = HudSkin.VW, vh = HudSkin.VH;

            // 조준점
            Texture2D cross = HudSkin.Tex("UI/Hud/hud_crosshair");
            if (cross != null) HudSkin.Icon(new Rect(vw * 0.5f - 14, vh * 0.5f - 14, 28, 28), cross, new Color(1f, 1f, 1f, 0.9f));
            else HudSkin.Fill(new Rect(vw * 0.5f - 2, vh * 0.5f - 2, 4, 4), new Color(1f, 1f, 1f, 0.9f));

            // 피격 시 화면 가장자리 번쩍임 + 피격 방향 호
            float since = Time.time - health.LastDamagedTime;
            if (since < 0.35f) HudSkin.Vignette(new Color(0.85f, 0.05f, 0.05f, 0.75f * (1f - since / 0.35f)));
            DrawHitIndicators(vw, vh);

            DrawHp(vh);

            if (health.IsDead)
                HudSkin.Text(new Rect(0, vh * 0.4f, vw, 70), Loc.T("쓰러짐 — 부활 중…", "Defeated — Respawning..."), 44, TextAnchor.MiddleCenter, HudSkin.Danger, FontStyle.Bold);

            if (!controller.CursorLocked && !controller.InputBlocked && !controller.Paused)
            {
                HudSkin.Fill(new Rect(0, vh * 0.45f - 10, vw, 70), new Color(0f, 0f, 0f, 0.5f));
                HudSkin.Text(new Rect(0, vh * 0.45f, vw, 50), Loc.T("클릭하여 계속", "Click to Resume"), 36, TextAnchor.MiddleCenter, HudSkin.Cream, FontStyle.Bold);
            }

            // 훈련장 조작 안내
            if (isTraining)
            {
                HudSkin.Box(new Rect(40, 30, 560, 96), HudSkin.PanelStyle);
                HudSkin.Text(new Rect(64, 42, 520, 34), Loc.T("WASD 이동 · 마우스 시점 · 좌클릭 공격(3연타)", "WASD Move · Mouse Look · LMB Attack (3-Hit)"), 16, TextAnchor.MiddleLeft, HudSkin.Muted);
                HudSkin.Text(new Rect(64, 76, 520, 34), Loc.T("Space 점프 · Shift 대시 · Esc 커서 해제", "Space Jump · Shift Dash · Esc Release Cursor"), 16, TextAnchor.MiddleLeft, HudSkin.Muted);
            }

            GUI.matrix = prev;
        }

        void DrawHitIndicators(float vw, float vh)
        {
            Texture2D arcTex = HudSkin.Tex("UI/Hud/hud_hit_arc");
            if (arcTex == null) return;

            Transform basis = Camera.main != null ? Camera.main.transform : transform;
            Vector3 fwd = new Vector3(basis.forward.x, 0f, basis.forward.z);
            if (fwd.sqrMagnitude < 0.0001f) fwd = Vector3.forward;
            fwd.Normalize();
            Vector3 right = new Vector3(fwd.z, 0f, -fwd.x);
            Vector2 pivot = new Vector2(vw * 0.5f, vh * 0.5f);

            for (int i = 0; i < MaxHitArcs; i++)
            {
                float age = Time.time - hitArcs[i].time;
                if (hitArcs[i].time <= 0f || age < 0f || age >= HitArcDuration) continue;

                Vector3 toSource = hitArcs[i].sourcePos - transform.position;
                toSource.y = 0f;
                if (toSource.sqrMagnitude < 0.0025f) continue;

                float angle = Mathf.Atan2(Vector3.Dot(toSource, right), Vector3.Dot(toSource, fwd)) * Mathf.Rad2Deg;
                float t = age / HitArcDuration;
                float alpha = age < 0.06f ? (age / 0.06f) : (1f - t) * (1f - t);

                Matrix4x4 saved = GUI.matrix;
                GUIUtility.RotateAroundPivot(angle, pivot);
                HudSkin.Icon(new Rect(pivot.x - 170f, pivot.y - 170f, 340f, 340f), arcTex, new Color(1f, 1f, 1f, alpha * 0.92f));
                GUI.matrix = saved;
            }
        }

        void DrawHp(float vh)
        {
            float ratio = health.Max > 0 ? Mathf.Clamp01((float)health.Current / health.Max) : 0f;
            if (ratio < lastRatio - 0.0001f) lagHoldUntil = Time.time + 0.6f;
            lastRatio = ratio;
            if (lagRatio < ratio) lagRatio = ratio;
            else if (Time.time >= lagHoldUntil) lagRatio = Mathf.MoveTowards(lagRatio, ratio, 0.8f * Time.unscaledDeltaTime);

            Rect frame = new Rect(40, vh - 132, 520, 72);
            HudSkin.Box(frame, HudSkin.HpFrameStyle);
            Rect bar = new Rect(frame.x + 30, frame.y + 30, 460, 22);
            HudSkin.Bar(bar, lagRatio, new Color(1f, 1f, 1f, 0.55f));
            HudSkin.Bar(bar, ratio, HudSkin.HpRed, false);
            HudSkin.Text(new Rect(frame.x + 30, frame.y + 4, 120, 24), Loc.T("체력", "HP"), 16, TextAnchor.MiddleLeft, HudSkin.Gold, FontStyle.Bold);
            HudSkin.Text(new Rect(frame.x + 30, frame.y + 2, 460, 26), health.Current + " / " + health.Max, 18, TextAnchor.MiddleRight, HudSkin.Cream);
        }
    }
}
