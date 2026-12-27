#!/usr/bin/env python3
"""Mekân çizimlerini üretir: 6 tür x 3 ışık (gündüz, gün batımı, gece) = 18 SVG.
Çalıştır: python3 araclar/sahne_ciz.py   (çıktı: src/Kurdele.Web/wwwroot/img/sahne)"""
import math, random, pathlib

CIKTI = pathlib.Path(__file__).parent.parent / "src/Kurdele.Web/wwwroot/img/sahne"
G, Y = 1200, 750
ISIK = {
    1: dict(ust="#8fc3e0", alt="#fbe7d3", gunes="#fff6dc", yer="#8fae5d", yer2="#6f9148", uzak="#9db7a6", yaprak="#5f8547", yaprak2="#7da35a", ortu="#ffffff", ortu2="#e6dcea", duvar="#f3e6da", duvar2="#e2cdbd", su="#6fb1c4", su2="#a9d6dc", lamba=.55, gece=0),
    2: dict(ust="#5b3a78", alt="#ffb27a", gunes="#ffe0a3", yer="#7f8445", yer2="#5d6a37", uzak="#8a5f7f", yaprak="#4d6237", yaprak2="#74803f", ortu="#fff3e6", ortu2="#e7c6c0", duvar="#eec3a2", duvar2="#cf9480", su="#8a6f9c", su2="#f3ae8d", lamba=.85, gece=.35),
    3: dict(ust="#1b1238", alt="#56306b", gunes="#f6efd2", yer="#2f4236", yer2="#22332b", uzak="#33244f", yaprak="#26402f", yaprak2="#345340", ortu="#e9def2", ortu2="#a992bd", duvar="#6d4a72", duvar2="#4b3057", su="#27305e", su2="#5a4d8c", lamba=1, gece=1),
}
AL, ALTIN = "#b3122d", "#e3ae3a"

class Cizim:
    def __init__(s, no, tohum):
        s.p, s.no, s.r, s.o = ISIK[no], no, random.Random(tohum), []
        s.defs = [f'<linearGradient id="g" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="{s.p["ust"]}"/><stop offset="1" stop-color="{s.p["alt"]}"/></linearGradient>',
                  '<radialGradient id="h"><stop offset="0" stop-color="#ffe9ad" stop-opacity=".95"/><stop offset=".25" stop-color="#ffd27a" stop-opacity=".45"/><stop offset="1" stop-color="#ffc45e" stop-opacity="0"/></radialGradient>']
    def __call__(s, *x): s.o += x
    def dik(s, x, y, w, h, renk, r=0, ek=""): s(f'<rect x="{x:.0f}" y="{y:.0f}" width="{w:.0f}" height="{h:.0f}" fill="{renk}"{f" rx=\"{r}\"" if r else ""}{ek}/>')
    def dai(s, x, y, r, renk, ek=""): s(f'<circle cx="{x:.0f}" cy="{y:.0f}" r="{r:.1f}" fill="{renk}"{ek}/>')
    def elp(s, x, y, a, b, renk, ek=""): s(f'<ellipse cx="{x:.0f}" cy="{y:.0f}" rx="{a:.0f}" ry="{b:.0f}" fill="{renk}"{ek}/>')
    def yol(s, d, renk="none", ek=""): s(f'<path d="{d}" fill="{renk}"{ek}/>')
    def hale(s, x, y, r, k=1): s.dai(x, y, r, "url(#h)", f' opacity="{min(1, s.p["lamba"]*k):.2f}"')

    def gok(s, ufuk):
        s.dik(0, 0, G, Y, "url(#g)")
        if s.no == 3:
            for _ in range(90): s.dai(s.r.uniform(0, G), s.r.uniform(0, ufuk*.8), s.r.uniform(.6, 1.9), "#fff", f' opacity="{s.r.uniform(.3,.9):.2f}"')
        gx, gy = (930, 120) if s.no != 2 else (820, ufuk-40)
        s.dai(gx, gy, 120, s.p["gunes"], ' opacity=".18"'); s.dai(gx, gy, 52, s.p["gunes"], ' opacity=".95"')
        if s.no != 3:
            for x, y, k in ((210, 130, 1), (560, 80, .7), (1080, 210, .8)):
                s(f'<g fill="#fff" opacity="{.7 if s.no==1 else .28}" transform="translate({x} {y}) scale({k})"><ellipse rx="90" ry="17"/><ellipse cx="-26" cy="-14" rx="40" ry="20"/><ellipse cx="24" cy="-20" rx="46" ry="26"/></g>')
    def tepe(s, y, genlik, renk, faz=0):
        d = f"M0 {Y} L0 {y}"
        for x in range(0, G+1, 60): d += f" L{x} {y - genlik*(math.sin(x/170+faz)+.5*math.sin(x/70+faz*2)):.0f}"
        s.yol(d + f" L{G} {Y}Z", renk)
    def agac(s, x, y, b, koyu=False):
        a, c = (s.p["yaprak"], s.p["yaprak2"])
        s.yol(f"M{x-b*.06} {y} C{x-b*.02} {y-b*.3} {x-b*.12} {y-b*.45} {x-b*.2} {y-b*.6} L{x} {y-b*.42} L{x+b*.18} {y-b*.62} C{x+b*.08} {y-b*.4} {x+b*.05} {y-b*.25} {x+b*.09} {y}Z", "#4a3340" if s.no==3 else "#6b4a3a")
        for i in range(16):
            t = s.r.uniform(0, 6.28); m = s.r.uniform(.1, .34)*b
            s.dai(x+math.cos(t)*m*1.2, y-b*.74+math.sin(t)*m*.72, b*s.r.uniform(.11, .19), a if i < 9 or koyu else c, ' opacity=".96"')
    def selvi(s, x, y, b): s.yol(f"M{x} {y-b} C{x+b*.17} {y-b*.6} {x+b*.15} {y-b*.1} {x} {y} C{x-b*.15} {y-b*.1} {x-b*.17} {y-b*.6} {x} {y-b}Z", s.p["yaprak"])
    def isik_teli(s, x1, y1, x2, y2, sarkma=60, n=14):
        cx, cy = (x1+x2)/2, (y1+y2)/2+sarkma*2
        s.yol(f"M{x1} {y1} Q{cx} {cy} {x2} {y2}", "none", ' stroke="#3a2238" stroke-width="2" opacity=".55"')
        for i in range(1, n):
            t = i/n; x = (1-t)**2*x1+2*t*(1-t)*cx+t*t*x2; y = (1-t)**2*y1+2*t*(1-t)*cy+t*t*y2
            s.hale(x, y+8, 26); s.dai(x, y+8, 4.6, "#fff0c4")
    def cicek(s, x, y, b, n=9):
        for i in range(n):
            t = s.r.uniform(0, 6.28); m = s.r.uniform(0, b)
            s.dai(x+math.cos(t)*m, y+math.sin(t)*m*.6, b*s.r.uniform(.26, .42), s.r.choice(["#fff7f2", "#f3c7cf", AL, "#d8506a", "#f7e3c4"]))
        for i in range(4): s.elp(x+s.r.uniform(-b, b), y+s.r.uniform(0, b*.6), b*.32, b*.13, s.p["yaprak"])
    def masa(s, x, y, k=1):
        p = s.p
        s.elp(x, y+66*k, 118*k, 17*k, "#1a0d1f", ' opacity=".2"')
        for dx in (-104, -58, 58, 104):
            s.dik(x+dx*k-13*k, y-34*k, 26*k, 52*k, ALTIN, 5*k, ' opacity=".85"'); s.dik(x+dx*k-8*k, y-28*k, 16*k, 34*k, p["ortu2"], 3*k)
        s.yol(f"M{x-86*k} {y} Q{x-92*k} {y+40*k} {x-98*k} {y+66*k} Q{x} {y+84*k} {x+98*k} {y+66*k} Q{x+92*k} {y+40*k} {x+86*k} {y}Z", p["ortu"])
        for i in range(-3, 4): s.yol(f"M{x+i*24*k} {y+10*k} Q{x+i*25*k} {y+44*k} {x+i*28*k} {y+72*k}", "none", f' stroke="{p["ortu2"]}" stroke-width="{3*k:.1f}"')
        s.elp(x, y, 88*k, 19*k, p["ortu"]); s.elp(x, y+1*k, 80*k, 15*k, p["ortu2"], ' opacity=".45"')
        s.dik(x-4*k, y-44*k, 8*k, 42*k, ALTIN, 2); s.cicek(x, y-54*k, 23*k)
        for dx in (-42, 42):
            s.hale(x+dx*k, y-24*k, 34*k); s.dik(x+dx*k-3*k, y-18*k, 6*k, 16*k, "#fff3dd", 2); s.dai(x+dx*k, y-22*k, 3.6*k, "#ffd46b")
    def kemer(s, x, y, w, h):
        s.yol(f"M{x-w/2} {y} L{x-w/2} {y-h*.55} A{w/2} {h*.45} 0 0 1 {x+w/2} {y-h*.55} L{x+w/2} {y}", "none", f' stroke="{ALTIN}" stroke-width="7"')
        s.yol(f"M{x-w/2} {y-h*.62} C{x-w*.42} {y-h*.4} {x-w*.3} {y-h*.2} {x-w*.46} {y} L{x-w*.56} {y} C{x-w*.52} {y-h*.3} {x-w*.56} {y-h*.5} {x-w/2} {y-h*.62}Z", s.p["ortu"], ' opacity=".92"')
        s.yol(f"M{x+w/2} {y-h*.62} C{x+w*.42} {y-h*.4} {x+w*.3} {y-h*.2} {x+w*.46} {y} L{x+w*.56} {y} C{x+w*.52} {y-h*.3} {x+w*.56} {y-h*.5} {x+w/2} {y-h*.62}Z", s.p["ortu"], ' opacity=".92"')
        for i in range(15):
            t = math.pi*(1 + i/14); s.cicek(x+math.cos(t)*w/2, y-h*.55+math.sin(t)*h*.45, 17, 5)
    def avize(s, x, y, k=1):
        s.yol(f"M{x} 0 L{x} {y-40*k}", "none", f' stroke="{ALTIN}" stroke-width="3"'); s.hale(x, y, 170*k, .9)
        for w, dy in ((84, 0), (56, -26), (28, -48)):
            s.yol(f"M{x-w*k} {y+dy*k} Q{x} {y+(dy+26)*k} {x+w*k} {y+dy*k}", "none", f' stroke="{ALTIN}" stroke-width="{4*k:.1f}"')
            for i in range(7):
                t = i/6; cx = x-w*k+2*w*k*t; cy = y+dy*k+26*k*2*t*(1-t)
                s.dik(cx-2*k, cy-13*k, 4*k, 12*k, "#fff6e2", 1); s.dai(cx, cy-16*k, 3.6*k, "#ffe08a")
                s.yol(f"M{cx} {cy} l{4*k} {9*k} l{-4*k} {9*k} l{-4*k} {-9*k}Z", "#fff", ' opacity=".75"')
    def perde(s, x, w, h, yon=1):
        s.yol(f"M{x} 0 L{x+w*yon} 0 C{x+w*.9*yon} {h*.45} {x+w*.25*yon} {h*.55} {x+w*.22*yon} {h*.62} C{x+w*.3*yon} {h*.8} {x+w*.42*yon} {h} {x+w*.45*yon} {h} L{x} {h}Z", "#7d0f2a")
        for i in range(1, 5): s.yol(f"M{x+w*yon*i/5} 0 C{x+w*yon*i/5.6} {h*.4} {x+w*yon*i/22} {h*.52} {x+w*yon*i/24} {h*.62} C{x+w*yon*i/18} {h*.8} {x+w*yon*i/12} {h*.9} {x+w*yon*i/11} {h}", "none", ' stroke="#4f0920" stroke-width="5" opacity=".55"')
        s.elp(x+w*.12*yon, h*.62, w*.13, 11, ALTIN)
    def cift(s, x, y, k=1):
        """Arkadan görünen gelin ve damat."""
        s.elp(x, y+4*k, 80*k, 10*k, "#1a0d1f", ' opacity=".25"')
        s.yol(f"M{x-22*k} {y-92*k} C{x-30*k} {y-60*k} {x-78*k} {y-14*k} {x-84*k} {y+4*k} Q{x-34*k} {y+14*k} {x+8*k} {y+3*k} C{x+2*k} {y-30*k} {x-4*k} {y-64*k} {x-8*k} {y-92*k}Z", "#fffdfb")
        s.yol(f"M{x-15*k} {y-124*k} C{x-40*k} {y-90*k} {x-52*k} {y-40*k} {x-60*k} {y-6*k} L{x-6*k} {y-20*k} L{x-4*k} {y-112*k}Z", "#fff", ' opacity=".55"')
        s.dai(x-14*k, y-112*k, 12*k, "#5a3426"); s.cicek(x-14*k, y-122*k, 6*k, 5)
        s.yol(f"M{x+14*k} {y-94*k} Q{x+30*k} {y-104*k} {x+48*k} {y-94*k} L{x+52*k} {y-46*k} L{x+46*k} {y+2*k} L{x+33*k} {y+2*k} L{x+31*k} {y-40*k} L{x+28*k} {y+2*k} L{x+15*k} {y+2*k} L{x+11*k} {y-46*k}Z", "#2a1a33")
        s.dai(x+31*k, y-114*k, 12*k, "#2c1a18"); s.yol(f"M{x-4*k} {y-84*k} Q{x+6*k} {y-62*k} {x+15*k} {y-60*k}", "none", f' stroke="#e9b99a" stroke-width="{6*k:.1f}" stroke-linecap="round"')
    def kaydet(s, ad):
        (CIKTI / f"{ad}-{s.no}.svg").write_text(f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {G} {Y}" preserveAspectRatio="xMidYMid slice"><defs>{"".join(s.defs)}</defs>{"".join(s.o)}</svg>', encoding="utf8")

def balo(c):
    ton = {1: ("#f5e9e6", "#e5cfd2", "#c9a8ae", "#b98a6a"), 2: ("#8d3b55", "#6f2844", "#53193a", "#8a4a3a"), 3: ("#4a1c4f", "#36133f", "#260b30", "#50283f")}[c.no]
    c.dik(0, 0, G, Y, ton[0]); c.yol(f"M0 0H{G}L960 120H240Z", ton[1]); c.dik(240, 120, 720, 330, ton[1])
    for i in range(5):
        x = 285+i*140; c.yol(f"M{x} 430V230a45 45 0 0 1 90 0V430Z", c.p["ust"] if c.no != 1 else "#cfe3ee"); c.yol(f"M{x} 430V230a45 45 0 0 1 90 0V430M{x+45} 186V430M{x} 300H{x+90}", "none", f' stroke="{ALTIN}" stroke-width="4"')
    c.yol(f"M0 {Y}L240 450H960L{G} {Y}Z", ton[3])
    for i in range(-6, 7): c.yol(f"M{600+i*60} 450L{600+i*190} {Y}", "none", f' stroke="{ton[2]}" stroke-width="2" opacity=".5"')
    for y in (480, 530, 610, 700): c.yol(f"M0 {y}H{G}", "none", f' stroke="{ton[2]}" stroke-width="2" opacity=".35"')
    c.elp(600, 610, 330, 78, "#ffe9c0", f' opacity="{.22+.12*c.p["gece"]:.2f}"')
    c.kemer(600, 470, 210, 250); c.cift(600, 560, 1.05)
    c.avize(600, 150, 1.15); c.avize(300, 120, .8); c.avize(900, 120, .8)
    c.masa(330, 520, .72); c.masa(870, 520, .72); c.masa(180, 630, 1.05); c.masa(1020, 630, 1.05)
    c.perde(0, 210, 700); c.perde(G, 210, 700, -1)
def kir(c):
    c.gok(390); c.tepe(380, 26, c.p["uzak"], 1); c.tepe(430, 18, c.p["yer2"], 2.4); c.tepe(480, 8, c.p["yer"], .4)
    for x, b in ((90, 170), (150, 210), (1080, 200), (1140, 160)): c.selvi(x, 480, b)
    c.yol("M540 480 L660 480 L840 750 L360 750Z", c.p["ortu"], ' opacity=".55"')
    for i in range(7): t = i/6; c.cicek(540-180*t, 488+240*t, 9+15*t, 6); c.cicek(660+180*t, 488+240*t, 9+15*t, 6)
    c.kemer(600, 500, 200, 250); c.cift(600, 575, .95)
    c.masa(300, 540, .7); c.masa(900, 540, .7); c.masa(170, 640, 1); c.masa(1030, 640, 1)
    c.agac(20, 660, 520); c.agac(1190, 660, 520)
    c.isik_teli(60, 250, 600, 190, 55); c.isik_teli(600, 190, 1140, 250, 55); c.isik_teli(30, 330, 1170, 330, 75, 24)
def konak(c):
    p = c.p; c.gok(300); c.tepe(330, 16, p["uzak"], 2)
    c.dik(150, 170, 900, 330, p["duvar"]); c.yol("M110 175L190 95H1010L1090 175Z", "#8f3b34" if c.no != 3 else "#4c2340")
    for i in range(24): c.yol(f"M{205+i*34} 98L{140+i*40} 174", "none", ' stroke="#000" stroke-width="2" opacity=".14"')
    for i in range(7):
        x = 195+i*122; c.dik(x, 200, 78, 100, "#6b3f34" if c.no != 3 else "#3a2038", 3); c.dik(x+7, 207, 64, 86, "#ffdf9b" if c.no > 1 else "#d9e8ea"); c.yol(f"M{x+39} 207V293M{x+7} 250H{x+71}", "none", ' stroke="#6b3f34" stroke-width="4"')
        if c.no > 1: c.hale(x+39, 250, 85, .5)
    c.dik(150, 316, 900, 14, p["duvar2"])
    for i in range(6):
        x = 176+i*146; c.yol(f"M{x} 500V400a59 56 0 0 1 118 0V500Z", "#3c2030" if c.no == 3 else "#8a5a52"); c.yol(f"M{x} 500V400a59 56 0 0 1 118 0V500", "none", f' stroke="{p["duvar2"]}" stroke-width="10"'); c.hale(x+59, 410, 72, .9); c.dai(x+59, 408, 6, "#ffe6a8")
    c.dik(0, 500, G, 250, "#b9a096" if c.no == 1 else "#8c6470" if c.no == 2 else "#3d2a49")
    for y in (520, 548, 586, 636, 700): c.yol(f"M0 {y}H{G}", "none", ' stroke="#000" stroke-width="2" opacity=".12"')
    for i in range(-8, 9): c.yol(f"M{600+i*75} 500L{600+i*200} {Y}", "none", ' stroke="#000" stroke-width="2" opacity=".1"')
    c.elp(600, 640, 120, 26, p["duvar2"]); c.elp(600, 632, 104, 20, p["su"]); c.dik(588, 560, 24, 70, p["duvar2"], 4); c.elp(600, 562, 52, 12, p["duvar"])
    for d in (-1, 1): c.yol(f"M600 556 Q{600+d*34} 520 {600+d*58} 622", "none", ' stroke="#fff" stroke-width="3" opacity=".7"')
    c.masa(300, 590, .85); c.masa(900, 590, .85); c.masa(110, 655, 1.05); c.masa(1090, 655, 1.05); c.cift(745, 690, .95)
    c.isik_teli(150, 180, 600, 330, 45); c.isik_teli(600, 330, 1050, 180, 45)
def su(c, y1, y2=Y):
    c.dik(0, y1, G, y2-y1, c.p["su"])
    for i in range(70):
        y = c.r.uniform(y1+4, y2); k = (y-y1)/(Y-y1); w = 20+90*k; x = c.r.uniform(-20, G); c.dik(x, y, w, 1.5+3*k, c.p["su2"], 2, f' opacity="{c.r.uniform(.25,.75):.2f}"')
    gx = 930 if c.no != 2 else 820
    for i in range(14): y = y1+6+i*(y2-y1)/15; c.dik(gx-30-i*4+c.r.uniform(-12, 12), y, 60+i*8, 4, c.p["gunes"], 2, ' opacity=".5"')
def sahil(c):
    c.gok(370); c.tepe(372, 20, c.p["uzak"], .6); su(c, 372)
    kum = {1: "#f0dcb8", 2: "#dba683", 3: "#5d4868"}[c.no]
    c.yol(f"M0 {Y}V600 C250 560 420 640 640 610 S1010 560 {G} 600V{Y}Z", kum); c.yol("M0 596 C250 556 420 636 640 606 S1010 556 1200 596", "none", ' stroke="#fff" stroke-width="7" opacity=".7"')
    c.yol("M520 640L575 420H665L760 640Z", "#a9795a" if c.no != 3 else "#573a53")
    for i in range(11): t = i/10; y = 420+220*t; c.yol(f"M{575-55*t:.0f} {y:.0f}H{665+95*t:.0f}", "none", ' stroke="#000" stroke-width="2" opacity=".2"')
    for i in range(5):
        t = i/4; y = 430+190*t; h = 40+42*t
        for x in (575-55*t, 665+95*t): c.dik(x-4, y-h, 8, h+8, ALTIN if i % 2 else "#fff", 2); c.hale(x, y-h, 34); c.dai(x, y-h-4, 5, "#fff0c4")
    c.kemer(620, 440, 150, 190); c.cift(622, 500, .72)
    c.masa(270, 610, .85); c.masa(960, 610, .85); c.masa(110, 660, 1.05); c.masa(1100, 660, 1.05); c.masa(430, 670, 1.0); c.masa(860, 680, 1.0)
    for x, y, d in ((40, 640, 1), (1165, 640, -1)):
        c.yol(f"M{x-8} {y}C{x-2} {y-140} {x+20*d} {y-230} {x+44*d} {y-330}l{12*d} 4C{x+36*d} {y-220} {x+20} {y-120} {x+14} {y}Z", "#7a5642" if c.no != 3 else "#40293f")
        for a in range(-200, 21, 37): r = math.radians(a); tx, ty = x+50*d+math.cos(r)*150, y-330+math.sin(r)*70+50; c.yol(f"M{x+50*d} {y-330}Q{(x+50*d+tx)/2:.0f} {y-400} {tx:.0f} {ty:.0f}Q{(x+50*d+tx)/2:.0f} {y-355} {x+50*d} {y-330}Z", c.p["yaprak"])
def sehir(c, taban, n, renk, pencere=True, ust=230):
    x = -20
    while x < G:
        w, h = c.r.randint(48, 100), c.r.randint(60, ust); c.dik(x, taban-h, w, h, renk)
        if pencere:
            for yy in range(int(taban-h+12), int(taban-8), 20):
                for xx in range(int(x+9), int(x+w-10), 17):
                    if c.r.random() < (.18 if c.no == 1 else .5): c.dik(xx, yy, 7, 9, "#ffe2a0" if c.no != 1 else "#eef6f8", 0, f' opacity="{c.r.uniform(.5,1):.2f}"')
        x += w+c.r.randint(0, 12)
def teras(c):
    c.gok(430); sehir(c, 470, 0, c.p["uzak"], False, 270); sehir(c, 500, 0, {1: "#8ba3b4", 2: "#6a4568", 3: "#2a1c47"}[c.no], True, 210)
    c.dik(0, 490, G, 260, {1: "#c9b3a4", 2: "#9b6a66", 3: "#41304f"}[c.no])
    for i in range(-9, 10): c.yol(f"M{600+i*70} 490L{600+i*200} {Y}", "none", ' stroke="#000" stroke-width="2" opacity=".13"')
    for y in (520, 565, 630, 710): c.yol(f"M0 {y}H{G}", "none", ' stroke="#000" stroke-width="2" opacity=".12"')
    c.dik(0, 420, G, 74, "#e8f4f8", 0, ' opacity=".28"'); c.dik(0, 414, G, 8, ALTIN)
    for x in range(0, G+1, 150): c.dik(x-3, 418, 6, 76, ALTIN)
    c.elp(600, 610, 260, 60, "#ffe9c0", ' opacity=".28"'); c.kemer(600, 520, 190, 250); c.cift(600, 600, 1)
    c.masa(310, 560, .78); c.masa(890, 560, .78); c.masa(150, 645, 1.08); c.masa(1050, 645, 1.08)
    for x in (30, 1170): c.dik(x-5, 120, 10, 400, "#3a2238", 3)
    c.isik_teli(30, 130, 600, 90, 60); c.isik_teli(600, 90, 1170, 130, 60); c.isik_teli(30, 215, 1170, 215, 75, 26); c.dik(595, 0, 10, 92, "#3a2238")
def tekne(c):
    c.gok(400); sehir(c, 418, 0, c.p["uzak"], True, 90)
    for x in (170, 1010):       # iki ayaklı köprü
        c.dik(x-7, 170, 14, 250, "#7d5673" if c.no != 1 else "#8296a3"); c.dik(x+17, 170, 14, 250, "#7d5673" if c.no != 1 else "#8296a3")
    c.yol("M-60 330Q60 260 182 172Q600 430 1022 172Q1140 260 1260 330", "none", f' stroke="{"#7d5673" if c.no != 1 else "#8296a3"}" stroke-width="4"'); c.dik(0, 362, G, 9, "#7d5673" if c.no != 1 else "#8296a3")
    for i in range(27): x = 200+i*31; t = (x-182)/840; y = 172+258*2*t*(1-t); c.dik(x, y, 2, 362-y, "#7d5673" if c.no != 1 else "#8296a3", 0, ' opacity=".7"')
    su(c, 418)
    c.elp(600, 676, 500, 26, "#120a1e", ' opacity=".3"')
    c.yol("M120 540H1085L1010 672Q600 700 235 672Q160 640 120 540Z", "#fffaf5" if c.no != 3 else "#d9cbe6"); c.yol("M150 600H1050L1040 618H162Z", AL)
    c.dik(235, 440, 740, 100, "#fff" if c.no != 3 else "#cbbbdc", 8); c.dik(300, 330, 560, 16, ALTIN, 6)
    for x in range(306, 860, 137): c.dik(x, 340, 8, 104, "#fff")
    for i in range(12): x = 262+i*58; c.dik(x, 462, 42, 48, "#ffdc95" if c.no != 1 else "#8cb9c9", 8); c.no != 1 and c.hale(x+21, 486, 60, .5)
    c.cift(600, 440, .62); c.masa(420, 405, .4); c.masa(770, 405, .4)
    c.isik_teli(120, 520, 300, 336, 12, 9); c.isik_teli(300, 322, 860, 322, 22, 20); c.isik_teli(860, 336, 1082, 520, 12, 9)
    for i in range(15): c.dai(150+i*62, 553, 6, "#ffe7a6"); 
    for i in range(22): y = 690+c.r.uniform(0, 50); c.dik(c.r.uniform(80, 1100), y, 80, 4, "#ffd98f" if c.no != 1 else "#fff", 2, ' opacity=".4"')

CIKTI.mkdir(parents=True, exist_ok=True)
for i, (ad, f) in enumerate(dict(balosalonu=balo, kirbahcesi=kir, tarihikonak=konak, sahilmekani=sahil, teras=teras, davetteknesi=tekne).items()):
    for no in ISIK:
        c = Cizim(no, i*10+no); f(c); c.kaydet(ad)
boyut = sum(p.stat().st_size for p in CIKTI.glob("*.svg"))
print(f"{len(list(CIKTI.glob('*.svg')))} çizim, {boyut//1024} KB")
