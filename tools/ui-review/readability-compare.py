#!/usr/bin/env python3
"""Compare two sweep reports for the readability bar.

Usage: readability-compare.py --before <dir|report.json> --after <dir|report.json>
           [--pages ids] [--allow allow.json]
           [--zero-contrast <comma ids|phase> --exceptions contrast-exceptions.json] [--root <phase-dir>]

A relative report path that does not exist from the current directory is read from the phase folder (QBR or --root).

A directory holds report.json (an array with one record per manifest id x UA x width). For every record present with
status 200 in BEFORE, AFTER fails when it has:
  - a contrast failure BEFORE did not have (multiset by selector, text sample and bar),
  - a control visible in BEFORE that is missing, hidden, zero-sized or outside the page in AFTER, minus renames and
    removals named in the allow file ({ id: { "renamed": {old: new}, "removed": [key, ...] } }),
  - horizontal overflow that BEFORE did not have,
  - a phone target under 44px that BEFORE did not have,
  - a focused control with no ring that BEFORE did not have,
  - a console error, page error or failed request BEFORE did not have,
  - an editor Tab probe that got worse (focus left before and does not now; label or description lost),
  - more poster text overflowing its box than BEFORE,
  - an action that failed, or an assert that failed, where BEFORE's did not,
  - a status other than 200 where BEFORE had 200, or the capture missing.
--zero-contrast also fails on every contrast failure with inMain true on the named rows (ids, or `phase` for every
phase-scope manifest row), under either User-Agent at every width, whether carried over from BEFORE or new, unless an
entry of the exceptions file matches it ({ "entries": [ { "id", "ua", "selector", "reason", "sample"? } ] }; an entry
without a reason does not count).
Poster glyph floors: an exceptions entry of kind "poster-glyph-floor" ({ "kind", "ids": [row ids], "ua": [..], "poster": key,
"floor": { "worstGlyphP10", "darkestPixel" }, "reason" }) records poster text accepted below 4.5:1 and holds it to a floor. With
--exceptions, every AFTER record of those rows is checked against the probe's per-poster glyph figures (posterGlyphs); a
poster key whose worst glyph or darkest pixel measures below its floor fails, an entry without a reason does not count, and a
poster absent from the page is not checked. An entry may carry "widths": [..]; it then applies only at those widths, and
replaces the unscoped entry for the same poster, row and UA there (the unscoped floor still holds at every other width).
Prints a JSON summary; prints `ok` and exits 0 when clean, exits 1 otherwise.
"""
import argparse
import json
import os
import re
import sys
from collections import Counter

from qbr import ROOT as QBR


def load(label):
    path = label if label.endswith(".json") else os.path.join(label, "report.json")
    if not os.path.isabs(path) and not os.path.exists(path):
        path = os.path.join(QBR, path)
    with open(path) as f:
        data = json.load(f)
    return {(r["id"], r["ua"], r.get("width") or r.get("variant")): r for r in data}


def norm(msg):
    return re.sub(r"https?://localhost:\d+", "", msg)


def cfail_key(f):
    # A failure without a text sample is keyed by selector and bar only, counted as a multiset, so an element that
    # already failed and only changed colour or size is not a new failure; a real new one still raises the count.
    return (f["selector"], f.get("sample") or "", f["bar"])


def phase_ids():
    with open(os.path.join(QBR, "manifest.json")) as f:
        m = json.load(f)
        return {r["id"] for r in (m if isinstance(m, list) else m["rows"]) if r["scope"] == "phase"}


def errs(r):
    return set(map(norm, (r.get("consoleErrors") or []) + (r.get("pageErrors") or []) + (r.get("failedRequests") or [])))


def compare(a, b, allow):
    problems = []
    if b.get("status") != 200:
        problems.append(f"status {b.get('status')} (BEFORE had 200)")
        return problems
    # A failure that BEFORE had on the same element, whose text sample only changed because the plan re-rendered it
    # (a date format), is named in the allow file as contrastCarried: [[selector, sample], ...] and is not counted new.
    carried = {tuple(x) for x in (allow.get("contrastCarried") or [])}
    b_fails = [f for f in (b.get("contrastFailures") or []) if (f["selector"], f.get("sample") or "") not in carried]
    new_c = Counter(map(cfail_key, b_fails)) - Counter(map(cfail_key, a.get("contrastFailures") or []))
    if new_c:
        problems.append({"newContrastFailures": [list(k) for k in new_c][:10], "count": sum(new_c.values())})
    bc = {c["key"]: c for c in (b.get("controls") or [])}
    renamed = (allow.get("renamed") or {})
    removed = set(allow.get("removed") or [])
    lost = []
    for c in a.get("controls") or []:
        # Only controls a person could reach in BEFORE count: one already off the page or zero-sized there is no loss.
        if not c.get("visible") or c.get("outside") or c.get("zeroSized") or c["key"] in removed:
            continue
        j = bc.get(renamed.get(c["key"], c["key"]))
        if j is None:
            lost.append([c["key"], "missing"])
        elif not j.get("visible") or j.get("zeroSized") or j.get("outside"):
            lost.append([c["key"], "hidden" if not j.get("visible") else ("zero-sized" if j.get("zeroSized") else "outside")])
    if lost:
        problems.append({"controlsLost": lost[:10], "count": len(lost)})
    if b.get("overflow") and not a.get("overflow"):
        problems.append("new horizontal overflow")
    small_carried = set(allow.get("smallCarried") or [])
    new_t = Counter(t["key"] for t in b.get("smallTargets") or [] if t["key"] not in small_carried) - Counter(t["key"] for t in a.get("smallTargets") or [])
    if new_t:
        problems.append({"newSmallTargets": sorted(new_t)[:10], "count": sum(new_t.values())})
    new_f = Counter(x["key"] for x in b.get("focusRingMissing") or []) - Counter(x["key"] for x in a.get("focusRingMissing") or [])
    if new_f:
        problems.append({"newFocusRingMissing": sorted(new_f)[:10], "count": sum(new_f.values())})
    if errs(b) - errs(a):
        problems.append({"newErrors": sorted(errs(b) - errs(a))[:5]})
    ea, eb = a.get("editorTab") or {}, b.get("editorTab") or {}
    if ea.get("present"):
        worse = []
        if not eb.get("present"):
            worse.append("editor missing")
        else:
            if ea.get("leaves") and not eb.get("leaves"):
                worse.append("Tab no longer leaves the editor")
            if ea.get("ariaLabel") and not eb.get("ariaLabel"):
                worse.append("editor lost its aria-label")
            if ea.get("describedby") and not eb.get("describedby"):
                worse.append("editor lost aria-describedby")
        if worse:
            problems.append({"editorTabWorse": worse})
    if len(b.get("posterOverflow") or []) > len(a.get("posterOverflow") or []):
        problems.append({"posterOverflow": len(b.get("posterOverflow") or []), "before": len(a.get("posterOverflow") or [])})
    af = {(x.get("type"), x.get("selector")) for x in a.get("actionFailures") or []}
    new_af = [x for x in b.get("actionFailures") or [] if (x.get("type"), x.get("selector")) not in af]
    if new_af:
        problems.append({"newActionFailures": new_af[:5]})
    asf = {x["expr"] for x in a.get("assertFailures") or []}
    new_as = [x for x in b.get("assertFailures") or [] if x["expr"] not in asf]
    if new_as:
        problems.append({"newAssertFailures": new_as[:5]})
    return problems


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--before", required=True)
    ap.add_argument("--after", required=True)
    ap.add_argument("--pages")
    ap.add_argument("--allow")
    ap.add_argument("--zero-contrast", dest="zero")
    ap.add_argument("--exceptions")
    args = ap.parse_args()

    A, B = load(args.before), load(args.after)
    allow = json.load(open(args.allow)) if args.allow else {}
    only = set(args.pages.split(",")) if args.pages else None
    ok = True
    rows = []
    for key in sorted(A, key=lambda k: (k[0], k[1], str(k[2]))):
        ra = A[key]
        if only and key[0] not in only:
            continue
        if ra.get("skipReason") or ra.get("status") != 200:
            continue
        rb = B.get(key)
        if rb is None or rb.get("skipReason"):
            problems = ["capture missing or skipped in AFTER"]
        else:
            problems = compare(ra, rb, {**allow.get(key[0], {}), **allow.get(f"{key[0]}@{key[1]}", {})})  # "<id>@<ua>" overrides the id's entry for one User-Agent
        if problems:
            ok = False
            rows.append({"id": key[0], "ua": key[1], "width": key[2], "problems": problems})

    residual = []
    if args.zero:
        ids = phase_ids() if args.zero == "phase" else set(args.zero.split(","))
        entries = []
        if args.exceptions:
            entries = [e for e in json.load(open(args.exceptions)).get("entries", []) if e.get("reason", "").strip()]

        def excepted(rid, ua, f):
            return any(e.get("id") == rid and e.get("ua") == ua and e.get("selector") == f["selector"]
                       and (not e.get("sample") or e.get("sample") == (f.get("sample") or "")) for e in entries)

        by_row = Counter()
        for key, rb in sorted(B.items(), key=lambda kv: (kv[0][0], kv[0][1], str(kv[0][2]))):
            if key[0] not in ids or (only and key[0] not in only) or rb.get("skipReason"):
                continue
            for f in rb.get("contrastFailures") or []:
                if f.get("inMain") and not excepted(key[0], key[1], f):
                    by_row[(key[0], key[1], str(key[2]))] += 1
        residual = [{"id": k[0], "ua": k[1], "width": k[2], "inMainContrastFailures": n} for k, n in by_row.items()]
        if residual:
            ok = False

    glyph_viol = []
    if args.exceptions:
        floors = [e for e in json.load(open(args.exceptions)).get("entries", []) if e.get("kind") == "poster-glyph-floor" and e.get("reason", "").strip()]
        for key, rb in sorted(B.items(), key=lambda kv: (kv[0][0], kv[0][1], str(kv[0][2]))):
            if only and key[0] not in only or rb.get("skipReason"):
                continue
            seen = {g["key"]: g for g in rb.get("posterGlyphs") or []}
            def _w(v):
                try:
                    return int(v)
                except (TypeError, ValueError):
                    return v
            for e in floors:
                if key[0] not in e.get("ids", []) or key[1] not in e.get("ua", []):
                    continue
                # Width-scoped floors: an entry with "widths" applies only at those widths; an entry without
                # "widths" applies at every width that no width-scoped entry for the same poster, row and UA covers.
                if "widths" in e:
                    if _w(key[2]) not in [_w(x) for x in e["widths"]]:
                        continue
                elif any(o is not e and o.get("poster") == e["poster"] and key[0] in o.get("ids", []) and key[1] in o.get("ua", [])
                         and _w(key[2]) in [_w(x) for x in o.get("widths", [])] for o in floors):
                    continue
                g = seen.get(e["poster"])
                if not g:
                    continue
                fl = e["floor"]
                if g["worstGlyphP10"] < fl["worstGlyphP10"] or g["darkestPixel"] < fl["darkestPixel"]:
                    glyph_viol.append({"id": key[0], "ua": key[1], "width": key[2], "poster": e["poster"], "measured": {"worstGlyphP10": g["worstGlyphP10"], "darkestPixel": g["darkestPixel"]}, "floor": fl})
        if glyph_viol:
            ok = False

    summary = {"compared": len([k for k in A if not only or k[0] in only]), "failingRows": len(rows), "problems": rows[:50]}
    if args.exceptions:
        summary["posterGlyphFloors"] = {"violations": len(glyph_viol), "detail": glyph_viol[:50]}
    if args.zero:
        summary["residualContrast"] = {"rows": len(residual), "total": sum(r["inMainContrastFailures"] for r in residual), "detail": residual[:50]}
    print(json.dumps(summary, indent=2))
    if ok:
        print("ok")
        return 0
    print("FAIL")
    return 1


if __name__ == "__main__":
    sys.exit(main())
