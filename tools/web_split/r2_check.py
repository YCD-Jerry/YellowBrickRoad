"""Make a tiny header-test set, and check what a server really sends for it.

    uv run --no-project --with brotli python tools/web_split/r2_check.py make OUT_DIR
        Writes OUT_DIR/site/ (upload this folder) and OUT_DIR/originals.sha256: index.html and Brotli files (Build/<hash>.wasm.unityweb, Build/<hash>.data.br)
        plus a Brotli test file of about 100 MB for the speed test (Build/<hash>.data.unityweb). No network.

    uv run --no-project --with brotli python tools/web_split/r2_check.py check BASE_URL TEST_DIR [--origin URL]
        For each test file: asks like a browser does (Accept-Encoding: br, Origin), prints the response headers,
        then checks that the raw body is the Brotli file we uploaded (not decoded, not re-encoded) and that it
        unpacks to the original. Works against serve_web.py too (http://localhost:8080).

If the network cannot be reached, set HTTPS_PROXY=http://127.0.0.1:10090. For the China speed test, turn the VPN
off and download the big file in a browser instead; this script runs through whatever network you are on.
"""
import argparse
import hashlib
import os
import sys
import time
import urllib.request

import brotli

HASH_W = "0123456789abcdef0123456789abcdef"
HASH_D = "fedcba9876543210fedcba9876543210"
HASH_B = "00112233445566778899aabbccddeeff"
# Smallest valid WebAssembly module: magic + version.
WASM = b"\x00asm\x01\x00\x00\x00" + b"\x00" * 4088
DATA = (b"YellowBrickRoad header test. " * 2000)
INDEX = b"<!doctype html><meta charset=utf-8><title>header test</title><p>wizofoz.cc header test</p>\n"


def make(out):
    site = os.path.join(out, "site")
    os.makedirs(os.path.join(site, "Build"), exist_ok=True)
    files = {
        "index.html": INDEX,
        f"Build/{HASH_W}.wasm.unityweb": brotli.compress(WASM),
        f"Build/{HASH_D}.data.br": brotli.compress(DATA),
    }
    # Speed-test file: ~100 MB of incompressible bytes, Brotli-wrapped like a real data file.
    big = os.urandom(100 * 2**20)
    files[f"Build/{HASH_B}.data.unityweb"] = brotli.compress(big, quality=1)
    originals = {"index.html": INDEX, f"Build/{HASH_W}.wasm.unityweb": WASM, f"Build/{HASH_D}.data.br": DATA,
                 f"Build/{HASH_B}.data.unityweb": big}
    for rel, body in files.items():
        with open(os.path.join(site, rel), "wb") as f:
            f.write(body)
    with open(os.path.join(out, "originals.sha256"), "w") as f:     # beside site/, so it is never uploaded
        for rel, body in originals.items():
            f.write(f"{hashlib.sha256(body).hexdigest()}  {rel}\n")
    print(f"Test set in {site}: " + ", ".join(f"{r} ({len(b)/2**20:.2f} MiB)" for r, b in files.items()))
    print(f"Upload {site}; keep {out} for the check.")


def check(base, folder, origin):
    expected = {}
    with open(os.path.join(folder, "originals.sha256")) as f:
        for line in f:
            digest, rel = line.strip().split("  ", 1)
            expected[rel] = digest
    ok = True
    for rel, digest in expected.items():
        url = base.rstrip("/") + "/" + rel
        req = urllib.request.Request(url, headers={"Accept-Encoding": "br, gzip", "Origin": origin,
                                                   "User-Agent": "Mozilla/5.0 (header check)"})
        t = time.time()
        try:
            with urllib.request.urlopen(req, timeout=300) as r:
                raw = r.read()          # urllib does not decode, so this is exactly what came over the wire
                h = r.headers
        except Exception as e:
            print(f"FAIL {rel}: {e}")
            ok = False
            continue
        dt = time.time() - t
        local_path = os.path.join(folder, "site", rel)
        local = open(local_path, "rb").read()
        enc = h.get("Content-Encoding")
        want_br = rel.endswith((".br", ".unityweb"))
        print(f"\n{rel}  ({len(raw)/2**20:.2f} MiB in {dt:.1f}s, {len(raw)/2**20/max(dt,1e-6):.2f} MiB/s)")
        for k in ("Content-Type", "Content-Encoding", "Cache-Control", "Content-Length", "ETag", "Last-Modified",
                  "Access-Control-Allow-Origin", "CF-Cache-Status", "Server"):
            print(f"  {k}: {h.get(k)}")
        problems = []
        if want_br and enc != "br":
            problems.append("Content-Encoding is not br")
        if not want_br and enc not in (None, "br", "gzip"):
            problems.append(f"unexpected Content-Encoding {enc}")
        if want_br:
            if raw != local:
                problems.append("body differs from the uploaded Brotli file (decoded or re-encoded on the way)")
            else:
                try:
                    if hashlib.sha256(brotli.decompress(raw)).hexdigest() != digest:
                        problems.append("unpacks, but not to the original")
                except Exception:
                    problems.append("does not unpack as Brotli")
            if "no-transform" not in (h.get("Cache-Control") or ""):
                problems.append("Cache-Control lacks no-transform")
        if rel.endswith(".wasm.unityweb") and (h.get("Content-Type") or "").split(";")[0] != "application/wasm":
            problems.append("wasm is not served as application/wasm")
        if rel != "index.html" and h.get("Access-Control-Allow-Origin") not in ("*", origin):
            problems.append("no CORS header for this origin (fine only if page and data share one host)")
        for p in problems:
            print("  PROBLEM: " + p)
        ok &= not [p for p in problems if not p.startswith("no CORS")]
    print("\nALL GOOD" if ok else "\nSOMETHING IS WRONG (see PROBLEM lines)")
    return ok


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    sub = ap.add_subparsers(dest="cmd", required=True)
    m = sub.add_parser("make")
    m.add_argument("out")
    c = sub.add_parser("check")
    c.add_argument("base_url")
    c.add_argument("test_dir")
    c.add_argument("--origin", default="https://wizofoz.cc")
    a = ap.parse_args()
    if a.cmd == "make":
        make(a.out)
    else:
        sys.exit(0 if check(a.base_url, a.test_dir, a.origin) else 1)


if __name__ == "__main__":
    main()
