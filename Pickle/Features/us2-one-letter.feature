Feature: The Nose Knows - one letter, not a stream
  Spec 001, User Story 2, SC-005 and the edge cases about a condition changing. Phase 5.
  Nothing here trains or examines. See us1-dog-warns.feature for the test map and for what the
  "dogs sniff" steps rest.

  Background:
    Given the master test save "noses-base" is up to date
    And the save "noses-base" is loaded
    And the loaded map matches the master test map definition
    And the mod's options are at their starting values
    And the condition "GutWorms" is switched on for the dogs
    And the condition "Carcinoma" is switched on for the dogs
    And the condition "Plague" is switched on for the dogs
    And the pawn "Ted" stands at (101, 101)
    And the pawn "Rex" stands at (102, 101)

  @us2 @master-save
  Scenario: US2-1 - no further letter, from the same dog or another
    Given "Ted" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    Then the number of dog alert letters is 1
    When the dogs sniff once and every roll succeeds
    Then the number of dog alert letters is 1
    When the pawn "Bella" stands at (101, 102)
    And the pawn "Pepper" stands at (102, 102)
    And the dogs sniff 20 times and every roll succeeds
    Then the number of dog alert letters is 1

  @us2 @master-save
  Scenario: US2-1 - several dogs noticing at the same moment send one letter
    Given the pawn "Bella" stands at (101, 102)
    And the pawn "Pepper" stands at (102, 102)
    And "Ted" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    Then the number of dog alert letters is 1

  # The ordinary game loop after an alert.
  @us2 @master-save @slow @timeout:600
  Scenario: US2-1 - no further letter while the game runs on
    Given the pawn "Bella" stands at (101, 102)
    And the pawn "Pepper" stands at (102, 102)
    And "Ted" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    And the game runs for 15000 ticks
    Then the number of dog alert letters is 1

  @us2 @master-save
  Scenario: US2-2 - two different conditions give one letter each, one for each of a dog's chances
    Given "Ted" has the condition "GutWorms"
    And "Ted" has the condition "Plague"
    When the dogs sniff once and every roll succeeds
    Then the number of dog alert letters is 1
    When the dogs sniff once and every roll succeeds
    Then the number of dog alert letters is 2
    When the dogs sniff once and every roll succeeds
    Then the number of dog alert letters is 2

  @us2 @master-save
  Scenario: US2-2 - two dogs report one condition each at the same moment
    Given the pawn "Bella" stands at (101, 102)
    And "Ted" has the condition "GutWorms"
    And "Ted" has the condition "Plague"
    When the dogs sniff once and every roll succeeds
    Then the number of dog alert letters is 2

  @us2 @master-save
  Scenario: US2-3 - the same condition on two body parts gives one letter
    Given "Ted" has the condition "Carcinoma" on the "left lung"
    And "Ted" has the condition "Carcinoma" on the "right lung"
    When the dogs sniff once and every roll succeeds
    And the dogs sniff once and every roll succeeds
    Then the number of dog alert letters is 1

  @us2 @master-save
  Scenario: US2-3 - the same condition appearing on a further body part gives no new letter
    Given "Ted" has the condition "Carcinoma" on the "left lung"
    When the dogs sniff once and every roll succeeds
    And "Ted" has the condition "Carcinoma" on the "right lung"
    And the dogs sniff once and every roll succeeds
    Then the number of dog alert letters is 1

  @us2 @master-save
  Scenario: US2-4 - cured and caught again, the dogs warn again
    Given "Ted" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    And "Ted" is cured of "GutWorms"
    And the dogs sniff once and every roll succeeds
    Then the number of dog alert letters is 1
    When "Ted" has the condition "GutWorms"
    And the dogs sniff once and every roll succeeds
    Then the number of dog alert letters is 2

  @us2 @edge @master-save
  Scenario: Edge - a condition that turns into another gets its own letter
    Given "Ted" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    And "Ted" is cured of "GutWorms"
    And "Ted" has the condition "Plague"
    And the dogs sniff once and every roll succeeds
    Then the number of dog alert letters is 2

  @us2 @master-save
  Scenario: US2-5 - no second letter after saving and loading
    Given "Ted" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    And I save and reload the game
    And the dogs sniff once and every roll succeeds
    Then the number of dog alert letters is 1
    And the master test save "noses-base" was not changed

  @us2 @edge @master-save
  Scenario: US2-4 - cured after saving and loading, the dogs still warn again
    Given "Ted" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    And I save and reload the game
    And "Ted" is cured of "GutWorms"
    And the dogs sniff once and every roll succeeds
    And "Ted" has the condition "GutWorms"
    And the dogs sniff once and every roll succeeds
    Then the number of dog alert letters is 2

  @us2 @master-save
  Scenario: US2-6 - two patients with the same condition give one letter each
    Given the pawn "Bram" stands at (101, 102)
    And "Ted" has the condition "GutWorms"
    And "Bram" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    Then the number of dog alert letters is 1
    When the dogs sniff once and every roll succeeds
    Then the number of dog alert letters is 2
    And the dog alert letter for "Ted" names the dog "Rex"
    And the dog alert letter for "Bram" names the dog "Rex"

  # FR-009: "until the condition is gone", whatever else happens in between.
  @us2 @edge @master-save
  Scenario: FR-009 - taking the condition off the list and adding it back gives no second letter
    Given "Ted" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    And the condition "GutWorms" is switched off for the dogs
    And the dogs sniff once and every roll succeeds
    And the condition "GutWorms" is switched on for the dogs
    And the dogs sniff once and every roll succeeds
    Then the number of dog alert letters is 1

  @us2 @edge @master-save
  Scenario: FR-009 - a prisoner released and taken again with the same condition gives no second letter
    Given the pawn "Rex" stands at (92, 91)
    And "Pim" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    And "Pim" is released from the colony
    And the dogs sniff once and every roll succeeds
    And "Pim" is taken prisoner by the colony
    And the dogs sniff once and every roll succeeds
    Then the number of dog alert letters is 1

  # 10 days is 10,000 scans of 60 ticks. Every roll succeeds and the dogs are rested before every
  # scan, the worst case for repeats.
  @us2 @sc-005 @master-save @slow @timeout:600
  Scenario: SC-005 - 5 dogs beside one patient for 10 days give one letter per condition
    Given the pawn "Bella" stands at (101, 102)
    And the pawn "Pepper" stands at (102, 102)
    And 2 more dogs stand around "Ted"
    And "Ted" has the condition "GutWorms"
    And "Ted" has the condition "Plague"
    When the dogs sniff 10000 times and every roll succeeds
    Then the number of dog alert letters is 2
