"""Scan finished videos for words that must never ship. The word list lives outside the repo
(D:/GameDev/_eval/private_words.txt, one per line), so the names themselves are never in a tracked file."""
import re, sys
words = [w.strip().lower().encode() for w in open(r'D:\GameDev\_eval\private_words.txt', encoding='utf8') if w.strip()]
for f in sys.argv[1:]:
    b = open(f, 'rb').read().lower()
    print(f, 'hits:', [w.decode() for w in words if w in b])
