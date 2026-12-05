"""Generates the animated SVGs used in the READMEs (light + dark). Run: python docs/images/build-readme-art.py
Only needs Python 3. Output goes next to this script as <name>.svg and <name>-dark.svg."""
import sys, pathlib
sys.path.insert(0, str(pathlib.Path(__file__).parent))
from svgkit import Svg
OUT = pathlib.Path(__file__).parent

def hero(th):
    s = Svg(1000, 330, th, 10)
    s.text(500, 78, "Hotel Reservation System", 40, weight=700, anchor="middle", at=0)
    s.text(500, 112, "WPF back office + ASP.NET Core MVC front office on one shared Clean Architecture core", 17, "mute", anchor="middle", at=6)
    s.box(230, 150, 220, 62, "Hotel.Wpf", "back office (staff)", "d", at=12)
    s.box(550, 150, 220, 62, "Hotel.Web", "front office (customers)", "a", at=16)
    s.arrow("M340 214 L340 244", "mute", at=22); s.arrow("M660 214 L660 244", "mute", at=22)
    s.text(500, 234, "same services, two thin screens", 13.5, "mute", anchor="middle", at=22)
    s.box(230, 248, 540, 54, "Hotel.Application  +  Hotel.Domain", None, "b", at=26, size=17)
    s.box(800, 248, 170, 54, "Infrastructure", None, "c", at=30, size=16)
    s.arrow("M798 275 L772 275", "c", at=34, width=2.4)
    return s.render("Hotel Reservation System: WPF and MVC on a shared core")

def architecture(th):
    s = Svg(1000, 560, th, 16)
    s.text(500, 36, "Clean Architecture: dependencies point inward", 22, weight=700, anchor="middle", at=0)
    s.text(40, 82, "PRESENTATION", 12.5, "mute", weight=700, at=4)
    s.box(40, 92, 430, 84, "Hotel.Wpf", subs=["MVVM views and view models", "one DI scope per click, no business rules"], hue="d", at=6)
    s.box(530, 92, 430, 84, "Hotel.Web", subs=["MVC controllers and Razor views", "cookie authentication, Bootstrap"], hue="a", at=10)
    s.arrow("M255 178 L255 214 L420 214 L420 236", "mute", at=20)
    s.arrow("M745 178 L745 214 L580 214 L580 236", "mute", at=22)
    s.text(500, 207, "call", 12.5, "mute", anchor="middle", at=22)
    s.text(40, 232, "USE CASES", 12.5, "mute", weight=700, at=14)
    s.box(240, 242, 520, 112, "Hotel.Application", subs=["BookingService  StaffService  ClientAdminService", "CatalogService  ReservationAdminService", "DashboardService  DataExchangeService", "+ ports (interfaces): IEmailSender, IVoucherGenerator, IClock, repositories"], hue="b", at=16, size=18)
    s.arrow("M500 356 L500 396", "mute", at=36)
    s.text(512, 382, "uses", 12.5, "mute", at=36)
    s.text(40, 410, "BUSINESS RULES", 12.5, "mute", weight=700, at=30)
    s.box(240, 404, 520, 84, "Hotel.Domain", subs=["Client, Room, RoomType, Reservation, Payment, AppUser", "StayRules: overlap, nights, price (depends on nothing)"], hue="e", at=32, size=18)
    s.text(850, 232, "OUTSIDE WORLD", 12.5, "mute", weight=700, anchor="middle", at=40)
    s.box(790, 244, 180, 160, "Hotel.Infrastructure", subs=["EF Core + SQLite", "QuestPDF + QRCoder", "ClosedXML (Excel)", "email: log file / SMTP", "PBKDF2 hashing"], hue="c", at=42, size=15.5)
    s.arrow("M790 322 L764 322", "c", at=50, width=2.6)
    s.text(777, 312, "", 1)
    s.text(850, 426, "implements the ports", 13, "c", anchor="middle", at=50)
    s.text(500, 530, "Swap the database, the PDF library or the email channel: Application and Domain do not change.", 14, "mute", anchor="middle", at=54)
    return s.render("Clean Architecture layers of the hotel project")

def booking(th):
    s = Svg(1000, 470, th, 18)
    s.text(500, 36, "What happens when a customer books a room", 22, weight=700, anchor="middle", at=0)
    xs = [30 + i * 163 for i in range(6)]
    items = [("Customer", "browser", "a"), ("Controller", "MVC", "a"), ("BookingService", "use case", "b"),
             ("SQLite", "EF Core", "c"), ("Email", "async, log / SMTP", "d"), ("PDF voucher", "QuestPDF + QR", "e")]
    for i, (x, (t1, t2, h)) in enumerate(zip(xs, items)):
        s.box(x, 90, 125, 66, t1, t2, h, at=4 + i * 2, size=15)
    for i in range(5):
        s.arrow(f"M{xs[i]+127} 123 L{xs[i+1]-3} 123", "mute", at=16 + i * 9, width=2.4)
    s.dot("M" + " L".join(f"{x+62} 123" for x in xs), 9, "a", 7, 2)
    steps = [("1", "Search free rooms for the dates", 1, "a"), ("2", "StayRules checks no overlap, price = nights x rate", 2, "b"),
             ("3", "Reservation saved (one transaction)", 3, "c"), ("4", "Confirmation email sent without blocking", 4, "d"),
             ("5", "PDF built, QR holds the reservation code", 5, "e"), ("6", "Only the owner can download it", 5, "e")]
    y = 210
    for i, (n, txt, col, h) in enumerate(steps):
        yy = y + i * 38
        s.raw(f'<g style="{s._appear(20 + i * 8)}"><circle cx="70" cy="{yy}" r="13" fill="{s.t["f"+h]}" stroke="{s.t[h]}" stroke-width="1.6"/>'
              f'<text x="70" y="{yy+5}" text-anchor="middle" fill="{s.t["ink"]}" style="font-family:Segoe UI,Arial,sans-serif;font-size:14px;font-weight:700">{n}</text>'
              f'<text x="98" y="{yy+5}" fill="{s.t["ink"]}" style="font-family:Segoe UI,Arial,sans-serif;font-size:16px">{txt}</text></g>')
    s.text(500, 452, "If any step fails (room taken, bad dates) nothing is saved and the customer sees a clear message.", 13.5, "mute", anchor="middle", at=70)
    return s.render("Booking flow: customer to confirmation email and PDF voucher")

def statuses(th):
    s = Svg(1000, 340, th, 14)
    s.text(500, 36, "Reservation status rules (ReservationAdminService)", 22, weight=700, anchor="middle", at=0)
    pos = {"Pending": 40, "Confirmed": 280, "CheckedIn": 520, "CheckedOut": 760}
    hue = {"Pending": "c", "Confirmed": "a", "CheckedIn": "b", "CheckedOut": "d"}
    for i, (k, x) in enumerate(pos.items()):
        s.box(x, 100, 190, 64, k, None, hue[k], at=4 + i * 4, size=18)
    for i, (a, b) in enumerate([("Pending", "Confirmed"), ("Confirmed", "CheckedIn"), ("CheckedIn", "CheckedOut")]):
        s.arrow(f"M{pos[a]+192} 132 L{pos[b]-3} 132", "mute", at=22 + i * 6)
    s.arrow("M135 166 L135 190 L240 190 L240 132", "mute", at=40, width=0.01, head=False)  # hidden helper (keeps layout stable)
    s.arrow("M135 166 Q135 215 330 215", "mute", at=40, head=False)
    s.arrow("M375 166 Q375 215 330 215", "mute", at=40, head=False)
    s.box(240, 232, 180, 56, "Cancelled", None, "e", at=44, size=17)
    s.arrow("M330 217 L330 230", "e", at=44, width=2.4)
    s.text(500, 262, "Not allowed: leaving CheckedOut, cancelling after check-in, skipping a step.", 14, "mute", at=50)
    s.text(500, 286, "A payment can never be larger than the remaining balance.", 14, "mute", at=54)
    s.dot("M135 132 L375 132 L615 132 L855 132", 8, "a", 7, 1)
    return s.render("Allowed reservation status transitions")

def tests(th):
    s = Svg(1000, 420, th, 12)
    s.text(500, 36, "Automated tests grew with every milestone (all passing)", 22, weight=700, anchor="middle", at=0)
    rows = [("Layers + booking rules", 9, "a"), ("PDF voucher + QR", 11, "d"), ("Back office services", 22, "b"), ("Client CRUD", 24, "c"), ("SMTP + final", 26, "e"), ("Postgres + Resend adapters", 32, "b")]
    for i, (lab, n, h) in enumerate(rows):
        y = 78 + i * 50
        s.text(260, y + 22, lab, 16, anchor="end", at=2 + i * 4)
        s.bar(280, y, n * 21, 32, h, at=4 + i * 5)
        s.text(280 + n * 21 + 12, y + 23, str(n), 17, weight=700, at=14 + i * 5)
    s.text(500, 396, "Run them yourself: dotnet test", 14, "mute", anchor="middle", at=40)
    return s.render("Test count per milestone: 9, 11, 22, 24, 26, 32")

for name, fn in [("hero", hero), ("architecture", architecture), ("booking", booking), ("statuses", statuses), ("tests", tests)]:
    (OUT / f"{name}.svg").write_text(fn("light"), encoding="utf-8")
    (OUT / f"{name}-dark.svg").write_text(fn("dark"), encoding="utf-8")
print("done")
