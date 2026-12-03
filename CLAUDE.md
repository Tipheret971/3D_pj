# 3D_pj 작업 규칙

1인칭 액션 + 탑 등반 게임(Unity 6, URP). 기획서는 `Docs/Design/`에 있고, 먼저 `Docs/Design/README.md`를 읽는다.

## 기획서에 남기는 규칙

- 나중에 기억해야 할 내용은 **기획서(`Docs/Design/*.md`)에 적는다.** 다른 세션이나 다른 컴퓨터에서도 저장소만 받으면 알 수 있게 하기 위해서다. 로컬 메모리나 대화에만 남기지 않는다.
  - 예: 플레이테스트로 바뀐 수치와 규칙, 추후 추가할 기능, 미리 만들어 둔 구현 훅(함수 이름과 파일 위치, 언제 쓸지), 코드에서 임의로 정한 값(기획서에 없던 것).
- 수치나 규칙을 바꾸면 해당 문서의 버전(v0.x)과 맨 위 변경 이력을 올린다.
- 코드를 고치면 관련 기획서도 같은 커밋에서 함께 고친다.
- 결정이 필요한 항목은 문서 끝의 **미결 사항** 표에 ID를 붙여 적고, 결정되면 **결정 사항** 표로 옮긴다.

## 작업 환경

- 문서와 응답은 한국어로 쓴다. 코드, 명령어, 경로, 식별자는 원래 표기를 유지한다.
- Unity 에디터가 프로젝트를 열고 있으면 batchmode를 쓸 수 없다. 에디터를 닫은 뒤 실행한다.
- 씬은 `Tools > TowerClimb > Build All Scenes`(batchmode: `-executeMethod PrototypeSceneBuilder.BuildAll`)로 다시 만든다. `Prepare`(준비화면, 빌드 0번), `Floor_Tower`(층 도전), `Proto_Arena`(훈련장)이다. 저장 파일은 `persistentDataPath/save.json`이며 준비화면 F12로 지운다.
- 전투 수치는 `Assets/Data/PlayerConfig.asset`에서 조정한다.
- MCP: `.mcp.json`에 `varco_sound`가 등록돼 있다. 새 PC에서는 서버를 허용하고 `/mcp`로 로그인해야 한다. VARCO 3D는 claude.ai 커넥터로 계정에 연결돼 있다.
