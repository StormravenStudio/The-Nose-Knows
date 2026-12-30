Feature: The Nose Knows loads cleanly
  The first check after any change (spec FR-026, US7-3, SC-001): the mod loads on RimWorld 1.7
  after Harmony, its Defs, icon and texts exist, and the game logged no errors, and no warnings
  involving The Nose Knows, on the way up. Passes from phase 1 on. Every phase runs this file.

  Log rule (as in the studio's other mods): every error fails. A warning fails when its message or
  stack trace involves The Nose Knows (its namespaces, the test steps' included, its package ID,
  its folder or files, or any of its Defs).

  "With all, some or none of the four optional mods": the normal run has none of them. The other
  combinations are this file run again in the separate setup (see optional-mods.feature).
  "With no DLC": this file run again with a base-game-only mod list (run-tests.ps1 -SaveDataFolder).

  @smoke @no-fixture
  Scenario: FR-026 - the mod loads after Harmony
    Then mod "stormravenstudio.thenoseknows" is loaded
    And mod "stormravenstudio.thenoseknows" loads after "brrainz.harmony"

  @smoke @no-fixture
  Scenario: US5-1 - the Sniffing skill exists and reads as the contract says
    Then def "TNK_Sniffing" of type "TrainableDef" exists
    And def "TNK_Sniffing" field "description" is "The animal is much more likely to notice health conditions on people and animals that come near it, and is ready to notice the next one sooner. Dogs can do this without training, only not as well, and every level of training helps."
    And def "TNK_Sniffing" field "steps" is "7"
    And the texture "TheNoseKnows/Sniffing" exists

  @smoke @no-fixture
  Scenario: US3-1 - the examination job and its own reservation layer exist
    Then def "TNK_ExamineAfterAlert" of type "JobDef" exists
    And def "TNK_Examination" of type "ReservationLayerDef" exists

  @smoke @no-fixture
  Scenario: US9-1 - the operation and its doctor work exist
    Then def "TNK_ExamineAfterAlertOperation" of type "RecipeDef" exists
    And def "TNK_ExamineAfterAlertOperation" field "label" is "Examine after a dog's alert"
    And def "TNK_ExamineAfterAlertOperation" field "description" is "A doctor examines the patient to find out what a dog was alerting to. It takes an hour, needs no bed or medicine, and can be tried again after the time set in the mod options. It stays on the list until the condition is identified."
    And def "TNK_ExamineFromList" of type "WorkGiverDef" exists

  @smoke @no-fixture
  Scenario: US10-1 - the health tab note exists and reads as the contract says
    Then def "TNK_DogMedicalAlerted" of type "HediffDef" exists
    And def "TNK_DogMedicalAlerted" field "label" is "Dog Medical Alerted"
    And def "TNK_DogMedicalAlerted" field "description" is "A dog has alerted to this patient. A doctor needs to examine them to find out why."

  @smoke @no-fixture
  Scenario: C2 and C4 - the texts of the operation and the self-examination have translation entries
    Then The Nose Knows has a translated text containing "Do a self-examination after the dog's alert"
    And The Nose Knows has a translated text containing "doing a self-examination after a dog's alert"
    And The Nose Knows has a translated text containing "did a self-examination and found out what the dogs were alerting to:"
    And The Nose Knows has a translated text containing "did a self-examination but couldn't identify the condition."
    And The Nose Knows has a translated text containing "already on the list"
    And The Nose Knows has a translated text containing "Can be examined again in"
    And The Nose Knows has a translated text containing "Being examined"
    And The Nose Knows has a translated text containing "Waiting for a doctor"

  @smoke @no-fixture
  Scenario: Clarifications - the options button is called Return to Default
    Then The Nose Knows has a translated text containing "Return to Default"

  @smoke @no-fixture
  Scenario: US1-1 - both letter kinds exist
    Then def "TNK_DogAlert" of type "LetterDef" exists
    And def "TNK_Identified" of type "LetterDef" exists

  @smoke @no-fixture
  Scenario: the texts of the player-facing contract have translation entries
    Then The Nose Knows has a translated text containing "Dog alert:"
    And The Nose Knows has a translated text containing "is alerting to an unknown health condition on"
    And The Nose Knows has a translated text containing "to find out what it is."
    And The Nose Knows has a translated text containing "Identified:"
    And The Nose Knows has a translated text containing "and found out what the dogs were alerting to:"
    And The Nose Knows has a translated text containing "but couldn't identify the condition."
    And The Nose Knows has a translated text containing "after the dog's alert"
    And The Nose Knows has a translated text containing "can be examined again in"
    And The Nose Knows has a translated text containing "already being examined"

  @smoke @no-fixture
  Scenario: FR-033 - the hover texts of the dog's button have translation entries
    Then The Nose Knows has a translated text containing "Sniffing level"
    And The Nose Knows has a translated text containing "Chance to notice:"
    And The Nose Knows has a translated text containing "Cooldown after a find:"
    And The Nose Knows has a translated text containing "Ready."
    And The Nose Knows has a translated text containing "On cooldown:"
    And The Nose Knows has a translated text containing "waits 2 hours before trying the same patient again."

  @smoke @no-fixture
  Scenario: SC-001 -the game starts without errors, and without warnings involving The Nose Knows
    Then no errors were logged while the game started
    And no warnings involving The Nose Knows were logged while the game started

  # The master test save every other file relies on. Nothing of the mod's behaviour is used here.
  @harness @master-save @slow @timeout:600
  Scenario: Harness - the master save builds, loads, runs and is left alone
    Given the master test save "noses-base" is up to date
    And the save "noses-base" is loaded
    And the loaded map matches the master test map definition
    When the game runs for 600 ticks
    Then no errors were logged
    And the master test save "noses-base" was not changed
