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
            return instance;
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
            src.PlayOneShot(clip, Mathf.Clamp01(volume));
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
    }
}
