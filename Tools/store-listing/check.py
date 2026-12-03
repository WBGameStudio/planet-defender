# -*- coding: utf-8 -*-
import re, sys, unicodedata
sys.path.insert(0, sys.argv[1])
from texts import LANGS, DESCRIPTION, PLATFORM, ATTRIBUTION

LIMITS = {"play_title": 30, "play_short": 80, "ios_name": 30, "ios_subtitle": 30, "ios_promo": 170, "whats_new": 170}

def desc(lang, store):
    return DESCRIPTION[lang].format(platform=PLATFORM[lang][store], attribution=ATTRIBUTION[lang])

def words(s):
    return set(w for w in re.split(r"[^\w']+", s.lower()) if w)

def has_emoji(s):
    return any(unicodedata.category(c) == "So" and c not in "•" for c in s)

problems = []
for lang, d in LANGS.items():
    print("==", lang)
    for k, lim in LIMITS.items():
        n = len(d[k])
        flag = "" if n <= lim else "  <-- OVER"
        if n > lim: problems.append(f"{lang} {k} {n}>{lim}")
        print(f"  {k:13} {n:4}/{lim}{flag}  {d[k]}")
    for store in ("play", "ios"):
        t = desc(lang, store)
        n = len(t)
        if n > 4000: problems.append(f"{lang} desc {store} {n}")
        print(f"  desc_{store:4}     {n:4}/4000")
        bad = ["Playgama", "#1", "web", "browser", "Android", "iOS", "iPhone"]
        if store == "play": bad += ["Game Center", "iCloud", "App Store"]
        else: bad += ["Google", "Play Games", "Play Oyunlar", "Play Игр", "Play Juegos"]
        for b in bad:
            if b in t: problems.append(f"{lang} desc {store} mentions {b}")
        if has_emoji(t): problems.append(f"{lang} desc {store} emoji")
    kw = d["ios_keywords"]
    b = len(kw.encode("utf-8"))
    if b > 100: problems.append(f"{lang} keywords {b} bytes")
    if ", " in kw or kw != kw.strip(): problems.append(f"{lang} keywords spacing")
    kws = kw.split(",")
    if len(set(kws)) != len(kws): problems.append(f"{lang} keyword dup")
    overlap = words(kw) & words(d["ios_name"] + " " + d["ios_subtitle"])
    if overlap: problems.append(f"{lang} keyword overlap {overlap}")
    print(f"  keywords      {b:4}/100 bytes ({len(kw)} chars)  {kw}")
    for i, c in enumerate(d["captions"], 1):
        n = len(c)
        if n > 26: problems.append(f"{lang} caption {i} {n}")
        print(f"  caption {i}     {n:4}/26  {c}")
    for k in ("play_title", "ios_name"):
        if "Planet Defender" not in d[k]: problems.append(f"{lang} {k} brand")
print()
print("PROBLEMS:" if problems else "ALL WITHIN LIMITS")
for p in problems: print("  ", p)
