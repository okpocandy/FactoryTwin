# FactoryTwin

소형 공기청정기 조립 공장을 운영하는 **Unity 3D 관제 시뮬레이터와 운영 게임**이다. 물류가 왜 멈췄는지 제품 번호로 추적하고, 같은 공장에서 여러 대응을 시험한 뒤 더 나은 조건으로 납기를 맞춘다. 6축 로봇은 필터 조립을 자동으로 수행한다.

![실제 게임의 필터 조립 셀과 물류 통로](Docs/Evidence/16-assembly.png)

[포트폴리오 PDF](output/pdf/FactoryTwin-Portfolio.pdf) · [실행 안내](Docs/PLAY.txt) · [기획과 참고 사례](GAME_DESIGN.md) · [개발 계획](ROADMAP.md) · [개발 기록](PROGRESS.md) · [작업 목록](TODO.md) · [기술 근거와 회고](Docs/PORTFOLIO.md)

## 바로 실행하기

**Windows x64**에서 배포 ZIP을 모두 풀고 `Player/FactoryTwin.exe`를 실행한다. 현재 작업 폴더에서는 `Builds/FactoryTwin-Windows/Player/FactoryTwin.exe`에 있다. 한국어 표시를 위해 맑은 고딕이 설치된 환경을 권장한다. 기본 모드는 서버 없이 작동한다.

| 해볼 일 | 시작 방법 |
|---|---|
| 60초에 전체 보기 | 첫 화면 오른쪽 위 **자동 시연 60초**를 누른다. 클릭하면 종료한다. 진행 중인 커리어는 유지한다. |
| 공장 관제 | **실시간 관제 시작** → **운영**에서 체결기를 정지시킨다. 경보를 누르고 **운영안 비교**에서 정비를 적용한다. |
| 첫 계약 | **커리어** → **첫 출하** → **운영**에서 절전을 표준으로 바꾼다. 148초 안에 양품 11대가 도크에 내려야 한다. |
| 생산 조건 실험 | **샌드박스**에서 증설과 고장, 복구, 배차를 바꿔 본다. **분석**은 현재 설정의 45초 예측, **운영안 비교**는 최대 90초의 분기 실험이다. |
| 외부 프로세스 연동 | 같은 PC에서 `Server/FactoryTwin.Server.exe`를 먼저 실행하고 **실시간 관제**의 **서버 연결**을 누른다. 종료는 해당 서버 창에서 Ctrl+C다. |

키 1~5는 전체·자유·현장·추적·관제실이다. WASD로 이동하고 마우스 오른쪽 드래그로 회전한다. 휠로 확대·축소하고 휠 드래그로 이동한다. Tab은 다음 설비, Space는 정지·재개, H는 화면 정보 숨김, Esc는 뒤로 가기다. **표준·고속**은 생산 정책이고 **1x·2x·4x**는 시뮬레이션 시간 배율이다.

진행 중인 커리어 한 건을 자동 저장한다. 새 계약은 진행 중인 교대를 대체한다. 저장 폴더는 `%USERPROFILE%\AppData\LocalLow\FactoryTwin\FactoryTwin`이며 사용자 지정 제품 CSV는 그 아래 `Reports`에 생긴다. **교대 이어하기**는 실행 중이던 커리어가 있을 때 나타난다.

## 두 직무에서 보여 줄 장면

| 산업용 Unity · 디지털 트윈 | 게임 클라이언트 |
|---|---|
| ![관제실의 모니터와 실제 3D 라인](Docs/Evidence/07-control.png) | ![기본 납기 안에 추가 물량을 받을지 결정하는 화면](Docs/Evidence/17-offer.png) |
| [제품 이력](Docs/Evidence/08-trace.png)에서 FT-0001의 포장과 출하 시각을 구별한다. [고장 시나리오](Docs/Evidence/14-forecast.png)에서 현재 유지와 정비를 비교한다. | [같은 공장 시점에서 내린 세 결정](Docs/Evidence/decisions.csv)을 비교한다. 추가 주문만 받으면 한 대가 부족하고, 출하 우선·고속·정밀 공정을 함께 선택하면 18대를 출하한다. |

- 공정 모델은 0.1초마다 입고 → 필터 조립 → 체결 → 비전 검사 → 포장 → AGV 운송 → 도크 하역을 계산한다. 제품별 이력은 최근 64대, 화면 이력은 최대 121개 시점이다.
- 계약 8개와 추가 주문 7개가 있다. 기본 계약의 제한 시간을 합치면 1배속 기준 28분 35초다. 조기 달성·재도전·게임 속도와 메뉴 이용에 따라 실제 플레이 시간은 달라진다.
- 가상 설비 기반의 디지털 트윈 프로토타입이다. 실제 공장·PLC 연동, 로봇의 토크·하중 및 안전 인증, 실측 예측 정확도 검증은 수행하지 않았다.

## 소스에서 시작하기

이 README가 있는 폴더를 Unity Hub에서 연다. 하위에 같은 이름의 기존 폴더가 있어도 **Assets, Packages, ProjectSettings가 함께 있는 루트**를 선택한다. Unity **6000.7.1f1**, URP 17.7.0, Input System 6.7.0, uGUI 2.7.0이 기준이다. [FactoryTwin 씬](Assets/Scenes/FactoryTwin.unity)을 열고 Play를 누른다. [LineA.workshop](Assets/FactoryTwin/LineA.workshop)이 임포트될 때 설비 메시와 재질이 생성된다. 운반차, 로봇 관절, 제품과 HUD는 Play에서 작동한다.

| 코드 | 책임 |
|---|---|
| [Simulation](Assets/FactoryTwin/Simulation) | Unity와 .NET 서버가 공유하는 공정, 물류, 로봇 기구학, 계약, 이력과 예측 |
| [Game](Assets/FactoryTwin/Game) | 앱 상태 전환, 저장·백업, 설비 통신과 시연 |
| [Presentation](Assets/FactoryTwin/Presentation) · [Editor](Assets/FactoryTwin/Editor) | 3D 설비 모델, 동작, 카메라, 기계음과 임포터 |
| [UI](Assets/FactoryTwin/UI) | uGUI 메뉴, 조작, KPI, 경보, 이력과 비교 화면 |
| [Server](Server/FactoryTwin.Server) | 루프백 WebSocket 모의 설비 서버. `ws://127.0.0.1:48761/plant`, 프로토콜 2 |
| [Tests](Tests/FactoryTwin.Checks) · [검증 도구](Tools/Verification) | 독립 공정 회귀, 에디터 플레이, 통신과 Windows 실행 검증 |

### 개발과 검증

.NET 11 SDK를 설치한 개발 환경에서 루트의 PowerShell로 실행한다. 배포된 게임과 서버 실행에는 SDK가 필요 없다.

```powershell
dotnet run --project Tests/FactoryTwin.Checks -c Release
dotnet run --project Server/FactoryTwin.Server -c Release
```

두 번째 명령은 모의 서버를 실행한다. 커리어와 샌드박스는 로컬 모드다. 연결 중 메뉴·분석 창을 열어도 서버의 시간이 흐르므로 고정된 조건을 비교하려면 먼저 Space로 정지한다.

에디터 Play의 첫 화면에서 Unity CLI와 프로젝트에 설치된 Pipeline으로 실행한다. `VerifyPlay`는 별도의 테스트 저장 경로를 사용한다.

```powershell
unity command script run --file Tools/Verification/VerifyPlay.cs --entry VerifyPlay.Run --timeout 120 --project-path . --format json -- --timeout 105
```

[검증 목록과 결과](Docs/Evidence/READ-ME.txt) · [모델 시험 로그](Docs/Evidence/model-checks.txt) · [서버 재접속과 시연 재현](Docs/PORTFOLIO.md#재현-절차)

### Windows 빌드와 자료 제작

Unity에서 Windows x64로 `Assets/Scenes/FactoryTwin.unity`만 활성화한 뒤 `Builds/FactoryTwin-Windows/Player/FactoryTwin.exe`로 빌드한다. 이 프로젝트에는 해당 씬과 설정이 저장돼 있다. 다음 명령은 별도 프로세스용 서버를 함께 패키징한다.

```powershell
dotnet publish Server/FactoryTwin.Server/FactoryTwin.Server.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=false -p:PublishTrimmed=false -o Builds/FactoryTwin-Windows/Server
./Tools/Verification/VerifyExport.ps1
./Tools/Distribution/PackageWindows.ps1
```

`Builds/`는 Git에서 제외한다. 배포물은 `FactoryTwin-Windows.zip`, `FactoryTwin-Tour.mp4`, `FactoryTwin-Tour.srt`, `FactoryTwin-Portfolio.zip`이다. PDF와 실행 근거는 Git에 보관한다. 게임 개발 재개 시 [최신 인수인계](PROGRESS.md)와 [남은 작업](TODO.md)을 먼저 확인한다.
