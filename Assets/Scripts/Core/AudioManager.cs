using System.Collections.Generic;
using UnityEngine;

namespace TowerClimb
{
    /// <summary>타격음·패링음 구분을 위한 적 재질 분류.</summary>
    public enum HitMaterial
    {
        Flesh,  // 시체·육체 (돌격병, 자폭체, 광전사, 소환사, 대마법사)
        Bone,   // 뼈 (투척병, 지휘관, 드래곤)
        Metal,  // 금속·갑옷·방패 (방패병, 쌍검 기사, 옥상 장검 기사)
        Stone,  // 바위·광물 (골렘, 라이프코어)
        Ether   // 영체·마력 (마법사, 고스트)
    }

    /// <summary>
    /// VARCO Sound로 제작한 전투·패링·보스 고유 패턴 효과음을 Resources/Audio/Sfx/에서 로드해 재생한다(M8-1).
    /// 최초 재생 시 DontDestroyOnLoad 싱글톤이 자동 생성된다.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        const int PoolSize = 16;
        const float DedupInterval = 0.03f;

        static AudioManager instance;
        readonly AudioSource[] pool = new AudioSource[PoolSize];
        readonly Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>();
        readonly Dictionary<string, float> lastPlayed = new Dictionary<string, float>();
        int nextSource;

        AudioSource bgmA, bgmB, ambSource;
        bool bgmAIsActive = true;
        string currentBgmKey = "";
        string currentAmbKey = "";
        float bgmTargetVol = 0.42f;
        float bgmFadeSpeed = 1f;
        float bgmFadeT = 1f;

        // 임시 음소거(사용자 요청) — BGM 재청취 시 설정/1f로 복구
        public static float BgmMasterVolume = 0f;
        public static float SfxMasterVolume = 1f;
        public static float AmbienceMasterVolume = 1f;
        float ambBaseVol = 0.36f;

        public static void SetBgmMasterVolume(float volume)
        {
            BgmMasterVolume = Mathf.Clamp01(volume);
            if (instance == null) return;
            AudioSource active = instance.bgmAIsActive ? instance.bgmA : instance.bgmB;
            if (active != null && instance.bgmFadeT >= 1f)
                active.volume = instance.bgmTargetVol * BgmMasterVolume;
        }

        public static void SetSfxMasterVolume(float volume)
        {
            volume = Mathf.Clamp01(volume);
            SfxMasterVolume = volume;
            AmbienceMasterVolume = volume;
            if (instance != null && instance.ambSource != null && instance.ambSource.isPlaying)
                instance.ambSource.volume = instance.ambBaseVol * AmbienceMasterVolume;
        }

        static AudioManager Ensure()
        {
            if (instance != null) return instance;
            var go = new GameObject("AudioManager");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<AudioManager>();
            for (int i = 0; i < PoolSize; i++)
            {
                var src = go.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.spatialBlend = 0f;
                instance.pool[i] = src;
            }
            instance.bgmA = MakeLoopSource(go);
            instance.bgmB = MakeLoopSource(go);
            instance.ambSource = MakeLoopSource(go);
            GameSettings.ApplyAudioOnly();
            return instance;
        }

        static AudioSource MakeLoopSource(GameObject go)
        {
            var src = go.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = true;
            src.spatialBlend = 0f;
            src.volume = 0f;
            return src;
        }

        void Update()
        {
            if (bgmFadeT >= 1f) return;
            bgmFadeT = Mathf.Min(1f, bgmFadeT + Time.unscaledDeltaTime * bgmFadeSpeed);
            AudioSource active = bgmAIsActive ? bgmA : bgmB;
            AudioSource prev = bgmAIsActive ? bgmB : bgmA;
            active.volume = Mathf.Lerp(0f, bgmTargetVol * BgmMasterVolume, bgmFadeT);
            prev.volume = Mathf.Lerp(prev.volume, 0f, bgmFadeT);
            if (bgmFadeT >= 1f && prev.isPlaying) prev.Stop();
        }

        AudioClip LoadClip(string key)
        {
            if (cache.TryGetValue(key, out AudioClip c)) return c;
            c = Resources.Load<AudioClip>("Audio/Sfx/" + key);
            cache[key] = c;
            return c;
        }

        public static void Play(string key, float volume = 1f, float pitchJitter = 0.06f)
        {
            if (string.IsNullOrEmpty(key)) return;
            AudioManager m = Ensure();
            float now = Time.unscaledTime;
            if (m.lastPlayed.TryGetValue(key, out float prev) && now - prev < DedupInterval) return;

            AudioClip clip = m.LoadClip(key);
            if (clip == null) return;

            m.lastPlayed[key] = now;
            AudioSource src = m.pool[m.nextSource];
            m.nextSource = (m.nextSource + 1) % PoolSize;
            src.pitch = 1f + Random.Range(-pitchJitter, pitchJitter);
            src.PlayOneShot(clip, Mathf.Clamp01(volume) * SfxMasterVolume);
        }

        static string Suffix(HitMaterial mat)
        {
            switch (mat)
            {
                case HitMaterial.Bone: return "bone";
                case HitMaterial.Metal: return "metal";
                case HitMaterial.Stone: return "stone";
                case HitMaterial.Ether: return "ether";
                default: return "flesh";
            }
        }

        public static void PlayHit(HitMaterial mat, bool heavy = false)
            => Play("sfx_hit_" + Suffix(mat), heavy ? 0.70f : 0.56f, 0.07f);

        public static void PlayParry(HitMaterial mat)
            => Play("sfx_parry_" + Suffix(mat), 0.95f, 0.05f);

        public static void PlayParryFail() => Play("sfx_parry_fail", 0.7f, 0.04f);
        public static void PlaySwing(bool heavy) => Play(heavy ? "sfx_sword_swing_3" : "sfx_sword_swing_1", heavy ? 0.55f : 0.44f, 0.07f);
        public static void PlayStrikeCharge() => Play("sfx_strike_charge", 0.75f, 0.03f);
        public static void PlayStrikeRelease() => Play("sfx_strike_release", 0.95f, 0.04f);
        public static void PlayDash() => Play("sfx_dash", 0.65f, 0.06f);
        public static void PlayJustDodge() => Play("sfx_just_dodge", 0.9f, 0.03f);
        public static void PlaySwordWave() => Play("sfx_sword_wave", 0.78f, 0.06f);
        public static void PlayPlayerHit() => Play("sfx_player_hit", 0.85f, 0.05f);
        public static void PlayEnemyDeath(bool boss) => Play("sfx_enemy_death", boss ? 1.0f : 0.7f, 0.05f);
        public static void PlayExplosion(float scale = 1f) => Play("sfx_explosion", Mathf.Clamp(0.65f * scale, 0.45f, 1.0f), 0.06f);
        public static void PlayBossGroggy() => Play("sfx_boss_groggy", 0.95f, 0.02f);
        public static void PlayBossPhase() => Play("sfx_boss_phase", 0.95f, 0.02f);

        // UI 효과음 (M8-3: 어둡고 절제된 톤)
        public static void PlayUiClick() => Play("sfx_ui_click", 0.42f, 0.03f);
        public static void PlayUiUpgrade() => Play("sfx_ui_upgrade", 0.55f, 0.02f);
        public static void PlayUiReset() => Play("sfx_ui_reset", 0.48f, 0.02f);
        public static void PlayUiStart() => Play("sfx_ui_start", 0.62f, 0.01f);
        public static void PlayUiResult(bool cleared) => Play(cleared ? "sfx_ui_result_clear" : "sfx_ui_result_fail", 0.58f, 0.01f);

        /// <summary>BGM을 크로스페이드로 전환한다(Resources/Audio/Bgm/{key}). 같은 곡이 재생 중이면 볼륨만 맞춘다.</summary>
        public static void PlayBgm(string key, float volume = 0.42f, float fadeSeconds = 1.0f)
        {
            if (string.IsNullOrEmpty(key)) return;
            AudioManager m = Ensure();
            volume = Mathf.Clamp01(volume);
            if (m.currentBgmKey == key)
            {
                m.bgmTargetVol = volume;
                if (m.bgmFadeT >= 1f) (m.bgmAIsActive ? m.bgmA : m.bgmB).volume = volume * BgmMasterVolume;
                return;
            }

            AudioClip clip = m.LoadPath("Audio/Bgm/" + key);
            if (clip == null) return;

            m.currentBgmKey = key;
            m.bgmAIsActive = !m.bgmAIsActive;
            AudioSource next = m.bgmAIsActive ? m.bgmA : m.bgmB;
            next.clip = clip;
            next.volume = 0f;
            next.Play();

            m.bgmTargetVol = volume;
            m.bgmFadeSpeed = 1f / Mathf.Max(0.05f, fadeSeconds);
            m.bgmFadeT = 0f;
        }

        public static void StopBgm(float fadeSeconds = 0.8f)
        {
            if (instance == null) return;
            instance.currentBgmKey = "";
            instance.bgmAIsActive = !instance.bgmAIsActive;
            AudioSource next = instance.bgmAIsActive ? instance.bgmA : instance.bgmB;
            next.Stop();
            instance.bgmTargetVol = 0f;
            instance.bgmFadeSpeed = 1f / Mathf.Max(0.05f, fadeSeconds);
            instance.bgmFadeT = 0f;
        }

        /// <summary>환경음 루프 재생(Resources/Audio/Ambience/{key}). 같은 키가 재생 중이면 유지.</summary>
        public static void PlayAmbience(string key, float volume = 0.36f)
        {
            if (string.IsNullOrEmpty(key)) return;
            AudioManager m = Ensure();
            volume = Mathf.Clamp01(volume);
            m.ambBaseVol = volume;
            if (m.currentAmbKey == key && m.ambSource.isPlaying) { m.ambSource.volume = volume * AmbienceMasterVolume; return; }

            AudioClip clip = m.LoadPath("Audio/Ambience/" + key);
            if (clip == null) return;

            m.currentAmbKey = key;
            m.ambSource.clip = clip;
            m.ambSource.volume = volume * AmbienceMasterVolume;
            m.ambSource.Play();
        }

        public static void StopAmbience()
        {
            if (instance == null) return;
            instance.currentAmbKey = "";
            if (instance.ambSource != null && instance.ambSource.isPlaying) instance.ambSource.Stop();
        }

        AudioClip LoadPath(string resourcePath)
        {
            if (cache.TryGetValue(resourcePath, out AudioClip c)) return c;
            c = Resources.Load<AudioClip>(resourcePath);
            cache[resourcePath] = c;
            return c;
        }
    }
}
