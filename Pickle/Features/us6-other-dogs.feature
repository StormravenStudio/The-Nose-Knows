Feature: The Nose Knows - dogs from other mods
  Spec 001, User Story 6. @lists is the behaviour behind the dogs list (phase 3), changed through
  the settings. @window goes through the options window. No optional mod
  adds a dog, so the base game's cat stands in for "an animal from another mod"; one from a real
  mod is a manual check. See us1-dog-warns.feature for the test map.

  Background:
    Given the master test save "noses-base" is up to date
    And the save "noses-base" is loaded
    And the loaded map matches the master test map definition
    And the mod's options are at their starting values
    And the condition "GutWorms" is switched on for the dogs
    And the pawn "Ted" stands at (120, 101)
    And "Ted" has the condition "GutWorms"

  @us6 @lists @master-save
  Scenario: US6-1 - the dogs list starts with the husky, labrador retriever and Yorkshire terrier
    Then the animals that count as dogs are exactly "Husky, LabradorRetriever, YorkshireTerrier"

  @us6 @lists @master-save
  Scenario Outline: US6-1 - an untouched <dog> alerts
    Given the pawn "<dog>" stands at (122, 101)
    When the dogs sniff once and every roll succeeds
    Then the number of dog alert letters is 1
    And the dog alert letter for "Ted" names the dog "<dog>"

    Examples:
      | dog    |
      | Rex    |
      | Bella  |
      | Pepper |

  @us6 @lists @master-save
  Scenario: US6-2 - an added animal alerts and can be trained
    Given a colony animal of kind "Cat" called "Tom" stands at (122, 101)
    When the dogs sniff once and every roll succeeds
    Then the number of dog alert letters is 0
    And "Tom" cannot be trained in Sniffing
    When the animal "Cat" is switched on for the dogs
    Then "Tom" can be trained in Sniffing
    When the dogs sniff once and every roll succeeds
    Then the number of dog alert letters is 1
    And the dog alert letter for "Ted" names the dog "Tom"

  @us6 @lists @master-save
  Scenario: US6-2 - a trained added animal has the trained chance
    Given the animal "Cat" is switched on for the dogs
    And a colony animal of kind "Cat" called "Tom" stands at (122, 101)
    And "Tom" has been taught Sniffing completely
    When the dogs sniff once with a roll only Sniffing level 7 or higher can win
    Then the number of dog alert letters is 1

  @us6 @lists @master-save
  Scenario: US6-3 - a removed base game dog no longer alerts
    Given the pawn "Rex" stands at (122, 101)
    And the animal "Husky" is switched off for the dogs
    When the dogs sniff once and every roll succeeds
    Then the number of dog alert letters is 0
    And "Rex" cannot be trained in Sniffing
    When the pawn "Bella" stands at (118, 101)
    And the dogs sniff once and every roll succeeds
    Then the number of dog alert letters is 1
    And the dog alert letter for "Ted" names the dog "Bella"

  # Assumptions: "Training already learned isn't erased, so it counts again if the kind is added back."
  @us6 @lists @master-save
  Scenario: US6-3 - training survives removing a kind and adding it back
    Given the pawn "Rex" stands at (122, 101)
    And "Rex" has been taught Sniffing completely
    And the animal "Husky" is switched off for the dogs
    When I save and reload the game
    Then no errors were logged
    And "Rex" knows Sniffing completely
    When the animal "Husky" is switched on for the dogs
    Then "Rex" knows Sniffing completely
    When the dogs sniff once with a roll only Sniffing level 7 or higher can win
    Then the number of dog alert letters is 1

  @us6 @window @master-save
  Scenario: US6-4 - the Dogs page search shows only matching animals
    When I open the options of The Nose Knows on the "Dogs" page
    And I type "HUSK" into the options search
    Then every shown animal has "husk" in its name
    And the shown animals include "Husky"
    And the shown animals do not include "LabradorRetriever"

  # "Back to the starting list" on the Dogs page: the player's additions and removals go, at once.
  @us6 @window @master-save
  Scenario: Back to the starting list - the dogs are the three starting kinds again, at once
    Given a colony animal of kind "Cat" called "Tom" stands at (122, 101)
    And the pawn "Rex" stands at (118, 101)
    And the options list the missing condition "TNK_Test_GoneCondition" and the missing animal "TNK_Test_GoneDog" switched on
    When I open the options of The Nose Knows on the "Dogs" page
    And I switch "Cat" on in the options
    And I switch "Husky" off in the options
    And I go back to the starting list in the options
    Then the animals that count as dogs are exactly "Husky, LabradorRetriever, YorkshireTerrier"
    And the shown animals include "Husky"
    And the shown animals do not include "Cat"
    And the options keep no change for "Cat"
    And the options keep no change for "Husky"
    And the options keep no change for "TNK_Test_GoneDog"
    And the options still list "TNK_Test_GoneCondition" switched on
    And the options still list "GutWorms" switched on
    When I close all dialogs
    Then "Rex" can be trained in Sniffing
    And "Tom" cannot be trained in Sniffing
    When the dogs sniff once and every roll succeeds
    Then the number of dog alert letters is 1
    And the dog alert letter for "Ted" names the dog "Rex"
    And no errors were logged

  # Assumptions: training already learned isn't erased when a kind leaves the list.
  @us6 @window @edge @master-save
  Scenario: Back to the starting list - what a dropped kind had learned counts again if it is added back
    Given the animal "Cat" is switched on for the dogs
    And a colony animal of kind "Cat" called "Tom" stands at (122, 101)
    And "Tom" has been taught Sniffing completely
    When I open the options of The Nose Knows on the "Dogs" page
    And I go back to the starting list in the options
    And I close all dialogs
    Then "Tom" cannot be trained in Sniffing
    When the dogs sniff once and every roll succeeds
    Then the number of dog alert letters is 0
    When the animal "Cat" is switched on for the dogs
    Then "Tom" knows Sniffing completely

  @us6 @window @master-save
  Scenario: FR-021 - adding and removing an animal in the window applies at once
    Given a colony animal of kind "Cat" called "Tom" stands at (122, 101)
    When I open the options of The Nose Knows on the "Dogs" page
    And I switch "Cat" on in the options
    And I close all dialogs
    Then "Tom" can be trained in Sniffing
    When I open the options of The Nose Knows on the "Dogs" page
    And I switch "Cat" off in the options
    And I close all dialogs
    Then "Tom" cannot be trained in Sniffing
