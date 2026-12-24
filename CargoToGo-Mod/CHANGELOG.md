# Changelog

## 2.0.4

### New
- **Play it in your language:** every text, the settings page included, can be translated. Copy `config/CargoToGo/translation/English.json` to `German.json`, `French.json` and so on and translate the right-hand side of each line.

### Changed
- Needs KydlCore 1.3.0 or newer. It now does the start-up, the F6 page and the settings for every KydlDev mod; nothing changes while you play.
- README: shorter.

### Testing
- Unit tests: 103 (6 of them check a rule with random values, FsCheck)
- Integration tests: 85
- Coverage of the testable code: 100%. Mutation testing (Stryker): 99.3% of the changes to the code are noticed by the tests, in every file at least 85%
- Benchmarks: 24, all inside their time limits
- TestLab tests: 15 in the suite, run 3 times in a row in the game on this build, all passed
- Visual tests: 1 (the F6 pages)

## 2.0.3

### New
- Cargos of the same piece stack: up to 10 share one inventory slot (`[General] Cargo stack size`, 1 = no stacking, up to 100, needs a game restart). Unpacking, building, repacking and the gravestone take one cargo off the stack.
- Packing also takes materials from the storage of carts and ships in range (`[Containers] IncludeCartsAndShips`, on by default). A cart or ship somebody else has open, or a cart somebody else is pulling, is skipped.
- Admin-only **Player cargos** tab in the KY hub (F6): the host and players on the server's admin list see every online player's cargos and what each holds, refreshed every 5 seconds while the tab is open. Only players whose game has CargoToGo are listed; other players never see the tab, and their game answers only the server or an admin.

### Changed
- Code clean-up for maintainability (no change in how the mod plays): the packing, cargo registration and key hint code is split into smaller parts, every file follows the same formatting and the code passes all static-analysis rules with no Medium or High issue.
- Debug log (`[DebugLog] Enable`): the few short methods that did not write a debug line yet now write one, so every step shows up in the log.

### Testing
- Unit tests: 102 passed.
- Integration tests: 75 passed.
- Property-based tests (FsCheck, included in the unit tests above): 8 property checks with generated inputs.
- Coverage and mutation testing (Stryker), every rule file of the mod measured on its own: 94.7% of the lines covered (each file at least 84%), 99.3% of the mutants caught (152 of 153).
- Performance benchmarks (BenchmarkDotNet): 8 (stacking, carts and ships as sources and the admin cargo list added; each stays far below one frame).
- Static analysis (SonarQube, all 456 C# rules): no Medium or High issues.
- TestLab tests (in game with DrakesTestLab): the full suite of 11 tests (stacking, carts and ships, admin view added), run 3 times in a row on the release build, all green (runs c2go-g16-1, -2 and -3 on 2026-12-08, the release requirement).
- Visual tests: 0 (the mod has no icons or 3D views of its own to check).
## 2.0.2

### New
- Gamepad support
  - Hold LT + LB and press X to pack / unpack a cargo (`[General] PackPad`, in place of Ctrl + Alt + click).
  - Hold LT + LB + Y in place of Alt to repack (`[Repack] AltPad`).
  - Both are changeable, `None` = off. Controller support is offered, but it has not been tested with a real controller yet (only with simulated button presses in the test lab).

### Changed
- The BepInExPack dependency is now 5.4.2360 (the latest on Hexium), the same as KydlCore.
- Needs KydlCore 1.2.3 or newer (it was 1.2.0; the version check on joining a server comes from KydlCore, as before: only when both sides have the mod the versions must match).
- Debug log (`[DebugLog] Enable`): much more detailed. Every step says what it did and with which values, every early stop says why, and frequent lines are throttled so the log stays readable.
- When CargoToGo stops you from dropping a cargo, KydlCore's flight recorder keeps where you were and how many cargos you carried, so a bug report after a problem shows what happened.

### Fixed
- The debug log no longer warns about a missing "CargoCrate" prefab on every start (the mod uses the stone item as the cargo base, as designed; the line is now a plain debug note).
- The README listed the old setting names; it now shows the `[General] Enable ...` names the config file uses since 2.0.1.

### Docs
- The README is shorter; the how-to and troubleshooting answers are now in the mod's FAQ (15 questions, with the gamepad one).

### Testing
- Unit tests: 27 passed.
- Integration tests: 48 passed.
- Property-based tests (FsCheck, included in the unit tests above): 8 property checks with generated inputs.
- Coverage of the testable code: 100%. Mutation testing (Stryker): 100% of the mutants are caught by the tests.
- Performance benchmarks (BenchmarkDotNet): 8 (stacking, carts and ships as sources and the admin cargo list added; each stays far below one frame).
- Static analysis (SonarQube): no Medium or High issues.
- TestLab tests (in game with DrakesTestLab): the suite now has 11 tests (stacking, carts and ships, admin view added); the 3 green runs on the release build are still to do (the release requirement).
- Visual tests: 0 (the mod has no icons or 3D views of its own to check).

## 2.0.1

- Changed: needs KydlCore 1.1.1 or newer (the KY hub shows every settings category of the mod as its own tab).
- Changed: all the **Enable** switches are now together in `[General]` and have new names: `Enable Mod` (was `EnableAll`) and `Enable Containers`, `Enable Pack In World`, `Enable Repack`, `Enable Effects`, `Enable Key Hints`, `Enable Cargo Tab` (each was `Enable` in its own section). The values you had set are taken over; the old entries are removed from your config file.
- Changed: `Enable Mod` is now the first setting of `[General]`, in the F1 menu and in the F6 hub (your value is taken over).
- Changed: `[General] WeightMultiplier` is now `[General] Weight multiplier` and is the last setting of the list (the value is taken over).

### Testing
- Unit tests: 27 passed. Integration tests: 38 passed.
- Property-based tests (FsCheck, included in the unit tests above): 8 property checks with generated inputs.
- Coverage of the testable code: 100%. Mutation testing (Stryker): 100% of the mutants are caught by the tests.
- Performance benchmarks (BenchmarkDotNet): 8 (stacking, carts and ships as sources and the admin cargo list added; each stays far below one frame).
- Static analysis (SonarQube): no Medium or High issues.
- In game with DrakesTestLab: the full suite of 6 tests per run, run 3 times in a row on the release build, all green (the release requirement).

## 2.0.0

- Tested in game with the full TestLab suite (6 tests): 3 green runs in a row on 2026-11-05, plus the ecosystem run with all 12 KydlDev mods loaded together.
- Internal port to the KydlDev spec (new folder layout, KydlCore feature registry, one hub tab, TestLab suite). No change to gameplay or to the config file.
- Checked in game on 2026-11-04 (clean start and quit with all mods loaded, no errors from this mod).
- Network: CargoToGo stays a client-side mod (nobody is required to have it), but a server that has it now refuses clients that have a different version (`VersionCheckOnly`, patch-strict). Players without CargoToGo can still join; they cannot take cargos out of a death gravestone.
- Breaking: CargoToGo now needs the KydlCore mod (hard dependency; the mod manager installs it).
- All settings are now also on the **CargoToGo > Settings** tab of the KY hub (F6), with the same controls as the config file.
- Log lines now use the shared KydlDev format (`VerboseLogging` still switches the detail lines on).

## 1.1.0

### Fixed
- **Cargos were destroyed when you died.** They now travel to your gravestone together with the rest of your items and are still there when the gravestone reloads (walking back to it after respawning, relogging, another player loading it).

### Changed
- **Cargos in a gravestone are locked.** They can be recovered into your own inventory with **Take all** (or by moving them over). While in a gravestone they can't be dropped on the ground, moved to another container, unpacked, used or built from.
- Clearer messages when you try to drop a cargo you dragged out of a gravestone, or to unpack a cargo that isn't in your own inventory.

### Added
- Each death that involves cargos writes a line to the BepInEx log (`Death of <name>: N cargo(s) moved to the gravestone.`), with a warning if the numbers don't add up. Useful when reporting an issue.

### Notes
- World modifiers that delete items on death still delete cargos, like any other item.
