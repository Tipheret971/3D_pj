using UnityEngine;

namespace TowerClimb
{
    /// <summary>
    /// 프로토타입용 임시 HUD (IMGUI). 05_Combat 11장 배치를 따르되 실제 UI는 M3에서 uGUI/UI Toolkit으로 다시 만든다.
    /// 기본 IMGUI 글꼴이 한글을 안정적으로 그리지 못할 수 있어 문구는 영어로 둔다.
    /// </summary>
    public class PrototypeHud : MonoBehaviour
    {
        PlayerStats stats;
        PlayerController controller;
        PlayerHealth health;
        PlayerCombat combat;
        GUIStyle label, big, center;

        void Awake()
        {
            stats = GetComponent<PlayerStats>();
            controller = GetComponent<PlayerController>();
            health = GetComponent<PlayerHealth>();
            combat = GetComponent<PlayerCombat>();
        }

        void Fill(float x, float y, float w, float h, Color c)
        {
            Color old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture);
            GUI.color = old;
        }

        void OnGUI()
        {
            if (label == null)
            {
                label = new GUIStyle(GUI.skin.label) { fontSize = 16, normal = { textColor = Color.white } };
                big = new GUIStyle(GUI.skin.label) { fontSize = 32, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
                center = new GUIStyle(GUI.skin.label) { fontSize = 16, alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.white } };
            }

            float w = Screen.width, h = Screen.height;

            // 조준점
            Fill(w * 0.5f - 2, h * 0.5f - 2, 4, 4, new Color(1f, 1f, 1f, 0.9f));

            // 피격 시 화면 가장자리 번쩍임
            float since = Time.time - health.LastDamagedTime;
            if (since < 0.35f)
            {
                Color red = new Color(1f, 0.1f, 0.1f, 0.5f * (1f - since / 0.35f));
                float t = 40f;
                Fill(0, 0, w, t, red); Fill(0, h - t, w, t, red);
                Fill(0, 0, t, h, red); Fill(w - t, 0, t, h, red);
            }

            // HP 바 (왼쪽 아래)
            float hpRatio = health.Max > 0 ? (float)health.Current / health.Max : 0f;
            Fill(20, h - 50, 304, 28, new Color(0, 0, 0, 0.6f));
            Fill(22, h - 48, 300 * hpRatio, 24, new Color(0.8f, 0.15f, 0.15f));
            GUI.Label(new Rect(28, h - 49, 300, 26), "HP " + health.Current + " / " + health.Max, label);

            // 대시 대기
            float cd = stats.config.dashCooldown;
            float ready = cd > 0f ? 1f - controller.DashCooldownRemaining / cd : 1f;
            Fill(20, h - 70, 304, 12, new Color(0, 0, 0, 0.6f));
            Fill(22, h - 68, 300 * ready, 8, ready >= 1f ? new Color(0.3f, 0.8f, 1f) : new Color(0.4f, 0.4f, 0.5f));
            GUI.Label(new Rect(330, h - 76, 100, 24), "DASH", label);

            // 콤보 단계
            if (combat.IsAttacking)
                GUI.Label(new Rect(w * 0.5f - 100, h * 0.5f + 30, 200, 30), "COMBO " + combat.CurrentStepNumber + " / " + combat.StepCount, center);

            // 저스트 회피
            if (Time.time - health.LastJustDodgeTime < 0.8f)
            {
                big.normal.textColor = new Color(1f, 0.9f, 0.3f);
                GUI.Label(new Rect(0, h * 0.35f, w, 50), "JUST DODGE!", big);
            }

            // 마지막 적중
            if (Time.time - combat.LastHitTime < 1.5f)
                GUI.Label(new Rect(w - 260, 20, 240, 30), "HIT " + combat.LastHitDamage + "  (" + combat.LastHitStepName + ")", label);

            if (health.IsDead)
            {
                big.normal.textColor = new Color(1f, 0.3f, 0.3f);
                GUI.Label(new Rect(0, h * 0.4f, w, 60), "DOWN - reviving...", big);
            }

            if (!controller.CursorLocked)
            {
                big.normal.textColor = Color.white;
                GUI.Label(new Rect(0, h * 0.45f, w, 60), "Click to resume", big);
            }

            // 조작 안내
            GUI.Label(new Rect(20, 16, 520, 120),
                "WASD move   Mouse look   LMB attack (3-hit combo)\n" +
                "Space jump   Shift dash   Esc release cursor", label);
        }
    }
}
