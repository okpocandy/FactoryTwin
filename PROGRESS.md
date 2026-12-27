# FactoryTwin 진행 기록

## 재개 방법

1. Unity 루트에서 `git status --short --branch`, `git log -6 --oneline`을 확인한다. 원래 하위 저장소는 건드리지 않는다.
2. 이 파일 하단의 최신 기록, TODO.md의 첫 미완료 항목, ROADMAP.md의 대응 검증 기준을 읽는다. 실제 파일과 다르면 변경 출처부터 확인한다.
3. 에디터가 열려 있으면 프로젝트 경로·저장 상태·콘솔을 먼저 확인한다. 최근 성공한 검증을 다시 실행하고 이어간다.
4. 단계별 커밋과 이 파일을 함께 보며 복구한다. 커밋 번호는 해당 변경을 포함한 `git log --oneline -- PROGRESS.md`로 찾는다.

## 2026-12-27 · 0 기준점

- 안쪽 FactoryTwin 폴더는 원래 초기 커밋 c75dd99만 가진 독립 저장소다. 루트가 초기 이력을 로컬에서 이어받았다. 기존 폴더와 원격 서버에는 변경이 없다.
- fc1aed5에 템플릿 Assets, Packages, ProjectSettings 및 제외 규칙을 보존했다. Unity 6000.7.1f1, PC_RPAsset, RTX 4070 Ti. CLI 1.4.0 최신 여부 확인, 에디터 오류·경고 각 0건, 원래 autoTick은 false였다. 작업 중에만 true로 설정한다.
- 개발 기준과 증거 기록을 작성했다. 다음 작업은 공정 모델과 자동 테스트다. 아직 실행 가능한 게임은 없다.
