# 진행 현황 (구현 로드맵)

> 갱신: 2026-12-05 · 다른 컴퓨터·세션에서 이어 작업할 때 가장 먼저 읽는다. 단계를 끝낼 때마다 이 문서를 고친다.
> 기획 내용은 [README](README.md)의 문서들이 기준이고, 이 문서는 "어디까지 만들었고 무엇이 남았나"만 적는다.

## 1. 이어서 작업하는 방법

1. 저장소를 받고 Unity 6000.6.10f1로 프로젝트를 연다. 씬이 없거나 깨졌으면 `Tools > TowerClimb > Build All Scenes`(batchmode: `-executeMethod PrototypeSceneBuilder.BuildAll`)로 다시 만든다. batchmode는 에디터를 닫고 실행해야 한다.
2. 플레이는 `Assets/Scenes/Prepare.unity`에서 시작한다. 준비화면 개발용 키: F9 재화 지급, F10·F11 도전 층 ±1, F12 저장 삭제.
3. MCP(`varco_sound`)는 서버를 허용하고 `/mcp`로 로그인한다. VARCO 3D는 claude.ai 커넥터로 계정에 연결돼 있다. (M6에서 쓴다)
4. 작업 규칙은 루트 `CLAUDE.md`를 따른다. 수치·규칙을 바꾸면 해당 기획서의 버전과 변경 이력을 올리고 같은 커밋에 넣는다.

## 2. 완료한 작업

| 단계 | 내용 | 커밋 기준 |
|---|---|---|
| M0 | Input System 도입 (`activeInputHandler: 1`) | 46acb95 |
| M1 | 플레이어블 캐릭터: 이동·점프·대시·저스트 회피, 3타 콤보, 공중 공격, 피격·경직, 훈련장(`Proto_Arena`) | 555770b ~ 7769f5e |
| M2 | 층 도전 루프: 돌격병·투척병, 웨이브, 제한 시간, 실패 보정, 결과 화면 (`Floor_Tower`) | 2cf03a9, d310515 |
| M3 | 준비화면, 저장(`save.json`), 능력치 5종 강화·초기화, 보상 지급, 연습 모드, 일시정지·포기 | fbc9995 |
| M4-1 | 액티브 능력: 패링, 일격. 준비화면의 특수 능력 탭(해금·레벨업·초기화). 플레이테스트 반영(일격 Lv3 슈퍼아머) | 27fb55d, caea147, "Strike Lv3 super armor" 커밋 |

## 3. 남은 작업

### 3.1 M4 나머지 — 특수 능력

- **M4-2 조건 발동 4종 (구현함, 플레이 확인)**: 폭주, 검기(구 충격파, 사용자 요청으로 변경), 시간 감속, 처형. 규칙은 05_Combat 7A.1~7A.4, 구현 메모는 12.2. 검기의 크기·사거리·속도는 임의 값이라 플레이로 확인이 필요하다. 효과음은 M6.
- **M4-3 공격 범위 증가·이중 도약·흡혈 (구현함, 플레이 확인)**: 규칙은 05_Combat 7.3, 7A.5, 7A.6, 구현 메모는 12.3. 2단 점프하면 공중 공격 횟수가 한 번 다시 채워진다(아래 플레이테스트 반영).
- 이제 9종 모두 준비화면에 나온다(`AbilityRules.Implemented`가 모두 true).
- **플레이테스트 반영 (2026-12-05)**: 능력 분류를 액티브 3종(패링·일격·이중 도약)과 패시브 6종으로 변경(03 P11), 준비화면은 액티브부터 보여 준다. 검 공격 부채꼴을 캐릭터 정면이 아니라 시선 방향 기준으로 변경(05 4.2) — 2단 점프 뒤 아래를 보고 치면 발밑의 적이 맞는다. 2단 점프 때 공중 공격 횟수·낙하 정지를 한 번 다시 채움(05 3.2) — 점프-공격-2단 점프-공격 가능, 쌓이지는 않음.
- 남은 일: 능력 수치 확인과 추가 플레이테스트 반영.

### 3.2 M4-1 플레이테스트 반영 (완료)

- 반영한 것: 일격 사거리 +30%, 패링 성공 시 "패링!" 문구(임시), **일격 Lv3 모으는 동안 슈퍼아머**(05_Combat 7.2). 슈퍼아머는 사용자가 플레이로 확인했다.
- 잡몹의 공격 예고(0.4~0.5초)는 짧아서 패링 타이밍이 빡빡하지만 기획 최소값 그대로 둔다. 엘리트·보스는 0.5초 이상이다(05 8.3).
- 사용자 의견: 엘리트·보스 경직은 일격을 미리 모아 두면 쉽게 낼 수 있어 편하다. M5에서 엘리트·보스를 만들 때 이 운용이 너무 강한지 함께 본다.

### 3.3 M5 — 엘리트·보스

세 단계로 나눠 진행한다(사용자 결정 2026-12-05): **M5-1 엘리트**(+자폭체) → **M5-2 5층 보스 문지기 골렘** → **M5-3 10층 보스 쌍검 기사**.

- **M5-1 (구현함, 플레이 확인 전)**: 자폭체(6층~), 광전사·마법사, 엘리트 층(7·9·12·14…층) 구성, 머리 위 이름·HP 바. 강공격(`DamageInfo.heavy`)에 맞으면 콤보 초기화 연결. 행동 수치는 04 7.1·7.3, 층 구성은 04 7.4, 구현 메모는 05 12.4. 플레이테스트 반영: 광전사 광역·정면 공격 추가와 돌진 재사용 5초, 마법사 순간이동 7초·장판 1.4배·2단 점프로만 피하는 높이·마법탄 추가. **밸런스(수치)는 레벨 디자인을 마친 뒤 맞춘다**(사용자 결정). 시험: 준비화면 F10·F11로 도전 층을 6·7·9층으로 옮긴다.
- M5-2: 보스 공통 구조(페이즈 전환과 짧은 무적, 붉게 빛나는 패링 불가 공격 `DamageInfo.unparryable`, 화면 위 보스 이름·대형 체력 바, 보스 아레나 지름 40 m)와 문지기 골렘. 보스 강공격에는 `heavy`를 채운다. 보스 층 제한 시간 7분은 `ProgressionRules.TimeLimit`에 이미 있다. 지금 보스 층은 잡몹 층으로 처리된다.
- M5-3: 쌍검 기사(빠른 연속 공격, 잡몹 소환).

### 3.4 M6 — 에셋 교체

- 프리미티브 도형을 VARCO 3D 모델로, 효과음·음악은 VARCO Sound로 교체. 패링 성공 문구는 모션·이펙트로 대체한다.
- 임시 IMGUI HUD·준비화면을 실제 UI로 교체(한글 글꼴 결정 포함).

### 3.5 그 밖의 미결·보류

| 항목 | 내용 |
|---|---|
| F5 | 추가 적 종류와 보스 콘셉트. 플레이어블 캐릭터가 나온 뒤 결정 |
| C5 | 전투 수치 확정. 프로토타입 플레이 뒤 |
| 키 설정 | 03 4.1.1 "키를 바꿀 수 있게 한다". `GameInput`을 `InputActionAsset`으로 옮길 때 구현 |
| 옥상 최종 보스 | 50층 이후 설계. 아직 시작 전 |

## 4. 구현된 코드 위치 (요약)

| 영역 | 파일 |
|---|---|
| 플레이어 | `Assets/Scripts/Player/` — `PlayerController`, `PlayerCombat`, `PlayerHealth`, `PlayerStats`, `PlayerParry`, `PlayerStrike`, `PlayerTriggers`, `SwordWave`, `PlayerPassives`, `GameInput` |
| 적 | `Assets/Scripts/Enemies/` — `Enemy`(기반), `Charger`, `Thrower`, `Bomber`, `Berserker`, `Mage`, `AoeZone`, `Projectile`, `TestEnemy` |
| 층 진행 | `Assets/Scripts/Floor/FloorRunner.cs` |
| 데이터·규칙 | `Assets/Scripts/Data/` — `PlayerConfig`, `ProgressionRules`, `AbilityRules`. 전투 수치는 `Assets/Data/PlayerConfig.asset` |
| 저장 | `Assets/Scripts/Core/SaveManager.cs` (`save.json`은 `Application.persistentDataPath`) |
| UI(임시 IMGUI) | `Assets/Scripts/UI/` — `PrepareScreen`, `FloorHud`, `PrototypeHud`, `AbilityHud`, `UiFont` |
| 씬 생성 | `Assets/Editor/PrototypeSceneBuilder.cs` |
