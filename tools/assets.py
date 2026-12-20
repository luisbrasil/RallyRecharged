"""Generate the original speed badge and input symbols with Python's standard library."""
import struct
import zlib
from pathlib import Path

OUT = Path(__file__).resolve().parents[1] / "build"
CLEAR = (0, 0, 0, 0)
INK = (15, 26, 49, 255)
WHITE = (250, 252, 255, 255)
GOLD = (255, 200, 33, 255)


def raster(width, height, pixel):
    data = bytearray()
    for y in range(height):
        for x in range(width):
            samples = [pixel(x + (i + .5) / 4, y + (j + .5) / 4)
                       for i in range(4) for j in range(4)]
            solid = [p for p in samples if p[3]]
            data.extend(sum(p[c] for p in solid) // max(1, len(solid)) for c in range(3))
            data.append(255 * len(solid) // 16)
    return bytes(data)


def png(size, rgba):
    def chunk(tag, data):
        return struct.pack(">I", len(data)) + tag + data + struct.pack(">I", zlib.crc32(tag + data))
    rows = b"".join(b"\0" + rgba[i:i+4*size] for i in range(0, len(rgba), 4*size))
    return (b"\x89PNG\r\n\x1a\n" +
            chunk(b"IHDR", struct.pack(">IIBBBBB", size, size, 8, 6, 0, 0, 0)) +
            chunk(b"IDAT", zlib.compress(rows, 9)) + chunk(b"IEND", b""))


def badge(x, y):
    if max(0, abs(x-32)-17)**2 + max(0, abs(y-32)-17)**2 > 14**2:
        return CLEAR
    if y > 46:
        return WHITE if (int(x/8) + int((y-46)/8)) % 2 else INK
    if 7 < y < 43:
        left = 31 - (y-7)*.77 if y < 27 else 30 - (y-27)*.42
        right = 47 - (y-7)*.8 if y < 21 else 49 - (y-21)*1.17
        if left < x < right:
            return GOLD
    return INK


LETTERS = {
    "A": ("01110","11011","11011","11111","11011","11011","11011"),
    "B": ("11110","11011","11011","11110","11011","11011","11110"),
    "E": ("111","100","110","100","111"),
    "S": ("111","100","111","001","111"),
    "C": ("111","100","100","100","111"),
}


def letter(x, y, name, scale):
    grid = LETTERS[name]
    row = int(y // scale + 0) if y >= 0 else -1
    col = int(x // scale) if x >= 0 else -1
    return 0 <= row < len(grid) and 0 <= col < len(grid[0]) and grid[row][col] == "1"


def prompt(x, y, family):
    second = x >= 31
    x -= 47 if second else 15
    y -= 14
    if family == 0:  # Legacy installations lack keyboard pixels. Draw a return arrow and Esc.
        if abs(x) > 14 or abs(y) > 11:
            return CLEAR
        if second:
            mark = any(letter(x+11-8*i, y+5, key, 2) for i, key in enumerate("ESC"))
        else:
            mark = ((-8 < x < 8 and 0 < y < 3) or (5 < x < 8 and -6 < y < 2)
                    or (-9 < x < -2 and abs(abs(y-1.5)-(x+9)) < 2))
        return INK if mark or max(abs(x)-12, abs(y)-9) > 0 else WHITE
    radius = (x*x + y*y)**.5
    if radius > 13.5:
        return CLEAR
    if family == 1:
        color = (240, 66, 70, 255) if second else (64, 215, 118, 255)
        mark = letter(x+5, y+7, "B" if second else "A", 2)
    else:
        color = (255, 108, 127, 255) if second else (105, 182, 255, 255)
        mark = 6 < radius < 9 if second else abs(abs(x)-abs(y)) < 2.1 and max(abs(x), abs(y)) < 7
    return color if mark or radius > 11.8 else INK


if __name__ == "__main__":
    OUT.mkdir(exist_ok=True)
    images = []
    for size in [16, 32, 48, 64, 128, 256]:
        im = png(size, raster(size, size, lambda x, y: badge(x*64/size, y*64/size)))
        images.append((size, im))
    index = struct.pack("<HHH", 0, 1, len(images))
    offset = len(index) + len(images)*16
    for n, im in images:
        index += struct.pack("<BBBBHHII", n % 256, n % 256, 0, 0, 1, 32, len(im), offset)
        offset += len(im)
    (OUT/"Rally.ico").write_bytes(index + b"".join(im for _, im in images))
    (OUT/"icon.png").write_bytes(images[-1][1])
    glyphs = [raster(63, 28, lambda x, y: prompt(x, y, k)) for k in range(3)]
    with (OUT/"prompts.h").open("w", encoding="ascii") as header:
        header.write("static const unsigned char glyphs[3][7056] = {\n")
        for g in glyphs:
            header.write("{" + ",".join(map(str, g)) + "},\n")
        header.write("};\n")
