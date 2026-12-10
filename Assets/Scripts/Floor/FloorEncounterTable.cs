using System.Collections.Generic;

namespace TowerClimb
{
    public enum EnemySlot { Charger, Thrower, Bomber, ShieldBearer, Berserker, Mage, Commander }

    public enum SpawnFormation
    {
        /// <summary>북쪽 부채꼴 일반 진형 (기본 대치)</summary>
        FrontArc,
        /// <summary>전열(방패·돌격·광전사·자폭) + 후열(투척·마법사·지휘관) 2열 진형</summary>
        Phalanx,
        /// <summary>동서 양측 협공 진형</summary>
        FlankPincer,
        /// <summary>플레이어 등 뒤(-160°~160° 밖)를 비운 360° 외곽 포위 진형</summary>
        Surround,
    }

    public struct WaveDef
    {
        public SpawnFormation formation;
        public EnemySlot[] enemies;

        public WaveDef(SpawnFormation formation, params EnemySlot[] enemies)
        {
            this.formation = formation;
            this.enemies = enemies;
        }
    }

    public struct FloorEncounter
    {
        public string title;
        public WaveDef[] waves;

        public FloorEncounter(string title, params WaveDef[] waves)
        {
            this.title = title;
            this.waves = waves;
        }
    }

    /// <summary>
    /// 1~49층 비보스 40개 층의 구역별 고정 웨이브·적 조합·스폰 진형 테이블 (F1 규칙, 04 7.2·7.4).
    /// 해금 규칙: 1F 돌격병, 2F~ 투척병, 6F~ 자폭체, 7F~ 엘리트(광전사·마법사), 11F~ 방패병·지휘관(마지막 웨이브 1체).
    /// </summary>
    public static class FloorEncounterTable
    {
        const EnemySlot C = EnemySlot.Charger;
        const EnemySlot T = EnemySlot.Thrower;
        const EnemySlot B = EnemySlot.Bomber;
        const EnemySlot S = EnemySlot.ShieldBearer;
        const EnemySlot Z = EnemySlot.Berserker;
        const EnemySlot M = EnemySlot.Mage;
        const EnemySlot K = EnemySlot.Commander;

        static WaveDef W(SpawnFormation f, params EnemySlot[] e) => new WaveDef(f, e);
        static FloorEncounter E(string kor, string eng, params WaveDef[] w) => new FloorEncounter(Loc.T(kor, eng), w);

        public static FloorEncounter Get(int floor)
        {
            switch (floor)
            {
                // ================= 1구역 (1~10F): 하층 석조 성채 =================
                case 1:  return E("성문 경비대", "Gate Watch",
                    W(SpawnFormation.FrontArc, C, C, C),
                    W(SpawnFormation.FrontArc, C, C, C, C));
                case 2:  return E("망루의 궁수", "Watchtower Archers",
                    W(SpawnFormation.FrontArc, C, C, T, C),
                    W(SpawnFormation.Phalanx, C, C, T, T));
                case 3:  return E("교차 사격선", "Crossfire Line",
                    W(SpawnFormation.Phalanx, C, C, C, T, T),
                    W(SpawnFormation.FlankPincer, C, C, C, T));
                case 4:  return E("초소 돌파", "Outpost Breach",
                    W(SpawnFormation.FrontArc, C, C, C, T),
                    W(SpawnFormation.Phalanx, C, C, T),
                    W(SpawnFormation.FlankPincer, C, C, T));
                // 5F: 보스 바위 골렘
                case 6:  return E("화약고의 망자", "Powder Keg Dead",
                    W(SpawnFormation.FrontArc, C, C, B, T),
                    W(SpawnFormation.FlankPincer, C, B, C, T),
                    W(SpawnFormation.Surround, C, B, B, T));
                case 7:  return E("광전사의 시험", "Trial of the Berserker",
                    W(SpawnFormation.FrontArc, Z, C, C, T),
                    W(SpawnFormation.Phalanx, M, C, B));
                case 8:  return E("성채 협공", "Citadel Pincer",
                    W(SpawnFormation.FlankPincer, C, C, B, T, C),
                    W(SpawnFormation.Phalanx, C, C, T, T, B),
                    W(SpawnFormation.Surround, C, B, C, T));
                case 9:  return E("하층 수비대 총공세", "Lower Garrison Assault",
                    W(SpawnFormation.FrontArc, Z, C, B, T),
                    W(SpawnFormation.Phalanx, M, Z, C, T));
                // 10F: 보스 세뇌된 쌍검 기사

                // ================= 2구역 (11~20F): 망자의 지하묘지 =================
                case 11: return E("방패병의 회랑", "Shieldbearer Corridor",
                    W(SpawnFormation.Phalanx, S, S, C, T, T),
                    W(SpawnFormation.Phalanx, S, C, B, T, C),
                    W(SpawnFormation.Phalanx, S, S, C, T, K));
                case 12: return E("지하묘지 수호조", "Catacomb Wardens",
                    W(SpawnFormation.Phalanx, Z, S, C, T),
                    W(SpawnFormation.Phalanx, M, S, B, K));
                case 13: return E("철벽 방진", "Iron Phalanx",
                    W(SpawnFormation.Phalanx, S, S, C, C, T, T),
                    W(SpawnFormation.FlankPincer, S, C, B, B, T, C),
                    W(SpawnFormation.Phalanx, S, S, C, T, T, K));
                case 14: return E("사제의 의식실", "Priest's Sanctum",
                    W(SpawnFormation.Phalanx, Z, S, C, B),
                    W(SpawnFormation.Phalanx, M, Z, S, T, K));
                // 15F: 보스 소환사
                case 16: return E("납골당 매복", "Ossuary Ambush",
                    W(SpawnFormation.FlankPincer, S, C, B, T, C, C),
                    W(SpawnFormation.Surround, S, C, B, T, C, T),
                    W(SpawnFormation.Phalanx, S, S, B, T, C, K));
                case 17: return E("묘지 파수꾼", "Crypt Watchers",
                    W(SpawnFormation.Phalanx, M, S, C, T),
                    W(SpawnFormation.FlankPincer, Z, S, B, K));
                case 18: return E("부패한 행렬", "Rotting Procession",
                    W(SpawnFormation.Phalanx, S, S, C, B, T, T),
                    W(SpawnFormation.Surround, S, C, B, B, T, C),
                    W(SpawnFormation.Phalanx, S, S, C, B, T, K));
                case 19: return E("지하묘지 정예대", "Catacomb Vanguard",
                    W(SpawnFormation.Phalanx, M, S, B, T),
                    W(SpawnFormation.Phalanx, Z, M, S, C, K));
                // 20F: 보스 고스트

                // ================= 3구역 (21~30F): 흑마법 수정 회랑 =================
                case 21: return E("수정 회랑 사수대", "Crystal Gallery Marksmen",
                    W(SpawnFormation.Phalanx, S, C, T, T, C, B),
                    W(SpawnFormation.FlankPincer, S, T, T, C, B, C),
                    W(SpawnFormation.Phalanx, S, S, T, T, B, K));
                case 22: return E("이중 술사 결계", "Twin Mage Ward",
                    W(SpawnFormation.Phalanx, M, S, C, T),
                    W(SpawnFormation.FlankPincer, M, S, B, K));
                case 23: return E("마력 포위망", "Arcane Encirclement",
                    W(SpawnFormation.Surround, C, B, T, T, S, C),
                    W(SpawnFormation.FlankPincer, S, C, B, T, T, C),
                    W(SpawnFormation.Phalanx, S, S, B, T, T, K));
                case 24: return E("수정 수호 술사단", "Crystal Guard Mages",
                    W(SpawnFormation.Phalanx, M, S, B, T),
                    W(SpawnFormation.FlankPincer, Z, M, S, T, K));
                // 25F: 보스 마녀
                case 26: return E("공명하는 수정실", "Resonant Crystal Hall",
                    W(SpawnFormation.Phalanx, S, S, C, T, T, B),
                    W(SpawnFormation.Surround, S, B, B, T, C, T),
                    W(SpawnFormation.Phalanx, S, S, C, T, T, B, K));
                case 27: return E("비전 합동 진형", "Arcane Combined Formation",
                    W(SpawnFormation.FlankPincer, Z, S, T, B),
                    W(SpawnFormation.Phalanx, M, M, S, T, K));
                case 28: return E("수정 미궁 교차포화", "Crystal Labyrinth Crossfire",
                    W(SpawnFormation.FlankPincer, S, C, T, T, B, C, C),
                    W(SpawnFormation.Surround, S, B, T, T, C, B, C),
                    W(SpawnFormation.Phalanx, S, S, B, T, T, K));
                case 29: return E("침식된 골렘 선봉대", "Corrupted Golem Vanguard",
                    W(SpawnFormation.Phalanx, M, S, C, T),
                    W(SpawnFormation.Surround, Z, M, S, B, K));
                // 30F: 보스 침식된 바위 골렘

                // ================= 4구역 (31~40F): 잿빛 흑염 성채 =================
                case 31: return E("잿빛 돌격대", "Ashen Raiders",
                    W(SpawnFormation.FlankPincer, C, C, B, B, S, T),
                    W(SpawnFormation.Surround, C, B, B, S, T, C),
                    W(SpawnFormation.Phalanx, S, S, B, B, T, C, K));
                case 32: return E("흑염 쌍도끼", "Blackflame Twin-Axes",
                    W(SpawnFormation.FlankPincer, Z, S, B, C),
                    W(SpawnFormation.Surround, Z, S, B, K));
                case 33: return E("불타는 포위진", "Burning Encirclement",
                    W(SpawnFormation.Surround, C, B, B, S, T, T, C),
                    W(SpawnFormation.FlankPincer, S, C, B, B, T, C),
                    W(SpawnFormation.Surround, S, B, B, C, T, K));
                case 34: return E("용혈의 시련", "Dragonblood Trial",
                    W(SpawnFormation.Phalanx, Z, S, B, T),
                    W(SpawnFormation.FlankPincer, M, Z, S, B, K));
                // 35F: 보스 본 드래곤
                case 36: return E("흑염 전초기지", "Blackflame Outpost",
                    W(SpawnFormation.Phalanx, S, S, B, C, T, T, C),
                    W(SpawnFormation.Surround, S, B, B, C, T, C, B),
                    W(SpawnFormation.FlankPincer, S, S, B, T, T, K));
                case 37: return E("광전사 삼연격", "Berserker Onslaught",
                    W(SpawnFormation.FlankPincer, Z, S, B, C),
                    W(SpawnFormation.Surround, Z, M, S, B, K));
                case 38: return E("잿빛 폭파 진형", "Ashen Blast Formation",
                    W(SpawnFormation.Surround, S, B, B, C, T, T, C),
                    W(SpawnFormation.FlankPincer, S, B, B, C, T, C, B),
                    W(SpawnFormation.Phalanx, S, S, B, B, T, K));
                case 39: return E("침식된 기사 근위대", "Corrupted Knight Guard",
                    W(SpawnFormation.Surround, Z, S, B, T),
                    W(SpawnFormation.Phalanx, M, Z, S, B, K));
                // 40F: 보스 침식된 쌍검 기사

                // ================= 5구역 (41~50F): 심연의 성소 =================
                case 41: return E("심연의 문턱", "Threshold of the Abyss",
                    W(SpawnFormation.Phalanx, S, S, C, B, T, T, C),
                    W(SpawnFormation.FlankPincer, S, B, B, C, T, T, C),
                    W(SpawnFormation.Surround, S, S, B, T, C, K));
                case 42: return E("심연 파수 정예", "Abyssal Elite Watch",
                    W(SpawnFormation.Phalanx, M, S, B, T),
                    W(SpawnFormation.Surround, Z, M, S, B, K));
                case 43: return E("영혼 포위 회랑", "Soul-Bound Corridor",
                    W(SpawnFormation.Surround, S, B, B, C, T, T, C),
                    W(SpawnFormation.FlankPincer, S, S, B, C, T, T, B),
                    W(SpawnFormation.Phalanx, S, S, B, T, C, K));
                case 44: return E("생명핵의 수호자", "Life Core Guardians",
                    W(SpawnFormation.FlankPincer, Z, S, B, T),
                    W(SpawnFormation.Phalanx, M, M, S, B, K));
                // 45F: 보스 라이프코어
                case 46: return E("최종 관문 수비병", "Final Gate Defenders",
                    W(SpawnFormation.Phalanx, S, S, B, C, T, T, C),
                    W(SpawnFormation.Surround, S, B, B, C, T, T, C),
                    W(SpawnFormation.FlankPincer, S, S, B, B, T, K));
                case 47: return E("심연 마도 기사단", "Abyssal Arcane Order",
                    W(SpawnFormation.Phalanx, Z, S, B, T),
                    W(SpawnFormation.Surround, M, Z, S, B, K));
                case 48: return E("멸망의 행렬", "March of Ruin",
                    W(SpawnFormation.Surround, S, B, B, C, T, T, C),
                    W(SpawnFormation.FlankPincer, S, S, B, B, T, T),
                    W(SpawnFormation.Phalanx, S, S, B, C, T, K));
                case 49: return E("마녀 직전 총력전", "Final Stand Before the Witch",
                    W(SpawnFormation.Phalanx, Z, S, B, T),
                    W(SpawnFormation.FlankPincer, M, S, B, T),
                    W(SpawnFormation.Surround, Z, M, S, B, K));
                // 50F: 보스 침식된 마녀, 51F: 옥상 최종 보스 ???

                default:
                {
                    // 정의 밖 비보스 층 폴백
                    var list = new List<EnemySlot> { C, C, T, B };
                    return E("", "",
                        W(SpawnFormation.FrontArc, list.ToArray()),
                        W(SpawnFormation.Phalanx, C, C, T, K));
                }
            }
        }
    }
}
