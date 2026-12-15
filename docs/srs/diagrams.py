"""Vẽ 5 sơ đồ của SRS (Việt và Anh) từ dữ liệu, chụp thành PNG bằng Microsoft Edge.
Chạy: python docs/srs/diagrams.py   ->  docs/srs/img/{vi,en}-{usecase,dfd0,dfd1,erd,db}.png
"""
import json, subprocess, sys, tempfile
from html import escape
from pathlib import Path

HERE = Path(__file__).parent
EDGE = r"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe"
SCHEMA = json.loads((HERE / "schema.json").read_text(encoding="utf-8"))
INK, SOFT, PINK, TINT, LINE = "#212529", "#6c757d", "#C2185B", "#FDEFF4", "#495057"


class Svg:
    """Bộ vẽ nhỏ: mỗi hàm thêm một hình vào danh sách."""
    def __init__(self, w, h): self.w, self.h, self.o = w, h, []
    def add(self, s): self.o.append(s)
    def rect(self, x, y, w, h, fill="#fff", stroke=INK, rx=0, sw=1.4):
        self.add(f'<rect x="{x}" y="{y}" width="{w}" height="{h}" rx="{rx}" fill="{fill}" stroke="{stroke}" stroke-width="{sw}"/>')
    def text(self, x, y, s, size=15, anchor="middle", bold=False, fill=INK, halo=False, deco="", mono=False):
        h = ' paint-order="stroke" stroke="#fff" stroke-width="5" stroke-linejoin="round"' if halo else ""
        f = ' font-family="Consolas, monospace"' if mono else ""
        self.add(f'<text x="{x}" y="{y}" font-size="{size}" text-anchor="{anchor}" font-weight="{600 if bold else 400}" fill="{fill}"{h}{f} {deco}>{escape(s)}</text>')
    def lines(self, x, y, s, size=15, gap=18, **k):
        """Nhiều dòng căn giữa theo chiều dọc quanh y."""
        rows = s.split("\n")
        for i, r in enumerate(rows): self.text(x, y + size * .35 + (i - (len(rows) - 1) / 2) * gap, r, size, **k)
    def path(self, d, color=LINE, sw=1.4, dash="", end=""):
        self.add(f'<path d="{d}" fill="none" stroke="{color}" stroke-width="{sw}" stroke-dasharray="{dash}" {f'marker-end="url(#{end})"' if end else ""}/>')
    def html(self):
        return (f'<!doctype html><meta charset="utf-8"><style>body{{margin:0}}text{{font-family:"Segoe UI",Arial,sans-serif}}</style>'
                f'<svg xmlns="http://www.w3.org/2000/svg" width="{self.w}" height="{self.h}" viewBox="0 0 {self.w} {self.h}">'
                f'<defs><marker id="arrow" markerWidth="10" markerHeight="8" refX="9" refY="4" orient="auto"><path d="M0,0L10,4L0,8z" fill="{LINE}"/></marker>'
                f'<marker id="open" markerWidth="11" markerHeight="10" refX="10" refY="5" orient="auto"><path d="M0,0L10,5L0,10" fill="none" stroke="{LINE}" stroke-width="1.4"/></marker>'
                f'<marker id="tri" markerWidth="14" markerHeight="12" refX="13" refY="6" orient="auto"><path d="M1,1L13,6L1,11z" fill="#fff" stroke="{LINE}" stroke-width="1.4"/></marker></defs>'
                f'<rect width="100%" height="100%" fill="#fff"/>{"".join(self.o)}</svg>')


def actor(s, x, y, name, color=INK):
    """Người que UML, (x, y) là giữa thân."""
    s.add(f'<g stroke="{color}" stroke-width="2" fill="#fff"><circle cx="{x}" cy="{y-26}" r="9"/><path d="M{x},{y-17}V{y+6}M{x-15},{y-8}H{x+15}M{x},{y+6}L{x-12},{y+24}M{x},{y+6}L{x+12},{y+24}" fill="none"/></g>')
    s.lines(x, y + 40 + 9 * name.count("\n"), name, 15, bold=True, halo=True)


# ---------- 1. Use case ----------
UC = [("UC01", "Đăng ký tài khoản", "Register account"), ("UC03", "Xem thiệp theo dịp", "Browse cards by occasion"),
      ("UC04", "Xem chi tiết mẫu thiệp", "View template details"), ("UC07", "Gửi phản hồi", "Send feedback"),
      ("UC09", "Quản lý gói của tôi", "Manage my package"), ("UC08", "Đăng ký gói Subscribe", "Subscribe to a package"),
      ("UC10", "Thanh toán tháng", "Pay for a month"), ("UC21", "Đăng nhập bằng Google", "Sign in with Google"),
      ("UC02", "Đăng nhập / Đăng xuất", "Sign in / Sign out"), ("UC22", "Đặt lại mật khẩu", "Reset password"),
      ("UC05", "Cá nhân hoá thiệp", "Personalise card"), ("UC06", "Gửi thiệp", "Send card"),
      ("UC19", "Gửi thiệp hằng ngày", "Send daily cards"), ("UC20", "Tự tắt gói hết hạn", "Stop expired packages"),
      ("UC15", "Duyệt thanh toán", "Review payments"), ("UC16", "Kích hoạt / tắt gói", "Turn package on / off"),
      ("UC11", "Quản lý danh mục", "Manage categories"), ("UC12", "Quản lý mẫu thiệp", "Manage templates"),
      ("UC13", "Xem phản hồi", "View feedback"), ("UC14", "Xem giao dịch gửi thiệp", "View transactions"),
      ("UC17", "Quản lý người dùng", "Manage users"), ("UC18", "Xem báo cáo theo ngày", "View daily report")]
ACTORS = [  # tên VI, EN, x, hàng, use case, màu
    ("Khách", "Guest", 70, 1.5, "01 03 04 07", "#1f6f8b"), ("Người dùng", "User", 70, 8, "09 08 10 21 02 22 05 06", PINK),
    ("Admin", "Admin", 70, 17.5, "02 22 15 16 11 12 13 14 17 18", "#4a5a23"),
    ("SePay", "SePay", 830, 5.2, "10", "#5a3ea6"), ("Google", "Google", 830, 7.4, "21", "#5a3ea6"),
    ("Dịch vụ email\n(Gmail SMTP)", "Email service\n(Gmail SMTP)", 830, 10.2, "22 06 19", "#5a3ea6"),
    ("Bộ lập lịch", "Scheduler", 830, 13.6, "19 20", "#5a3ea6")]
RELS = [("04", "03", "extend"), ("08", "10", "include"), ("21", "02", "extend"), ("22", "02", "extend"), ("06", "05", "include"), ("15", "16", "include")]


def usecase(L):
    s = Svg(900, 1200); step, top, cx, rx = 51, 74, 420, 148
    y = {c[2:]: top + i * step for i, (c, *_) in enumerate(UC)}
    s.rect(205, 12, 490, 1176, "#fff", INK, 8, 1.6); s.text(450, 36, "E-Greetings", 18, bold=True)
    for vi, en, ax, row, ucs, color in ACTORS:
        ay, left = top + row * step, ax < 450
        for u in ucs.split(): s.path(f"M{ax + (20 if left else -20)},{ay - 8} L{cx + (-rx if left else rx)},{y[u]}", color, 1.1)
    # Người dùng kế thừa Khách
    s.path(f"M70,{top + 8*step - 40} V{top + 1.5*step + 56}", end="tri")
    for a, b, kind in RELS:
        ya, yb = y[a], y[b]; off = 6 if yb > ya else -6
        s.path(f"M{cx+rx-30},{ya+off*2.05} C{cx+rx+40},{ya+off*1.6} {cx+rx+40},{yb-off*1.6} {cx+rx-34},{yb-off*2.25}", dash="5 4", end="open")
        s.text(cx + rx + 26, (ya + yb) / 2 + 5, f"«{kind}»", 13, "start", halo=True, fill=SOFT)
    for c, vi, en in UC:
        yy = y[c[2:]]
        s.add(f'<ellipse cx="{cx}" cy="{yy}" rx="{rx}" ry="20" fill="{TINT}" stroke="{PINK}" stroke-width="1.3"/>')
        s.text(cx, yy + 5, f"{c} {(vi, en)[L]}", 14.5)
    for vi, en, ax, row, _, color in ACTORS: actor(s, ax, top + row * step, (vi, en)[L], color)
    return s


# ---------- 2. DFD mức 0 ----------
DFD0 = {"L": [  # (tên VI, EN), vào hệ thống, ra khỏi hệ thống
    (("E1 Khách", "E1 Guest"), ("thông tin đăng ký, phản hồi", "registration, feedback"), ("danh mục và mẫu thiệp", "categories, templates")),
    (("E2 Người dùng", "E2 User"), ("nội dung thiệp, gói,\nkhai báo thanh toán", "card content, package,\npayment declaration"), ("thiệp xem trước, kết quả gửi,\ntrạng thái gói", "preview, sending result,\npackage status")),
    (("E3 Admin", "E3 Admin"), ("danh mục, mẫu thiệp,\nquyết định duyệt", "categories, templates,\napproval decisions"), ("giao dịch, phản hồi,\nbáo cáo theo ngày", "transactions, feedback,\ndaily report"))],
    "R": [
    (("E6 Google", "E6 Google"), ("hồ sơ đã xác thực", "verified profile"), ("yêu cầu đăng nhập", "sign-in request")),
    (("E7 SePay", "E7 SePay"), ("báo tiền vào", "incoming money"), None),
    (("E4 Dịch vụ email", "E4 Email service"), ("kết quả gửi", "sending result"), ("email thiệp,\nemail đặt lại mật khẩu", "card email,\npassword reset email"))]}


def dfd0(L):
    s = Svg(900, 690); ys = [100, 290, 480]
    s.rect(355, 30, 190, 520, TINT, PINK, 40, 1.8); s.lines(450, 290, ("0\nHệ thống\nE-Greetings", "0\nE-Greetings\nsystem")[L], 18, 24, bold=True)
    for side, rows in DFD0.items():
        for y, (name, ins, outs) in zip(ys, rows):
            x = 10 if side == "L" else 760
            s.rect(x, y - 32, 130, 64); s.lines(x + 65, y, name[L].replace(" ", "\n", 1), 15, 19, bold=True)
            a, b, mid = (140, 355, 247) if side == "L" else (760, 545, 652)
            up = ins[L]
            if not outs:  # tác nhân chỉ gửi vào, như SePay báo tiền
                s.path(f"M{a},{y} H{b}", end="arrow"); s.lines(mid, y - 12, up, 13.5, 16); continue
            down = outs[L]
            s.path(f"M{a},{y-18} H{b}", end="arrow"); s.path(f"M{b},{y+18} H{a}", end="arrow")
            n = up.count("\n"); s.lines(mid, y - 30 - 8 * n, up, 13.5, 16)
            n = down.count("\n"); s.lines(mid, y + 31 + 8 * n, down, 13.5, 16)
    s.rect(760, 614, 130, 64); s.lines(825, 646, ("E5\nNgười nhận", "E5\nRecipient")[L], 15, 19, bold=True)
    s.path("M825,512 V614", end="arrow"); s.text(815, 572, ("email thiệp", "card email")[L], 13.5, "end")
    return s


# ---------- 3. DFD mức 1: mỗi tiến trình một hàng ----------
STORE = {"D1": ("Người dùng", "Users"), "D2": ("Danh mục", "Categories"), "D3": ("Mẫu thiệp", "Templates"), "D4": ("Thiệp", "Cards"),
         "D5": ("Giao dịch gửi", "Transactions"), "D6": ("Gói Subscribe", "Subscriptions"), "D7": ("Thanh toán", "Payments"),
         "D8": ("Phản hồi", "Feedback"), "D9": ("Kho ảnh", "Image store")}
G, U, A = ("E1 Khách", "E1 Guest"), ("E2 Người dùng", "E2 User"), ("E3 Admin", "E3 Admin")
GU, UA = ("E1, E2", "E1, E2"), ("E2, E3", "E2, E3")
M, GO, ST = ("E4 Email", "E4 Email"), ("E6 Google", "E6 Google"), ("E7 SePay", "E7 SePay")
DFD1 = [  # tiến trình, [(tác nhân, vào, ra)], [(kho, r/w/rw)]
    (("1.0\nQuản lý\ntài khoản", "1.0\nManage\naccounts"), [(G, ("thông tin đăng ký", "registration"), None), (UA, ("thông tin đăng nhập", "credentials"), ("kết quả đăng nhập", "sign-in result")), (A, ("khoá / mở khoá người dùng", "lock / unlock users"), None),
      (GO, ("hồ sơ đã xác thực", "verified profile"), ("yêu cầu đăng nhập", "sign-in request")), (M, None, ("email đặt lại mật khẩu", "password reset email"))], [("D1", "rw"), ("D6", "w")]),
    (("2.0\nQuản lý và\nhiển thị mẫu", "2.0\nManage and\nshow templates"), [(A, ("danh mục, mẫu, ảnh", "categories, templates"), None), (GU, ("yêu cầu xem", "view request"), ("danh mục và mẫu", "categories, templates"))], [("D2", "rw"), ("D3", "rw"), ("D9", "rw")]),
    (("3.0\nCá nhân hoá\nvà gửi thiệp", "3.0\nPersonalise\nand send"), [(U, ("nội dung, người nhận", "content, recipients"), ("xem trước, kết quả", "preview, result")), (M, ("kết quả gửi", "sending result"), ("email thiệp", "card email"))], [("D3", "r"), ("D4", "w"), ("D5", "w"), ("D9", "rw")]),
    (("4.0\nGói và\nthanh toán", "4.0\nPackages and\npayments"), [(U, ("gói, khai báo trả tiền", "package, payment"), ("trạng thái gói", "package status")), (A, ("duyệt, bật / tắt gói", "approve, on / off"), ("khoản chờ duyệt", "pending payments")),
      (ST, ("báo tiền vào", "incoming money"), None)], [("D3", "r"), ("D6", "rw"), ("D7", "rw")]),
    (("5.0\nGửi thiệp\nhằng ngày", "5.0\nSend daily\ncards"), [(M, ("kết quả gửi", "sending result"), ("email thiệp", "card email"))], [("D2", "r"), ("D3", "r"), ("D4", "w"), ("D5", "w"), ("D6", "rw"), ("D9", "r")]),
    (("6.0\nXử lý phản hồi", "6.0\nHandle feedback"), [(GU, ("phản hồi", "feedback"), None), (A, ("đánh dấu đã đọc", "mark as read"), ("danh sách phản hồi", "feedback list"))], [("D8", "rw")]),
    (("7.0\nGiao dịch\nvà báo cáo", "7.0\nTransactions\nand reports"), [(A, ("bộ lọc, khoảng ngày", "filters, date range"), ("giao dịch, báo cáo", "transactions, report"))], [("D2", "r"), ("D3", "r"), ("D4", "r"), ("D5", "r"), ("D7", "r")])]


def dfd1(L):
    eh, sh, gap = 54, 27, 22
    H = [max(len(e) * eh, len(d) * sh + 6, 78) for _, e, d in DFD1]
    s = Svg(900, sum(H) + gap * (len(H) + 1)); y = gap
    for (name, ents, stores), h in zip(DFD1, H):
        m = y + h / 2
        s.rect(365, y + 2, 150, h - 4, TINT, PINK, 18, 1.6); s.lines(440, m, name[L], 15, 19, bold=True)
        for i, (e, ins, outs) in enumerate(ents):
            ey = m + (i - (len(ents) - 1) / 2) * eh
            s.rect(8, ey - 19, 122, 38); s.text(69, ey + 5, e[L], 14.5, bold=True)
            one = not (ins and outs)
            if ins: s.path(f"M130,{ey-(0 if one else 8)} H365", end="arrow"); s.text(247, ey - (5 if one else 12), ins[L], 13)
            if outs: s.path(f"M365,{ey+(0 if one else 10)} H130", end="arrow"); s.text(247, ey + (-5 if one else 23), outs[L], 13)
        for i, (d, rw) in enumerate(stores):
            dy = m + (i - (len(stores) - 1) / 2) * sh
            s.path(f"M655,{dy-11} H892 M655,{dy+11} H892", INK); s.text(665, dy + 5, d, 14, "start", bold=True); s.text(694, dy + 5, STORE[d][L], 14, "start")
            if rw == "rw":
                s.path(f"M655,{dy-5} H515", end="arrow"); s.path(f"M515,{dy+5} H655", end="arrow")
            elif rw == "r": s.path(f"M655,{dy} H515", end="arrow")
            else: s.path(f"M515,{dy} H655", end="arrow")
        y += h + gap
    return s


# ---------- 4 và 5. ERD, sơ đồ CSDL ----------
COLOR = {"AspNetUsers": "#1f6f8b", "AspNetRoles": "#6c757d", "Categories": "#8a5a00", "Templates": "#4a7a23", "Cards": "#5a3ea6", "Subscriptions": PINK}


def foot(s, x, y, d, color, optional):
    """Đầu “nhiều” của ký hiệu Crow’s Foot; d = 1 nếu đường đi sang phải."""
    s.path(f"M{x},{y-6} L{x+d*11},{y} L{x},{y+6}", color)
    if optional: s.add(f'<circle cx="{x+d*15}" cy="{y}" r="4" fill="#fff" stroke="{color}" stroke-width="1.3"/>')
    else: s.path(f"M{x+d*15},{y-6} V{y+6}", color)


def one(s, x, y, d, color, optional=False):
    s.path(f"M{x+d*8},{y-6} V{y+6}", color)
    if optional: s.add(f'<circle cx="{x+d*15}" cy="{y}" r="4" fill="#fff" stroke="{color}" stroke-width="1.3"/>')
    else: s.path(f"M{x+d*13},{y-6} V{y+6}", color)


def boxes(tables, W, colx, colw, rowh, head, typed):
    """tables: cột -> [(mã, tên, [(cột, kiểu, khoá)], khoảng trống phía trên)]. Trả về hình, vị trí từng dòng."""
    pos, h = {}, 0
    for c, items in enumerate(tables):
        y = 30
        for key, title, cols, pad in items:
            y += pad; pos[key] = {"x": colx[c], "w": colw[c], "y": y, "rows": {n: y + head + rowh * (i + .5) for i, (n, *_) in enumerate(cols)}}
            y += head + rowh * len(cols) + 8 + 24
        h = max(h, y)
    s = Svg(W, h)
    def draw():
        for items in tables:
            for key, title, cols, _ in items:
                p = pos[key]; s.rect(p["x"], p["y"], p["w"], head + rowh * len(cols) + 6, "#fff", INK, 5)
                s.add(f'<path d="M{p["x"]},{p["y"]+head} V{p["y"]+5} q0,-5 5,-5 H{p["x"]+p["w"]-5} q5,0 5,5 V{p["y"]+head} z" fill="{COLOR.get(key, "#495057")}"/>')
                s.text(p["x"] + 9, p["y"] + head * .68, title, 15, "start", bold=True, fill="#fff")
                for n, t, k in cols:
                    yy = p["rows"][n] + 5
                    s.text(p["x"] + 9, yy, n, 13.5, "start", bold="PK" in k, deco='text-decoration="underline"' if "PK" in k else "")
                    s.text(p["x"] + p["w"] - 8, yy, (t + ("  " + k if k else "")) if typed else k, 12, "end", fill=SOFT)
    return s, pos, draw


def link(s, pos, child, ccol, parent, pcol, lane, optional, over=None):
    """Đường khoá ngoại đi vuông góc theo làn `lane`; `over` = (y, làn thứ hai) khi phải vòng qua một cột."""
    c, p, color = pos[child], pos[parent], COLOR.get(parent, LINE)
    def end(b, col, ln):
        d = 1 if ln > b["x"] else -1
        return b["x"] + (b["w"] if d > 0 else 0), b["rows"][col], d
    cx, cy, cd = end(c, ccol, lane); px, py, pd = end(p, pcol, over[1] if over else lane)
    if optional: py = p["y"] + 14  # nối vào tiêu đề bảng, để không đè ký hiệu của quan hệ bắt buộc
    if over: s.path(f"M{cx},{cy} H{lane} V{over[0]} H{over[1]} V{py} H{px}", color)
    else: s.path(f"M{cx},{cy} H{lane} V{py} H{px}", color)
    foot(s, cx, cy, cd, color, True)          # cha có thể có 0..N con
    one(s, px, py, pd, color, optional)       # con thuộc 1 cha, hoặc 0..1 nếu khoá ngoại cho phép null


def dbdiagram(L):
    def t(name, pad=0):
        k = lambda c: " ".join(x for x in ("PK" if "PK" in c[3] else "", "FK" if "FK" in c[3] else "") if x)
        return name, name, [(c[0], c[1].replace("nvarchar", "nvarchar") + ("?" if c[2] else ""), k(c)) for c in SCHEMA[name]], pad
    W = 1180
    cols = [[t("AspNetUsers"), t("AspNetUserLogins"), t("AspNetUserRoles"), t("AspNetRoles"), t("Feedbacks")],
            [t("Subscriptions", 20), t("Payments"), t("SubscriptionRecipients"), t("SubscriptionTemplates")],
            [t("Categories", 20), t("Templates"), t("Cards"), t("CardTransactions")]]
    s, pos, draw = boxes(cols, W, [50, 450, 850], [290, 290, 300], 21, 28, True)
    for a in [("AspNetUserLogins", "UserId", "AspNetUsers", "Id", 34, 0), ("AspNetUserRoles", "UserId", "AspNetUsers", "Id", 24, 0), ("AspNetUserRoles", "RoleId", "AspNetRoles", "Id", 34, 0),
              ("Feedbacks", "UserId", "AspNetUsers", "Id", 12, 1), ("Subscriptions", "UserId", "AspNetUsers", "Id", 395, 0), ("Payments", "ReviewedById", "AspNetUsers", "Id", 380, 1),
              ("Payments", "SubscriptionId", "Subscriptions", "SubscriptionId", 425, 0), ("SubscriptionRecipients", "SubscriptionId", "Subscriptions", "SubscriptionId", 418, 0),
              ("SubscriptionTemplates", "SubscriptionId", "Subscriptions", "SubscriptionId", 411, 0), ("Cards", "SubscriptionId", "Subscriptions", "SubscriptionId", 765, 1),
              ("SubscriptionTemplates", "TemplateId", "Templates", "TemplateId", 780, 0), ("Templates", "CategoryId", "Categories", "CategoryId", 825, 0),
              ("Cards", "TemplateId", "Templates", "TemplateId", 812, 0), ("CardTransactions", "CardId", "Cards", "CardId", 822, 0)]:
        link(s, pos, *a[:5], a[5])
    link(s, pos, "Templates", "CreatedById", "AspNetUsers", "Id", 795, 1, (26, 365)); link(s, pos, "Cards", "SenderId", "AspNetUsers", "Id", 752, 0, (36, 354))
    draw(); return s


def erd(L):
    T = lambda vi, en: (vi, en)[L]
    def e(key, vi, en, attrs, pad=0): return key, T(vi, en), [(a.rstrip("*+"), "", "PK" if a.endswith("*") else "FK" if a.endswith("+") else "") for a in attrs.split()], pad
    cols = [[e("AspNetRoles", "Vai trò", "Role", "Id* Name"), e("AspNetUsers", "Người dùng", "User", "Id* FullName Email PhoneNumber IsActive CreatedAt", 30),
             e("Feedbacks", "Phản hồi", "Feedback", "FeedbackId* UserId+ FullName Email Content IsRead", 60)],
            [e("Subscriptions", "Gói Subscribe", "Subscription", "SubscriptionId* UserId+ Mode Message SendTime Status StartDate EndDate LastSentDate", 20),
             e("Payments", "Thanh toán", "Payment", "PaymentId* SubscriptionId+ PeriodStart Amount Status ReviewedById+", 20), e("SubscriptionRecipients", "Email nhận", "Recipient", "RecipientId* SubscriptionId+ Email", 20)],
            [e("Categories", "Danh mục", "Category", "CategoryId* Name Slug EventDay EventMonth", 20), e("Templates", "Mẫu thiệp", "Template", "TemplateId* CategoryId+ Title ImagePath DefaultMessage CreatedById+"),
             e("Cards", "Thiệp", "Card", "CardId* TemplateId+ SenderId+ SubscriptionId+ Message PhotoPath YoutubeUrl"), e("CardTransactions", "Giao dịch gửi", "Transaction", "TransactionId* CardId+ RecipientEmail SentAt Status")]]
    s, pos, draw = boxes(cols, 1000, [36, 385, 745], [215, 225, 215], 23, 30, False)
    for a in [("Feedbacks", "UserId", "AspNetUsers", "Id", 14, 1), ("Subscriptions", "UserId", "AspNetUsers", "Id", 330, 0), ("Payments", "ReviewedById", "AspNetUsers", "Id", 316, 1),
              ("Payments", "SubscriptionId", "Subscriptions", "SubscriptionId", 362, 0), ("SubscriptionRecipients", "SubscriptionId", "Subscriptions", "SubscriptionId", 350, 0),
              ("Cards", "SubscriptionId", "Subscriptions", "SubscriptionId", 655, 1), ("Templates", "CategoryId", "Categories", "CategoryId", 724, 0),
              ("Cards", "TemplateId", "Templates", "TemplateId", 712, 0), ("CardTransactions", "CardId", "Cards", "CardId", 720, 0)]:
        link(s, pos, *a[:5], a[5])
    link(s, pos, "Templates", "CreatedById", "AspNetUsers", "Id", 688, 1, (16, 302)); link(s, pos, "Cards", "SenderId", "AspNetUsers", "Id", 640, 0, (28, 288))
    # Hai quan hệ N – N, trong CSDL là hai bảng nối
    r, u = pos["AspNetRoles"], pos["AspNetUsers"]; x = r["x"] + 60; y1 = r["y"] + 30 + 46 + 6; y2 = u["y"]
    s.path(f"M{x},{y1} V{y2} M{x-6},{y2} L{x},{y2-11} L{x+6},{y2} M{x-6},{y1} L{x},{y1+11} L{x+6},{y1}", LINE); s.text(x + 14, (y1 + y2) / 2 + 5, "N – N", 13, "start", fill=SOFT)
    b, t = pos["Subscriptions"], pos["Templates"]; y1, y2 = b["rows"]["SendTime"], t["rows"]["Title"]
    s.path(f"M610,{y1} H672 V{y2} H745", "#4a7a23"); foot(s, 610, y1, 1, "#4a7a23", True); foot(s, 745, y2, -1, "#4a7a23", True)
    draw(); return s


def shoot(name, s):
    with tempfile.TemporaryDirectory(ignore_cleanup_errors=True) as d:
        f = Path(d) / "d.html"; f.write_text(s.html(), encoding="utf-8")
        out = HERE / "img" / f"{name}.png"; out.parent.mkdir(exist_ok=True)
        subprocess.run([EDGE, "--headless=new", "--disable-gpu", "--hide-scrollbars", f"--user-data-dir={d}/p", "--force-device-scale-factor=2",
                        f"--window-size={s.w},{int(s.h)}", f"--screenshot={out}", f.as_uri()], check=True, capture_output=True, timeout=90)


if __name__ == "__main__":
    only = sys.argv[1:]
    for i, lang in enumerate(("vi", "en")):
        for n, fn in (("usecase", usecase), ("dfd0", dfd0), ("dfd1", dfd1), ("erd", erd), ("db", dbdiagram)):
            if not only or n in only or f"{lang}-{n}" in only: shoot(f"{lang}-{n}", fn(i))
