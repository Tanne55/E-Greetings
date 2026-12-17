"""Ghép tài liệu Word từ các file .md, schema.json, data.py và ảnh trong img/.
Chạy: python docs/srs/build.py                    ->  E-Greetings_SRS_VI.docx và E-Greetings_SRS_EN.docx ở thư mục gốc.
      python docs/srs/build.py --doc user-guide   ->  tài liệu khác, xem bảng DOCS.
      python docs/srs/build.py --doc all          ->  mọi tài liệu.
"""
import argparse, copy, json, re
from pathlib import Path
from docx import Document
from docx.enum.section import WD_SECTION
from docx.enum.table import WD_TABLE_ALIGNMENT
from docx.enum.text import WD_ALIGN_PARAGRAPH as AL, WD_BREAK
from docx.oxml import OxmlElement
from docx.oxml.ns import qn
from docx.shared import Inches, Pt, RGBColor
from PIL import Image
from data import COLS, TASKS

HERE = Path(__file__).parent
ROOT = HERE.parents[1]
SCHEMA = json.loads((HERE / "schema.json").read_text(encoding="utf-8"))
W, PINK = 6.5, RGBColor(0xC2, 0x18, 0x5B)      # bề rộng phần chữ (inch) và màu chính
TX = {
 "vi": dict(title="E-Greetings", sub="Tài liệu đặc tả yêu cầu phần mềm (SRS)", prj="eProject – ASP.NET Core MVC (.NET 10) và SQL Server", toc="Mục lục", fig="Hình", page="Trang",
            team=[("Thành viên", "Vai trò"), ("Nguyễn Duy Tân", "Trưởng nhóm, BA, backend lõi"), ("Phạm Thanh Nhân", "CSDL, phân hệ Admin, test lead"), ("Phan Thị Phương Trúc", "Giao diện, phân hệ Người dùng")],
            db=["Cột", "Kiểu", "Null", "Ràng buộc", "Mô tả"], yes="Có", no="Không", lang="vi-VN"),
 "en": dict(title="E-Greetings", sub="Software Requirements Specification (SRS)", prj="eProject – ASP.NET Core MVC (.NET 10) and SQL Server", toc="Table of Contents", fig="Figure", page="Page",
            team=[("Member", "Role"), ("Nguyễn Duy Tân", "Leader, BA, core backend"), ("Phạm Thanh Nhân", "Database, Admin module, test lead"), ("Phan Thị Phương Trúc", "User interface, User module")],
            db=["Column", "Type", "Null", "Constraints", "Description"], yes="Yes", no="No", lang="en-US")}


# Tên file .md -> (tên trong file Word, tiêu đề phụ VI, tiêu đề phụ EN)
DOCS = {
 "srs": ("SRS", TX["vi"]["sub"], TX["en"]["sub"]),
 "user-guide": ("UserGuide", "Hướng dẫn sử dụng", "User Guide"),
 "install-guide": ("InstallationGuide", "Hướng dẫn cài đặt", "Installation Guide"),
 "report": ("ProjectReport", "Báo cáo dự án", "Project Report"),
}


def section(text, number):
    """Lấy một mục theo số (ví dụ 7 hoặc 11.1) trong file .md, gồm cả dòng tiêu đề và các mục con."""
    lines = text.splitlines(); start = next(i for i, l in enumerate(lines) if re.match(rf"#+ {re.escape(number)}\.? ", l))
    level = len(lines[start].split(" ")[0]); end = next((i for i in range(start + 1, len(lines)) if re.match(rf"#{{1,{level}}} ", lines[i])), len(lines))
    return lines[start:end]


def load(name, lang):
    """Đọc file .md, thay [[include:file#mục]] bằng nội dung thật để không phải chép tay.
    Thêm + ở cuối để giữ tiêu đề của mục, đưa nó về cấp 2 và hạ các mục con theo."""
    out = []
    for l in (HERE / f"{name}.{lang}.md").read_text(encoding="utf-8").splitlines():
        if not (m := re.fullmatch(r"\[\[include:([\w-]+)(?:#([\d.]+))?(\+?)\]\]", l)): out.append(l); continue
        part = load(m[1], lang)
        if m[2]: part = section("\n".join(part), m[2])
        if m[3]: down = "#" * max(0, 2 - part[0].index(" ")); part = [down + x if re.match("#+ ", x) else x for x in part]
        elif m[2]: part = part[1:]
        out += part
    return out


def el(tag, **attrs):
    e = OxmlElement(tag)
    for k, v in attrs.items(): e.set(qn("w:" + k), str(v))
    return e


def field(p, code, text=""):
    """Chèn trường Word (số trang, mục lục); Word tự tính giá trị."""
    for kind in ("begin", None, "separate", "text", "end"):
        r = p.add_run()
        if kind is None:
            t = OxmlElement("w:instrText"); t.set(qn("xml:space"), "preserve"); t.text = code; r._r.append(t)
        elif kind == "text": r.text = text
        else: r._r.append(el("w:fldChar", fldCharType=kind))


class Book:
    def __init__(self, lang, doc="srs"):
        self.lang, self.i, self.doc, self.figs = lang, 0 if lang == "vi" else 1, doc, 0
        self.t = TX[lang] | {"sub": DOCS[doc][1 + self.i]}
        self.d = Document(); d = self.d
        s = d.sections[0]; s.page_width, s.page_height = Inches(8.5), Inches(11)
        s.left_margin = s.right_margin = s.top_margin = s.bottom_margin = Inches(1)
        self.styles(); self.bullet, self.number = self.numbering()

    def styles(self):
        st = self.d.styles
        def font(s, size, bold=None, color=None, before=0, after=6, keep=False):
            s = st[s]; s.font.name = "Calibri"; s.font.size = Pt(size); s.font.bold = bold
            rf = s.element.get_or_add_rPr().get_or_add_rFonts()
            for a in list(rf.attrib): del rf.attrib[a]
            for a in ("ascii", "hAnsi", "eastAsia", "cs"): rf.set(qn("w:" + a), "Calibri")
            if color is not None: s.font.color.rgb = color
            f = s.paragraph_format; f.space_before, f.space_after, f.keep_with_next = Pt(before), Pt(after), keep
        font("Normal", 11); st["Normal"].paragraph_format.line_spacing = 1.08
        st["Normal"].element.get_or_add_rPr().append(el("w:lang", val=self.t["lang"], eastAsia=self.t["lang"]))
        font("Heading 1", 16, True, PINK, 18, 8, True); font("Heading 2", 13, True, RGBColor(0x21, 0x25, 0x29), 14, 5, True)
        font("Heading 3", 12, True, None, 10, 4, True); font("Caption", 9.5, False, RGBColor(0x55, 0x5B, 0x61), 3, 12)
        st["Caption"].paragraph_format.alignment = AL.CENTER
        for i, (size, ind) in enumerate(((11, 0), (10.5, .2)), 1):
            s = st.add_style(f"toc {i}", 1, builtin=True) if f"toc {i}" not in [x.name for x in st] else st[f"toc {i}"]
            s.base_style = st["Normal"]; s.font.size = Pt(size); s.font.bold = i == 1
            s.paragraph_format.left_indent = Inches(ind); s.paragraph_format.space_after = Pt(0); s.paragraph_format.space_before = Pt(5 if i == 1 else 0); s.paragraph_format.line_spacing = 1
            s.paragraph_format.tab_stops.add_tab_stop(Inches(W), 2, 1)

    def numbering(self):
        """Hai kiểu danh sách: chấm tròn và số. Mỗi danh sách số tạo một w:num riêng để đếm lại từ 1."""
        n = self.d.part.numbering_part.element; ids = []
        for k, (fmt, txt) in enumerate((("bullet", "•"), ("decimal", "%1."))):
            a = el("w:abstractNum", abstractNumId=90 + k); a.append(el("w:multiLevelType", val="singleLevel"))
            l = el("w:lvl", ilvl=0); l.append(el("w:start", val=1)); l.append(el("w:numFmt", val=fmt)); l.append(el("w:lvlText", val=txt)); l.append(el("w:lvlJc", val="left"))
            pp = OxmlElement("w:pPr"); pp.append(el("w:ind", left=425, hanging=283)); l.append(pp); a.append(l)
            first = n.find(qn("w:num")); first.addprevious(a) if first is not None else n.append(a); ids.append(90 + k)
        self.numroot = n; return ids

    def newnum(self, abstract):
        ids = [int(x.get(qn("w:numId"))) for x in self.numroot.findall(qn("w:num"))]; i = max(ids + [0]) + 1
        x = el("w:num", numId=i); x.append(el("w:abstractNumId", val=abstract))
        o = el("w:lvlOverride", ilvl=0); o.append(el("w:startOverride", val=1)); x.append(o); self.numroot.append(x); return i

    def rich(self, p, text, size=None, bold=False):
        for part in re.split(r"(\*\*.+?\*\*|`.+?`)", text):
            if not part: continue
            code, b = part[0] == "`", part.startswith("**")
            r = p.add_run(part.strip("`") if code else part[2:-2] if b else part)
            if b or bold: r.bold = True
            if code: r.font.name = "Consolas"; r.font.size = Pt((size or 11) - 1)
            elif size: r.font.size = Pt(size)

    def item(self, text, num, p=None, size=None):
        p = p or self.d.add_paragraph(); p.paragraph_format.space_after = Pt(3)
        pr = p._p.get_or_add_pPr(); n = OxmlElement("w:numPr"); n.append(el("w:ilvl", val=0)); n.append(el("w:numId", val=num)); pr.insert(0, n)
        self.rich(p, text, size)

    def command(self, text):
        """Dòng lệnh để gõ vào PowerShell: chữ đều, nền xám. Trong file .md là dòng lùi vào 4 dấu cách."""
        p = self.d.add_paragraph(); f = p.paragraph_format; f.left_indent = Inches(.3); f.space_after = Pt(6); f.line_spacing = 1
        r = p.add_run(text); r.font.name = "Consolas"; r.font.size = Pt(9.5); p._p.get_or_add_pPr().append(el("w:shd", val="clear", color="auto", fill="F1F3F5"))

    def table(self, rows, size=9.5, mono=()):
        n = max(map(len, rows)); rows = [r + [""] * (n - len(r)) for r in rows]
        # Tên dài kiểu a_b_c (tên test) được phép xuống dòng sau dấu gạch dưới, nếu không nó chiếm hết bảng
        rows = [[re.sub(r"\w{25,}", lambda m: m[0].replace("_", "_\u200b"), c) for c in r] for r in rows]
        # Cột rộng theo lượng chữ, nhưng không hẹp hơn từ dài nhất
        clean = [[re.sub(r"[*`]", "", c) for c in r] for r in rows]
        need = [max(len(w) for r in clean for w in re.split("[ \n\u200b]", r[c]) or [""]) * size * .0078 + .2 for c in range(n)]
        # Chia dần phần còn dư, mỗi lần cho cột làm bảng thấp đi nhiều nhất
        widths = [w * min(1, W / sum(need)) for w in need]; text = [[len(x) * size * .0072 for x in r] for r in clean]; step = (W - sum(widths)) / 80
        def height(c, w): return sum(max(1, r[c] / (w - .15)) ** 2 for r in text)
        for _ in range(80):
            best = max(range(n), key=lambda c: (height(c, widths[c]) - height(c, widths[c] + step), len(clean[-1][c]))); widths[best] += step
        t = self.grid(len(rows), widths)
        for ri, r in enumerate(rows):
            row = t.rows[ri]; trp = row._tr.get_or_add_trPr(); trp.append(el("w:cantSplit"))
            if ri == 0: trp.append(el("w:tblHeader"))
            for c, txt in enumerate(r):
                cell = row.cells[c]; p = cell.paragraphs[0]; p.paragraph_format.space_after = Pt(0); p.paragraph_format.line_spacing = 1
                if ri == 0: self.shade(cell); p.paragraph_format.keep_with_next = True
                self.rich(p, txt, size, ri == 0)
        self.gap()

    def shade(self, cell): cell._tc.get_or_add_tcPr().append(el("w:shd", val="clear", color="auto", fill="FDEFF4"))

    def gap(self):
        g = self.d.add_paragraph(); g.paragraph_format.space_after = Pt(4); g.paragraph_format.line_spacing = Pt(8)

    def grid(self, n, widths):
        """Bảng trống có viền xám, lề ô và độ rộng cột cho trước (inch)."""
        t = self.d.add_table(n, len(widths)); t.style = "Table Grid"; t.autofit = False; t.alignment = WD_TABLE_ALIGNMENT.CENTER
        pr = t._tbl.tblPr; b = OxmlElement("w:tblBorders")
        for side in ("top", "left", "bottom", "right", "insideH", "insideV"): b.append(el("w:" + side, val="single", sz=4, space=0, color="BFC4C9"))
        pr.append(b); m = OxmlElement("w:tblCellMar")
        for side, v in (("top", 50), ("left", 90), ("bottom", 50), ("right", 90)): m.append(el("w:" + side, w=v, type="dxa"))
        pr.append(m)
        for c, w in enumerate(widths):
            t.columns[c].width = Inches(w)
            for cell in t.columns[c].cells: cell.width = Inches(w)
        return t

    def usecase(self, lines):
        """Đặc tả một use case thành bảng hai cột: tên phần bên trái, nội dung từng ý bên phải.
        Luồng chính đánh số vì các ngoại lệ (4a, 5b...) trỏ tới số bước."""
        parts = []      # [tên phần, [(đánh số?, nội dung)]]
        for l in filter(None, lines):
            if m := re.fullmatch(r"\*\*(.+)\*\*", l): parts.append([m[1], []])
            elif m := re.match(r"- \*\*(.+?):\*\* (.+)", l):
                ideas = re.split(r", " if m[1] in ("Tác nhân", "Actor", "Actors") else r"(?<=\.) ", m[2])
                parts.append([m[1], [(False, x[0].upper() + x[1:]) for x in ideas]])
            elif m := re.match(r"(- |1\. )(.+)", l): parts[-1][1].append((m[1] != "- ", m[2]))
            else: raise ValueError(f"Dòng lạ trong đặc tả use case: {l}")
        t = self.grid(len(parts), (1.35, W - 1.35))
        for row, (name, items) in zip(t.rows, parts):
            row._tr.get_or_add_trPr().append(el("w:cantSplit")); left, right = row.cells; self.shade(left)
            title, _, note = name.partition(": "); p = left.paragraphs[0]; p.paragraph_format.space_after = Pt(0); self.rich(p, title, 10, True)
            if note: p = left.add_paragraph(); p.paragraph_format.space_after = Pt(0); self.rich(p, note[0].upper() + note[1:], 9)
            num = self.newnum(self.number) if items[0][0] else self.bn
            for i, (_, text) in enumerate(items):
                p = right.paragraphs[0] if i == 0 else right.add_paragraph(); self.item(text, num, p, 10); p.paragraph_format.line_spacing = 1
                p.paragraph_format.space_after = Pt(2 if i < len(items) - 1 else 0)
        self.gap()

    def caption(self, text, p=None):
        self.figs += 1
        p = p or self.d.add_paragraph(style="Caption"); p.add_run(f"{self.t['fig']} {self.figs}. {text}"); return p

    def picture(self, name, text, maxh=8.1):
        if name.startswith("SC"): maxh = 3.95     # ảnh màn hình: hai ảnh một trang
        f = HERE / "img" / f"{name}.png"; iw, ih = Image.open(f).size; w = min(W, maxh * iw / ih)
        p = self.d.add_paragraph(); p.alignment = AL.CENTER; p.paragraph_format.keep_with_next = True; p.paragraph_format.space_after = Pt(0)
        self.alt(p.add_run().add_picture(str(f), width=Inches(w)), text); self.caption(text)

    def alt(self, pic, text): pic._inline.docPr.set("descr", text)

    def pair(self, a, ca, b, cb):
        """Hai ảnh cạnh nhau, cùng chiều cao khung."""
        t = self.d.add_table(1, 2); t.autofit = False; t.alignment = WD_TABLE_ALIGNMENT.CENTER; t.rows[0]._tr.get_or_add_trPr().append(el("w:cantSplit"))
        for c, (n, text) in enumerate(((a, ca), (b, cb))):
            f = HERE / "img" / f"{n}.png"; iw, ih = Image.open(f).size; w = min(3.1, 4.3 * iw / ih)
            cell = t.rows[0].cells[c]; cell.width = Inches(W / 2); p = cell.paragraphs[0]; p.alignment = AL.CENTER; p.paragraph_format.space_after = Pt(0); p.paragraph_format.keep_with_next = True
            self.alt(p.add_run().add_picture(str(f), width=Inches(w)), text); q = cell.add_paragraph(style="Caption"); self.caption(text, q)

    def dbtable(self, name):
        y, n = self.t["yes"], self.t["no"]; assert len(SCHEMA[name]) == len(COLS[name]), name
        self.table([self.t["db"]] + [[c[0], c[1], y if c[2] else n, c[3], d.split("|")[self.i]] for c, d in zip(SCHEMA[name], COLS[name])], 9)

    def dbml(self):
        out = []
        for t, cols in SCHEMA.items():
            out.append(f"Table {t} {{"); pks = [c[0] for c in cols if c[3].startswith("PK")]
            for c, ty, null, cons in cols:
                a = []
                if c in pks and len(pks) == 1: a.append("pk")
                if "IDENTITY" in cons: a.append("increment")
                if not null and c not in pks: a.append("not null")
                if "UNIQUE" in cons: a.append("unique")
                if m := re.search(r"FK → (\w+)", cons):
                    p = m.group(1); a.append(f"ref: > {p}.{next(x[0] for x in SCHEMA[p] if x[3].startswith('PK'))}")
                if (m := re.search(r"DEFAULT (\S+)", cons)) and "SYSUTC" not in cons: a.append("default: " + (f"`{m.group(1)}`" if "(" in m.group(1) else m.group(1)))
                if m := re.search(r"CHECK IN \((.+?)\)", cons): a.append("note: '" + m.group(1).replace("'", "").replace(", ", " | ") + "'")
                ty = f'"{ty}"' if "max" in ty else ty
                out.append(f"  {c} {ty}" + (f" [{', '.join(a)}]" if a else ""))
            if len(pks) > 1: out.append(f"  indexes {{ ({', '.join(pks)}) [pk] }}")
            out.append("}")
        (HERE / "EGreetingsDb.dbml").write_text("\n".join(out), encoding="utf-8")
        p = self.d.add_paragraph(); p.paragraph_format.line_spacing = 1
        for i, l in enumerate(out):
            r = p.add_run(l); r.font.name = "Consolas"; r.font.size = Pt(8)
            if i < len(out) - 1: r.add_break()
        self.columns(p)

    def columns(self, p):
        """Đặt đoạn mã thành hai cột bằng hai ngắt phần liên tục."""
        for where, cols in ((p._p.getprevious(), 1), (p._p, 2)):
            s = copy.deepcopy(self.d.sections[-1]._sectPr)
            for x in s.findall(qn("w:cols")) + s.findall(qn("w:type")): s.remove(x)
            s.insert(len(s.findall(qn("w:headerReference")) + s.findall(qn("w:footerReference"))), el("w:type", val="continuous"))
            pg = s.find(qn("w:pgMar")); pg.addnext(el("w:cols", num=cols, space=360)); where.get_or_add_pPr().append(s)
        self.d.sections[-1].start_type = WD_SECTION.CONTINUOUS

    def cover(self):
        d, t = self.d, self.t
        for text, size, color, before in ((t["title"], 34, PINK, 170), (t["sub"], 18, None, 6), (t["prj"], 12, None, 6)):
            p = d.add_paragraph(); p.alignment = AL.CENTER; p.paragraph_format.space_before = Pt(before); r = p.add_run(text); r.font.size = Pt(size); r.bold = size > 12
            if color: r.font.color.rgb = color
        d.add_paragraph().paragraph_format.space_after = Pt(60); self.table([list(r) for r in t["team"]], 11)
        if self.doc != "report": self.toc()     # báo cáo đặt mục lục sau Certificate, bằng lệnh [[toc]]
        s = d.sections[0]; s.different_first_page_header_footer = True
        p = s.footer.paragraphs[0]; p.alignment = AL.RIGHT; p.add_run(f"E-Greetings · {t['page']} "); field(p, "PAGE", "1")
        for r in p.runs: r.font.size = Pt(9)

    def toc(self):
        """Mục lục ở trang riêng; Word điền số trang khi chạy finalize.ps1."""
        self.d.add_paragraph().add_run().add_break(WD_BREAK.PAGE)
        p = self.d.add_paragraph(); r = p.add_run(self.t["toc"]); r.bold = True; r.font.size = Pt(16); r.font.color.rgb = PINK
        field(self.d.add_paragraph(), r'TOC \o "1-2" \h \z \u', "…")

    def build(self):
        self.cover(); rows, num, first, uc = [], None, True, None     # uc: các dòng của use case đang đọc
        lines = load(self.doc, self.lang) + [""]
        def flush():
            if rows: self.table(list(rows)); rows.clear()
        for l in lines:
            if uc is not None:
                if not l.startswith("#"): uc.append(l); continue
                self.usecase(uc); uc = None
            if l.startswith("|"): rows.append([c.strip() for c in l.strip().strip("|").split("|")]) if l.strip() else 0; continue
            if l == "[[tasks]]":
                for n, (wk, vi, en, who, a, b, st) in enumerate(TASKS, 1): rows.append([str(n), str(wk), (vi, en)[self.i], who if isinstance(who, str) else who[self.i], a, b, st[self.i]])
                continue
            flush()
            if not l.startswith(("1. ", "    ")): num = None
            if not l: continue
            if m := re.match(r"(#+) (.+)", l):
                h = self.d.add_heading(m[2], len(m[1]))
                # Mục 1 sang trang mới, sau mục lục. Báo cáo thì mỗi phần lớn một trang mới
                if first or self.doc == "report" and len(m[1]) == 1: h.paragraph_format.page_break_before, first = True, False
                if re.search(r"UC\d+ – ", m[2]): uc = []
            elif l.startswith("    "): self.command(l.strip())
            elif l.startswith("- "): self.item(l[2:], self.bn)
            elif l.startswith("1. "): num = num or self.newnum(self.number); self.item(l[3:], num)
            elif m := re.match(r"!\[(.+)\]\((.+)\)", l): self.picture(m[2], m[1])
            elif m := re.match(r"\[\[(\w+):?(.*)\]\]", l):
                {"db": self.dbtable, "pair": lambda a: self.pair(*a.split("|")), "dbml": lambda a: self.dbml(), "toc": lambda a: self.toc()}[m[1]](m[2])
            else:
                p = self.d.add_paragraph(); self.rich(p, l)
                if re.fullmatch(r"\*\*.+\*\*", l): p.paragraph_format.keep_with_next = True; p.paragraph_format.space_before = Pt(6); p.paragraph_format.space_after = Pt(3)
        c = self.d.core_properties; c.title = f"E-Greetings – {self.t['sub']}"; c.author = "Nguyễn Duy Tân, Phạm Thanh Nhân, Phan Thị Phương Trúc"; c.language = self.t["lang"]; c.comments = ""
        out = ROOT / f"E-Greetings_{DOCS[self.doc][0]}_{self.lang.upper()}.docx"; self.d.save(out); return out

    @property
    def bn(self):
        if not hasattr(self, "_b"): self._b = self.newnum(self.bullet)
        return self._b


if __name__ == "__main__":
    ap = argparse.ArgumentParser(); ap.add_argument("lang", nargs="*", default=["vi", "en"]); ap.add_argument("--doc", default="srs", choices=[*DOCS, "all"]); a = ap.parse_args()
    for doc in DOCS if a.doc == "all" else [a.doc]:
        for lang in a.lang: print(Book(lang, doc).build())
