Feature: The Nose Knows - the dog's button
  Spec 001, change request C1 (FR-032, FR-033). The wording is in contracts/player-facing.md, "The
  dog's button". See us1-dog-warns.feature for the test map and for what the scan steps rest.

  Every "Sniffing button" step reads what the pawn itself offers on its button bar (GetGizmos): the
  button labelled "Sniffing", its picture, whether it is greyed out, what is written on it, its hover
  text, and what a click does. Times are compared with the game's own way of writing a period. The
  game stays paused. FR-034 (no picture on the Training tab) is checked by eye, in looks.feature.

  Background:
    Given the master test save "noses-base" is up to date
    And the save "noses-base" is loaded
    And the loaded map matches the master test map definition
    And the mod's options are at their starting values
    And the condition "GutWorms" is switched on for the dogs

  # Ready means "not on cooldown": the 2 hours after a failed chance don't count.
  @us8 @master-save
  Scenario: C1 / FR-032 - an untrained dog has a ready button that says its chance and cooldown
    Given the pawn "Ted" stands at (101, 101)
    And the pawn "Rex" stands at (102, 101)
    Then "Rex" has one Sniffing button
    And the Sniffing button of "Rex" looks ready
    And the hover text of the Sniffing button of "Rex" reads level 0, 30 percent, 16 hours cooldown, ready
    Given "Ted" has the condition "GutWorms"
    When without resting the dogs, a scan runs where every roll fails
    Then the number of dog alert letters is 0
    And the Sniffing button of "Rex" looks ready

  @us8 @master-save
  Scenario: C1 / FR-033 - a fully trained dog's hover text
    Given "Rex" has been taught Sniffing completely
    Then the Sniffing button of "Rex" looks ready
    And the hover text of the Sniffing button of "Rex" reads level 7, 100 percent, 2 hours cooldown, ready

  @us8 @master-save
  Scenario: C1 / FR-033 - after a find the button is greyed out with the time left, until the cooldown is over
    Given the pawn "Ted" stands at (101, 101)
    And the pawn "Rex" stands at (102, 101)
    And "Ted" has the condition "GutWorms"
    When without resting the dogs, a scan runs where every roll succeeds
    Then the number of dog alert letters is 1
    And the Sniffing button of "Rex" is greyed out with 16 hours left
    And the hover text of the Sniffing button of "Rex" reads level 0, 30 percent, 16 hours cooldown, 16 hours left
    When the game clock moves on 15 hours without running
    Then the Sniffing button of "Rex" is greyed out with 1 hours left
    When the game clock moves on 1 hours without running
    Then the Sniffing button of "Rex" looks ready
    And the hover text of the Sniffing button of "Rex" reads level 0, 30 percent, 16 hours cooldown, ready

  # 3 hours after the find, level 3's 10 hours leave 7.
  @us8 @edge @master-save
  Scenario: C1 / FR-033 - a level gained during the cooldown shows on the button at once
    Given the pawn "Ted" stands at (101, 101)
    And the pawn "Rex" stands at (102, 101)
    And "Ted" has the condition "GutWorms"
    When without resting the dogs, a scan runs where every roll succeeds
    And the game clock moves on 3 hours without running
    Then the Sniffing button of "Rex" is greyed out with 13 hours left
    Given "Rex" has learned 3 steps of Sniffing
    Then the Sniffing button of "Rex" is greyed out with 7 hours left
    And the hover text of the Sniffing button of "Rex" reads level 3, 60 percent, 10 hours cooldown, 7 hours left

  @us8 @master-save
  Scenario: C1 / FR-032 - clicking the button does nothing, ready or on cooldown
    Given the pawn "Ted" stands at (101, 101)
    And the pawn "Rex" stands at (102, 101)
    And "Ted" has the condition "GutWorms"
    Then clicking the Sniffing button of "Rex" does nothing
    And the number of dog alert letters is 0
    When without resting the dogs, a scan runs where every roll succeeds
    Then clicking the Sniffing button of "Rex" does nothing
    And the Sniffing button of "Rex" is greyed out with 16 hours left

  @us8 @master-save
  Scenario: C1 / FR-032 - no button for colonists, other animals, puppies or dogs that aren't the colony's
    Given a colony animal of kind "Cat" called "Tom" stands at (120, 101)
    And a wild "Husky" called "Ash" stands at (122, 101)
    And an outsider's "Husky" called "Fido" stands at (124, 101)
    Then "Ada" has no Sniffing button
    And "Cow" has no Sniffing button
    And "Tom" has no Sniffing button
    And "Pup" has no Sniffing button
    And "Ash" has no Sniffing button
    And "Fido" has no Sniffing button
    And "Rex" has one Sniffing button
    And "Bella" has one Sniffing button
    And "Pepper" has one Sniffing button

  @us8 @master-save
  Scenario: C1 / FR-032 - the button comes and goes with being grown, the colony's, on the list and on the map
    Given a wild "Husky" called "Ash" stands at (122, 101)
    When "Pup" grows up
    Then "Pup" has one Sniffing button
    When "Ash" joins the colony
    Then "Ash" has one Sniffing button
    When "Ash" is released from the colony
    Then "Ash" has no Sniffing button
    Given the animal "Husky" is switched off for the dogs
    Then "Rex" has no Sniffing button
    And "Bella" has one Sniffing button
    Given the animal "Husky" is switched on for the dogs
    Then "Rex" has one Sniffing button
    When "Ted" and "Rex" leave the map as a caravan
    Then "Rex" has no Sniffing button

  @us8 @edge @master-save
  Scenario: C1 / FR-032 - a sleeping or downed dog keeps its button
    When "Rex" falls asleep
    Then "Rex" has one Sniffing button
    And the Sniffing button of "Rex" looks ready
    When "Rex" wakes up
    And "Rex" is knocked down
    Then "Rex" has one Sniffing button
    And the Sniffing button of "Rex" looks ready

  # "Not merged": the game folds matching buttons of selected pawns into one.
  @us8 @master-save
  Scenario: C1 / FR-032 - several dogs each have their own button and cooldown
    Given the pawn "Ted" stands at (101, 101)
    And the pawn "Rex" stands at (102, 101)
    And "Ted" has the condition "GutWorms"
    When without resting the dogs, a scan runs where every roll succeeds
    Then the Sniffing button of "Rex" is greyed out with 16 hours left
    And the Sniffing button of "Bella" looks ready
    And the Sniffing buttons of "Rex" and "Bella" are not merged into one
    And the Sniffing buttons of "Bella" and "Pepper" are not merged into one
