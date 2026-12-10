<div align="center">
  <img src="Assets/Resources/UI/app_icon.png" alt="Requiem Icon" width="128" />
  <h1>레퀴엠 (REQUIEM)</h1>
  <p><strong>다크판타지 1인칭 검술 액션 탑 등반 게임</strong></p>
  <p>Unity 6 (6000.6.10f1) · Windows PC · KOR / ENG</p>
</div>

---

## 게임 소개

평원 한가운데 갑자기 솟아오른 **흑마법의 탑**.  
탑 주변에 들끓기 시작한 언데드와 재앙의 근원을 끊기 위해, 한 모험가가 탑의 문을 엽니다.

**레퀴엠(REQUIEM)**은 1인칭 근접 검술과 패링·회피를 바탕으로 1층부터 50층, 그리고 붉은 달이 뜬 옥상(`???`)까지 오르는 **층 단위 액션 등반 게임**입니다. 각 층을 돌파하며 얻은 **정수**와 **각인석**으로 캐릭터를 성장시키고, 5층마다 등장하는 개성 있는 보스들의 패턴을 파훼해 탑의 정상에 도달하세요.

(개발중인 미완성 게임입니다)

---

## 스크린샷

<div align="center">
  <img src="Docs/Media/gameplay_preview.gif" alt="Gameplay Preview" width="760" />
  <p><em>5층 보스전 진입</em></p>
</div>

| 준비화면 (ENG) | 1층 전투 | 5층 보스: 바위 골렘 |
|---|---|---|
| ![Preparation Screen](Docs/Media/prepare_screen.jpg) | ![Floor 1 Combat](Docs/Media/combat_floor1.jpg) | ![Boss Stone Golem](Docs/Media/boss_stone_golem.jpg) |

---

## 주요 특징

- **1인칭 검술 & 특수 능력 9종**
  - 3타 콤보와 공중 공격, 대시(저스트 회피)를 기본으로, **액티브 3종**(패링 · 일격 · 이중 도약)과 **패시브 6종**(폭주 · 검기 · 시간 감속 · 처형 · 공격 범위 증가 · 흡혈)을 자유롭게 해금·강화·초기화할 수 있습니다.
- **6개 구역 테마 & 보스 11종**
  - 10층 단위 5개 실내 구역과 빗속 붉은 달이 뜬 옥상 결투장까지 총 6개 테마 아레나로 구성되어 있습니다.
  - 바위 골렘, 세뇌된 쌍검 기사, 소환사, 고스트, 마녀, 침식된 바위 골렘, 본 드래곤, 침식된 쌍검 기사, 라이프코어, 침식된 마녀, 그리고 옥상의 `???`까지 11종의 보스가 등장합니다.
- **스토리 컷신 & 엔딩**
  - 서막부터 10·25·40·50층 및 옥상 결말까지 8편의 스토리 컷신과 엔딩 크레딧을 제공합니다.
- **편의 기능**
  - 타이틀 화면에서 **한국어(`KOR`) / 영어(`ENG`)** 즉시 전환 지원
  - 설정 창에서 BGM/SFX 볼륨, 마우스 감도, 전체화면/창모드, 조작 키 리바인딩 지원
  - 클리어한 층을 다시 연습할 수 있는 **연습 모드** 및 연속 실패 시 적용되는 **실패 보정** 시스템

---

## 기본 조작

| 동작 | 기본 키 | 비고 |
|---|---|---|
| 이동 / 시점 | `W A S D` / 마우스 | |
| 점프 / 2단 점프 | `Space` | 이중 도약 해금 시 2단 점프 |
| 기본 공격 | `좌클릭` | 3연타 콤보 |
| 패링 | `우클릭` | 패링 해금 시 사용 |
| 일격 | `Q` (길게 누르기) | 차지 후 강력한 일격 |
| 대시 | `Left Shift` | 타이밍에 맞추면 저스트 회피 |
| 일시정지 | `ESC` | |

> 모든 전투 조작 키는 게임 내 **설정** 메뉴에서 변경할 수 있습니다.

---

## 개발 정보 & 실행 방법

- **개발**: `Tiphereth971`
- **엔진**: Unity 6 (`6000.6.10f1`, URP)
- **에셋·사운드·컷신**: VARCO 3D · VARCO Sound · Google Flow

### 프로젝트 열기 (개발 환경)
1. 3D 모델·텍스처·사운드 에셋이 Git LFS로 관리되므로 먼저 LFS를 활성화한 뒤 클론합니다.
   ```bash
   git lfs install
   git clone https://github.com/Tipheret971/3D_pj.git
   ```
2. Unity `6000.6.10f1`로 프로젝트를 열고 `Assets/Scenes/Title.unity`에서 플레이합니다.

---

## 문서

- 기획서 목록: [Docs/Design/README.md](Docs/Design/README.md)
- 개발 진행 현황: [Docs/Design/Progress.md](Docs/Design/Progress.md)
