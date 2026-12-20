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

## Open question

Does local multiplayer persist circuit results? The scoring loop includes all racers.
That alone cannot establish the rules for writing a trophy. A report of a missing
Grape Cup time on Hard motivates this test.

Use independent copies of the same backed-up profile with no prior medal. Complete the same
cup and difficulty solo, with player one winning in split screen, and with player two winning.
Record the podium, any save messages and Hall of Fame values after a restart for each run.
Compare results locally. Report observations without uploading saves. The next cup may
require more than one gold medal, so its availability alone is inconclusive.
