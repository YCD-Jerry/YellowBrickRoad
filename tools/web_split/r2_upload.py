"""Upload a web build (or a small test set) to Cloudflare R2 with the headers a browser needs.

    uv run --no-project --with boto3 python tools/web_split/r2_upload.py FOLDER PREFIX          # dry run: prints the plan
    uv run --no-project --with boto3 python tools/web_split/r2_upload.py FOLDER PREFIX --go     # really uploads

FOLDER is a local folder (a build, or a test set made by r2_check.py make). PREFIX is the folder in the
bucket, e.g. test/headers-1 or v1. Without --go nothing is sent, and no credentials are needed.

Rules (docs/promo/11_hosting_and_domain.md):
- Brotli files (*.br, *.unityweb from a Brotli build) get Content-Encoding: br, the real Content-Type of the file
  inside, and no-transform so Cloudflare does not re-encode them.
- index.html, Addressables catalogs and settings are never cached for long (no-cache).
- Files whose name carries a 32-hex hash are cached for a year (immutable). Everything else: 5 minutes.
- A prefix outside test/ needs --release, and a build with uncompressed .data/.wasm is refused unless
  --allow-uncompressed (test prefixes only). Putting the game online is the user's call, not this script's.

Credentials come only from environment variables, which the user sets in their own terminal:
    R2_ACCOUNT_ID, R2_ACCESS_KEY_ID, R2_SECRET_ACCESS_KEY, R2_BUCKET
They are never printed, written to a file or passed on the command line.
If R2 cannot be reached, set HTTPS_PROXY=http://127.0.0.1:10090 (the VPN's local proxy) first.
"""
import argparse
import os
import re
import sys

# Inner extension -> Content-Type. Checked against the name with any .br/.unityweb suffix removed.
TYPES = (
    (".wasm", "application/wasm"),
    (".framework.js", "application/javascript"),
    (".loader.js", "application/javascript"),
    (".js", "application/javascript"),
    (".data", "application/octet-stream"),
    (".symbols.json", "application/json"),
    (".json", "application/json"),
    (".html", "text/html; charset=utf-8"),
    (".css", "text/css; charset=utf-8"),
    (".bundle", "application/octet-stream"),
    (".bin", "application/octet-stream"),
    (".hash", "text/plain; charset=utf-8"),
    (".xml", "application/xml"),
    (".png", "image/png"),
    (".jpg", "image/jpeg"),
    (".jpeg", "image/jpeg"),
    (".webp", "image/webp"),
    (".ico", "image/x-icon"),
    (".svg", "image/svg+xml"),
    (".woff2", "font/woff2"),
    (".txt", "text/plain; charset=utf-8"),
    (".mp4", "video/mp4"),
    (".zip", "application/zip"),
)
BROTLI_SUFFIXES = (".br", ".unityweb")
HASH = re.compile(r"[0-9a-f]{32}")
NO_CACHE_NAMES = ("index.html", "catalog.bin", "catalog.json", "catalog.hash", "settings.json")

LONG = "public, max-age=31536000, immutable"
SHORT = "public, max-age=300"
NO_CACHE = "no-cache"


def plan_for(rel_path):
    """Headers for one file, from its path relative to the upload folder (forward slashes)."""
    name = rel_path.rsplit("/", 1)[-1].lower()
    inner = name
    encoding = None
    for suffix in BROTLI_SUFFIXES:
        if inner.endswith(suffix):
            inner = inner[: -len(suffix)]
            encoding = "br"
            break
    content_type = "application/octet-stream"
    for suffix, kind in TYPES:
        if inner.endswith(suffix):
            content_type = kind
            break
    if name in NO_CACHE_NAMES or inner in NO_CACHE_NAMES:
        cache = NO_CACHE
    elif HASH.search(name):
        cache = LONG
    else:
        cache = SHORT
    if encoding:
        cache += ", no-transform"
    return content_type, encoding, cache


def collect(folder):
    files = []
    for root, _, names in os.walk(folder):
        for n in sorted(names):
            full = os.path.join(root, n)
            rel = os.path.relpath(full, folder).replace("\\", "/")
            files.append((rel, full, os.path.getsize(full)))
    return sorted(files)


def uncompressed_build(files):
    """True when Build/ holds raw .data or .wasm and no Brotli files: the quick test build, never for players."""
    build = [r for r, _, _ in files if r.lower().startswith("build/")]
    raw = [r for r in build if r.lower().endswith((".data", ".wasm"))]
    brotli = [r for r in build if r.lower().endswith(BROTLI_SUFFIXES)]
    return bool(raw) and not brotli


def client():
    need = ("R2_ACCOUNT_ID", "R2_ACCESS_KEY_ID", "R2_SECRET_ACCESS_KEY", "R2_BUCKET")
    missing = [k for k in need if not os.environ.get(k)]
    if missing:
        sys.exit("Missing environment variables: " + ", ".join(missing) + " (set them yourself; never paste them in chat)")
    import boto3
    from botocore.config import Config
    s3 = boto3.client(
        "s3",
        endpoint_url=f"https://{os.environ['R2_ACCOUNT_ID']}.r2.cloudflarestorage.com",
        aws_access_key_id=os.environ["R2_ACCESS_KEY_ID"],
        aws_secret_access_key=os.environ["R2_SECRET_ACCESS_KEY"],
        region_name="auto",
        config=Config(retries={"max_attempts": 5, "mode": "standard"}),
    )
    return s3, os.environ["R2_BUCKET"]


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("folder")
    ap.add_argument("prefix", help="folder in the bucket, e.g. test/headers-1 or v1")
    ap.add_argument("--go", action="store_true", help="really upload (default is a dry run)")
    ap.add_argument("--release", action="store_true", help="allow a prefix outside test/ (only after the user says so)")
    ap.add_argument("--allow-uncompressed", action="store_true", help="allow the uncompressed test build (test/ only)")
    ap.add_argument("--skip-existing", action="store_true", help="skip hashed files already in the bucket with the same size")
    args = ap.parse_args()

    folder = os.path.abspath(args.folder)
    prefix = args.prefix.strip("/")
    if not os.path.isdir(folder):
        sys.exit("No folder " + folder)
    if not prefix or ".." in prefix.split("/"):
        sys.exit("Give a prefix such as test/headers-1 or v1 (never the bucket root)")
    is_test = prefix == "test" or prefix.startswith("test/")
    if not is_test and not args.release:
        sys.exit(f"Prefix '{prefix}' is outside test/. Uploading the game is the user's decision: add --release only after they say so.")

    files = collect(folder)
    if not files:
        sys.exit("Folder is empty")
    if uncompressed_build(files):
        if not args.allow_uncompressed or not is_test:
            sys.exit("This is an uncompressed build (raw .data/.wasm, no Brotli files). It must not go online; "
                     "for a header test use a test/ prefix and --allow-uncompressed.")

    total = sum(s for _, _, s in files)
    print(f"{'UPLOAD' if args.go else 'DRY RUN'}: {len(files)} files, {total / 2**20:.2f} MiB -> <bucket>/{prefix}/")
    for rel, _, size in files:
        kind, enc, cache = plan_for(rel)
        print(f"  {rel:<80} {size / 2**20:9.2f} MiB  {kind:<28} {('br' if enc else '-'):<3} {cache}")
    if not args.go:
        print("Nothing sent. Add --go to upload.")
        return

    from boto3.s3.transfer import TransferConfig
    s3, bucket = client()
    transfer = TransferConfig(multipart_threshold=64 * 2**20, multipart_chunksize=64 * 2**20, max_concurrency=4)
    sent = skipped = 0
    for rel, full, size in files:
        key = f"{prefix}/{rel}"
        kind, enc, cache = plan_for(rel)
        if args.skip_existing and HASH.search(rel.rsplit("/", 1)[-1].lower()):
            try:
                if s3.head_object(Bucket=bucket, Key=key)["ContentLength"] == size:
                    skipped += 1
                    continue
            except Exception:
                pass
        extra = {"ContentType": kind, "CacheControl": cache}
        if enc:
            extra["ContentEncoding"] = enc
        s3.upload_file(full, bucket, key, ExtraArgs=extra, Config=transfer)
        sent += 1
        print(f"  sent {key}")
    print(f"Done: {sent} sent, {skipped} skipped.")


if __name__ == "__main__":
    main()
