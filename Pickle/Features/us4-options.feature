Feature: The Nose Knows - choosing what dogs react to
  Spec 001, User Story 4, SC-008, SC-009. @lists is the behaviour behind the options, built in
  phase 3 and changed here through the settings. @window goes through the options window, built
  from the mockup the customer approved. Those scenarios test what the window must do, never its
  layout or how its buttons look. See us1-dog-warns.feature for the test map.

  "Restart" is played by writing the options to disk and reading them back as at a game start; a
  real restart is a manual check.

  Background:
    Given the master test save "noses-base" is up to date
    And the save "noses-base" is loaded
    And the loaded map matches the master test map definition
    And the mod's options are at their starting values
    And the pawn "Ted" stands at (101, 101)
    And the pawn "Rex" stands at (102, 101)

  # The normal run has none of the starter mods. With them: optional-mods.feature.
  @us4 @lists @master-save
  Scenario: US4-2 - with no starter mod the list is empty, and conditions can be added
    Then the dogs react to no conditions
    And no errors were logged while the game started
    Given "Ted" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    Then the number of dog alert letters is 0
    When the condition "GutWorms" is switched on for the dogs
    Then the conditions the dogs react to include "GutWorms"
    When the dogs sniff once and every roll succeeds
    Then the number of dog alert letters is 1

  @us4 @lists @master-save
  Scenario: US4-5 - an added base game disease works without a restart
    Given "Ted" has the condition "Malaria"
    When the dogs sniff once and every roll succeeds
    Then the number of dog alert letters is 0
    When the condition "Malaria" is switched on for the dogs
    And the dogs sniff once and every roll succeeds
    Then the number of dog alert letters is 1

  @us4 @lists @master-save
  Scenario: US4-6 - a removed condition is no longer alerted to
    Given the condition "GutWorms" is switched on for the dogs
    And the condition "Plague" is switched on for the dogs
    And the condition "GutWorms" is switched off for the dogs
    And "Ted" has the condition "GutWorms"
    And "Ted" has the condition "Plague"
    When the dogs sniff once and every roll succeeds
    Then the number of dog alert letters is 1
    And the conditions the dogs react to do not include "GutWorms"

  # The normal run has no starter mod, so these two take a starting name off the list while its mod
  # is missing (FR-028: the entry is kept). With the mod there: US4-7 in optional-mods.feature. An
  # update of the mod is rule case R62.
  @us4 @lists @master-save
  Scenario: US4-7 - a removed starting condition stays removed after a restart
    Given the missing mod's starting condition "AvP_ParasiteFever" is switched off for the dogs
    When the options are written to disk and read back as at a game start
    Then the options still list "AvP_ParasiteFever" switched off

  @us4 @lists @sc-008 @master-save
  Scenario: US4-8 SC-008 - every option is as left after a restart, missing mods' entries included
    Given the condition "GutWorms" is switched on for the dogs
    And the missing mod's starting condition "AvP_ParasiteFever" is switched off for the dogs
    And the animal "Cat" is switched on for the dogs
    And the animal "Husky" is switched off for the dogs
    And the options list the missing condition "TNK_Test_GoneCondition" and the missing animal "TNK_Test_GoneDog" switched on
    And the examination cooldown is set to 36 hours
    When the options are written to disk and read back as at a game start
    Then the options still list "GutWorms" switched on
    And the options still list "AvP_ParasiteFever" switched off
    And the options still list "Cat" switched on
    And the options still list "Husky" switched off
    And the options still list "TNK_Test_GoneCondition" switched on
    And the options still list "TNK_Test_GoneDog" switched on
    And the examination cooldown setting is 36 hours

  # Needs the examination (phase 7).
  @us4 @lists @master-save
  Scenario: US4-9 - the cooldown starts at half a day, and a change applies to every patient
    Then the examination cooldown setting is 12 hours
    Given the condition "GutWorms" is switched on for the dogs
    And the pawn "Ada" stands at (100, 102)
    And the pawn "Bram" stands at (103, 102)
    And "Ted" has the condition "GutWorms"
    And "Bram" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    And the dogs sniff once and every roll succeeds
    Then the number of dog alert letters is 2
    When "Ada" finishes examining "Ted" with a roll of 0.999
    And "Ada" finishes examining "Bram" with a roll of 0.999
    And the examination cooldown is set to 48 hours
    Then "Ted" has 48 hours of examination cooldown left
    And "Bram" has 48 hours of examination cooldown left

  # ---------------------------------------------------------------------------------------------
  # The window (phase 9)
  # ---------------------------------------------------------------------------------------------

  @us4 @window @master-save
  Scenario: US4-2 - the Conditions page offers every condition in the game with its mod
    When I open the options of The Nose Knows on the "Conditions" page
    Then the options offer every condition in the game, each with its mod
    And no errors were logged

  @us4 @window @master-save
  Scenario Outline: US4-3 - searching "<typed>" shows only names containing it, capitals or not
    When I open the options of The Nose Knows on the "Conditions" page
    And I type "<typed>" into the options search
    Then every shown condition has "<typed>" in its name
    And the shown conditions include "Malaria"
    And the shown conditions do not include "GutWorms"

    Examples:
      | typed |
      | malar |
      | MALAR |
      | alari |

  @us4 @window @master-save
  Scenario: US4-3 - clearing the search shows everything again
    When I open the options of The Nose Knows on the "Conditions" page
    And I type "no condition is called this" into the options search
    Then no conditions are shown
    When I type "" into the options search
    Then the options offer every condition in the game, each with its mod
    And the shown conditions include "Malaria"
    And the shown conditions include "GutWorms"

  @us4 @window @master-save
  Scenario: US4-4 - picking a mod shows only its conditions, and the search applies within them
    When I open the options of The Nose Knows on the "Conditions" page
    And I pick the mod "Core" in the options filter
    Then every shown condition is from the mod "Core"
    And the shown conditions include "Malaria"
    When I type "flu" into the options search
    Then every shown condition is from the mod "Core"
    And every shown condition has "flu" in its name

  @us4 @window @master-save
  Scenario: US4-5 - adding and removing in the window applies at once
    Given "Ted" has the condition "Malaria"
    When I open the options of The Nose Knows on the "Conditions" page
    And I switch "Malaria" on in the options
    And I close all dialogs
    And the dogs sniff once and every roll succeeds
    Then the number of dog alert letters is 1
    When I open the options of The Nose Knows on the "Conditions" page
    And I switch "Malaria" off in the options
    And I close all dialogs
    Then the conditions the dogs react to do not include "Malaria"

  @us4 @window @master-save
  Scenario Outline: US4-9 - the window sets the cooldown, from none to 5 days (<asked> asked)
    When I open the options of The Nose Knows on the "Examination" page
    And I set the cooldown in the options to <asked> hours
    Then the examination cooldown setting is <kept> hours

    Examples:
      | asked | kept |
      | 0     | 0    |
      | 12    | 12   |
      | 120   | 120  |
      | -5    | 0    |
      | 500   | 120  |

  # "Return to Default" (Clarifications, mockup session; renamed from "Back to the starting list",
  # which the step text still says): drops the player's own additions
  # and removals on that page, at once. The normal run has no starter mod, so the starting conditions
  # list is empty here; with a starter mod: optional-mods.feature. The Dogs page: us6-other-dogs.feature.
  @us4 @window @master-save
  Scenario: Return to Default - the added conditions are dropped at once
    Given "Ted" has the condition "Malaria"
    When I open the options of The Nose Knows on the "Conditions" page
    And I switch "Malaria" on in the options
    And I switch "GutWorms" on in the options
    And I go back to the starting list in the options
    Then the dogs react to no conditions
    And no conditions are shown
    And the options keep no change for "Malaria"
    And the options keep no change for "GutWorms"
    When the dogs sniff once and every roll succeeds
    Then the number of dog alert letters is 0
    And no errors were logged

  # Missing mods' entries have no row on the page, but they are the player's own changes on it, so
  # they go too. FR-028 keeps them when the mod is merely missing, which the other page shows here.
  @us4 @window @edge @master-save
  Scenario: Return to Default - missing mods' entries on that page go too, the rest stays
    Given the missing mod's starting condition "AvP_ParasiteFever" is switched off for the dogs
    And the options list the missing condition "TNK_Test_GoneCondition" and the missing animal "TNK_Test_GoneDog" switched on
    And the animal "Cat" is switched on for the dogs
    And the examination cooldown is set to 36 hours
    When I open the options of The Nose Knows on the "Conditions" page
    And I go back to the starting list in the options
    Then the options keep no change for "TNK_Test_GoneCondition"
    And the options keep no change for "AvP_ParasiteFever"
    And the options still list "AvP_ParasiteFever" switched on
    And the options still list "TNK_Test_GoneDog" switched on
    And the options still list "Cat" switched on
    And the examination cooldown setting is 36 hours
    When I close all dialogs
    And the options are written to disk and read back as at a game start
    Then the options keep no change for "TNK_Test_GoneCondition"
    And the options keep no change for "AvP_ParasiteFever"
    And the options still list "TNK_Test_GoneDog" switched on
    And no errors were logged

  # Edge: "A condition is removed from the list after an alert: the alert already given stands."
  @us4 @window @edge @master-save
  Scenario: Return to Default - an alert already given stands, and no new one comes
    Given the condition "GutWorms" is switched on for the dogs
    And the pawn "Ada" stands at (100, 102)
    And "Ted" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    Then the number of dog alert letters is 1
    When I open the options of The Nose Knows on the "Conditions" page
    And I go back to the starting list in the options
    And I close all dialogs
    Then "Ada" can order the examination of "Ted"
    Given the pawn "Bram" stands at (101, 102)
    And "Bram" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    Then the number of dog alert letters is 1

  # "No visible delay": at most 50 ms per keystroke, our limit, not a number of the spec.
  @us4 @window @sc-009 @perf @slow @master-save
  Scenario: SC-009 - searching 5,000 conditions updates with no visible delay
    Then searching 5000 condition rows takes at most 50 milliseconds per keystroke
