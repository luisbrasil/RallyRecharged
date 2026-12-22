"""Exercise the assembled selector with synthetic state and simulated callbacks."""
from itertools import permutations
from pathlib import Path
from struct import pack

from unicorn import Uc, UC_ARCH_X86, UC_HOOK_CODE, UC_MODE_32
from unicorn.x86_const import (
    UC_X86_REG_EAX, UC_X86_REG_EBX, UC_X86_REG_ECX, UC_X86_REG_EDI,
    UC_X86_REG_EIP, UC_X86_REG_ESI, UC_X86_REG_ESP,
)

CODE = (Path(__file__).resolve().parents[1] / "build" / "Circuit.bin").read_bytes()
ENTRY, RESUME, SKIP = 0x41A15E, 0x41A227, 0x41B64E
STATE, ROSTER, VTABLE, ELIGIBLE, STACK = 0x100000, 0x120000, 0x124000, 0x125000, 0x13F000


def select(order, humans=2, mode=4, network=0, eligible=None):
    if eligible is None:
        eligible = range(1, humans + 1)
    cpu = Uc(UC_ARCH_X86, UC_MODE_32)
    cpu.mem_map(0x400000, 0x50000)
    cpu.mem_map(STATE, 0x40000)
    cpu.mem_write(ENTRY, CODE)

    def put(address, value):
        cpu.mem_write(address, pack("<I", value))

    def read(address):
        return int.from_bytes(cpu.mem_read(address, 4), "little")

    def callback(machine, address, size, data):
        if address in (RESUME, SKIP):
            machine.emu_stop()
            return
        sp = machine.reg_read(UC_X86_REG_ESP)
        cleanup = 4
        if address == 0x41BF60:
            value = ROSTER
        elif address == ELIGIBLE:
            value = int(read(machine.reg_read(UC_X86_REG_ECX) + 0x4C) in eligible)
        elif address == 0x446240:
            assert read(sp + 4) == 200
            value = 2
            cleanup += 20
        else:
            return
        machine.reg_write(UC_X86_REG_EAX, value)
        machine.reg_write(UC_X86_REG_ESP, sp + cleanup)
        machine.reg_write(UC_X86_REG_EIP, read(sp))

    put(STACK + 0x20, mode)
    put(STATE + 0x34B4, network)
    put(STATE + 0x212C, humans)
    put(STATE + 0x212E, len(order))
    for index, driver in enumerate(order):
        put(STATE + 0x2EB0 + index * 4, driver)
    put(VTABLE + 20, ELIGIBLE)
    # Deliberately place a CPU driver first in the linked list.
    put(ROSTER + 0x2C, ROSTER + 256)
    for index, driver in enumerate((5, 1, 2, 3, 4), 1):
        node = ROSTER + index * 256
        put(node, VTABLE)
        put(node + 0x4C, driver)
        if index < 5:
            put(node + 0x1C, node + 256)
    cpu.reg_write(UC_X86_REG_ESP, STACK)
    cpu.reg_write(UC_X86_REG_ESI, STATE)
    cpu.reg_write(UC_X86_REG_EAX, humans)
    cpu.hook_add(UC_HOOK_CODE, callback)
    cpu.emu_start(ENTRY, 0x450000, count=1000)
    assert cpu.reg_read(UC_X86_REG_ESP) == STACK
    assert cpu.reg_read(UC_X86_REG_ESI) == STATE
    if cpu.reg_read(UC_X86_REG_EIP) == SKIP:
        return None
    assert cpu.reg_read(UC_X86_REG_EIP) == RESUME
    assert read(STACK + 0x18) == 2
    assert read(STACK + 0x14) == cpu.reg_read(UC_X86_REG_EDI)
    return read(read(STACK + 0x14) + 0x4C), cpu.reg_read(UC_X86_REG_EBX)


if __name__ == "__main__":
    for first, second in permutations(range(8), 2):
        others = iter(range(3, 9))
        order = [1 if i == first else 2 if i == second else next(others) for i in range(8)]
        rank = min(first, second)
        assert select(order) == (order[rank], max(0, 3 - rank))
        assert select(order, humans=1, eligible=(1,)) == (1, max(0, 3 - first))
    for invalid in ([], [1], [1, 1], [1, 2, 2], [0, 1, 2], [1, 2, 4], range(1, 10)):
        assert select(invalid) is None
    for count in (3, 4):
        for positions in permutations(range(8), count):
            others = iter(range(count + 1, 9))
            order = [positions.index(i) + 1 if i in positions else next(others) for i in range(8)]
            rank = min(positions)
            assert select(order, humans=count) == (order[rank], max(0, 3 - rank))
        assert select(range(1, count), humans=count) is None
        assert select(range(1, count + 1), humans=count, network=1) is None
        assert select(range(count, 0, -1), humans=count) == (count, 3)
    for count in (0, 5):
        assert select([1, 2], humans=count) is None
    assert select([2, 1], eligible=(1,)) is None
    assert select([1, 2], network=1) is None
    assert select([1, 2], mode=5) is None
    assert select([2, 1]) == (2, 3)
    print("Circuit selection, solo routing and exclusion tests passed.")
