"""Tiny helper to write animated SVGs (CSS keyframes + SMIL) in light and dark themes.
No dependencies. GitHub shows animated SVGs inside <img>/<picture> tags in a README."""
from html import escape

THEMES = {
    "light": dict(bg="#f6f8fa", card="#ffffff", line="#d0d7de", ink="#1f2328", mute="#57606a",
                  a="#0969da", b="#1a7f37", c="#9a6700", d="#8250df", e="#cf222e",
                  fa="#ddf4ff", fb="#dafbe1", fc="#fff8c5", fd="#fbefff", fe="#ffebe9"),
    "dark":  dict(bg="#0d1117", card="#161b22", line="#30363d", ink="#e6edf3", mute="#8b949e",
                  a="#58a6ff", b="#3fb950", c="#d29922", d="#bc8cff", e="#ff7b72",
                  fa="#0c2d4d", fb="#0f2d1a", fc="#3a2d08", fd="#2a1a47", fe="#4a1a1a"),
}
FONT = "font-family:'Segoe UI',Roboto,Helvetica,Arial,sans-serif"


class Svg:
    def __init__(self, w, h, theme, cycle=12.0):
        self.w, self.h, self.t, self.cycle = w, h, THEMES[theme], cycle
        self.body, self.keys = [], {}
        self.uid = 0

    # ---- animation helpers -------------------------------------------------
    def _appear(self, p):
        name = f"ap{int(p*10)}"
        if name not in self.keys:
            self.keys[name] = (f"@keyframes {name}{{0%,{p:.1f}%{{opacity:0;transform:translateY(10px)}}"
                               f"{p+3:.1f}%,93%{{opacity:1;transform:none}}98%,100%{{opacity:0;transform:none}}}}")
        return f"animation:{name} {self.cycle}s ease-out infinite"

    def _draw(self, p, span=4):
        name = f"dr{int(p*10)}"
        if name not in self.keys:
            self.keys[name] = (f"@keyframes {name}{{0%,{p:.1f}%{{stroke-dashoffset:1;opacity:1}}"
                               f"{p+span:.1f}%,93%{{stroke-dashoffset:0;opacity:1}}98%,100%{{stroke-dashoffset:0;opacity:0}}}}")
        return f"stroke-dasharray:1;stroke-dashoffset:1;animation:{name} {self.cycle}s linear infinite"

    def _grow(self, p, span=6):
        name = f"gr{int(p*10)}"
        if name not in self.keys:
            self.keys[name] = (f"@keyframes {name}{{0%,{p:.1f}%{{transform:scaleX(0)}}"
                               f"{p+span:.1f}%,93%{{transform:scaleX(1)}}98%,100%{{transform:scaleX(0)}}}}")
        return f"transform-box:fill-box;transform-origin:0 50%;animation:{name} {self.cycle}s cubic-bezier(.2,.7,.2,1) infinite"

    def _growy(self, p, span=6):
        name = f"gy{int(p*10)}"
        if name not in self.keys:
            self.keys[name] = (f"@keyframes {name}{{0%,{p:.1f}%{{transform:scaleY(0)}}"
                               f"{p+span:.1f}%,93%{{transform:scaleY(1)}}98%,100%{{transform:scaleY(0)}}}}")
        return f"transform-box:fill-box;transform-origin:50% 100%;animation:{name} {self.cycle}s cubic-bezier(.2,.7,.2,1) infinite"

    # ---- shapes -------------------------------------------------------------
    def color(self, k):
        return self.t[k]

    def text(self, x, y, s, size=16, fill="ink", weight=400, anchor="start", at=None, rtl=False, opacity=1):
        st = f"{FONT};font-size:{size}px;font-weight:{weight}"
        if at is not None: st += ";" + self._appear(at)
        self.body.append(f'<text x="{x}" y="{y}" fill="{self.t.get(fill, fill)}" text-anchor="{anchor}" opacity="{opacity}" style="{st}">{escape(s)}</text>')

    def box(self, x, y, w, h, title, sub=None, hue="a", at=0, size=17, subs=None, r=10):
        t = self.t
        g = [f'<g style="{self._appear(at)}">',
             f'<rect x="{x}" y="{y}" width="{w}" height="{h}" rx="{r}" fill="{t["f"+hue]}" stroke="{t[hue]}" stroke-width="1.6"/>']
        lines = subs if subs else ([sub] if sub else [])
        ty = y + (h/2 + 6 if not lines else 26)
        g.append(f'<text x="{x+w/2}" y="{ty}" text-anchor="middle" fill="{t["ink"]}" style="{FONT};font-size:{size}px;font-weight:600">{escape(title)}</text>')
        for i, l in enumerate(lines):
            g.append(f'<text x="{x+w/2}" y="{ty+20+i*16}" text-anchor="middle" fill="{t["mute"]}" style="{FONT};font-size:12.5px">{escape(l)}</text>')
        g.append('</g>')
        self.body.append("".join(g))

    def arrow(self, d, hue="mute", at=0, width=2.2, head=True, dash=None):
        t = self.t; self.uid += 1; mid = f"m{self.uid}"
        col = t[hue]
        mark = f' marker-end="url(#{mid})"' if head else ""
        self.body.append(f'<defs><marker id="{mid}" viewBox="0 0 10 10" refX="8" refY="5" markerWidth="7" markerHeight="7" orient="auto-start-reverse"><path d="M0 0L10 5L0 10z" fill="{col}"/></marker></defs>'
                         f'<path d="{d}" pathLength="1" fill="none" stroke="{col}" stroke-width="{width}" stroke-linecap="round"{mark} style="{self._draw(at)}"/>')

    def dot(self, path, dur, hue="a", r=6, begin=0):
        self.body.append(f'<circle r="{r}" fill="{self.t[hue]}"><animateMotion dur="{dur}s" begin="{begin}s" repeatCount="indefinite" path="{path}"/></circle>')

    def bar(self, x, y, w, h, hue="a", at=0, vertical=False, rx=4):
        st = self._growy(at) if vertical else self._grow(at)
        self.body.append(f'<rect x="{x}" y="{y}" width="{w}" height="{h}" rx="{rx}" fill="{self.t[hue]}" style="{st}"/>')

    def raw(self, s): self.body.append(s)

    def render(self, title):
        t = self.t
        css = "".join(self.keys.values()) + "@media (prefers-reduced-motion:reduce){*{animation:none!important;opacity:1!important;transform:none!important;stroke-dashoffset:0!important}}"
        return (f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {self.w} {self.h}" width="{self.w}" height="{self.h}" role="img" aria-label="{escape(title)}">'
                f'<title>{escape(title)}</title><style>{css}</style>'
                f'<rect width="{self.w}" height="{self.h}" rx="14" fill="{t["bg"]}" stroke="{t["line"]}"/>'
                + "".join(self.body) + '</svg>')
