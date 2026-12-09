# SonarQube CargoToGo - OK (Medium/High impact issues: 0; Sonar server gate: ERROR)

Run 2026-12-09 15:08:10, http://localhost:9000/dashboard?id=CargoToGo

| Measure | Value |
|---|---|
| branch_coverage | 94.9 |
| bugs | 0 |
| code_smells | 79 |
| coverage | 94.8 |
| duplicated_lines_density | 2.5 |
| line_coverage | 94.7 |
| ncloc | 5921 |
| reliability_rating | 1.0 |
| security_hotspots | 0 |
| security_rating | 1.0 |
| sqale_rating | 1.0 |
| vulnerabilities | 0 |

## Open issues (79), most severe first

- [MINOR CODE_SMELL] CargoToGo-Mod/src/Features/Packing/Domain/PackPlan.cs :122 - Loops should be simplified using the "Where" LINQ method (csharpsquid:S3267)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Features/Packing/Infrastructure/Rules.cs :47 - Extract this nested code block into a separate method. (csharpsquid:S1199)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Integrations/Harmony/CargoRulesPatches.cs :236 - Rename class 'Hum_Use' to match pascal case naming rules, consider using 'HumUse'. (csharpsquid:S101)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Testing/InGameTests.cs :89 - Loops should be simplified using the "Where" LINQ method (csharpsquid:S3267)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Features/Packing/Domain/PackPlan.cs :160 - Extract this nested code block into a separate method. (csharpsquid:S1199)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Integrations/Harmony/CargoTabPatches.cs :14 - Rename class 'BuildUi_Awake' to match pascal case naming rules, consider using 'BuildUiAwake'. (csharpsquid:S101)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Integrations/Harmony/CargoRulesPatches.cs :265 - Rename class 'Gui_RightClick' to match pascal case naming rules, consider using 'GuiRightClick'. (csharpsquid:S101)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Integrations/Harmony/KeyHintPatches.cs :12 - Rename class 'KeyHints_UpdateHints' to match pascal case naming rules, consider using 'KeyHintsUpdateHints'. (csharpsquid:S101)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Integrations/Harmony/CargoRulesPatches.cs :73 - Rename class 'Inv_Add3' to match pascal case naming rules, consider using 'InvAdd3'. (csharpsquid:S101)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Integrations/Harmony/CargoRegistrationPatches.cs :50 - Rename class 'ZNetScene_Awake' to match pascal case naming rules, consider using 'ZNetSceneAwake'. (csharpsquid:S101)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Integrations/Harmony/CargoRulesPatches.cs :222 - Extract this nested code block into a separate method. (csharpsquid:S1199)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Integrations/Harmony/CargoRulesPatches.cs :101 - Rename class 'Inv_Move1' to match pascal case naming rules, consider using 'InvMove1'. (csharpsquid:S101)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Integrations/Harmony/PackingPatches.cs :15 - Rename class 'Player_TryPlacePiece' to match pascal case naming rules, consider using 'PlayerTryPlacePiece'. (csharpsquid:S101)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Features/Packing/Domain/PackPlan.cs :181 - Extract this nested code block into a separate method. (csharpsquid:S1199)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Integrations/Harmony/CargoRulesPatches.cs :130 - Rename class 'Inv_Move2' to match pascal case naming rules, consider using 'InvMove2'. (csharpsquid:S101)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Integrations/Harmony/GravestonePatches.cs :22 - Rename class 'Inv_Load_Allow' to match pascal case naming rules, consider using 'InvLoadAllow'. (csharpsquid:S101)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Testing/InGameTests.cs :66 - Loop should be simplified by calling Select(kv => kv.Key) (csharpsquid:S3267)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Features/Packing/Infrastructure/AzuCompat.cs :215 - Extract this nested code block into a separate method. (csharpsquid:S1199)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Integrations/Harmony/CargoRulesPatches.cs :309 - Extract this nested code block into a separate method. (csharpsquid:S1199)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Integrations/Harmony/CargoRegistrationPatches.cs :15 - Rename class 'ObjectDB_Awake' to match pascal case naming rules, consider using 'ObjectDbAwake'. (csharpsquid:S101)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Features/Packing/Infrastructure/CargoFactory.cs :124 - Loops should be simplified using the "Where" LINQ method (csharpsquid:S3267)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Configuration/ModSettings.cs :112 - Extract this nested code block into a separate method. (csharpsquid:S1199)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Bootstrap/ModInstaller.cs :97 - Extract this nested code block into a separate method. (csharpsquid:S1199)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Features/AdminView/Infrastructure/CargoReportNet.cs :250 - Loops should be simplified using the "Where" LINQ method (csharpsquid:S3267)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Integrations/Harmony/CargoRulesPatches.cs :16 - Rename class 'Inv_Add1' to match pascal case naming rules, consider using 'InvAdd1'. (csharpsquid:S101)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Integrations/Harmony/PackingPatches.cs :76 - Rename class 'Player_UpdatePlacement' to match pascal case naming rules, consider using 'PlayerUpdatePlacement'. (csharpsquid:S101)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Testing/TestHooks/TestHooks.cs :84 - Loops should be simplified using the "FirstOrDefault" LINQ method (csharpsquid:S3267)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Integrations/Harmony/CargoRulesPatches.cs :159 - Rename class 'Grid_Drop' to match pascal case naming rules, consider using 'GridDrop'. (csharpsquid:S101)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Features/Packing/Infrastructure/CargoSources.cs :21 - Convert this 'abstract' class to an interface. (csharpsquid:S1694)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Integrations/Harmony/PackingPatches.cs :273 - Rename class 'Hud_OnLeftClickPiece' to match pascal case naming rules, consider using 'HudOnLeftClickPiece'. (csharpsquid:S101)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Configuration/ModSettings.cs :170 - Define a constant instead of using this literal 'Enable' 7 times. (csharpsquid:S1192)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Features/Packing/Infrastructure/AzuCompat.cs :187 - Extract this nested code block into a separate method. (csharpsquid:S1199)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Features/Packing/Infrastructure/Packer.cs :204 - Define a constant instead of using this literal '' by ' 6 times. (csharpsquid:S1192)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Integrations/Harmony/CargoRegistrationPatches.cs :32 - Rename class 'ObjectDB_Copy' to match pascal case naming rules, consider using 'ObjectDbCopy'. (csharpsquid:S101)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Features/Packing/Infrastructure/AzuCompat.cs :340 - Extract this nested code block into a separate method. (csharpsquid:S1199)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Features/Packing/Infrastructure/AzuCompat.cs :231 - Move this method inside 'AzuSource'. (csharpsquid:S3398)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Features/KeyHints/Infrastructure/KeyHintTemplate.cs :188 - Loops should be simplified using the "Where" LINQ method (csharpsquid:S3267)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Features/Packing/Infrastructure/AzuCompat.cs :207 - Move this method inside 'AzuSource'. (csharpsquid:S3398)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Presentation/Hub/Registration/HubTabs.cs :37 - Extract this nested code block into a separate method. (csharpsquid:S1199)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Features/Packing/Domain/PackPlan.cs :88 - Loops should be simplified using the "Where" LINQ method (csharpsquid:S3267)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Integrations/Harmony/GravestonePatches.cs :87 - Rename class 'Player_CreateTombStone' to match pascal case naming rules, consider using 'PlayerCreateTombStone'. (csharpsquid:S101)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Features/Gravestone/Infrastructure/Gravestone.cs :66 - Loops should be simplified using the "Where" LINQ method (csharpsquid:S3267)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Bootstrap/Plugin.cs :35 - Remove the unused local variable 'adminShared'. (csharpsquid:S1481)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Integrations/Harmony/CargoRulesPatches.cs :297 - Extract this nested code block into a separate method. (csharpsquid:S1199)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Testing/TestHooks/TestHooks.cs :266 - Loops should be simplified using the "Where" LINQ method (csharpsquid:S3267)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Integrations/Harmony/PackingPatches.cs :191 - Rename class 'Player_HaveRequirements' to match pascal case naming rules, consider using 'PlayerHaveRequirements'. (csharpsquid:S101)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Integrations/Harmony/PackingPatches.cs :91 - Rename class 'Player_ConsumeResources' to match pascal case naming rules, consider using 'PlayerConsumeResources'. (csharpsquid:S101)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Features/Packing/Infrastructure/CargoSources.cs :64 - Extract this nested code block into a separate method. (csharpsquid:S1199)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Integrations/Harmony/RepackPatches.cs :17 - Rename class 'Player_RemovePiece' to match pascal case naming rules, consider using 'PlayerRemovePiece'. (csharpsquid:S101)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Integrations/Harmony/GravestonePatches.cs :115 - Rename class 'TombStone_Setup' to match pascal case naming rules, consider using 'TombStoneSetup'. (csharpsquid:S101)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Bootstrap/ModInstaller.cs :53 - Extract this nested code block into a separate method. (csharpsquid:S1199)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Configuration/ModSettings.cs :170 - Define a constant instead of using this literal 'Containers' 5 times. (csharpsquid:S1192)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Configuration/ModSettings.cs :165 - Define a constant instead of using this literal 'General' 14 times. (csharpsquid:S1192)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Features/Packing/Infrastructure/AzuCompat.cs :380 - Extract this nested code block into a separate method. (csharpsquid:S1199)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Testing/InGameTests.cs :56 - Define a constant instead of using this literal 'PASS: ' 4 times. (csharpsquid:S1192)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Integrations/Harmony/CargoRulesPatches.cs :334 - Rename class 'Inv_IsTeleportable' to match pascal case naming rules, consider using 'InvIsTeleportable'. (csharpsquid:S101)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Configuration/ModSettings.cs :140 - Extract this nested code block into a separate method. (csharpsquid:S1199)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Testing/InGameTests.cs :116 - Loops should be simplified using the "Where" LINQ method (csharpsquid:S3267)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Features/Gravestone/Infrastructure/Gravestone.cs :74 - Extract this nested code block into a separate method. (csharpsquid:S1199)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Features/Packing/Domain/PackPlan.cs :131 - Extract this nested code block into a separate method. (csharpsquid:S1199)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Features/Packing/Domain/PackPlan.cs :50 - Extract this nested code block into a separate method. (csharpsquid:S1199)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Features/Packing/Infrastructure/CargoSources.cs :103 - Extract this nested code block into a separate method. (csharpsquid:S1199)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Configuration/ModSettings.cs :100 - Extract this nested code block into a separate method. (csharpsquid:S1199)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Integrations/Harmony/RepackPatches.cs :154 - Rename class 'Piece_DropResources' to match pascal case naming rules, consider using 'PieceDropResources'. (csharpsquid:S101)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Testing/TestHooks/AdminViewHooks.cs :49 - Loop should be simplified by calling Select(kv => kv.Value) (csharpsquid:S3267)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Integrations/Harmony/PackingPatches.cs :147 - Rename class 'Piece_SetCreator' to match pascal case naming rules, consider using 'PieceSetCreator'. (csharpsquid:S101)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Testing/TestHooks/TestHooks.cs :56 - Loops should be simplified using the "Where" LINQ method (csharpsquid:S3267)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Integrations/Harmony/CargoRulesPatches.cs :188 - Rename class 'Hum_Drop' to match pascal case naming rules, consider using 'HumDrop'. (csharpsquid:S101)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Features/Packing/Domain/PackPlan.cs :203 - Extract this nested code block into a separate method. (csharpsquid:S1199)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Configuration/ModSettings.cs :152 - Extract this nested code block into a separate method. (csharpsquid:S1199)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Integrations/Harmony/CargoTabPatches.cs :30 - Rename class 'BuildUi_Update' to match pascal case naming rules, consider using 'BuildUiUpdate'. (csharpsquid:S101)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Integrations/Harmony/CargoRulesPatches.cs :340 - Loops should be simplified using the "Where" LINQ method (csharpsquid:S3267)
- [MINOR CODE_SMELL] CargoToGo-Mod/src/Integrations/Harmony/CargoRulesPatches.cs :44 - Rename class 'Inv_Add2' to match pascal case naming rules, consider using 'InvAdd2'. (csharpsquid:S101)
- [INFO CODE_SMELL] CargoToGo-Mod/tests/Unit/AdminViewRulesTests.cs :127 - Call independent Assert statements from inside an Assert.Multiple (external_roslyn:NUnit2045)
- [INFO CODE_SMELL] CargoToGo-Mod/tests/Unit/AdminViewRulesTests.cs :129 - Call independent Assert statements from inside an Assert.Multiple (external_roslyn:NUnit2045)
- [INFO CODE_SMELL] CargoToGo-Mod/tests/Unit/AdminViewRulesTests.cs :167 - Call independent Assert statements from inside an Assert.Multiple (external_roslyn:NUnit2045)
- [INFO CODE_SMELL] CargoToGo-Mod/tests/Unit/AdminViewRulesTests.cs :132 - Call independent Assert statements from inside an Assert.Multiple (external_roslyn:NUnit2045)
- [INFO CODE_SMELL] CargoToGo-Mod/tests/Unit/AdminViewRulesTests.cs :181 - Call independent Assert statements from inside an Assert.Multiple (external_roslyn:NUnit2045)
- [INFO CODE_SMELL] CargoToGo-Mod/tests/Unit/AdminViewRulesTests.cs :146 - Call independent Assert statements from inside an Assert.Multiple (external_roslyn:NUnit2045)
