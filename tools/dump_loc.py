"""Write every I2 Localization term with all translations to re/loc/terms.json and one TSV per language.
usage: python -I tools/dump_loc.py [CloverPit_Data]"""
import sys, os, json; sys.stdout.reconfigure(encoding="utf-8")
G = sys.argv[1] if len(sys.argv) > 1 else r"C:\Program Files (x86)\Steam\steamapps\common\CloverPit\CloverPit_Data"
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__))); OUT = os.path.join(ROOT, "re", "loc")
import struct
data = None
for f in ("resources.assets", "sharedassets0.assets", "globalgamemanagers.assets"):
    b = open(os.path.join(G, f), "rb").read()
    i = b.find(b"SCREEN_MENU_TITLE_BET")
    if i >= 0: data = b; print("source:", f, i); break
def s(p):
    n = struct.unpack_from("<i", data, p)[0]
    if not 0 <= n < 60000: raise ValueError(n)
    e = p + 4 + n; return data[p + 4:e].decode("utf-8"), (e + 3) & ~3
# A TermData: Term, TermType int, Description?, Languages[], Flags[], Languages_Touch[] ; found by trying each candidate layout.
import re
terms = {}
for m in re.finditer(rb"[A-Z][A-Z0-9_ /\-]{3,90}", data):
    p = m.start() - 4
    if p < 0 or p % 4: continue
    try:
        name, q = s(p)
        if name != m.group().decode(): continue
        typ = struct.unpack_from("<i", data, q)[0]
        if not 0 <= typ < 12: continue
        q += 4
        n = struct.unpack_from("<i", data, q)[0]
        if not 5 <= n <= 20: 
            _, q = s(q); n = struct.unpack_from("<i", data, q)[0]
            if not 5 <= n <= 20: continue
        q += 4; tr = []
        for _ in range(n): t, q = s(q); tr.append(t)
        terms[name] = tr
    except (ValueError, UnicodeDecodeError, struct.error): continue
print(len(terms), "terms;", "columns:", {len(v) for v in terms.values()})
print(terms.get("YOUR_LANGUAGE_TRANSLATED"))
json.dump(terms, open(os.path.join(OUT, "terms.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=0)
# Column 0 holds the developers' comment on the term; then the languages in this order.
LANGS = ["note", "en", "it", "fr", "de", "es", "pt-br", "zh-hans", "ja", "ko", "ru"]
for c, code in enumerate(LANGS):
    with open(os.path.join(OUT, code + ".tsv"), "w", encoding="utf-8", newline="\n") as f:
        for k in sorted(terms): f.write(k + "\t" + terms[k][c].replace("\n", "\\n") + "\n")
