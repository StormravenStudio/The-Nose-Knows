Feature: The Nose Knows - a note on the health tab
  Spec 001, User Story 10 (change request C3, FR-038, FR-039). The wording is in
  contracts/player-facing.md, "The note on the health tab". See us1-dog-warns.feature for the test map.

  A "dog alert note" is the health tab line "Dog Medical Alerted". "Has no dog alert note" means
  none shows on the pawn; "has exactly one" means one, and it shows. The tracker brings the note in
  line at each scan, so after a cure or a release a scan runs before the check.

  Background:
    Given the master test save "noses-base" is up to date
    And the save "noses-base" is loaded
    And the loaded map matches the master test map definition
    And the mod's options are at their starting values
    And the condition "GutWorms" is switched on for the dogs
    And the condition "LungRotExposure" is switched on for the dogs
    And the pawn "Ted" stands at (101, 101)
    And the pawn "Rex" stands at (102, 101)
    And the pawn "Ada" stands at (100, 102)

  @us10 @master-save
  Scenario: US10-1 - an alert puts the line on the health tab, reading as the contract says
    Given "Ted" has the condition "LungRotExposure" at severity 0.1
    Then "Ted" has no dog alert note
    When the dogs sniff once and every roll succeeds
    Then "Ted" has exactly one dog alert note
    And the dog alert note of "Ted" reads as the contract says
    And "Ada" has no dog alert note

  @us10 @master-save
  Scenario: US10-1 - a colony animal gets it too
    Given the pawn "Cow" stands at (101, 103)
    And "Cow" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    Then "Cow" has exactly one dog alert note

  @us10 @master-save
  Scenario: US10-1 - a prisoner gets it too
    Given the pawn "Rex" stands at (92, 91)
    And "Pim" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    Then "Pim" has exactly one dog alert note

  @us10 @master-save @requires:Ideology
  Scenario: US10-1 - a slave gets it too
    Given a slave "Sol" stands at (103, 103)
    And "Sol" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    Then "Sol" has exactly one dog alert note

  @us10 @master-save
  Scenario: US10-2 - several alerts, one line
    Given "Ted" has the condition "GutWorms"
    And "Ted" has the condition "LungRotExposure" at severity 0.1
    When the dogs sniff once and every roll succeeds
    And the dogs sniff once and every roll succeeds
    Then the number of dog alert letters is 2
    And "Ted" has exactly one dog alert note

  @us10 @master-save
  Scenario: US10-3 - the line and its description give nothing away
    Given "Ted" has the condition "LungRotExposure" at severity 0.1
    When the dogs sniff once and every roll succeeds
    Then the dog alert note of "Ted" does not give away "LungRotExposure"
    And the health tab of "Ted" does not show "LungRotExposure"

  @us10 @master-save
  Scenario: US10-4 - it stays after a failed examination and goes after a successful one
    Given "Ted" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    And "Ada" finishes examining "Ted" with a roll of 0.999
    Then "Ted" has exactly one dog alert note
    When the game clock moves on 12 hours without running
    And "Ada" finishes examining "Ted" with a roll of 0.0
    Then "Ted" has no dog alert note

  @us10 @master-save
  Scenario: US10-4 - it goes when the condition is gone
    Given "Ted" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    And "Ted" is cured of "GutWorms"
    And the dogs sniff once and every roll succeeds
    Then "Ted" has no dog alert note

  @us10 @edge @master-save
  Scenario: US10-4 - a new alert after everything was identified brings it back
    Given "Ted" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    And "Ada" finishes examining "Ted" with a roll of 0.0
    And "Ted" has the condition "LungRotExposure" at severity 0.1
    And the dogs sniff once and every roll succeeds
    Then "Ted" has exactly one dog alert note

  @us10 @master-save
  Scenario: US10-5 - released, a prisoner no longer shows it
    Given the pawn "Rex" stands at (92, 91)
    And "Pim" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    And "Pim" is released from the colony
    And the dogs sniff once and every roll succeeds
    Then "Pim" has no dog alert note

  @us10 @master-save
  Scenario: US10-5 - sold, an animal no longer shows it
    Given the pawn "Cow" stands at (101, 103)
    And "Cow" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    And "Cow" is released from the colony
    And the dogs sniff once and every roll succeeds
    Then "Cow" has no dog alert note

  @us10 @master-save
  Scenario: US10-5 - a quest lodger who has left no longer shows it
    Given a temporary colonist "Tam" joins on a quest at (103, 103)
    And "Tam" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    And the temporary colonist "Tam" leaves
    And the dogs sniff once and every roll succeeds
    Then "Tam" has no dog alert note

  @us10 @master-save
  Scenario: US10-5 - the dead don't show it
    Given "Ted" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    And "Ted" dies
    Then "Ted" has no dog alert note

  # An alert from before this version is one without the note; taking the note off makes that save.
  @us10 @master-save
  Scenario: US10-6 - a patient with an open alert in a running colony gets the line on loading
    Given "Ted" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    And the dog alert note is taken off "Ted" by hand
    And I save and reload the game
    And the game runs for 120 ticks
    Then "Ted" has exactly one dog alert note
    And the number of dog alert letters is 1

  @us10 @master-save
  Scenario: US10-7 - after saving and loading there is still exactly one
    Given "Ted" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    And I save and reload the game
    And the game runs for 120 ticks
    Then "Ted" has exactly one dog alert note
    And no errors were logged
    And the master test save "noses-base" was not changed

  @us10 @master-save
  Scenario: US10-8 - no dog alerts to the line, even if its name got into the settings
    Given "Ted" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    And the condition "TNK_DogMedicalAlerted" is switched on for the dogs
    Then the conditions the dogs react to do not include "TNK_DogMedicalAlerted"
    When the dogs sniff 3 times and every roll succeeds
    Then the number of dog alert letters is 1

  @us10 @window @master-save
  Scenario: US10-8 - the options don't list the line
    When I open the options of The Nose Knows on the "Conditions" page
    Then the options do not offer the condition "TNK_DogMedicalAlerted"
    And the options offer every condition in the game, each with its mod
    And I close all dialogs

  @us10 @master-save
  Scenario: US10-9 - the line changes no ability, mood, pain or need of treatment
    Given "Ted" has the condition "GutWorms"
    And the abilities, mood, pain and need of treatment of "Ted" are noted
    When the dogs sniff once and every roll succeeds
    Then "Ted" has exactly one dog alert note
    And the abilities, mood, pain and need of treatment of "Ted" are as noted
