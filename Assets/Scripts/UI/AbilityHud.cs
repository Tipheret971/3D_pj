using UnityEngine;

namespace TowerClimb
{
    /// <summary>
    /// 능력 슬롯 HUD(M9-2): 화면 아래 가운데에 2단 점프·대시·패링·일격 슬롯, 오른쪽에 폭주·시간 감속 작은 슬롯,
    /// 발동 문구, 일격 모으기 게이지, 상태 비네트(폭주·감속·패링).
    /// 쿨다운 최대값은 알 수 없는 슬롯이 있어 "관측 최대값"으로 비율을 계산한다.
    /// </summary>
    public class AbilityHud : MonoBehaviour
    {
        class Slot { public float max; }

        PlayerParry parry;
        PlayerStrike strike;
        PlayerTriggers triggers;
        PlayerPassives passives;
        PlayerController controller;
        PlayerStats stats;

        readonly Slot sParry = new Slot(), sStrike = new Slot(), sFrenzy = new Slot(), sSlow = new Slot();

        void Awake()
        {
            parry = GetComponent<PlayerParry>();
            strike = GetComponent<PlayerStrike>();
            stats = GetComponent<PlayerStats>();
        }

        // PlayerCombat.Awake가 붙일 수 있어 Start에서 찾는다
        void Start()
        {
            triggers = GetComponent<PlayerTriggers>();
            passives = GetComponent<PlayerPassives>();
            controller = GetComponent<PlayerController>();
        }

        static float Ratio(Slot s, float cd)
        {
            if (cd <= 0f) { s.max = 0f; return 0f; }
            if (cd > s.max) s.max = cd;
            return s.max > 0f ? Mathf.Clamp01(cd / s.max) : 0f;
        }

        void OnGUI()
        {
            if (CutscenePlayer.IsPlaying || EndingScreen.IsOpen) return;

            GUI.depth = 0;
            Matrix4x4 prev = HudSkin.Begin();
            float vw = HudSkin.VW, vh = HudSkin.VH;

            DrawSlots(vw, vh);
            DrawEffects(vw, vh);

            GUI.matrix = prev;
        }

        void DrawSlots(float vw, float vh)
        {
            const float size = 84f, gap = 16f, small = 60f;
            bool hasJump = controller != null && passives != null && passives.HasDoubleJump;
            bool hasParry = parry != null && parry.Unlocked;
            bool hasStrike = strike != null && strike.Unlocked;
            bool hasFrenzy = triggers != null && triggers.FrenzyLevel > 0;
            bool hasSlow = triggers != null && triggers.SlowLevel > 0;

            int bigCount = 1 + (hasJump ? 1 : 0) + (hasParry ? 1 : 0) + (hasStrike ? 1 : 0);
            int smallCount = (hasFrenzy ? 1 : 0) + (hasSlow ? 1 : 0);
            float total = bigCount * size + (bigCount - 1) * gap;
            if (smallCount > 0) total += 24f + smallCount * small + (smallCount - 1) * 10f;

            float x = vw * 0.5f - total * 0.5f;
            float y = vh - 150f;

            var gs = GameSettings.Data;
            if (hasJump)
            {
                DrawSlot(new Rect(x, y, size, size), HudSkin.Skill("skill_double_jump"), GameSettings.DisplayName(gs.jumpBinding), 0f, 0f, false, !controller.DoubleJumpReady);
                x += size + gap;
            }
            if (controller != null)
            {
                float cdMax = stats != null && stats.config != null ? stats.config.dashCooldown : 1f;
                DrawSlot(new Rect(x, y, size, size), HudSkin.Skill("skill_dash"), GameSettings.DisplayName(gs.dashBinding), controller.DashCooldownRemaining, cdMax, false, false);
            }
            x += size + gap;
            if (hasParry)
            {
                float cd = parry.CooldownRemaining;
                float ratio = Ratio(sParry, cd);
                DrawSlot(new Rect(x, y, size, size), HudSkin.Skill("skill_parry"), GameSettings.DisplayName(gs.parryBinding), cd, ratio > 0f ? cd / ratio : 0f, parry.IsActive, parry.IsLocked);
                x += size + gap;
            }
            if (hasStrike)
            {
                float cd = strike.CooldownRemaining;
                float ratio = Ratio(sStrike, cd);
                DrawSlot(new Rect(x, y, size, size), HudSkin.Skill("skill_strike"), GameSettings.DisplayName(gs.strikeBinding), cd, ratio > 0f ? cd / ratio : 0f, strike.IsCharging, false);
                x += size + gap;
            }

            if (smallCount > 0)
            {
                x += 24f - gap;
                float sy = y + (size - small) * 0.5f;
                if (hasFrenzy)
                {
                    DrawSmall(new Rect(x, sy, small, small), HudSkin.Skill("skill_frenzy"), Loc.T("폭주", "Frenzy"), sFrenzy, triggers.FrenzyActive, triggers.FrenzyRemaining, triggers.FrenzyRearmRemaining);
                    x += small + 10f;
                }
                if (hasSlow)
                    DrawSmall(new Rect(x, sy, small, small), HudSkin.Skill("skill_timeslow"), Loc.T("시간 감속", "Time Slow"), sSlow, triggers.SlowActive, triggers.SlowRemaining, triggers.SlowRearmRemaining);
            }
        }

        void DrawSlot(Rect r, Texture2D icon, string key, float cd, float cdMax, bool active, bool locked)
        {
            HudSkin.Box(r, active ? HudSkin.SlotActiveStyle : HudSkin.SlotStyle);
            Rect ir = new Rect(r.x + 10, r.y + 10, r.width - 20, r.height - 20);
            HudSkin.Icon(ir, icon, locked ? new Color(0.4f, 0.4f, 0.45f, 1f) : Color.white);

            if (cd > 0f)
            {
                float ratio = cdMax > 0f ? Mathf.Clamp01(cd / cdMax) : 1f;
                HudSkin.Fill(new Rect(ir.x, ir.y, ir.width, ir.height * ratio), new Color(0f, 0f, 0f, 0.65f));
                HudSkin.Text(r, cd.ToString("0.0"), 22, TextAnchor.MiddleCenter, HudSkin.Cream, FontStyle.Bold);
            }

            float kw = Mathf.Max(40f, HudSkin.TextWidth(key, 14) + 18f);
            Rect kr = new Rect(r.x + (r.width - kw) * 0.5f, r.yMax + 6f, kw, 26f);
            HudSkin.Box(kr, HudSkin.KeycapStyle);
            HudSkin.Text(kr, key, 14, TextAnchor.MiddleCenter, HudSkin.Cream);
        }

        void DrawSmall(Rect r, Texture2D icon, string name, Slot s, bool active, float remaining, float rearm)
        {
            HudSkin.Box(r, active ? HudSkin.SlotActiveStyle : HudSkin.SlotStyle);
            Rect ir = new Rect(r.x + 8, r.y + 8, r.width - 16, r.height - 16);
            bool waiting = !active && rearm > 0f;
            HudSkin.Icon(ir, icon, waiting ? new Color(0.5f, 0.5f, 0.55f, 1f) : Color.white);

            if (active)
            {
                HudSkin.Text(r, remaining.ToString("0.0"), 18, TextAnchor.MiddleCenter, HudSkin.Gold, FontStyle.Bold);
                s.max = 0f;
            }
            else if (rearm > 0f)
            {
                float ratio = Ratio(s, rearm);
                HudSkin.Fill(new Rect(ir.x, ir.y, ir.width, ir.height * ratio), new Color(0f, 0f, 0f, 0.65f));
                HudSkin.Text(r, rearm.ToString("0"), 18, TextAnchor.MiddleCenter, HudSkin.Cream, FontStyle.Bold);
            }
            else s.max = 0f;

            HudSkin.Text(new Rect(r.x - 20, r.yMax + 4, r.width + 40, 22), name, 13, TextAnchor.MiddleCenter, HudSkin.Muted);
        }

        void DrawEffects(float vw, float vh)
        {
            if (triggers != null)
            {
                if (triggers.FrenzyActive) HudSkin.Vignette(new Color(0.9f, 0.12f, 0.08f, 0.45f));
                if (triggers.SlowActive) HudSkin.Vignette(new Color(0.3f, 0.4f, 1f, 0.35f));
            }

            // 일격 모으기 게이지 (조준점 아래)
            if (strike != null && strike.IsCharging)
            {
                float p = strike.ChargeProgress;
                HudSkin.Bar(new Rect(vw * 0.5f - 80f, vh * 0.5f + 44f, 160f, 12f), p, p >= 1f ? HudSkin.Gold : HudSkin.Cream);
            }

            // 패링 자세: 하늘색 비네트, 성공 직후 흰색
            if (parry != null && parry.IsActive) HudSkin.Vignette(new Color(0.4f, 0.85f, 1f, 0.55f));
            else if (parry != null && Time.time - parry.LastSuccessTime < 0.15f) HudSkin.Vignette(new Color(1f, 1f, 1f, 0.5f));
        }
    }
}
