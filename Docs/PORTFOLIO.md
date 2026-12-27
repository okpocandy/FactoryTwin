# FactoryTwin 포트폴리오 근거 장부

최종 소개에 사용할 수 있는 구현, 재현 방법, 측정치, 한계와 출처를 보존한다. 기획서의 예시 수치를 실측값으로 사용하지 않는다. 기능을 소개할 때 해당 커밋의 코드와 실행 장면을 함께 확인한다.

[7쪽 사례 연구](../output/pdf/FactoryTwin-Portfolio.pdf) · [검증 결과와 영상 순서](Evidence/READ-ME.txt) · [실행 안내](PLAY.txt) · [수치가 나온 테스트](Evidence/model-checks.txt)

## 지원 분야별 구성

| 대상 | 시연 순서 | 근거로 남길 것 |
|---|---|---|
| 산업용 Unity 개발 | 설비 연동 → 생산 상태 추적 → 정체 원인 확인 → 운영안 비교 | 데이터 계약, 재접속 시험, 물류와 생산 수량 일치, 비교 전후 수치 |
| 게임 클라이언트 개발 | 첫 주문 → 현장 탐색 → 판단에 따른 결과 변화 → 정산과 재시도 | 조작·HUD, 상태 전이, 경로와 기구학, 데이터 기반 미션, 실행 성능 |

### 채용 공고에서 고른 시연 기준

아래 공고는 직무의 기술 요구를 비교한 사례다. 인턴·경력직과 마감 공고를 포함하며, 현재 모집 중인 포지션 목록이나 특정 연차의 지원 자격을 뜻하지 않는다.

| 참고한 공고 | 확인한 업무와 적용 방법 |
|---|---|
| [아이지 Unity 3D 인턴](https://zighang.com/recruitment/9fdef840-957d-45e1-9096-c225bfa5ef3d) | 스마트팩토리와 디지털 트윈 콘텐츠 업무에 맞춰 [공장 전체](Evidence/03-floor.png)에서 [검사 불량](Evidence/11-reject.png)까지 시점을 바꾼다. |
| [엔시스 Unity 3D 개발](https://zighang.com/recruitment/5eb6d557-32d8-48ca-9b98-40c65dc3764f) | 시뮬레이션, 사용자 조작과 데이터 연동을 함께 보여준다. [WebSocket 재연결 시험](../Tools/Verification/VerifyLink.cs)을 제시하고 실물 PLC 연동 경험과 구별한다. |
| [데브시스터즈 게임 클라이언트](https://www.wanted.co.kr/wd/338712) | Unity·uGUI·C#과 게임 구조 설계를 보여 주기 위해 공정 모델, 미션 규칙, 화면과 저장을 나눈 경계를 설명한다. |
| [도파민팩토리 클라이언트](https://dopaminefactory.ninehire.site/job_posting/xSnfIyrw?lang=en) | 최적화·디버깅과 Unity 도구 제작에 대응하는 근거로 [워크숍 임포터](../Assets/FactoryTwin/Editor/WorkshopImporter.cs)와 [독립 빌드 검증](../Tools/Verification/VerifyExport.ps1)을 시연한다. 이 프로젝트에서 성능을 측정한 플랫폼은 Windows다. |

**디지털 트윈 지원용 소개**　가상 조립 공장을 0.1초 간격으로 계산하고 3D 설비, 제품 이력, 관제 지표에 연결했다. 체결기가 정지한 동일한 상태에서 네 가지 운영안을 비교하고 정비 시점과 출하량이 어떻게 달라지는지 추적했다.

**게임 클라이언트 지원용 소개**　플레이어가 생산 속도, 품질, 배차와 투자를 바꾸는 운영 게임이다. 같은 주문을 받아도 운영 조건에 따라 납기 실패와 추가 이익이 갈리도록 구성했다. 8개 계약의 성공·실패, 추가 주문과 저장 복구를 회귀 테스트로 확인했다.

## 작성 원칙

- 각 기술 항목에 문제, 선택 근거, 구현 파일, 관찰한 결과, 재현 조건, 남아 있는 한계를 추가한다. 출처가 있는 외부 자료와 자체 제작 자료를 구별한다.
- 원본 캡처에는 실행한 모드·시점·해상도를 기록한다. 성능은 에디터와 플레이어를 구별한다. 실제 장비 통신이나 공장 개선 실적으로 표현하지 않는다.
- 최종 이력서에서는 사용자가 결정한 디자인·기획, 구현에 사용한 AI 지원, 직접 검토·변경한 범위를 사실대로 적는다.

## 검증 기록

**기준점**　초기 Unity URP 프로젝트. 게임 기능 검증 전이다. 버전과 도구 확인은 [진행 기록](../PROGRESS.md)에 있다.

### 1 · 출하와 생산이 어긋나는 원인 재현

포장 완료와 상차 완료를 별도 상태로 관리한다. 상차까지 운반차가 보유한 수량을 추적한다. 입고 수량은 미사용 키트와 공급 중 물량, 투입량의 합이다. 투입량은 공정 중 제품, 격리품, 출하 대기, 운송 중 제품과 누적 출하의 합이다. [Plant](../Assets/FactoryTwin/Simulation/Plant.cs)의 100 ms 단위 계산에 이 두 보존식을 매번 검사한다.

[PlantLayout](../Assets/FactoryTwin/Simulation/PlantLayout.cs)은 정적 일방통행 경로에서 A*로 다음 노드를 미리 구한다. 진입 시 앞차가 출발점과 도착점을 완전히 비울 때까지 기다린다. 물리 충돌이나 동적인 장애물 회피를 검증한 것은 아니다.

[자동 시험](../Tests/FactoryTwin.Checks/Program.cs)에서 동일한 초기 상태로 가상 1시간을 실행했다. 기본 운전, AGV 두 대, 각 3개 적재 기준이다. 균형 배차 382대, 공급 우선 379대, 출하 우선 386대를 출하했다. 각각 총 대기 시간은 99.5초, 212.2초, 143.1초다. 배차 정책에 따라 결과가 달라지는 예시이며 다른 조건의 최적 정책은 별도로 실험한다.

첫 계약은 절전 유지 시 9대로 실패하고 표준 전환 시 137.5초에 11대로 성공했다. 8개 계약 모두 입력에 따른 성패 차이를 확인했다. 고장 및 불량 패턴은 비교를 위해 고정했다. 가상 설비의 전력 모델과 OEE는 게임용 추정 지표다. OEE는 체결기 정지 시간을 제외한 가용 비율, 이상 주기 6초를 기준으로 한 검사 처리 성능, 검사 양품률의 곱으로 계산한다.

### 2 · 제조 현장 구성

[WorkshopImporter](../Assets/FactoryTwin/Editor/WorkshopImporter.cs)는 색상 설계 파일에서 40 × 28 m 공장의 부재를 생성한다. 정적 형상은 임포트 시 구역과 도장별로 결합한다. 물류 도색에는 운반차 경로 좌표를 재사용한다. 원본에 포함되는 것은 C# 생성 규칙, 팔레트, Unity 씬과 메타 파일이다. 기계 외장, 트러스, 문자, 랙, 콘크리트 질감과 반사 환경은 이 프로젝트용으로 만들었다. CAD 실측 자료를 사용하지 않았다.

첫 렌더에서 철골 그림자가 없어 기계가 평면적으로 보였다. 철골은 그림자를 드리우고 벽과 지붕은 통과광을 허용하도록 분리했다. 실내의 색온도 차이를 두 방향광과 반사 환경으로 표현했다. 정적 메시 수는 실제 드로 콜 수와 다르다.

### 3 · 필터 조립 로봇의 역기구학

[ArmKinematics](../Assets/FactoryTwin/Simulation/ArmKinematics.cs)에서 손목 중심을 구한 뒤 회전대와 평면 2링크, 구형 손목의 X-Z-X 회전을 차례로 푼다. 작업대 앞쪽의 팔꿈치가 위로 향하는 해를 고정해 자세 반전을 억제했다. 경유점 사이 위치는 5차 보간하고 자세는 쿼터니언으로 보간한다. [RobotRig](../Assets/FactoryTwin/Presentation/RobotRig.cs)의 실제 관절 계층에 여섯 각도를 각각 적용한다.

집기부터 복귀까지 같은 간격으로 1,001개 자세를 검사했다. 독립적인 .NET FK 계산 결과와 Unity 계층에서 측정한 끝점 오차는 모두 0.001 mm 미만이었다. 이는 수치 구현의 일관성을 검증한 값이다. 실기 정밀도, 모든 역해, 물리적 접촉, 모터 토크나 충돌 안전성은 평가하지 않았다.

### 4 · 운영 판단과 저장 복원

하나의 FactoryTwin 씬에서 가상 설비 관제·커리어·샌드박스를 전환한다. uGUI와 Input System을 사용하며 카메라와 UI를 분리했다. 관제는 과거 초 단위 상태를 최대 121개 보관한다. 운영안 비교에서는 같은 시점에 복제한 공장에서 최대 90초를 계산하고 선택한 명령만 원본에 적용한다.

[Play 검증 도구](../Tools/Verification/VerifyPlay.cs)는 실제 게임 저장 경로를 대체한 테스트 폴더에 버전이 있는 JSON을 쓴다. 보통 운전 416틱에 저장해 같은 상태를 복원했고, 성공 후 재시작하면 0대에서 다시 시작해 무대응 실패가 재현됐다. 기본 파일을 손상시킨 뒤 백업에서 해금 기록도 복구했다. 에디터 실행과 독립 실행 파일 검증은 별도 항목이다.

**의존 자료**　Unity 기본 URP 템플릿, com.unity.ugui의 TextMesh Pro 필수 리소스와 동봉 라이선스를 유지한다. 한글은 Windows 맑은 고딕, 표제는 Bahnschrift를 실행 시 읽는다. 시스템 폰트 파일을 게임과 함께 배포하지 않는다. 배포 ZIP의 Licenses에는 Liberation Sans와 사용한 .NET 및 ASP.NET Core 런타임의 원본 고지문을 포함한다.

### 5 · 별도 프로세스와 양방향 동기화

[서버](../Server/FactoryTwin.Server/Program.cs)는 로컬 루프백 주소에서만 동작한다. WebSocket으로 100 ms마다 상태를 전송한다. 서버는 여러 명령을 공장 시계와 같은 잠금에서 처리한다. Unity의 [DeviceLink](../Assets/FactoryTwin/Game/DeviceLink.cs)는 수신 데이터 조각을 조립하고 프로토콜·배열·인덱스를 확인한 뒤 최신 상태를 갱신한다. 명령마다 순번과 수락 여부를 확인한다.

에디터 관제 시험에서 서버 종료 후 서로 다른 시점의 2회 조회 모두 128.4초에 고정됐다. 서버를 다시 실행하면 수동 재접속 없이 세션이 전환되고 이전 이력을 비운다. 서버 재개 후 명령 응답도 확인했다. 실험용 웹소켓이며 공장망의 보안·이중화·PLC 호환성을 입증하지 않는다.

### 6 · 자동 시연과 증거 수집

[Showcase](../Assets/FactoryTwin/Game/Showcase.cs)는 실제 계약을 시작하고 명령을 내려 정산과 복구를 시연한다. 별도 시연용 결과 화면은 없다. 가려진 Windows 창에서 화면 캡처가 누락되는 현상은 카메라 렌더 타깃에 uGUI를 함께 제출하는 방식으로 해결했다. `-factoryTour`는 체험용, `-exportPortfolio`는 캡처 후 종료용 실행 인수다.

첫 성공한 독립 실행 시험의 54.01초 동안 4,777프레임, 평균 88.5 fps, 프레임 간격 p95 11.13 ms. Unity 6000.7.1f1, Windows, RTX 4070 Ti, 1600 × 900, 목표 90 fps, 수직 동기화 해제. PNG 저장을 포함한 한 번의 시연 기록으로 다른 하드웨어나 장시간의 성능을 보장하지 않는다.

### 7 · 현재 관측치와 미래 가정 분리

[LineAnalysis](../Assets/FactoryTwin/Simulation/LineAnalysis.cs)는 최근 30초의 누적 카운터 차이로 지연 시간을 비교한다. 후속 공정을 가장 오래 기다린 지점은 원인 설비와 다를 수 있다. 원인은 이벤트와 설비 상세에서 추적한다. 옆의 예측 영역은 현재 정책을 유지할 때 향후 최대 45초의 첫 출하·재고 0·대기대 만재 시각을 보여 준다. 중간에 계약이 끝나면 예측도 멈춘다. 151개 시점에서 별도 진행한 결과와 대조했다.

[MotionGuides](../Assets/FactoryTwin/Presentation/MotionGuides.cs)는 로봇 끝점의 계획 경유점과 운반차의 목적지까지의 예정 경로를 3D에 표시한다. 운반차가 실제 배타적으로 예약하는 구간은 현재 이동 중인 한 구간이다.

### 8 · 같은 시점에서 선택별 수익 비교

[회귀 시험의 CheckOffers](../Tests/FactoryTwin.Checks/Program.cs)에서 2번 계약을 40초까지 진행하고 정비한 뒤 66초에 상태를 복제했다. 이때 수락과 운전 결정을 바꾸었다. 수치는 실제 원가와 무관한 게임 내 금액이다.

| 66초에 내린 결정 | 출하 / 목표 | 순수익 |
|---|---|---|
| 기본 계약 유지 | 13 / 12대 | 590만 원 |
| 추가 주문만 수락 | 16 / 17대 | −60만 원 |
| 추가 주문 수락, 출하 우선·고속·정밀 공정 | 18 / 17대 | 1,020만 원 |

최초에 추가 목표를 15대로 설정하니 표준 운전으로도 달성했다. 17대로 조정하여 같은 초기 상태에서 주문을 수락할지, 운전 조건도 함께 바꿀지가 결과에 영향을 주게 했다. 시점·제어 순서를 바꾸면 출하 묶음과 도착 시각도 바뀐다.

### 9 · 한 대의 제품을 끝까지 추적하기

[제품 이력 모델](../Assets/FactoryTwin/Simulation/Traceability.cs)은 제품별 시각을 0.1초 단위로 보관한다. 생산 순서가 유지되는 단일 라인에서 먼저 포장한 제품을 먼저 상차하고, 차량이 도크에서 하역할 때 해당 운반차에 배정된 제품만 출하 처리한다. 장시간 관제 중에는 최근 64대만 남긴다. 원격 패킷·이력 재생·커리어 저장·실험 복제본에도 같은 이력을 넣는다.

표준 모의 운전의 FT-0004는 18.1초에 투입되어 45.6초에 검사를 통과했고 운반차 01이 78.0초에 적재한 뒤 82.1초에 출하했다. FT-0011은 104.3초에 불량 판정을 받아 포장과 출하 기록이 없다. 시작 조건과 운전 설정이 바뀌면 시각도 바뀐다. 대기와 적재가 같은 틱인 실제 시험 사례를 회귀 검증에 반영했다.

### 10 · 실행본에서 달라진 유리와 관제실

[관제실 콘솔](../Assets/FactoryTwin/Presentation/ControlDesk.cs)은 메인 화면과 같은 스냅샷의 수량과 양품률을 표시한다. 에디터에서 보이던 유리 너머 설비가 Windows 빌드에서는 가려졌다. [GuardGlass](../Assets/FactoryTwin/Presentation/GuardGlass.shader)에서 투명 패스, 알파 혼합, 시선 각도와 환경 큐브맵 반사를 명시했다. 실행본 관제실 시점에서 라인과 모니터가 모두 보이는지 확인했다. [Unity URP 셰이더 구조](https://docs.unity3d.com/6000.0/Documentation/Manual/urp/writing-shaders-urp-basic-unlit-structure.html)와 [Blend](https://docs.unity3d.com/6000.0/Documentation/Manual/SL-Blend.html)를 참고했다.

[RecordTour](../Tools/Verification/RecordTour.cs)는 에디터에서 공장 시계와 카메라에 초당 30프레임의 같은 간격을 공급하고 [MediaEncoder](https://docs.unity3d.com/kr/6000.0/ScriptReference/Media.MediaEncoder.html)로 렌더링 결과와 기계음을 기록한다. [FFmpeg](https://ffmpeg.org/ffmpeg-bitstream-filters.html#h264_005fmetadata)로 색상 메타데이터와 음량, 한국어 자막을 정리했다. 실시간 처리 성능은 Windows 실행본에서 따로 측정한다.

### 11 · 전경과 근접 화면의 가독성

전체 시점에서 도크가 화면 밖으로 나가는 문제를 두 구역의 월드 좌표를 뷰포트에 투영해 검증했다. [InspectionRig](../Assets/FactoryTwin/Presentation/InspectionRig.cs)는 화면이 좁으면 원근 카메라 거리를 늘린다. 3가지 화면 비율에서 좌우 도크 외측 상단이 화면 안에 존재한다. 격자 펜스와 롤러의 계단 현상을 줄이기 위해 [Unity의 안티앨리어싱 방식](https://docs.unity3d.com/6000.7/Documentation/Manual/urp/anti-aliasing.html)을 비교했다. 게임은 TAA를 사용한다. 캡처는 같은 프레임을 두 번째로 그리므로 이전 화면을 참조하지 않는 SMAA와 초과 표본 추출을 함께 사용한다.

자동 시연 저장 직후 숨겨진 창이 남은 사례가 있어, 내보내기의 [백그라운드 실행](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/Application-runInBackground.html)을 [종료 요청](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/Application.Quit.html)까지 유지하도록 고쳤다. 검증은 파일 개수, 제품 기록과 실제 종료 코드를 함께 확인한다.

### 12 · 첫 계약의 실측과 근거

[Windows 실행본의 시점별 기록](Evidence/frames.csv)에서 [정산 화면](Evidence/12-result.png)은 1,377틱이다. 1초 동안 절전 운전 후 표준으로 전환해 목표 11대를 137.7초에 달성했다. 처음부터 표준 운전을 지시한 공정 단위 시험의 137.5초와 조건이 다르다. [제품 18대 기록](Evidence/products.csv)에서 투입 18 = 출하 11 + 대기 2 + 공정 중 4 + 격리 1이다. 화면의 양품률은 13 / 14를 백분율로 바꿔 소수점 아래를 버린 92%다.

- [FT-0001](Evidence/08-trace.png)은 투입 0.1초, 검사 20.6초, 포장 26.4초, 대기 28.5초, 적재 59.7초, 출하 63.8초다. 전체 63.7초 중 운반차를 기다린 시간은 31.2초다. [FT-0011](Evidence/11-reject.png)은 104.6초에 불량으로 격리했다.
- 별도로 [고장 재현](Evidence/13-fault.png) 후 [운영안 비교](Evidence/14-forecast.png)에서 90초간 예상 추가 출하가 현 상태 유지 3대, 체결기 정비 7대였다. [복구 화면](Evidence/15-recovery.png)은 8초 정비가 끝난 뒤 찍었다. 이 장면은 90초 전체의 실측이 아니다.
- [추가 주문 화면](Evidence/17-offer.png)에서 [기본 계약](Evidence/18-base.png), [설정 유지](Evidence/19-extra.png), [운전 조정](Evidence/20-adjusted.png)을 비교한다. [결정별 CSV](Evidence/decisions.csv)에 출하량과 순수익을 남겼다.
- [성능 기록](Evidence/performance.txt)은 RTX 4070 Ti 기준 1600 × 900, 54초, 4,748프레임, 평균 87.9 fps, 프레임 간격 95백분위 11.12 ms다. 화면과 KPI가 포함된 실행본의 자동 시연 1회 기록이다. 7A의 초기 빌드 값과 섞지 않는다.

### 13 · 캐시가 없는 첫 실행

작업하던 PC에서 정상인 프로젝트도 소스만 새 경로로 가져오면 다르게 동작했다. `aa54687`을 별도로 추출해 처음 임포트하자 공장 재질 생성 시점에 URP Lit 셰이더를 찾지 못했고 `LineA.workshop`이 비어 있었다. [임포터](../Assets/FactoryTwin/Editor/WorkshopImporter.cs)에서 [셰이더 의존성을 미리 선언](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/AssetImporters.ScriptedImporter.GatherDependenciesFromSourceFile.html)하고 경로를 지정해 불러오도록 고쳤다. 수정 커밋은 `3f599a8`이다.

빈 캐시에서 같은 절차를 다시 실행했다. 고정 메시 177개와 재질 27종 및 씬 참조가 모두 유효했다. Play 검증과 독립 Windows 빌드, 실행·종료가 통과했다. 두 실행에서 [제품 이력](Evidence/products.csv)은 바이트 단위로 같았다. 실시간 시연은 프레임 경계에 따라 캡처 시각이 조금씩 달라진다. [이력 화면](Evidence/09-replay.png)은 1초 단위로 저장한 상태를 사용해 67초와 66초가 표시됐다. 15개 화면의 양품·출하 수와 양품률은 모두 일치했다. 재현을 확인할 때는 캡처 이미지 자체와 공장 계산 결과를 구분한다.

## 재현 절차

공정 모델과 Windows 빌드 절차는 [루트 문서](../README.md)를 따른다. 다음 PowerShell 함수는 Unity CLI 1.4.0에서 실행할 파일과 진입점만 바꾼다. 루트에서 FactoryTwin 씬을 열고 Play 첫 화면을 유지한다. CLI 호출 중 편집기 시간이 멈추는 환경에서는 에디터를 전면에 둔다.

```powershell
function Invoke-FactoryVerification([string]$Suite, [string]$Task) {
    unity command script run --file "Tools/Verification/$Suite.cs" --entry "$Suite.$Task" --timeout 120 --project-path . --format json -- --timeout 105
}
Invoke-FactoryVerification VerifyPlay Run
```

1. **통신**　실제 조작 중인 세션과 구분해 새 모의 서버를 시작한다. `Invoke-FactoryVerification VerifyLink Run`을 실행한다. 에디터 Play 상태를 유지하며 해당 서버만 종료하고 `Invoke-FactoryVerification VerifyLink Loss`를 실행한다. 서버를 새로 시작하고 `Invoke-FactoryVerification VerifyLink Recover`를 실행한 뒤 시험 서버를 종료한다. 두 세션 ID가 달라야 하며 명령 적용과 이력 초기화를 확인한다.
2. **Windows 자료**　`./Tools/Verification/VerifyExport.ps1`으로 실행 화면 원본 PNG 15장, 시점과 제품 CSV, 성능 기록을 만든다. `-Graphics D3D11 -Width 1280`, `-Graphics D3D12 -Width 1920`으로 다른 설정을 시험할 수 있다. 기본 실행 결과는 Player/Captures 폴더에 날짜별로 생긴다.
3. **결정별 자료**　`Invoke-FactoryVerification RecordTour Evidence`로 `Artifacts/Decisions`에 16~20번 화면과 decisions.csv를 만든다. 계약 상태를 따로 복제해 기존 커리어는 건드리지 않는다.
4. **영상**　첫 화면에서 `Invoke-FactoryVerification RecordTour Run`으로 60초 원본을 만든다. `./Tools/Distribution/FinalizeMovie.ps1 -FFmpeg <실행파일경로>`로 [한국어 자막](FactoryTwin-Tour.srt)과 소리를 묶고 전체 디코딩을 시험한다. `Invoke-FactoryVerification RecordTour Check`로 16개 시점의 재생을 확인한다. 이 작업에는 [imageio-ffmpeg 0.6.0](https://pypi.org/project/imageio-ffmpeg/0.6.0/)에 들어 있는 FFmpeg 7.1을 사용했다. 도구 자체는 게임에 포함하지 않았다.
5. **자료 고정**　새 수치를 기존 기준과 비교한 뒤 이 문서와 [Evidence](Evidence)를 함께 갱신한다. 화면 번호와 CSV 이름을 유지한다. 새 미션이나 배차 규칙을 넣었다면 [Portfolio.py](../Tools/Distribution/Portfolio.py)의 수치 검증과 본문도 대조한다.
6. **사례 연구**　Windows에서 맑은 고딕·Segoe UI·Consolas와 ReportLab 4.4.9를 갖춘 Python으로 `./Tools/Distribution/PackagePortfolio.ps1 -Python python -PdfOnly`를 실행한다. 영상과 자막이 준비되면 `-PdfOnly` 없이 실행해 전체 자료를 ZIP으로 묶는다. 7쪽의 한글, 그래프와 수치를 다시 검토한다. 이 도구는 실행·개발에 필수인 패키지와 분리되어 있다.

## 구현 근거를 설명할 때

- **기구학**　유효 해 중 자세가 뒤집히지 않는 조립용 해를 선택한다. 관절 한계와 궤적 샘플의 수치 오차를 확인한다. 충돌, 관절 토크, 실물 작업 정밀도를 증명하는 데 이 수치를 쓰지 않는다.
- **로컬과 외부 상태**　로컬 모드와 별도 서버가 같은 규칙을 사용한다. 연동 중에는 서버가 보낸 상태가 기준이다. 이력과 비교 화면을 열어 둔 동안 서버는 계속 진행하므로 비교 시점과 명령 시점을 구분한다.
- **자기소개에 남길 정보**　사용자가 선택한 복합 포트폴리오 방향, 현실적인 제조 현장과 uGUI, AI가 지원한 구현·검증·문서 작업을 구분한다. 직접 구현 또는 개선한 범위와 날짜는 이후 커밋을 근거로 보완한다. 개인 경력, 팀 규모, 매출·사업 효과를 추정해 쓰지 않는다.

개발 과정에서 Unity CLI의 프로젝트·연동 안내와 Pipeline의 연결, 에디터 수명 주기, 스크립트, 컴파일·빌드, 런타임, 캡처 문서를 참고했다. Unity 플러그인의 게임 제작 가이드에서는 현장 표현·조명·카메라·메뉴·플레이 흐름·효과음·화면 평가를, URP와 UI 가이드에서는 후처리와 uGUI 캔버스·입력·스케일링을 참고했다.
