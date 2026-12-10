using System;
using System.IO;
using UnityEngine;

namespace TowerClimb
{
    [Serializable]
    public class GameSettingsData
    {
        public float bgmVolume = 0.7f;
        public float sfxVolume = 1f;
        public float mouseSensitivity = 1f;
        public int language = 0; // 0: 한국어, 1: 영어
        public bool fullscreen = true;
        public string attackBinding = "<Mouse>/leftButton";
        public string jumpBinding = "<Keyboard>/space";
        public string dashBinding = "<Keyboard>/leftShift";
        public string parryBinding = "<Mouse>/rightButton";
        public string strikeBinding = "<Keyboard>/q";

        public void Fix()
        {
            bgmVolume = Mathf.Clamp01(bgmVolume);
            sfxVolume = Mathf.Clamp01(sfxVolume);
            mouseSensitivity = Mathf.Clamp(mouseSensitivity, 0.2f, 3f);
            language = language == 1 ? 1 : 0;
            if (string.IsNullOrEmpty(attackBinding)) attackBinding = "<Mouse>/leftButton";
            if (string.IsNullOrEmpty(jumpBinding)) jumpBinding = "<Keyboard>/space";
            if (string.IsNullOrEmpty(dashBinding)) dashBinding = "<Keyboard>/leftShift";
            if (string.IsNullOrEmpty(parryBinding)) parryBinding = "<Mouse>/rightButton";
            if (string.IsNullOrEmpty(strikeBinding)) strikeBinding = "<Keyboard>/q";
        }
    }

    /// <summary>볼륨·마우스 감도·키 바인딩 설정 저장(persistentDataPath/settings.json) 및 런타임 반영.</summary>
    public static class GameSettings
    {
        static GameSettingsData data;

        public static string FilePath => Path.Combine(Application.persistentDataPath, "settings.json");

        public static GameSettingsData Data
        {
            get
            {
                if (data == null) Load();
                return data;
            }
        }

        public static void Load()
        {
            data = null;
            try
            {
                if (File.Exists(FilePath))
                    data = JsonUtility.FromJson<GameSettingsData>(File.ReadAllText(FilePath));
            }
            catch (Exception e)
            {
                Debug.LogWarning("[GameSettings] 설정 로드 실패, 기본값 사용: " + e.Message);
            }
            if (data == null) data = new GameSettingsData();
            data.Fix();
        }

        public static void Save()
        {
            Data.Fix();
            try { File.WriteAllText(FilePath, JsonUtility.ToJson(Data, true)); }
            catch (Exception e) { Debug.LogError("[GameSettings] 설정 저장 실패: " + e.Message); }
        }

        public static void ApplyAudioOnly()
        {
            var d = Data;
            AudioManager.SetBgmMasterVolume(d.bgmVolume);
            AudioManager.SetSfxMasterVolume(d.sfxVolume);
        }

        public static void ApplyDisplay()
        {
            if (Data.fullscreen)
            {
                Resolution r = Screen.currentResolution;
                Screen.SetResolution(r.width, r.height, FullScreenMode.FullScreenWindow);
            }
            else
            {
                Screen.SetResolution(1280, 720, FullScreenMode.Windowed);
            }
        }

        public static void Apply()
        {
            ApplyAudioOnly();
            ApplyDisplay();
            var inputs = UnityEngine.Object.FindObjectsByType<GameInput>(FindObjectsSortMode.None);
            foreach (var inp in inputs) inp.RefreshBindings();
        }

        public static void ResetDefaults()
        {
            data = new GameSettingsData();
            Save();
            Apply();
        }

        public static string DisplayName(string bindingPath)
        {
            if (string.IsNullOrEmpty(bindingPath)) return "-";
            switch (bindingPath)
            {
                case "<Mouse>/leftButton": return Loc.T("좌클릭", "LMB");
                case "<Mouse>/rightButton": return Loc.T("우클릭", "RMB");
                case "<Mouse>/middleButton": return Loc.T("휠클릭", "MMB");
                case "<Keyboard>/leftShift":
                case "<Keyboard>/rightShift": return "Shift";
                case "<Keyboard>/leftCtrl":
                case "<Keyboard>/rightCtrl": return "Ctrl";
                case "<Keyboard>/leftAlt":
                case "<Keyboard>/rightAlt": return "Alt";
                case "<Keyboard>/space": return "Space";
                case "<Keyboard>/tab": return "Tab";
                case "<Keyboard>/enter": return "Enter";
            }
            int slash = bindingPath.LastIndexOf('/');
            string raw = slash >= 0 ? bindingPath.Substring(slash + 1) : bindingPath;
            return raw.Length == 1 ? raw.ToUpperInvariant() : char.ToUpperInvariant(raw[0]) + raw.Substring(1);
        }
    }
}
