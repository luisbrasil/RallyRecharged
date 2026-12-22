# Local multiplayer test checklist

Use this checklist for the 0.2.0 public preview and later builds. A merged
change or a passing Windows build does not complete a hardware test. Check a
box only after observing the expected result in the game. Record the exact
build tested. The public 0.1.0 preview predates these changes.

## Evidence so far

- **In game, internal 0.2.0** - P1 won Grape in a two-player Circuit. The gold medal
  remained in the Hall of Fame after the game restarted.
- **On hardware, internal 0.2.1** - The launcher recognized one controller, loaded
  the previous P1 controller and P2 keyboard settings, and reopened saved
  settings. The game reached the menu with and without DeMoPEx.
- **Simulated** - Tests covered 200 manual input layouts and 2,072 placements
  of two to four humans among eight racers. Simulated results do not verify
  physical devices, actual unlock notifications or persistence on disk.

## Setup

1. Back up the game folder and profile. Use a separate test profile for
   progression cases. Restore the same starting state between comparisons.
2. Use the [supported game build](Building.md) with DeMoPEx 1.1.3 Random
   Edition for split-screen play. Connect devices before opening the launcher.
3. For each input case, choose the player count in the game. At character
   selection, move each cursor independently. In a race, steer and accelerate
   one racer at a time, then all together. Each device should control only
   its assigned racer. Shared menu navigation alone is inconclusive.

## Pending physical input tests

- [ ] Two controllers - Assign P1 and P2 by name. Swap their assignments
      and confirm the racers swap devices without duplicate input.
- [ ] Three controllers - Assign P1 through P3. Leave P4 on Auto.
- [ ] Four controllers - Assign all rows in a different order from the
      device list. Check steering, brakes, drift and items for every racer.
- [ ] Keyboard on P3 - Use controllers for P1 and P2 and verify all three.
- [ ] Keyboard on P4 - Use three controllers and verify all four.
- [ ] Identical controllers - Use Identify on each row. Press one face
      button at a time and verify the selected physical unit in a race.
- [ ] Reconnect - Save and close. Disconnect one assigned controller.
      Play should report the missing player. Reconnect in a different
      order using the same ports and verify the saved assignments.
- [ ] Auto - Keep P3 assigned, allow the other rows to fill automatically,
      and verify no duplicate inputs. Then use Auto All and restart to
      confirm the original game routing works for solo play.

## Pending Circuit tests

For each completed cup, compare the podium with the active profile after
restarting. Use a fresh result slot to check medal, character, points and
time together. Existing best times and points can be retained separately.

- [ ] Repeat the confirmed P1 Grape result on the current build.
- [ ] Win as P2 with two players. Confirm the result belongs to P2.
- [ ] Win as P3 with three players. Confirm the result belongs to P3.
- [ ] Win as P4 with four players. Confirm the result belongs to P4.
- [ ] Let a CPU win. The highest human in second should earn silver.
- [ ] Finish below an existing gold. Confirm the medal stays gold.
- [ ] Quit before the final race. Confirm no new cup result appears.
- [ ] With Cherry gold on Hard, win Grape on Hard. Check Watermelon
      availability after restart. Repeat without Cherry gold as a control.
- [ ] Verify character unlocks against a solo run from the same starting
      profile and difficulty.
- [ ] Verify LAN play does not grant shared local Circuit progress.

## Recording a result

Add a row for each run. Keep failed or incomplete cases unchecked and link
a reproduction issue if needed. Omit personal paths, hardware identifiers,
game files and saves.

| Date | Build or commit | Case | Devices and assignments | Expected | Observed after restart | Result or issue |
| --- | --- | --- | --- | --- | --- | --- |
| Earlier test | Internal 0.2.0 | Grape, two players | P1 winner | Gold | Gold persisted | Passed |
