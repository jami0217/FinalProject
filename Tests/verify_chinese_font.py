"""Read-only check of bundled CJK coverage and the Resources font configuration.

This checks font data, not Unity's native glyph rendering or Game View layout.
"""
from bisect import bisect_right
from pathlib import Path
import re
import struct

project = Path(__file__).resolve().parents[1]
assets = project / "Assets"
configuration = (assets / "Resources/GymChineseFont.asset").read_text()
paths = {}
for meta in assets.rglob("*.meta"):
    match = re.search(r"^guid: (\w+)", meta.read_text(), re.M)
    if match:
        paths[match[1]] = Path(str(meta)[:-5])

def reference(field):
    guid = re.search(r"^  " + field + r": .*guid: (\w+)", configuration, re.M)[1]
    assert guid in paths, f"Missing {field} reference: {guid}"
    return paths[guid]

source = reference("sourceFont")
font_asset = reference("fontAsset")
script = reference("m_Script")
assert script.name == "ChineseFontProvider.cs"
assert "includeFontData: 1" in Path(str(source) + ".meta").read_text()
source_guid = re.search(r"^guid: (\w+)", Path(str(source) + ".meta").read_text(), re.M)[1]
assert "m_SourceFontFileGUID: " + source_guid in font_asset.read_text()

data = source.read_bytes()
assert data[:4] in (b"OTTO", b"\x00\x01\x00\x00"), "Source must contain actual font bytes"
tables = {}
for index in range(struct.unpack_from(">H", data, 4)[0]):
    tag, _, offset, length = struct.unpack_from(">4sIII", data, 12 + 16 * index)
    tables[tag] = (offset, length)
cmap = tables[b"cmap"][0]
groups = None
for index in range(struct.unpack_from(">H", data, cmap + 2)[0]):
    platform, encoding, offset = struct.unpack_from(">HHI", data, cmap + 4 + 8 * index)
    start = cmap + offset
    if struct.unpack_from(">H", data, start)[0] == 12 and (platform == 0 or (platform == 3 and encoding == 10)):
        count = struct.unpack_from(">I", data, start + 12)[0]
        groups = list(struct.iter_unpack(">III", data[start + 16:start + 16 + count * 12]))
        break
assert groups, "A Unicode format-12 cmap is required for this bundled font"
starts = [group[0] for group in groups]

def has_glyph(character):
    code = ord(character)
    index = bisect_right(starts, code) - 1
    return index >= 0 and code <= groups[index][1] and groups[index][2] + code - groups[index][0] != 0

characters = set("繁體中文深蹲焦慮器材對話")
for path in list((assets / "script").rglob("*.cs")) + list((assets / "Scenes").glob("*.unity")) + list((assets / "Dialogue").glob("*.asset")):
    text = path.read_text()
    if path.suffix == ".unity":
        text += "".join(chr(int(code, 16)) for code in re.findall(r"\\u([0-9a-fA-F]{4})", text))
    characters.update(c for c in text if "\u3400" <= c <= "\u9fff" or "\uf900" <= c <= "\ufaff")
missing = sorted(c for c in characters if not has_glyph(c))
assert not missing, "Missing CJK glyphs: " + "".join(missing)
print(f"PASS: bundled font covers {len(characters)} CJK characters used by the scripts/scenes/dialogue assets; Resources references and included font data are valid.")
