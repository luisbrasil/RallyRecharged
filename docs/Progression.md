# Circuit mode research

Scope: static analysis of the English PC executable identified in [Building](Building.md).
Addresses are virtual addresses for this build. Field names describe observed behavior.

| Address | Observation |
| --- | --- |
| 0x410B23 | Orders participants by ascending unsigned race value. |
| 0x410C95 | Mode 4 increments the completed race count and checks the target. |
| 0x410CC1 and 0x4127C8 | Awards 10, 8, 6, 4, 3, 2, 1 and 0 points in finish order. |
| 0x410D24 | Orders accumulated points. Equal values take the next free slot in participant order. |
| 0x40E2C0 | Reads a 16-byte entry indexed by two values, with four entries per group. |
| 0x4102CE | Initializes the 448-byte results region. |

The Hall of Fame menu has separate award, points, race time and character fields per
difficulty. The results layout is consistent with a profile table starting at file offset
0x120. Its complete interpretation is unverified. Do not use this inference to edit saves.

## Local Circuit results in 0.2.0

The original result handler reads the human count (218) at 0x41A152 and skips
record evaluation unless it equals one. The launcher installs its own selector
in the verified local variant. It never opens a profile file for editing.

For two to four human players, require Circuit mode (4), no network flag and a complete
standings permutation. Slots 1 through the human count represent local players. The first
one in the final order supplies the driver object for the entire evaluation.
Use the actual overall position for the medal. The game decides independently
whether to improve medal, points or time, so existing personal bests may remain.
Solo play keeps the first eligible driver. Other multiplayer cases skip evaluation.

The original mode dispatch at 0x41A227 retains its final-race check and unlock
conditions. In isolated emulation with synthetic state, Grape gold on Hard
triggered the pending Watermelon unlock only with Cherry gold on Hard as well.
This does not confirm a physical disk write or an unlock notification.

## In-game verification

In the 0.2.0 test build, P1 won Grape in local two-player mode and the gold
medal persisted after restarting. Other winners and unlock notifications
still need verification.

Back up the profile first. Use separate copies for solo and each local player winning
with two, three and four players. Check the podium, points, time, character and medal after a restart.
Repeat with a CPU winner and an unfinished cup. Verify that a worse finish
does not downgrade an existing medal and that network play remains unchanged.
Do not upload profiles or game files.
