using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TowerClimb
{
    /// <summary>
    /// 씬 전환 시 부드러운 검은 화면 페이드 아웃/인을 담당하는 공용 싱글톤.
    /// 최초 실행 시 초기 페이드 인과 모든 씬 이동의 비동기 로딩을 처리한다.
    /// </summary>
    public class ScreenFader : MonoBehaviour
    {
        static ScreenFader instance;

        /// <summary>페이드 아웃 후 새 씬을 불러오는 중인지 여부(중복 입력 방지용).</summary>
        public static bool IsTransitioning => instance != null && instance.busy;

        bool busy;
        float alpha;
        Coroutine activeRoutine;

        static ScreenFader Ensure()
        {
            if (instance != null) return instance;
            var go = new GameObject("ScreenFader");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<ScreenFader>();
            return instance;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void OnFirstSceneLoaded()
        {
            ScreenFader fader = Ensure();
            fader.alpha = 1f;
            fader.StartFadeRoutine(fader.FadeInRoutine(0.4f));
        }

        /// <summary>페이드 아웃 → 씬 비동기 로드 → 페이드 인 순서로 씬을 전환한다.</summary>
        public static void LoadScene(string sceneName, float fadeOut = 0.28f, float fadeIn = 0.35f, Action beforeLoad = null)
        {
            ScreenFader fader = Ensure();
            if (fader.busy) return;
            fader.StartFadeRoutine(fader.TransitionRoutine(sceneName, fadeOut, fadeIn, beforeLoad));
        }

        void StartFadeRoutine(IEnumerator routine)
        {
            if (activeRoutine != null) StopCoroutine(activeRoutine);
            activeRoutine = StartCoroutine(routine);
        }

        IEnumerator TransitionRoutine(string sceneName, float fadeOut, float fadeIn, Action beforeLoad)
        {
            busy = true;

            yield return FadeAlphaRoutine(alpha, 1f, fadeOut);
            alpha = 1f;
            // 완전한 검은 화면을 1프레임 먼저 그려 씬 로딩 스터터를 가린다.
            yield return null;

            beforeLoad?.Invoke();
            Time.timeScale = 1f;

            AsyncOperation op = SceneManager.LoadSceneAsync(sceneName);
            while (op != null && !op.isDone)
                yield return null;

            // 새 씬의 Start()와 첫 배치가 끝날 때까지 1프레임 대기한다.
            yield return null;
            busy = false;

            yield return FadeAlphaRoutine(1f, 0f, fadeIn);
            alpha = 0f;
            activeRoutine = null;
        }

        IEnumerator FadeInRoutine(float duration)
        {
            yield return FadeAlphaRoutine(alpha, 0f, duration);
            alpha = 0f;
            activeRoutine = null;
        }

        IEnumerator FadeAlphaRoutine(float from, float to, float duration)
        {
            if (duration <= 0.001f)
            {
                alpha = to;
                yield break;
            }

            float elapsed = 0f;
            while (elapsed < duration)
            {
                float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                elapsed += dt;
                float t = Mathf.Clamp01(elapsed / duration);
                alpha = Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t));
                yield return null;
            }
            alpha = to;
        }

        void OnGUI()
        {
            if (alpha <= 0.001f) return;

            GUI.depth = -100;
            Color prev = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, alpha);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = prev;
        }
    }
}
