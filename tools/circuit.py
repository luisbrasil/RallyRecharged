"""Extract only our self-contained x86 routine from the MASM COFF object."""
from pathlib import Path
from struct import unpack_from

obj = Path("Circuit.obj").read_bytes()
machine, count, _, _, _, optional, _ = unpack_from("<HHIIIHH", obj)
if machine != 0x14C or optional:
    raise ValueError("Expected an x86 object")
sections = []
for i in range(count):
    name, _, _, size, offset, _, _, reloc, _, _ = unpack_from("<8s6I2HI", obj, 20 + i * 40)
    if name.rstrip(b"\0") in (b".text", b".text$mn"):
        if reloc or not 0 < size <= 0x1A227 - 0x1A15E or offset + size > len(obj):
            raise ValueError("Unexpected Circuit code size or unresolved references")
        sections.append(obj[offset:offset + size])
code, = sections
Path("Circuit.bin").write_bytes(code.ljust(0x1A227 - 0x1A15E, b"\x90"))
