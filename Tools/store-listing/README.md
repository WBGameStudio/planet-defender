# Store listing generator

`Documentation/Mobile/STORE_LISTING.md` is generated from `texts.py` so every length-limited field stays checked.

```bash
python3 Tools/store-listing/check.py Tools/store-listing
python3 Tools/store-listing/build.py Tools/store-listing Documentation/Mobile/STORE_LISTING.md
```

`check.py` reports lengths, emoji and keyword overlaps; `build.py` stops with an error if any field is over its store
limit (Play title 30, short description 80, full description 4000; App Store name and subtitle 30, promotional text
170, keywords 100 UTF-8 bytes; "What's new" 170; screenshot captions 26).
