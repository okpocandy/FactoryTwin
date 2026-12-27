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

## 2026-12-27 · 1 생산·물류

- C# 모델의 상태, 명령, 8개 계약과 양방향 비교를 구현했다. `dotnet run --project Tests/FactoryTwin.Checks -c Release`로 반복한다. .NET 11 SDK 사용, 외부 테스트 패키지 없음.
- 8개 무대응 실패와 8개 대응 성공, 경로 그래프의 모든 출발·도착 조합, 장시간 배차별 수량 보존·점유, 정비, 복제와 직렬화 재현 통과. Unity에서 동일 모델의 1시간 출하 382대를 교차 확인했다. 컴파일 오류·경고 각 0건.
- 템플릿 DefaultVolumeProfile에서 활성 23개 이외에 미참조 스크립트 4개가 메타 검사에 잡혔다. 기존 파일 ID에 대한 사용처 없음 확인. 다음 단계에서 렌더링 설정과 함께 점검한다. 화면과 서버는 아직 미연결이다.

## 2026-12-27 · 2A 공장 모델과 전용 씬

- Assets/Scenes/FactoryTwin.unity를 빌드의 첫 씬으로 지정했다. SampleScene은 그대로 보존했다. LineA.workshop을 임포트해 40 × 28 m 실내의 구조물·창고·설비·동선을 생성한다. 에디터에서 선택 후 Reimport로 갱신할 수 있다.
- 실제 카메라로 전경과 로봇 구역 근접 화면을 확인했다. 26개 재질, 정적 메시 162개, 정점 121,070개, 누락 재질 0. URP 17.7의 RealtimeDirectEmission으로 발광 키워드 활성화 확인. FactoryDay 전역 Volume에 ACES, Bloom, Color Adjustments, Vignette 적용.
- 기존 템플릿 검사기 지적 4건은 활성 목록 밖의 하위 에셋이다. Unity API의 일괄 정리 대상은 9건으로 범위가 달라 원본을 유지했다. 전용 씬을 별도로 검사한다. 다음은 로봇팔, 제품 및 AGV 움직임과 카메라 조작 연결이다.
