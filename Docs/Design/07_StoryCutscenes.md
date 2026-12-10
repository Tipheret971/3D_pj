# 07. 스토리 컷신 & Google Flow 제작 가이드

> 작성일: 2026-12-10 · 시스템: `CutsceneCatalog.cs`, `CutscenePlayer.cs`, `FloorRunner.cs`, `TitleScreen.cs`

## 1. 영상 파일 배치 규칙
- 폴더: `Assets/StreamingAssets/Cutscenes/`
- 형식: **MP4 (H.264, 16:9, 1920×1080 권장)**
- 파일이 아직 없는 컷신은 자막 기반 **다크판타지 스토리 카드** 모드로 자동 대체 재생되며, 1회 시청 후에는 `SaveData.seenCutscenes`에 기록되어 재도전·연습 모드에서 반복되지 않습니다.

| ID | 파일명 | 재생 시점 |
|---|---|---|
| `opening` | `01_opening.mp4` | 타이틀 화면에서 **게임 시작 / 새로 시작** 직후 |
| `floor10_clear` | `02_floor10_clear.mp4` | 10층 쌍검 기사 첫 클리어 직후 |
| `floor25_clear` | `03_floor25_clear.mp4` | 25층 대마법사 첫 클리어 직후 |
| `floor40_clear` | `04_floor40_clear.mp4` | 40층 흑염 쌍검 기사 첫 클리어 직후 |
| `floor50_intro` | `05_floor50_intro.mp4` | 50층 첫 진입 시 |
| `floor50_clear` | `06_floor50_clear.mp4` | 50층 타락한 마녀 첫 클리어 직후 |
| `floor51_intro` | `07_floor51_intro.mp4` | 51층(옥상) 첫 도달 시 |
| `floor51_clear` | `08_floor51_clear.mp4` | 51층 최종 보스 첫 클리어 시 |

---

## 2. Google Flow 제작 팁
1. **일관된 캐릭터 외형**: `Assets/Art/Characters/`의 쌍검 기사·대마법사·옥상 장검 기사 3D 모델 스크린샷을 Google Flow의 **Frames to Video / Ingredients** 레퍼런스로 첨부하면 게임 본편과 컷신이 자연스럽게 이어집니다.
2. **대사는 자막으로 처리**: 영상 안에 글자/음성 대사를 억지로 넣지 말고 연출·표정·모션에만 집중하세요. 한국어 자막은 `CutsceneCatalog.cs`에서 타이밍에 맞춰 자동 출력됩니다.
3. **공통 스타일 접미사**: 프롬프트 뒤에 아래 스타일 문구를 붙이면 8편의 톤이 통일됩니다.
   `dark fantasy cinematic animation, grim gothic atmosphere, desaturated obsidian and violet lighting, moody fog, high detail, 16:9, no text, no subtitles`

---

## 3. 컷신별 Google Flow 프롬프트 & 자막 대본

### 01. `01_opening.mp4` — 서막 (게임 최초 진입)
- **Google Flow 프롬프트:**
  > Wide establishing shot of a peaceful misty green plain at dusk as a colossal dark gothic stone tower erupts from the earth surrounded by swirling purple black magic mist, followed by glowing-eyed undead silhouettes rising from the ground around the tower, then a lone armored swordsman seen from behind walking courageously toward the towering open gate, dark fantasy cinematic animation, moody lighting, no text.
- **자막 (`CutsceneCatalog`):**
  1. (0.3~4.0초) 어느 날, 평원 한가운데 거대한 흑마법의 탑이 솟아올랐다.
  2. (4.0~8.0초) 그 뒤로 탑 주변에 정체 모를 언데드들이 들끓기 시작했고…
  3. (8.0~12.0초) 재앙의 근원을 끊기 위해, 한 모험가가 탑의 문을 열었다.

### 02. `02_floor10_clear.mp4` — 10층 클리어 직후
- **Google Flow 프롬프트:**
  > Medium shot inside a dark gothic stone hall, a wounded dual-dagger knight in dark light armor kneeling on one knee, slowly lifting his head as his glowing blue eyes flicker back to consciousness, speaking urgently, then sudden thick black smoke erupts from the floor, engulfs the knight as he screams in agony and dissolves into black mist, dark fantasy cinematic animation, no text.
- **자막:**
  1. (0.3~3.8초) [쌍검 기사] 크윽… 제정신이… 돌아왔군.
  2. (3.8~7.5초) [쌍검 기사] 이 탑을 세운 마녀를… 반드시 죽여야 한다…!
  3. (7.5~11.5초) [쌍검 기사] 크아아악—!!

### 03. `03_floor25_clear.mp4` — 25층 클리어 직후
- **Google Flow 프롬프트:**
  > Inside a dark arcane crystal chamber, an enigmatic witch in a wide-brimmed pointed witch hat and indigo-teal robes holding a glowing blue staff steps back from an incoming sword slash, smirks coldly, and vanishes into swirling black and violet smoke before the blade can reach her, dark fantasy cinematic animation, no text.
- **자막:**
  1. (0.3~4.0초) [마녀] 후후… 제법이네. 여기까지 올라오다니.
  2. (4.0~8.0초) [마녀] 하지만 아직은 때가 아니야. 나중에 다시 보자고.

### 04. `04_floor40_clear.mp4` — 40층 클리어 직후
- **Google Flow 프롬프트:**
  > Inside a dark obsidian obelisk hall, the fallen black-flame dual-dagger knight collapses to the stone floor, violet runes fading from his armor as he looks up weakly, raises one trembling hand as if entrusting a final mission, and then closes his eyes and passes away peacefully as dark embers drift upward, dark fantasy cinematic animation, no text.
- **자막:**
  1. (0.3~4.2초) [쌍검 기사] 45층에 있는… 라이프 코어를 부수면… 마녀를 죽일 수 있다…
  2. (4.2~8.2초) [쌍검 기사] 부디… 뒤를 부탁한다…

### 05. `05_floor50_intro.mp4` — 50층 첫 시작 시
- **Google Flow 프롬프트:**
  > Dramatic close-up to medium shot inside a ruined dark gothic sanctum, the witch from before widens her eyes in shock and fury upon seeing the adventurer, then dark purple-black magic erupts violently around her body, cracking her robes with glowing violet runes and corrupting her form with dark aura, dark fantasy cinematic animation, no text.
- **자막:**
  1. (0.3~3.8초) [마녀] 라이프 코어까지 부수고 여기까지 오다니…!
  2. (3.8~7.8초) [마녀] 절대… 그를 되찾는 걸 방해하게 두지 않겠어!!

### 06. `06_floor50_clear.mp4` — 50층 클리어 직후
- **Google Flow 프롬프트:**
  > Behind the defeated witch in a dark gothic chamber, a towering glowing violet portal to the rooftop opens up; the badly wounded witch staggers desperately in front of the portal trying to block it with outstretched trembling arms, then her strength gives out and she collapses motionless onto the stone floor, dark fantasy cinematic animation, no text.
- **자막:**
  1. (0.3~4.0초) [마녀] 안 돼… 거기엔… 아직 올라가선 안 돼…
  2. (4.0~8.0초) [마녀] 부탁이야… 조금만 더…

### 07. `07_floor51_intro.mp4` — 51층(옥상) 첫 도달 시
- **Google Flow 프롬프트:**
  > On a rain-swept gothic stone tower rooftop under a huge hazy blood-red moon, a towering undead knight in cracked purple-glowing armor leaning on a massive two-handed greatsword speaks solemnly and sorrowfully; brief ethereal flashback haze shows a grieving half-elf witch mourning over a fallen human knight before returning to the rooftop knight raising his greatsword slowly, dark fantasy cinematic animation, no text.
- **자막:**
  1. (0.3~4.2초) [장검 기사] 나는 먼 옛날, 이 평원에서 죽은 과거의 망령이다.
  2. (4.2~8.8초) [장검 기사] 그 마녀는 내 반려였던 하프엘프였지. 단명종인 내가 먼저 죽자, 절망에 빠져 나를 되살리려 이 탑을 세운 것 같더군.
  3. (8.8~13.5초) [장검 기사] 나를 베어 이 끔찍한 만행을 멈춰 다오. 내가 죽으면 이 탑도 자연스레 사라질 것이다.

### 08. `08_floor51_clear.mp4` — 51층 클리어 시
- **Google Flow 프롬프트:**
  > On the rain-swept rooftop under the clearing night sky, the greatsword knight lets his sword drop, kneels slowly as the dark purple magic fades from his cracked armor leaving calm peace, falls gently to the wet stones, and as morning light breaks through the parting dark clouds, the dark tower quietly begins to crumble and dissolve into mist, dark fantasy cinematic animation, no text.
- **자막:**
  1. (0.3~4.5초) [장검 기사] 마침내… 인간으로 죽을 수 있게 해 줘서… 고맙다…
  2. (4.5~8.5초) 검은 안개가 걷히고, 흑마법의 탑은 조용히 무너져 내렸다.
