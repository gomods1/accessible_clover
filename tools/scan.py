"""Looks through the texts dumped in the game (Core/Dev.cs: charms, abilities) for left-over markup, lost or doubled words. usage: python tools/scan.py [lang ...]"""
import re, sys, glob, os
sys.stdout.reconfigure(encoding="utf-8")
want = sys.argv[1:]
for f in sorted(glob.glob(os.path.join(os.path.dirname(__file__), "..", "re", "dumps", "dump_*_*.txt"))):
    lang = os.path.basename(f).split("_", 2)[2][:-4]
    if want and lang not in want: continue
    rows = [l.rstrip("\n") for l in open(f, encoding="utf-8-sig")]
    bad = [r for r in rows if re.search(r"[<>\[\]{}\ue000\ue001]|NULL|No string|sprite|€|\$", r)]
    dbl = [m.group() for r in rows for m in re.finditer(r"\b(\w{2,})[ ,«»\"“”„]+\1\b|\b(\w{3})\w*[ «»\"“”„]+\2\w*\b", r, re.I) if not re.search(r"\d", m.group())]
    lost = [m.group() for r in rows for m in [re.search(r".{0,14}(?:\d(?:张|枚の|点)[。，、をがで和）]| \.| ,|\( ?\)|（）).{0,8}", r)] if m]
    print(lang, os.path.basename(f).split("_")[1], len(rows), "markup", len(bad), "doubled", len(dbl), "lost", len(lost))
    for x in bad[:3]: print("   M", x[:160])
    for x in dbl[:7]: print("   D", x)
    for x in lost[:6]: print("   L", x)
