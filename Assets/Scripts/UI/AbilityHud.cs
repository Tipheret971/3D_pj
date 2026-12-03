using UnityEngine;

namespace TowerClimb
{
    /// <summary>패링·일격의 상태 표시 (05_Combat 11장). 화면 아래 가운데에 키, 재사용 대기, 일격 모으기 게이지를 그린다.</summary>
    public class AbilityHud : MonoBehaviour
    {
        PlayerParry parry;
        PlayerStrike strike;
        GUIStyle label;

        void Awake()
        {
            parry = GetComponent<PlayerParry>();
            strike = GetComponent<PlayerStrike>();
        }

        void Fill(Rect r, Color c)
        {
            Color old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = old;
        }

        void OnGUI()
        {
            if (label == null)
            {
                label = UiFont.Make(16, TextAnchor.MiddleCenter);
                label.normal.textColor = Color.white;
            }

            float w = Screen.width, h = Screen.height;
            float x = w * 0.5f - 130f, y = h - 70f;

            if (parry != null && parry.Unlocked) DrawIcon(new Rect(x, y, 120, 44), "패링 [우클릭]", parry.CooldownRemaining, parry.IsActive, parry.IsLocked);
            if (strike != null && strike.Unlocked) DrawIcon(new Rect(x + 140, y, 120, 44), "일격 [Q]", strike.CooldownRemaining, strike.IsCharging, false);

            // 일격 모으기 게이지 (조준점 아래)
            if (strike != null && strike.IsCharging)
            {
                float p = strike.ChargeProgress;
                var bar = new Rect(w * 0.5f - 60f, h * 0.5f + 40f, 120f, 8f);
                Fill(bar, new Color(0, 0, 0, 0.6f));
                Fill(new Rect(bar.x, bar.y, bar.width * p, bar.height), p >= 1f ? new Color(1f, 0.85f, 0.2f) : new Color(1f, 1f, 1f, 0.85f));
            }

            // 패링 성공 문구 (추후 성공 모션·이펙트로 대체)
            if (parry != null && Time.time - parry.LastSuccessTime < 0.7f)
            {
                float a = Mathf.Clamp01(1f - (Time.time - parry.LastSuccessTime - 0.4f) / 0.3f);
                var big = UiFont.Make(40, TextAnchor.MiddleCenter, FontStyle.Bold);
                big.normal.textColor = new Color(0.5f, 0.9f, 1f, a);
                GUI.Label(new Rect(0, h * 0.5f - 110f, w, 60f), "패링!", big);
            }

            // 패링 자세 표시: 화면 테두리가 하늘색으로 빛난다
            if (parry != null && parry.IsActive) DrawFrame(w, h, new Color(0.4f, 0.85f, 1f, 0.5f));
            else if (Time.time - (parry != null ? parry.LastSuccessTime : -999f) < 0.15f) DrawFrame(w, h, new Color(1f, 1f, 1f, 0.5f));
        }

        void DrawFrame(float w, float h, Color c)
        {
            const float t = 10f;
            Fill(new Rect(0, 0, w, t), c);
            Fill(new Rect(0, h - t, w, t), c);
            Fill(new Rect(0, 0, t, h), c);
            Fill(new Rect(w - t, 0, t, h), c);
        }

        void DrawIcon(Rect r, string name, float cooldown, bool active, bool locked)
        {
            bool ready = cooldown <= 0f && !locked;
            Fill(r, active ? new Color(0.3f, 0.6f, 0.8f, 0.8f) : new Color(0f, 0f, 0f, 0.55f));
            if (!ready && !active) Fill(r, new Color(0.5f, 0.1f, 0.1f, 0.4f));
            string text = name + (cooldown > 0f ? "\n" + cooldown.ToString("0.0") + "초" : "");
            GUI.Label(r, text, label);
        }
    }
}
