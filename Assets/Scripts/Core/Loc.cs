using System.Collections.Generic;

namespace TowerClimb
{
    public enum GameLanguage { Kor = 0, Eng = 1 }

    /// <summary>
    /// 한국어/영어 다국어 지원 도우미.
    /// 타이틀 화면의 KOR / ENG 버튼으로 전환하며 GameSettings에 저장된다.
    /// </summary>
    public static class Loc
    {
        public static bool IsEng => GameSettings.Data.language == (int)GameLanguage.Eng;
        public static GameLanguage Current => IsEng ? GameLanguage.Eng : GameLanguage.Kor;

        public static void Set(GameLanguage lang)
        {
            GameSettings.Data.language = (int)lang;
            GameSettings.Save();
        }

        public static string T(string kor, string eng) => IsEng ? eng : kor;

        static readonly Dictionary<string, string> enemyNames = new Dictionary<string, string>
        {
            // 보스 11종
            ["바위 골렘"] = "Stone Golem",
            ["세뇌된 쌍검 기사"] = "Enthralled Twin-Blade Knight",
            ["소환사"] = "Summoner",
            ["고스트"] = "Ghost",
            ["마녀"] = "Witch",
            ["침식된 바위 골렘"] = "Corrupted Stone Golem",
            ["본 드래곤"] = "Bone Dragon",
            ["침식된 쌍검 기사"] = "Corrupted Twin-Blade Knight",
            ["라이프코어"] = "Life Core",
            ["침식된 마녀"] = "Corrupted Witch",
            ["???"] = "???",
            // 잡몹·엘리트·파츠
            ["돌격병"] = "Charger",
            ["투척병"] = "Archer",
            ["자폭체"] = "Bomber",
            ["방패병"] = "Shield Bearer",
            ["광전사"] = "Berserker",
            ["마법사"] = "Mage",
            ["지휘관"] = "Commander",
            ["분신"] = "Clone",
            ["유령 손"] = "Ghost Hand",
        };

        public static string BossOrEnemyName(string korName)
        {
            if (!IsEng || string.IsNullOrEmpty(korName)) return korName;
            return enemyNames.TryGetValue(korName, out string eng) ? eng : korName;
        }
    }
}
