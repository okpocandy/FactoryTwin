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

## 2026-12-27 · 2B / 3A 3D 동작 부품

- 6축 IK와 FK, 로봇 계층, 파지와 필터, 제품 단계, 구동 헤드와 AGV 표시, 카메라 조작 클래스를 추가했다. 임시 프리뷰에서 83초의 공장 상태를 렌더로 확인한 뒤 해당 오브젝트를 제거했다.
- 1,001자세에 대해 .NET 최대 FK 오차 0.00099 mm, Unity의 실제 Transform 계층 최대 오차 0.000738 mm 이하. .NET 시험의 인접 표본 최대 관절 변화는 1.026도. 아직 씬의 실행 컨트롤러와 화면에 상시 연결하기 전이다.
- 다음은 uGUI, 실행·저장, 커리어 및 관제 연결이다. 사용자 선택은 uGUI이며 Unity에 포함된 TMP Essentials를 가져왔다. Malgun Gothic 보통/굵은 글리프 생성을 에디터에서 확인했다.

## 2026-12-27 · 2~6 로컬 플레이

- FactoryTwin 씬을 열고 Play하면 메뉴가 시작된다. 현장·관제·샌드박스·8개 계약과 운영안 비교, 초 단위 이력, 장애 주입·복구, 투자·정산·이어하기를 연결했다. 로컬 가상 설비로 실행 가능하다.
- Play 모드 제목 화면에서 `unity command script run --file Tools/Verification/VerifyPlay.cs --entry VerifyPlay.Run --project-path D:/Unity_study/FactoryTwin --caller plugin --skill unity-pipeline --format json` 통과. 별도 Artifacts/profile-check에서 41.6초 재개, 정상/실패·재시작·백업 복구, 관절 검증. 에디터 플레이 화면에서 한글·정산·이력 확인.
- 다음은 단계 4 외부 프로세스 연결과 통신 장애 검증, 단계 7 실제 Windows 빌드 검증이다. 운영안·계약 화면은 로컬 모델로 먼저 시험했다.

## 2026-12-27 · 4 가상 설비 연결

- `dotnet run --project Server/FactoryTwin.Server -c Release`로 같은 PC에서 서버를 시작한다. 실시간 관제 상단의 서버 연결을 선택한다. 외부 프로세스가 가상 공장을 구동하며 연결 해제 시 마지막 상태에서 로컬로 전환한다.
- 에디터 시험에서 세션 dccf7508의 체결기 고장, 정비 80틱, 4배속, 정지·재개 명령과 서버 응답을 확인했다. 서버 종료 시 1,284틱에 정지했다. 재시작 후 자동으로 새 세션 7259c65d에 연결했고 새 이력은 834틱부터 시작했다. 다시 고속 운전 명령 수락을 확인했다. 테스트 프로세스 종료, 에디터 오류·경고 0건.
- 다음은 Windows 독립 실행과 배포, 비주얼·조작 피드백·추가 미션 품질 개선이다.

## 2026-12-27 · 7A Windows 실행과 자동 시연

- StandaloneWindows64 일반 빌드 `build_4c7dac50623a` 오류·경고 각 0. 기본 창 1600 × 900, 기계·경보·스위치 효과음과 볼륨 조절, 60초 자동 시연 추가. 시연은 커리어 저장을 건너뛴다.
- 실행 파일은 `Builds/FactoryTwin-Windows/Player/FactoryTwin.exe`다. 같은 폴더의 터미널에서 `.\FactoryTwin.exe -exportPortfolio`로 결과를 Captures 하위에 새로 생성한다. 첫 실행에서 숨겨진 창을 캡처하지 못해 별도 렌더 타깃에 HUD를 합성하도록 고쳤다. 재시험에서 이미지 11장, frames.csv, performance.txt, 정상 종료와 로그를 확인했다.
- 다음은 공정 원인 추적, 진로 표시와 실제 선택에 따라 달라지는 추가 과제를 검증하고 한 번에 실행할 수 있는 배포 묶음과 증거 자료를 정리하는 것이다. Unity 빌드가 자동 변경한 템플릿 설정은 최종 빌드 후 대조한다.
