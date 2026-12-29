Feature: The Nose Knows - training makes a dog better at it
  Spec 001, User Story 5. Phase 6, before the examination exists. See us1-dog-warns.feature for the
  test map and for what the "dogs sniff" steps rest.

  "Rolls only a trained dog can win" is the one-scan entry with a roll between the untrained and the
  trained chance, worked out from the mod's own numbers, so that tuning them changes nothing here.
  The cooldown scenarios use today's 12 and 4 hours. The averages (US5-2, SC-004) are rule cases R3
  and R4. Probe P3 decides how Sniffing gets onto the
  Training tab; what these scenarios expect does not change with the answer.

  Background:
    Given the master test save "noses-base" is up to date
    And the save "noses-base" is loaded
    And the loaded map matches the master test map definition
    And the mod's options are at their starting values
    And the condition "GutWorms" is switched on for the dogs

  @us5 @master-save
  Scenario Outline: US5-1 - <dog> can be trained in Sniffing
    Then "<dog>" can be trained in Sniffing

    Examples:
      | dog    |
      | Rex    |
      | Bella  |
      | Pepper |

  # The handler really teaches it, through the game's own training work.
  @us5 @master-save @slow @timeout:900
  Scenario: US5-1 - a handler teaches Sniffing like any other skill
    Given "Ada" has "Animals" at level 20 with 2 flames
    And the handler "Ada" is set to teach "Rex" Sniffing
    When the game runs until "Rex" has learned a step of Sniffing, for at most 180000 ticks
    Then no errors were logged

  @us5 @master-save
  Scenario: US5-2 - a trained dog notices where an untrained dog does not
    Given the pawn "Ted" stands at (101, 101)
    And the pawn "Rex" stands at (102, 101)
    And "Ted" has the condition "GutWorms"
    When the dogs sniff once with rolls only a trained dog can win
    Then the number of dog alert letters is 0
    Given "Rex" has been taught Sniffing completely
    When the dogs sniff once with rolls only a trained dog can win
    Then the number of dog alert letters is 1
    And the dog alert letter for "Ted" names the dog "Rex"

  @us5 @master-save
  Scenario: US5-2 - only the trained dog's patient is noticed when one dog is trained and one is not
    Given the pawn "Ted" stands at (101, 101)
    And the pawn "Rex" stands at (102, 101)
    And the pawn "Bram" stands at (120, 101)
    And the pawn "Bella" stands at (122, 101)
    And "Rex" has been taught Sniffing completely
    And "Ted" has the condition "GutWorms"
    And "Bram" has the condition "GutWorms"
    When the dogs sniff once with rolls only a trained dog can win
    Then the number of dog alert letters is 1
    And the dog alert letter for "Ted" names the dog "Rex"

  # 3 steps (data-model, "Defs").
  @us5 @master-save
  Scenario Outline: US5-3 - a partly trained dog (<steps> of 3 steps) has the untrained chance
    Given the pawn "Ted" stands at (101, 101)
    And the pawn "Rex" stands at (102, 101)
    And "Rex" has learned <steps> steps of Sniffing
    And "Ted" has the condition "GutWorms"
    When the dogs sniff once with rolls only a trained dog can win
    Then the number of dog alert letters is 0
    When the dogs sniff once and every roll succeeds
    Then the number of dog alert letters is 1

    Examples:
      | steps |
      | 1     |
      | 2     |

  @us5 @master-save
  Scenario Outline: US5-3 - a partly trained dog (<steps> of 3 steps) has the untrained cooldown
    Given the pawn "Ted" stands at (101, 101)
    And the pawn "Rex" stands at (102, 101)
    And "Rex" has learned <steps> steps of Sniffing
    And "Ted" has the condition "GutWorms"
    When without resting the dogs, a scan runs where every roll succeeds
    Given the pawn "Bram" stands at (101, 102)
    And "Bram" has the condition "GutWorms"
    When the game clock moves on 4 hours without running
    And without resting the dogs, a scan runs where every roll succeeds
    Then the number of dog alert letters is 1

    Examples:
      | steps |
      | 1     |
      | 2     |

  @us5 @master-save
  Scenario: US5-2 - a trained dog is ready again after 4 hours, where an untrained one needs 12
    Given the pawn "Ted" stands at (101, 101)
    And the pawn "Rex" stands at (102, 101)
    And "Rex" has been taught Sniffing completely
    And "Ted" has the condition "GutWorms"
    When without resting the dogs, a scan runs where every roll succeeds
    Given the pawn "Bram" stands at (101, 102)
    And "Bram" has the condition "GutWorms"
    When the game clock moves on 3 hours without running
    And without resting the dogs, a scan runs where every roll succeeds
    Then the number of dog alert letters is 1
    When the game clock moves on 1 hours without running
    And without resting the dogs, a scan runs where every roll succeeds
    Then the number of dog alert letters is 2
    And the dog alert letter for "Bram" names the dog "Rex"

  @us5 @edge @master-save
  Scenario: Edge - learning Sniffing during the cooldown shortens it at once
    Given the pawn "Ted" stands at (101, 101)
    And the pawn "Rex" stands at (102, 101)
    And "Ted" has the condition "GutWorms"
    When without resting the dogs, a scan runs where every roll succeeds
    Given the pawn "Bram" stands at (101, 102)
    And "Bram" has the condition "GutWorms"
    When the game clock moves on 5 hours without running
    And without resting the dogs, a scan runs where every roll succeeds
    Then the number of dog alert letters is 1
    Given "Rex" has been taught Sniffing completely
    When without resting the dogs, a scan runs where every roll succeeds
    Then the number of dog alert letters is 2

  @us5 @edge @master-save
  Scenario: Edge - the trained cooldown counts from the last find, not from the learning
    Given the pawn "Ted" stands at (101, 101)
    And the pawn "Rex" stands at (102, 101)
    And "Ted" has the condition "GutWorms"
    When without resting the dogs, a scan runs where every roll succeeds
    Given the pawn "Bram" stands at (101, 102)
    And "Bram" has the condition "GutWorms"
    When the game clock moves on 3 hours without running
    Given "Rex" has been taught Sniffing completely
    When without resting the dogs, a scan runs where every roll succeeds
    Then the number of dog alert letters is 1
    When the game clock moves on 1 hours without running
    And without resting the dogs, a scan runs where every roll succeeds
    Then the number of dog alert letters is 2

  @us5 @master-save
  Scenario: US5-4 - an animal not on the dogs list can't be trained in Sniffing
    Then "Cow" cannot be trained in Sniffing
    Given a colony animal of kind "Cat" called "Tom" stands at (120, 101)
    Then "Tom" cannot be trained in Sniffing
    Given a colony animal of kind "Warg" called "Fang" stands at (122, 101)
    Then "Fang" cannot be trained in Sniffing

  @us5 @master-save
  Scenario: US5-5 - a trained dog is still trained after saving and loading
    Given "Rex" has been taught Sniffing completely
    When I save and reload the game
    Then "Rex" knows Sniffing completely
    Given the pawn "Ted" stands at (101, 101)
    And the pawn "Rex" stands at (102, 101)
    And the condition "GutWorms" is switched on for the dogs
    And "Ted" has the condition "GutWorms"
    When the dogs sniff once with rolls only a trained dog can win
    Then the number of dog alert letters is 1
    And the master test save "noses-base" was not changed
