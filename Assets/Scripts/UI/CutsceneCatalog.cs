using System.Collections.Generic;

namespace TowerClimb
{
    public struct SubtitleLine
    {
        public float start;
        public float end;
        public string speaker;
        public string text;

        public SubtitleLine(float start, float end, string speaker, string text)
        {
            this.start = start;
            this.end = end;
            this.speaker = speaker;
            this.text = text;
        }
    }

    public sealed class CutsceneDef
    {
        public string id;
        public string[] fileNames;
        public string title;
        public SubtitleLine[] subtitles;
    }

    /// <summary>
    /// 스토리 컷신 8종 카탈로그(M10-1).
    /// 영상 파일은 Assets/StreamingAssets/Cutscenes/{fileNames} 에 순서대로 배치한다.
    /// </summary>
    public static class CutsceneCatalog
    {
        static readonly Dictionary<string, CutsceneDef> defs = new Dictionary<string, CutsceneDef>
        {
            ["opening"] = new CutsceneDef
            {
                id = "opening",
                fileNames = new[] { "01_opening.mp4", "01_opening_2.mp4" },
                title = "서막 — 흑마법의 탑",
                subtitles = new[]
                {
                    new SubtitleLine(0.3f, 4.8f, "", "어느 날, 평원 한가운데 거대한 흑마법의 탑이 솟아올랐다."),
                    new SubtitleLine(5.0f, 9.8f, "", "그 뒤로 탑 주변에 정체 모를 언데드들이 들끓기 시작했고…"),
                    new SubtitleLine(10.0f, 14.8f, "", "재앙의 근원을 끊기 위해, 한 모험가가 탑의 문을 열었다."),
                }
            },
            ["floor10_clear"] = new CutsceneDef
            {
                id = "floor10_clear",
                fileNames = new[] { "02_floor10_clear.mp4" },
                title = "10층 — 쌍검 기사의 경고",
                subtitles = new[]
                {
                    new SubtitleLine(0.2f, 2.5f, "쌍검 기사", "크윽… 제정신이… 돌아왔군."),
                    new SubtitleLine(2.6f, 5.4f, "쌍검 기사", "이 탑을 세운 마녀를… 반드시 죽여야 한다…!"),
                    new SubtitleLine(5.5f, 7.7f, "쌍검 기사", "크아아악—!!"),
                }
            },
            ["floor25_clear"] = new CutsceneDef
            {
                id = "floor25_clear",
                fileNames = new[] { "03_floor25_clear.mp4" },
                title = "25층 — 마녀의 조소",
                subtitles = new[]
                {
                    new SubtitleLine(0.3f, 3.8f, "마녀", "후후… 제법이네. 여기까지 올라오다니."),
                    new SubtitleLine(3.9f, 7.6f, "마녀", "하지만 아직은 때가 아니야. 나중에 다시 보자고."),
                }
            },
            ["floor40_clear"] = new CutsceneDef
            {
                id = "floor40_clear",
                fileNames = new[] { "04_floor40_clear.mp4" },
                title = "40층 — 마지막 부탁",
                subtitles = new[]
                {
                    new SubtitleLine(0.3f, 4.0f, "쌍검 기사", "45층에 있는… 라이프 코어를 부수면… 마녀를 죽일 수 있다…"),
                    new SubtitleLine(4.1f, 7.6f, "쌍검 기사", "부디… 뒤를 부탁한다…"),
                }
            },
            ["floor50_intro"] = new CutsceneDef
            {
                id = "floor50_intro",
                fileNames = new[] { "05_floor50_intro.mp4" },
                title = "50층 — 타락한 마녀",
                subtitles = new[]
                {
                    new SubtitleLine(0.3f, 3.8f, "마녀", "라이프 코어까지 부수고 여기까지 오다니…!"),
                    new SubtitleLine(3.9f, 7.6f, "마녀", "절대… 그를 되찾는 걸 방해하게 두지 않겠어!!"),
                }
            },
            ["floor50_clear"] = new CutsceneDef
            {
                id = "floor50_clear",
                fileNames = new[] { "06_floor50_clear.mp4" },
                title = "50층 — 열린 옥상의 문",
                subtitles = new[]
                {
                    new SubtitleLine(0.3f, 3.8f, "마녀", "안 돼… 거기엔… 아직 올라가선 안 돼…"),
                    new SubtitleLine(3.9f, 7.6f, "마녀", "부탁이야… 조금만 더…"),
                }
            },
            ["floor51_intro"] = new CutsceneDef
            {
                id = "floor51_intro",
                fileNames = new[] { "07_floor51_intro.mp4", "07_floor51_intro_2.mp4" },
                title = "옥상 — 망령의 고백",
                subtitles = new[]
                {
                    new SubtitleLine(0.3f, 4.5f, "장검 기사", "나는 먼 옛날, 이 평원에서 죽은 과거의 망령이다."),
                    new SubtitleLine(4.6f, 10.0f, "장검 기사", "그 마녀는 내 반려였던 하프엘프였지. 단명종인 내가 먼저 죽자, 절망에 빠져 나를 되살리려 이 탑을 세운 것 같더군."),
                    new SubtitleLine(10.1f, 15.0f, "장검 기사", "나를 베어 이 끔찍한 만행을 멈춰 다오. 내가 죽으면 이 탑도 자연스레 사라질 것이다."),
                }
            },
            ["floor51_clear"] = new CutsceneDef
            {
                id = "floor51_clear",
                fileNames = new[] { "08_floor51_clear.mp4" },
                title = "종막 — 인간의 죽음",
                subtitles = new[]
                {
                    new SubtitleLine(0.3f, 4.0f, "장검 기사", "마침내… 인간으로 죽을 수 있게 해 줘서… 고맙다…"),
                    new SubtitleLine(4.1f, 7.7f, "", "검은 안개가 걷히고, 흑마법의 탑은 조용히 무너져 내렸다."),
                }
            },
        };

        public static CutsceneDef Get(string id) => defs.TryGetValue(id, out var d) ? d : null;
    }
}
