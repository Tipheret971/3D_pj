using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Video;

namespace TowerClimb
{
    /// <summary>
    /// 스토리 컷신 전체화면 재생기(M10-1).
    /// StreamingAssets/Cutscenes/{fileNames} mp4들을 순차 연속 재생하고,
    /// 파일이 없으면 다크판타지 스토리 카드(자막 순차 표시)로 대체 재생한다.
    /// </summary>
    public class CutscenePlayer : MonoBehaviour
    {
        static CutscenePlayer instance;

        public static bool IsPlaying => instance != null && instance.playing;

        bool playing;
        bool videoMode;
        bool videoReady;
        CutsceneDef current;
        Action onComplete;
        float elapsed;
        float accumulatedTime;
        int cardIndex;

        readonly List<string> playlist = new List<string>();
        int clipIndex;

        VideoPlayer vp;
        RenderTexture rt;

        static CutscenePlayer Ensure()
        {
            if (instance != null) return instance;
            var go = new GameObject("CutscenePlayer");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<CutscenePlayer>();
            return instance;
        }

        public static void PlayIfUnseen(string id, Action onDone)
        {
            if (SaveManager.HasSeenCutscene(id))
            {
                onDone?.Invoke();
                return;
            }
            CutsceneDef def = CutsceneCatalog.Get(id);
            if (def == null)
            {
                onDone?.Invoke();
                return;
            }
            Ensure().StartCutscene(def, onDone);
        }

        void StartCutscene(CutsceneDef def, Action onDone)
        {
            CleanupVideo();
            current = def;
            onComplete = onDone;
            playing = true;
            elapsed = 0f;
            accumulatedTime = 0f;
            cardIndex = 0;
            videoReady = false;
            playlist.Clear();
            clipIndex = 0;

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            if (def.fileNames != null)
            {
                foreach (string fn in def.fileNames)
                {
                    if (string.IsNullOrEmpty(fn)) continue;
                    string path = Path.Combine(Application.streamingAssetsPath, "Cutscenes", fn);
                    if (File.Exists(path)) playlist.Add(path);
                }
            }

            videoMode = playlist.Count > 0;
            if (videoMode)
            {
                rt = new RenderTexture(1920, 1080, 0);
                vp = gameObject.AddComponent<VideoPlayer>();
                vp.playOnAwake = false;
                vp.source = VideoSource.Url;
                vp.renderMode = VideoRenderMode.RenderTexture;
                vp.targetTexture = rt;
                vp.audioOutputMode = VideoAudioOutputMode.Direct;
                vp.isLooping = false;
                vp.prepareCompleted += _ => { videoReady = true; vp.Play(); };
                vp.loopPointReached += _ => OnClipFinished();
                vp.errorReceived += (_, msg) =>
                {
                    Debug.LogWarning("[CutscenePlayer] 영상 재생 오류, 자막 카드 모드로 전환: " + msg);
                    CleanupVideo();
                    videoMode = false;
                };
                PlayClip(0);
            }
        }

        void PlayClip(int index)
        {
            videoReady = false;
            clipIndex = index;
            vp.url = "file:///" + playlist[index].Replace('\\', '/');
            vp.Prepare();
        }

        void OnClipFinished()
        {
            if (!playing) return;
            if (vp != null && vp.length > 0) accumulatedTime += (float)vp.length;
            int next = clipIndex + 1;
            if (next < playlist.Count)
                PlayClip(next);
            else
                FinishCutscene();
        }

        void Update()
        {
            if (!playing) return;

            Keyboard kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame)
            {
                AudioManager.PlayUiClick();
                FinishCutscene();
                return;
            }

            if (videoMode)
            {
                elapsed = accumulatedTime + (videoReady && vp != null ? (float)vp.time : 0f);
            }
            else
            {
                elapsed += Time.unscaledDeltaTime;
                if (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame))
                    AdvanceCard();
            }
        }

        void AdvanceCard()
        {
            if (current == null || current.subtitles == null) { FinishCutscene(); return; }
            cardIndex++;
            if (cardIndex >= current.subtitles.Length) FinishCutscene();
        }

        void FinishCutscene()
        {
            if (!playing) return;
            playing = false;
            string id = current != null ? current.id : "";
            CleanupVideo();
            playlist.Clear();
            if (!string.IsNullOrEmpty(id)) SaveManager.MarkCutsceneSeen(id);
            Action cb = onComplete;
            onComplete = null;
            current = null;
            cb?.Invoke();
        }

        void CleanupVideo()
        {
            if (vp != null) { Destroy(vp); vp = null; }
            if (rt != null) { rt.Release(); Destroy(rt); rt = null; }
            videoReady = false;
        }

        void OnGUI()
        {
            if (!playing || current == null) return;

            GUI.depth = -50;
            Matrix4x4 prev = HudSkin.Begin();
            float vw = HudSkin.VW, vh = HudSkin.VH;

            HudSkin.Fill(new Rect(0, 0, vw, vh), Color.black);

            if (videoMode)
            {
                if (videoReady && rt != null)
                    GUI.DrawTexture(new Rect(0, 0, vw, vh), rt, ScaleMode.ScaleToFit);
                else
                    HudSkin.Text(new Rect(0, vh * 0.45f, vw, 50f), current.Title, 28, TextAnchor.MiddleCenter, HudSkin.Gold, FontStyle.Bold);

                DrawActiveSubtitle(vw, vh);
            }
            else
            {
                DrawStoryCardFallback(vw, vh);
            }

            // 우측 하단 건너뛰기 버튼
            if (GUI.Button(new Rect(vw - 240f, vh - 86f, 200f, 52f), Loc.T("건너뛰기 (ESC)", "Skip (ESC)"), HudSkin.ButtonSecondary))
            {
                AudioManager.PlayUiClick();
                FinishCutscene();
            }

            GUI.matrix = prev;
        }

        void DrawActiveSubtitle(float vw, float vh)
        {
            if (current.subtitles == null) return;
            for (int i = 0; i < current.subtitles.Length; i++)
            {
                var line = current.subtitles[i];
                if (elapsed >= line.start && elapsed <= line.end)
                {
                    DrawSubtitleBar(vw, vh, line);
                    break;
                }
            }
        }

        void DrawSubtitleBar(float vw, float vh, SubtitleLine line)
        {
            HudSkin.Fill(new Rect(vw * 0.14f, vh - 172f, vw * 0.72f, 94f), new Color(0f, 0f, 0f, 0.72f));
            string full = string.IsNullOrEmpty(line.Speaker) ? line.Text : "[" + line.Speaker + "]  " + line.Text;
            HudSkin.TextWrapped(new Rect(vw * 0.16f, vh - 166f, vw * 0.68f, 82f), full, 24, TextAnchor.MiddleCenter, HudSkin.Cream);
        }

        void DrawStoryCardFallback(float vw, float vh)
        {
            Texture2D bg = HudSkin.Tex("UI/prepare_bg");
            if (bg != null)
            {
                Color old = GUI.color;
                GUI.color = new Color(0.35f, 0.35f, 0.42f, 1f);
                GUI.DrawTexture(new Rect(0, 0, vw, vh), bg, ScaleMode.ScaleAndCrop);
                GUI.color = old;
            }
            HudSkin.Fill(new Rect(0, 0, vw, vh), new Color(0f, 0f, 0f, 0.6f));

            Rect box = new Rect(vw * 0.5f - 520f, vh * 0.5f - 170f, 1040f, 340f);
            HudSkin.Box(box, HudSkin.PanelStyle);

            HudSkin.Text(new Rect(box.x + 40f, box.y + 34f, box.width - 80f, 40f), current.Title, 28, TextAnchor.MiddleCenter, HudSkin.Gold, FontStyle.Bold);
            Texture2D div = HudSkin.Tex("UI/divider_ornament");
            if (div != null) GUI.DrawTexture(new Rect(box.x + 180f, box.y + 84f, box.width - 360f, 12f), div, ScaleMode.StretchToFill);

            if (current.subtitles != null && cardIndex < current.subtitles.Length)
            {
                var line = current.subtitles[cardIndex];
                if (!string.IsNullOrEmpty(line.Speaker))
                    HudSkin.Text(new Rect(box.x + 60f, box.y + 114f, box.width - 120f, 34f), line.Speaker, 22, TextAnchor.MiddleCenter, HudSkin.Gold, FontStyle.Bold);
                HudSkin.TextWrapped(new Rect(box.x + 60f, box.y + 150f, box.width - 120f, 96f), line.Text, 24, TextAnchor.MiddleCenter, HudSkin.Cream);
            }

            if (GUI.Button(new Rect(box.x + box.width * 0.5f - 120f, box.yMax - 76f, 240f, 48f), Loc.T("다음  (Space)", "Next  (Space)"), HudSkin.ButtonPrimary))
            {
                AudioManager.PlayUiClick();
                AdvanceCard();
            }
        }
    }
}
