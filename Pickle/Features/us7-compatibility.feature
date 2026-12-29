Feature: The Nose Knows - getting along with other mods and saves
  Spec 001, User Story 7 (what needs no optional mod), FR-027 to FR-030, SC-010. Phase 8.
  US7-1, 2, 7 and 8 and the starting list with the optional mods are in optional-mods.feature.
  US7-3 with none of them is loads-cleanly.feature. See us1-dog-warns.feature for the test map.

  Background:
    Given the master test save "noses-base" is up to date
    And the save "noses-base" is loaded
    And the loaded map matches the master test map definition
    And the mod's options are at their starting values

  @us7 @master-save @slow @timeout:600
  Scenario: US7-4 - added to a running colony, dogs and conditions already there work
    Given the condition "GutWorms" is switched on for the dogs
    And the pawn "Ted" stands at (101, 101)
    And the pawn "Rex" stands at (102, 101)
    And "Ted" has the condition "GutWorms"
    When the game is reloaded from a save stripped of The Nose Knows
    Then no errors were logged
    And "Rex" can be trained in Sniffing
    When the dogs sniff once and every roll succeeds
    Then the number of dog alert letters is 1
    And "Ada" has no examination order for "Bram"
    And the master test save "noses-base" was not changed

  @us7 @master-save
  Scenario: US7-5 - listed conditions and animals whose mod is missing are skipped and kept
    Given the options list the missing condition "TNK_Test_GoneCondition" and the missing animal "TNK_Test_GoneDog" switched on
    And the condition "GutWorms" is switched on for the dogs
    When the options are written to disk and read back as at a game start
    And I save and reload the game
    Then no errors were logged
    And the options still list "TNK_Test_GoneCondition" switched on
    And the options still list "TNK_Test_GoneDog" switched on
    Given the pawn "Ted" stands at (101, 101)
    And the pawn "Rex" stands at (102, 101)
    And "Ted" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    Then the number of dog alert letters is 1

  # The mod of an alerted condition is removed: only the saved name is left behind.
  @us7 @master-save @slow @timeout:600
  Scenario: US7-5 - a save holding an alert for a condition that no longer exists loads cleanly
    Given the condition "GutWorms" is switched on for the dogs
    And the pawn "Ted" stands at (101, 101)
    And the pawn "Rex" stands at (102, 101)
    And "Ted" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    And the game is reloaded with the saved alert condition "GutWorms" renamed to "TNK_Test_GoneCondition"
    Then no errors were logged
    When the dogs sniff once and every roll succeeds
    Then no errors were logged

  # "They work again if that mod comes back": a mod can't be taken out and put back inside one run,
  # so this only shows that a saved name is matched to its Def again when the options are read.
  # Removing and restoring a real mod is a manual check.
  @us7 @master-save
  Scenario: US7-5 - an added animal works again after the options are read back
    Given the animal "Cat" is switched on for the dogs
    And the condition "GutWorms" is switched on for the dogs
    When the options are written to disk and read back as at a game start
    Given a colony animal of kind "Cat" called "Tom" stands at (122, 101)
    And the pawn "Ted" stands at (120, 101)
    And "Ted" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    Then the number of dog alert letters is 1
    And "Tom" can be trained in Sniffing

  # "Game speed within 2%": the time one scan costs, shared over the ticks between scans, against
  # the colony's own average tick time measured with the mod's lists empty. Every roll fails, so
  # every carrier stays unalerted, no dog is on cooldown and every scan compares all of them. Measured
  # twice: with every dog and patient due a roll (the upper bound) and with none due (the usual case).
  @us7 @sc-010 @perf @slow @timeout:1800 @master-save
  Scenario: US7-6 SC-010 - 20 dogs and 100 patients cost at most 2 percent of game speed
    Given the colony has 20 dogs and 100 patients with conditions of the base game
    Then scans with every roll due and with none due each cost at most 2 percent of the colony's tick time
    And no errors were logged
