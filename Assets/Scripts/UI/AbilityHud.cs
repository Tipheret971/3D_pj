using UnityEngine;

namespace TowerClimb
{
    /// <summary>패링·일격의 상태 표시 (05_Combat 11장). 화면 아래 가운데에 키, 재사용 대기, 일격 모으기 게이지를 그린다.</summary>
    public class AbilityHud : MonoBehaviour
    {
        PlayerParry parry;
        PlayerStrike strike;
        PlayerTriggers triggers;
        GUIStyle label, small;

        void Awake()
        {
            parry = GetComponent<PlayerParry>();
            strike = GetComponent<PlayerStrike>();
        }

        PlayerPassives passives;
        PlayerController controller;

        // PlayerCombat.Awake가 붙일 수 있어 Start에서 찾는다
        void Start()
        {
            triggers = GetComponent<PlayerTriggers>();
            passives = GetComponent<PlayerPassives>();
            controller = GetComponent<PlayerController>();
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
            // 이중 도약(액티브): 공중에서 이미 썼으면 착지할 때까지 어둡게
            if (controller != null && passives != null && passives.HasDoubleJump)
                DrawIcon(new Rect(x - 140, y, 120, 44), "2단 점프 [Space]", 0f, false, !controller.DoubleJumpReady);

            // 조건 발동 능력 (05 11장): 액티브 아이콘 오른쪽의 작은 아이콘. 발동 중이면 남은 시간, 대기 중이면 대기 시간.
            if (small == null)
            {
                small = UiFont.Make(13, TextAnchor.MiddleCenter);
                small.normal.textColor = Color.white;
            }
            if (triggers != null)
            {
                float sx = x + 280f;
                if (triggers.FrenzyLevel > 0)
                {
                    DrawSmall(new Rect(sx, y + 6, 78, 32), "폭주", triggers.FrenzyActive, triggers.FrenzyRemaining, triggers.FrenzyRearmRemaining, new Color(0.85f, 0.25f, 0.15f, 0.85f));
                    sx += 86f;
                }
                if (triggers.SlowLevel > 0)
                {
                    DrawSmall(new Rect(sx, y + 6, 78, 32), "시간 감속", triggers.SlowActive, triggers.SlowRemaining, triggers.SlowRearmRemaining, new Color(0.35f, 0.4f, 0.9f, 0.85f));
                }

                // 발동 순간 화면 가운데 위에 짧은 문구 (효과음은 M6)
                float since = Time.time - triggers.LastTriggerTime;
                if (since < 0.8f)
                {
                    float a = Mathf.Clamp01(1f - (since - 0.5f) / 0.3f);
                    var big = UiFont.Make(30, TextAnchor.MiddleCenter, FontStyle.Bold);
                    big.normal.textColor = new Color(1f, 0.85f, 0.4f, a);
                    GUI.Label(new Rect(0, h * 0.5f - 170f, w, 50f), triggers.LastTriggerName, big);
                }

                // 발동 중 화면 테두리: 폭주는 붉게, 시간 감속은 푸르게
                if (triggers.FrenzyActive) DrawFrame(w, h, new Color(0.9f, 0.15f, 0.1f, 0.25f));
                if (triggers.SlowActive) Fill(new Rect(0, 0, w, h), new Color(0.3f, 0.35f, 0.8f, 0.12f));
            }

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

        void DrawSmall(Rect r, string name, bool active, float remaining, float rearm, Color activeColor)
        {
            Fill(r, active ? activeColor : new Color(0f, 0f, 0f, 0.55f));
            string text = active ? name + " " + remaining.ToString("0.0") : rearm > 0f ? name + "\n대기 " + rearm.ToString("0") + "초" : name;
            GUI.Label(r, text, small);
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
