"""Publish the English article or both languages from a Windows terminal."""

import argparse
import hashlib
from urllib.error import URLError
from urllib.request import urlopen

from server import ARTICLE, upload_article_file


def upload_and_verify(relative_path, content_type):
    path = ARTICLE / relative_path
    contents = path.read_bytes()
    url = upload_article_file(relative_path, path, content_type)
    print(f"Uploaded: {url}")
    revision = hashlib.sha256(contents).hexdigest()[:16]
    try:
        with urlopen(f"{url}?revision={revision}", timeout=12) as response:
            if response.read(len(contents) + 1) == contents:
                print(f"Verified: {relative_path}")
                return True
    except (OSError, URLError):
        pass
    print(f"Public verification pending: {relative_path}")
    return False


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--all", action="store_true", help="Publish both articles and the updated Chinese images.")
    args = parser.parse_args()
    html = "text/html; charset=utf-8"
    files = [("en.html", html)]
    if args.all:
        files = [
            ("images/cover-zh.webp", "image/webp"),
            ("images/team-zh.webp", "image/webp"),
            ("zh.html", html),
            *files,
        ]
    try:
        checks = [upload_and_verify(relative_path, content_type) for relative_path, content_type in files]
    except (OSError, RuntimeError) as error:
        raise SystemExit(str(error)) from error
    if all(checks):
        print("All files uploaded and verified.")
    else:
        print("All files uploaded. Some public responses are still pending verification.")


if __name__ == "__main__":
    main()
