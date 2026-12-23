# SonarQube CargoToGo - OK (Medium/High impact issues: 0; Sonar server gate: ERROR)

Run 2026-12-23 20:42:35, http://localhost:9000/dashboard?id=CargoToGo

| Measure | Value |
|---|---|
| branch_coverage | 98.3 |
| bugs | 0 |
| code_smells | 55 |
| coverage | 99.5 |
| duplicated_lines_density | 2.6 |
| line_coverage | 100.0 |
| ncloc | 5721 |
| reliability_rating | 1.0 |
| security_hotspots | 0 |
| security_rating | 1.0 |
| sqale_rating | 1.0 |
| vulnerabilities | 0 |

## Open issues (55), most severe first

- [MINOR CODE_SMELL] CargoToGo-Mod/src/Features/Packing/Domain/PackPlan.cs :119 - Loops should be simplified using the "Where" LINQ method (csharpsquid:S3267)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Integrations/Harmony/CargoRulesPatches.cs :233 - Rename class 'Hum_Use' to match pascal case naming rules, consider using 'HumUse'. (csharpsquid:S101)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Testing/InGameTests.cs :81 - Loops should be simplified using the "Where" LINQ method (csharpsquid:S3267)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Integrations/Harmony/CargoTabPatches.cs :13 - Rename class 'BuildUi_Awake' to match pascal case naming rules, consider using 'BuildUiAwake'. (csharpsquid:S101)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Integrations/Harmony/CargoRulesPatches.cs :262 - Rename class 'Gui_RightClick' to match pascal case naming rules, consider using 'GuiRightClick'. (csharpsquid:S101)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Integrations/Harmony/KeyHintPatches.cs :11 - Rename class 'KeyHints_UpdateHints' to match pascal case naming rules, consider using 'KeyHintsUpdateHints'. (csharpsquid:S101)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Integrations/Harmony/CargoRulesPatches.cs :72 - Rename class 'Inv_Add3' to match pascal case naming rules, consider using 'InvAdd3'. (csharpsquid:S101)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Integrations/Harmony/CargoRegistrationPatches.cs :50 - Rename class 'ZNetScene_Awake' to match pascal case naming rules, consider using 'ZNetSceneAwake'. (csharpsquid:S101)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Integrations/Harmony/CargoRulesPatches.cs :100 - Rename class 'Inv_Move1' to match pascal case naming rules, consider using 'InvMove1'. (csharpsquid:S101)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Integrations/Harmony/PackingPatches.cs :14 - Rename class 'Player_TryPlacePiece' to match pascal case naming rules, consider using 'PlayerTryPlacePiece'. (csharpsquid:S101)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Integrations/Harmony/CargoRulesPatches.cs :129 - Rename class 'Inv_Move2' to match pascal case naming rules, consider using 'InvMove2'. (csharpsquid:S101)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Integrations/Harmony/GravestonePatches.cs :21 - Rename class 'Inv_Load_Allow' to match pascal case naming rules, consider using 'InvLoadAllow'. (csharpsquid:S101)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Testing/InGameTests.cs :58 - Loop should be simplified by calling Select(kv => kv.Key) (csharpsquid:S3267)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Integrations/Harmony/CargoRegistrationPatches.cs :15 - Rename class 'ObjectDB_Awake' to match pascal case naming rules, consider using 'ObjectDbAwake'. (csharpsquid:S101)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Features/Packing/Infrastructure/CargoFactory.cs :123 - Loops should be simplified using the "Where" LINQ method (csharpsquid:S3267)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Features/AdminView/Infrastructure/CargoReportNet.cs :264 - Loops should be simplified using the "Where" LINQ method (csharpsquid:S3267)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Configuration/ModSettings.cs :66 - Define a constant instead of using this literal 'Containers' 5 times. (csharpsquid:S1192)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Integrations/Harmony/CargoRulesPatches.cs :15 - Rename class 'Inv_Add1' to match pascal case naming rules, consider using 'InvAdd1'. (csharpsquid:S101)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Integrations/Harmony/PackingPatches.cs :75 - Rename class 'Player_UpdatePlacement' to match pascal case naming rules, consider using 'PlayerUpdatePlacement'. (csharpsquid:S101)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Testing/TestHooks/TestHooks.cs :84 - Loops should be simplified using the "FirstOrDefault" LINQ method (csharpsquid:S3267)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Integrations/Harmony/CargoRulesPatches.cs :158 - Rename class 'Grid_Drop' to match pascal case naming rules, consider using 'GridDrop'. (csharpsquid:S101)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Features/Packing/Infrastructure/CargoSources.cs :20 - Convert this 'abstract' class to an interface. (csharpsquid:S1694)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Integrations/Harmony/PackingPatches.cs :272 - Rename class 'Hud_OnLeftClickPiece' to match pascal case naming rules, consider using 'HudOnLeftClickPiece'. (csharpsquid:S101)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Features/Packing/Infrastructure/Packer.cs :203 - Define a constant instead of using this literal '' by ' 6 times. (csharpsquid:S1192)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Integrations/Harmony/CargoRegistrationPatches.cs :32 - Rename class 'ObjectDB_Copy' to match pascal case naming rules, consider using 'ObjectDbCopy'. (csharpsquid:S101)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Features/Packing/Infrastructure/AzuCompat.cs :226 - Move this method inside 'AzuSource'. (csharpsquid:S3398)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Features/KeyHints/Infrastructure/KeyHintTemplate.cs :187 - Loops should be simplified using the "Where" LINQ method (csharpsquid:S3267)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Features/Packing/Infrastructure/AzuCompat.cs :204 - Move this method inside 'AzuSource'. (csharpsquid:S3398)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Features/Packing/Domain/PackPlan.cs :85 - Loops should be simplified using the "Where" LINQ method (csharpsquid:S3267)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Integrations/Harmony/GravestonePatches.cs :86 - Rename class 'Player_CreateTombStone' to match pascal case naming rules, consider using 'PlayerCreateTombStone'. (csharpsquid:S101)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Features/Gravestone/Infrastructure/Gravestone.cs :65 - Loops should be simplified using the "Where" LINQ method (csharpsquid:S3267)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Bootstrap/Plugin.cs :34 - Remove the unused local variable 'adminShared'. (csharpsquid:S1481)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Testing/TestHooks/TestHooks.cs :266 - Loops should be simplified using the "Where" LINQ method (csharpsquid:S3267)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Integrations/Harmony/PackingPatches.cs :190 - Rename class 'Player_HaveRequirements' to match pascal case naming rules, consider using 'PlayerHaveRequirements'. (csharpsquid:S101)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Integrations/Harmony/PackingPatches.cs :90 - Rename class 'Player_ConsumeResources' to match pascal case naming rules, consider using 'PlayerConsumeResources'. (csharpsquid:S101)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Configuration/ModSettings.cs :60 - Define a constant instead of using this literal 'General' 14 times. (csharpsquid:S1192)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Integrations/Harmony/RepackPatches.cs :16 - Rename class 'Player_RemovePiece' to match pascal case naming rules, consider using 'PlayerRemovePiece'. (csharpsquid:S101)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Integrations/Harmony/GravestonePatches.cs :114 - Rename class 'TombStone_Setup' to match pascal case naming rules, consider using 'TombStoneSetup'. (csharpsquid:S101)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Integrations/Harmony/CargoRulesPatches.cs :327 - Rename class 'Inv_IsTeleportable' to match pascal case naming rules, consider using 'InvIsTeleportable'. (csharpsquid:S101)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Testing/InGameTests.cs :108 - Loops should be simplified using the "Where" LINQ method (csharpsquid:S3267)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Integrations/Harmony/RepackPatches.cs :153 - Rename class 'Piece_DropResources' to match pascal case naming rules, consider using 'PieceDropResources'. (csharpsquid:S101)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Testing/TestHooks/AdminViewHooks.cs :49 - Loop should be simplified by calling Select(kv => kv.Value) (csharpsquid:S3267)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Integrations/Harmony/PackingPatches.cs :146 - Rename class 'Piece_SetCreator' to match pascal case naming rules, consider using 'PieceSetCreator'. (csharpsquid:S101)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Testing/TestHooks/TestHooks.cs :56 - Loops should be simplified using the "Where" LINQ method (csharpsquid:S3267)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Integrations/Harmony/CargoRulesPatches.cs :187 - Rename class 'Hum_Drop' to match pascal case naming rules, consider using 'HumDrop'. (csharpsquid:S101)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Configuration/ModSettings.cs :67 - Define a constant instead of using this literal 'Enable' 7 times. (csharpsquid:S1192)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Integrations/Harmony/CargoTabPatches.cs :29 - Rename class 'BuildUi_Update' to match pascal case naming rules, consider using 'BuildUiUpdate'. (csharpsquid:S101)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Integrations/Harmony/CargoRulesPatches.cs :333 - Loops should be simplified using the "Where" LINQ method (csharpsquid:S3267)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Integrations/Harmony/CargoRulesPatches.cs :43 - Rename class 'Inv_Add2' to match pascal case naming rules, consider using 'InvAdd2'. (csharpsquid:S101)
- [INFO CODE_SMELL] CargoToGo-Mod/tests/Unit/AdminViewRulesTests.cs :127 - Call independent Assert statements from inside an Assert.Multiple (external_roslyn:NUnit2045)
- [INFO CODE_SMELL] CargoToGo-Mod/tests/Unit/AdminViewRulesTests.cs :129 - Call independent Assert statements from inside an Assert.Multiple (external_roslyn:NUnit2045)
- [INFO CODE_SMELL] CargoToGo-Mod/tests/Unit/AdminViewRulesTests.cs :167 - Call independent Assert statements from inside an Assert.Multiple (external_roslyn:NUnit2045)
- [INFO CODE_SMELL] CargoToGo-Mod/tests/Unit/AdminViewRulesTests.cs :132 - Call independent Assert statements from inside an Assert.Multiple (external_roslyn:NUnit2045)
- [INFO CODE_SMELL] CargoToGo-Mod/tests/Unit/AdminViewRulesTests.cs :181 - Call independent Assert statements from inside an Assert.Multiple (external_roslyn:NUnit2045)
- [INFO CODE_SMELL] CargoToGo-Mod/tests/Unit/AdminViewRulesTests.cs :146 - Call independent Assert statements from inside an Assert.Multiple (external_roslyn:NUnit2045)
