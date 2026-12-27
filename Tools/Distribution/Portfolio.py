"""Build the Korean case study from the verified screenshots and CSVs in Docs/Evidence."""
import csv
import os
import re
import sys
from pathlib import Path

from reportlab.lib.colors import HexColor
from reportlab.lib.utils import ImageReader
from reportlab.pdfbase import pdfmetrics
from reportlab.pdfbase.ttfonts import TTFont
from reportlab.pdfgen.canvas import Canvas

ROOT = Path(__file__).resolve().parents[2]
PRINT_DIR = ROOT / "tmp" / "pdfs" / "embedded" if "--compact" in sys.argv else None
DATA = ROOT / "Docs" / "Evidence"
OUTPUT = ROOT / "output" / "pdf" / "FactoryTwin-Portfolio.pdf"
OUTPUT.parent.mkdir(parents=True, exist_ok=True)
for alias, font in {"K": "malgun", "B": "malgunbd", "L": "segoeui", "H": "segoeuib", "M": "consola"}.items():
    pdfmetrics.registerFont(TTFont(alias, str(Path(os.environ["WINDIR"]) / "Fonts" / (font + ".ttf"))))

W, H = 1280, 720
DARK, INK, MID, PALE, PAPER = "#0C202B", "#132E39", "#465F6A", "#B5CAD0", "#F4F7F6"
MINT, TEAL, LINE, WHITE, GOLD = "#5AE1CC", "#006D65", "#C4D2D2", "#FFFFFF", "#FFBC52"
RUST, SHADE = "#9C401E", "#264350"
doc = Canvas(str(OUTPUT), pagesize=(W, H), pageCompression=1, invariant=1, lang="ko-KR")
doc.setTitle("FactoryTwin | 스마트팩토리 운영 시뮬레이터")
doc.setAuthor("FactoryTwin")
doc.setSubject("Unity 기반 가상 공장 관제와 3D 운영 게임")
doc.setCreator("FactoryTwin | Tools/Distribution/Portfolio.py")


def records(name):
    with (DATA / name).open(encoding="utf-8-sig", newline="") as stream:
        return list(csv.DictReader(stream))


units = records("products.csv")
frames = records("frames.csv")
choices = records("decisions.csv")
stats = (DATA / "performance.txt").read_text(encoding="utf-8").strip()
checks = (DATA / "model-checks.txt").read_text(encoding="utf-8")
stats_match = re.search(r"(\d+) frames \| ([\d.]+) s \| mean ([\d.]+) fps \| p95 ([\d.]+) ms", stats)
if not stats_match or "1600x900" not in stats or "RTX 4070 Ti" not in stats:
    raise ValueError("Check the performance caption against the new run.")
samples, period, avg, p95 = stats_match.groups()
assert len(units) == 18 and len(frames) == 15 and "PASS | 541,167 checks" in checks
assert sum(bool(r["shipped_s"]) for r in units) == 11 and sum(r["inspection"] == "OK" for r in units) == 13
assert sum(bool(r["queued_s"]) and not r["loaded_s"] for r in units) == 2
assert units[10]["inspection"] == "NG" and units[10]["inspected_s"] == "104.6" and not units[10]["boxed_s"]
assert [r["net_10000_krw"] for r in choices] == ["590", "-60", "1020"]
assert [r["delivered"] for r in choices] == ["13", "16", "18"]
assert frames[11]["tick"] == "1377" and units[0]["lead_s"] == "63.7"


def rect(x, y, w, h, color):
    doc.setFillColor(HexColor(color))
    doc.rect(x, H - y - h, w, h, fill=1, stroke=0)


def line(x1, y1, x2, y2, color=LINE, width=1):
    doc.setLineWidth(width)
    doc.setStrokeColor(HexColor(color))
    doc.line(x1, H - y1, x2, H - y2)


def text(x, y, value, size, font="K", color=INK, width=None, align="left"):
    value = str(value)
    actual = pdfmetrics.stringWidth(value, font, size)
    if width and actual > width + 1:
        raise ValueError(f"Text {actual:.1f} > {width} on page {doc.getPageNumber()}: {value}")
    origin = x - (actual if align == "right" else actual * .5 if align == "center" else 0)
    if origin < -.1 or origin + actual > W + .1 or y > H:
        raise ValueError(f"Outside page: {value}")
    doc.setFillColor(HexColor(color))
    doc.setFont(font, size)
    doc.drawString(origin, H - y, value)


def paragraph(x, baseline, lines, width, color=MID, size=19, step=31):
    for i, value in enumerate(lines):
        text(x, baseline + step * i, value, size, "K", color, width)


def photo(number, x, y, w):
    path, = DATA.glob(f"{number:02d}-*.png")
    im = ImageReader(str(PRINT_DIR / (path.stem + ".jpg") if PRINT_DIR else path))
    iw, ih = im.getSize()
    assert iw * 9 == ih * 16
    doc.drawImage(im, x, H - y - w * 9 / 16, w, w * 9 / 16)


def top(section, title, dark=False):
    num = doc.getPageNumber()
    doc.bookmarkPage(f"p{num}")
    doc.addOutlineEntry(title, f"p{num}")
    rect(0, 0, W, H, DARK if dark else PAPER)
    fg, accent, sub = (WHITE, MINT, PALE) if dark else (INK, TEAL, MID)
    for k in range(3):
        line(55 + k * 7, 50, 60 + k * 7, 33, fg if k == 2 else accent, 4)
    text(88, 47, "FACTORYTWIN", 16, "H", fg)
    text(251, 47, section, 16, "M", accent)
    text(1226, 47, f"{num:02d}   /   07", 16, "M", sub, align="right")
    if num > 1:
        text(54, 118, title, 38, "B", fg, 1172)


def bottom(left, right, dark=False):
    color = PALE if dark else MID
    line(54, 655, 1226, 655, SHADE if dark else LINE)
    text(54, 689, left, 15, "K", color, 790)
    text(1226, 689, right, 15, "M", color, 450, "right")
    doc.showPage()


def label(x, y, name, dark=False):
    text(x, y, name, 16, "H", MINT if dark else TEAL)


# 1. One uninterrupted shot of the actual line, with HUD hidden.
top("PROJECT OVERVIEW", "FactoryTwin", True)
text(50, 223, "Factory", 100, "H", WHITE, 410)
text(50, 321, "Twin", 100, "H", MINT, 410)
text(56, 387, "스마트팩토리 운영 시뮬레이터", 27, "B", WHITE, 417)
paragraph(57, 447, ["공기청정기 조립 라인을 운영하며", "재고와 고장, 품질의 변화를 읽고", "트럭 출발 전까지 주문을 출하한다."], 407, PALE, 21, 35)
photo(16, 470, 135, 810)
text(127, 603, "UNITY 6.7  /  C#  /  URP  /  uGUI", 16, "M", MINT, 355)
line(57, 598, 110, 598, MINT, 3)
text(1225, 620, "가상 설비 관제  ·  현장 시점  ·  필터 삽입", 16, "K", PALE, 630, "right")
bottom("6축 조립 로봇  ·  무인 운반차 2대  ·  계약 8개  ·  추가 주문 7개", "WINDOWS x64    /    2026.12", True)

# 2. Data source, topology and transport.
top("01    /    DIGITAL TWIN", "입고부터 출하까지, 공장 전체를 한 화면에서")
photo(3, 54, 156, 721)
text(54, 589, "조립 라인 A", 20, "B", INK)
text(201, 589, "입고 도크에서 조립 라인을 지나 출하 도크까지 이동하는 제품을 추적한다.", 16, "K", MID, 600)
label(820, 181, "01     /     CLOCK")
text(820, 221, "0.1초 단위로 움직이는 공장", 24, "B", INK, 406)
paragraph(820, 260, ["C# 모델이 제품과 설비 상태를 계산한다.", "Unity는 같은 시점의 수량과 설비 ID를", "3D 현장과 uGUI에 반영한다."], 407)
line(820, 349, 1226, 349)
label(820, 388, "02     /     LIVE LINK")
text(820, 429, "로컬 실행과 서버 관제", 24, "B", INK)
paragraph(820, 468, ["별도 .NET 서버와 연결하면 WebSocket으로", "100 ms마다 상태가 도착한다. 통신이 끊기면", "마지막 수신 상태를 유지한다. 서버가 바뀌면", "새 세션의 이력만 표시한다."], 408, MID, 18, 30)
bottom("데이터는 자체 모의 설비에서 발생한다. 실제 PLC, 센서와 공장 제어기는 연결하지 않았다.", "PLANT.CS    /    DEVICELINK.CS")

# 3. Kinematics and transport.
top("02    /    AUTOMATION", "6축 로봇의 필터 삽입과 무인 운반차의 경로 제어", True)
for n, x in ((5, 54), (6, 658)):
    photo(n, x, 151, 568)
label(54, 508, "01     /     6-AXIS ARM", True)
label(658, 508, "02     /     AGV ROUTING", True)
paragraph(54, 551, ["역기구학으로 필터의 목표 위치와 방향에 맞는 여섯 관절각을", "구했다. 1,001개 자세에서 순기구학과 Unity 관절 계층의", "끝점 위치를 각각 목표와 대조했다."], 564, WHITE, 18.5, 30)
paragraph(658, 551, ["A*로 일방통행 경로를 미리 계산한다. 운반차는 앞차가", "이동 구간의 양 끝점을 모두 비울 때까지 기다린다.", "포장한 제품은 도크에서 내릴 때 출하 실적에 포함된다."], 568, WHITE, 18.5, 30)
bottom("두 검증의 최대 위치 오차는 각각 0.001 mm 미만이다. 가상 모델 내부의 수치 일치도다.", "ARMKINEMATICS.CS    /    PLANTLAYOUT.CS", True)

# 4. One product's timeline, measured on the standalone player.
top("03    /    TRACEABILITY", "양품은 13대인데, 왜 11대만 출하됐을까?")
photo(8, 54, 153, 610)
label(714, 179, "01     /     137.7 s")
text(714, 224, "정산 시점의 제품 18대", 27, "B")
paragraph(714, 269, ["검사에 합격한 13대 중 11대가 도크를 통과했다.", "두 대는 포장을 끝내고 운반차를 기다리고 있었다."], 506)
for i, (count, name, col) in enumerate([(11, "출하 완료", TEAL), (2, "출하 대기", INK), (4, "공정 중", MID), (1, "불량 격리", RUST)]):
    x = 714 + 128 * i
    text(x, 369, count, 45, "H", col)
    text(x, 400, name, 17, "B", col)
line(714, 424, 1226, 424)
paragraph(714, 458, ["FT-0011은 104.6초에 검사에서 탈락해", "포장과 출하 기록이 없다."], 509, MID, 18, 27)
text(54, 546, "FT-0001   /   첫 제품의 공정 이력", 20, "B", TEAL)
text(1226, 546, "투입부터 출하까지 63.7초 중 31.2초가 상차 대기 시간이었다.", 18, "K", MID, 735, "right")
events = [("투입", "released_s"), ("조립", "assembled_s"), ("체결", "fastened_s"), ("검사", "inspected_s"),
          ("포장", "boxed_s"), ("대기", "queued_s"), ("적재", "loaded_s"), ("출하", "shipped_s")]
line(95, 581, 1180, 581, LINE, 3)
line(870, 581, 1025, 581, TEAL, 4)
for i, (stage, key) in enumerate(events):
    x = 95 + 155 * i
    rect(x - 5, 576, 10, 10, TEAL)
    text(x, 618, f"{stage}   {units[0][key]}초", 16, "B", INK, 145, "center")
bottom(f"왼쪽 제품 추적 화면은 {int(frames[7]['tick']) / 10:.1f}초에 찍었다. 오른쪽은 첫 계약을 달성한 137.7초의 기록이다.", "PRODUCTS.CSV    /    TRACEABILITY.CS")

# 5. Four forecasts use the same snapshot and a fixed horizon.
top("04    /    WHAT IF", "체결기가 멈췄을 때, 어떤 조치가 출하량을 늘릴까?", True)
photo(14, 54, 156, 707)
label(800, 181, "90 s     /     SIMULATED SHIPMENTS", True)
text(800, 226, "다음 90초의 추가 출하량", 24, "B", WHITE)
for i, (name, value) in enumerate([("현재 유지", 3), ("체결기 정비", 7), ("출하 우선", 3), ("정밀 공정", 3)]):
    y = 268 + 55 * i
    col = MINT if i == 1 else PALE
    text(800, y + 13, name, 18, "B", col, 130)
    rect(926, y, 230, 14, SHADE)
    rect(926, y, 230 * value / 7, 14, MINT if i == 1 else "#6C929E")
    text(1223, y + 14, f"{value}대", 20, "B", col, align="right")
paragraph(800, 517, ["이 시점의 병목은 체결기였다. 정비를 선택하면", "8초 뒤 체결이 재개되고, 현 설정을 유지할 때보다", "4대를 더 출하할 것으로 계산됐다."], 429, WHITE, 17.5, 30)
paragraph(54, 594, ["현장 상태를 복제해 네 가지 조건으로 각각 계산했다.", "선택한 운영 명령만 현재 라인에 적용한다."], 698, PALE, 18, 29)
bottom("가상 설비의 체결기 고장을 재현했다. 실제 공장에 적용하려면 설비 데이터와 비교 검증이 필요하다.", "14-FORECAST.PNG    /    PLANT.CS", True)

# 6. Same decision, same initial state, three settlements.
top("05    /    GAME DESIGN", "납기는 그대로인데, 다섯 대를 더 받을까?")
photo(17, 54, 148, 534)
label(643, 178, "CONTRACT 02     /     BONUS ORDER")
text(643, 226, "추가 보상 430만 원, 목표 17대", 26, "B", INK, 507)
paragraph(643, 274, ["교대 시작 40초 후에 체결기 정비를 지시했다.", "66초에 추가 주문을 수락하면 출하 목표는 12대에서", "17대로 늘어나고 마감은 180초로 고정된다."], 575)
paragraph(643, 387, ["한 대라도 모자라면 기본 보상도 잃는다.", "현 설정의 예상 출하량은 16대다."], 507, TEAL, 20, 32)
table_x = [64, 762, 963, 1214]
for i, value in enumerate(["66초에 내린 결정", "출하 / 목표", "계약 결과", "순수익"]):
    text(table_x[i], 484, value, 16, "B", MID, align="right" if i else "left")
line(54, 498, 1226, 498, MID, 1.3)
labels = ["기본 계약 유지", "추가 주문 수락, 설정 유지", "추가 주문 수락, 출하 우선·고속·정밀 공정 적용"]
for i, (row, label_text) in enumerate(zip(choices, labels)):
    y = 529 + 43 * i
    if i == 2:
        rect(54, y - 29, 1172, 42, "#D9EFEB")
    values = (label_text, f"{row['delivered']} / {row['goal']}대", "달성" if row["result"] == "Won" else "미달",
              f"{int(row['net_10000_krw']):,}만 원")
    for j, value in enumerate(values):
        ink = TEAL if i == 2 else RUST if i == 1 and j > 1 else INK
        text(table_x[j], y, value, 19, "B" if i == 2 or j == 3 else "K", ink, 562 if j == 0 else 185, "right" if j else "left")
    if i < 2:
        line(54, y + 14, 1226, y + 14)
bottom("세 분기는 같은 스냅샷에서 시작했다. 금액은 게임 내 계약 보상에서 투자·정비비를 뺀 값이다.", "DECISIONS.CSV    /    CONTRACTS.CS")

# 7. Test conditions and scope.
top("06    /    VALIDATION", "실행본에서 확인한 성능과 검증 범위")
photo(7, 54, 153, 574)
text(54, 527, f"{avg} fps", 42, "H", TEAL)
text(295, 527, f"{p95} ms", 42, "H", TEAL)
text(54, 556, "평균 프레임률", 17, "B")
text(295, 556, "프레임 간격 95백분위", 17, "B")
paragraph(54, 597, [f"RTX 4070 Ti  ·  1600 × 900  ·  {period}초 동안 {int(samples):,}프레임", "Windows 실행본 1회 측정. 목표 90 fps, 수직 동기화 해제, PNG 저장 포함."], 574, MID, 16, 26)
for index, (title, lines) in enumerate([
    ("생산과 물류", ["가상 1시간 동안 균형 배차는 382대, 공급 우선은", "379대, 출하 우선은 386대를 출하했다."]),
    ("관제와 복구", ["모의 서버가 멈춘 뒤 126.2초의 상태를 유지했다.", "재접속 후 새 이력과 고속 운전 명령을 확인했다."]),
    ("운영 게임", ["계약 8개 모두 개입 없이 실패했고 운전 조건을 바꾸면", "성공했다. 추가 주문 7개도 성공 전략을 확인했다."]),
    ("로봇 모델의 한계", ["로봇은 위치와 자세를 계산한다. 토크와 하중, 실물 충돌", "안전성은 검증 범위에 포함되지 않는다."]),
]):
    y = 177 + index * 122
    text(680, y, f"0{index+1}", 19, "M", TEAL)
    text(723, y, title, 21, "B", INK)
    paragraph(723, y + 36, lines, 501, MID, 18, 28)
    if index < 3:
        line(680, y + 89, 1226, y + 89)
bottom("자체 시뮬레이션과 실행 화면 기반 사례 연구  ·  구현과 테스트, 자료 제작에 AI 활용", "UNITY 6000.7.1f1    /    BUILD 0.1.0")
doc.save()
print(f"{OUTPUT.name}  {OUTPUT.stat().st_size:,} bytes")
