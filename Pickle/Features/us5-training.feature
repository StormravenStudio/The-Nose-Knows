Feature: The Nose Knows - training makes a dog better at it
  Spec 001, User Story 5. Phase 6, before the examination exists. See us1-dog-warns.feature for the
  test map and for what the "dogs sniff" steps rest.

  Sniffing has 7 levels, the training steps learned (0 to 7), and every level counts. "A roll only
  Sniffing level N or higher can win" is the one-scan entry with a roll between the chances of level
  N-1 and level N, worked out from the mod's own numbers. Level 7 always hits, so no scenario lets a
  level 7 dog lose. The cooldown scenarios use the spec's hours: 16, less 2 for each level. The
  averages (US5-2, SC-004) are rule cases R3 and R4. Probe P3 decides how Sniffing gets onto the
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

  # ---------------------------------------------------------------------------------------------
  # The chance
  # ---------------------------------------------------------------------------------------------

  @us5 @master-save
  Scenario: US5-2 - a fully trained dog notices where an untrained dog does not
    Given the pawn "Ted" stands at (101, 101)
    And the pawn "Rex" stands at (102, 101)
    And "Ted" has the condition "GutWorms"
    When the dogs sniff once with a roll only Sniffing level 7 or higher can win
    Then the number of dog alert letters is 0
    Given "Rex" has been taught Sniffing completely
    When the dogs sniff once with a roll only Sniffing level 7 or higher can win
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
    When the dogs sniff once with a roll only Sniffing level 7 or higher can win
    Then the number of dog alert letters is 1
    And the dog alert letter for "Ted" names the dog "Rex"

  # The same roll loses one level below and wins at the level.
  @us5 @master-save
  Scenario Outline: US5-3 - level <level> wins a roll that level <below> loses
    Given the pawn "Ted" stands at (101, 101)
    And the pawn "Rex" stands at (102, 101)
    And "Rex" has learned <below> steps of Sniffing
    And "Ted" has the condition "GutWorms"
    When the dogs sniff once with a roll only Sniffing level <level> or higher can win
    Then the number of dog alert letters is 0
    Given "Rex" has learned <level> steps of Sniffing
    When the dogs sniff once with a roll only Sniffing level <level> or higher can win
    Then the number of dog alert letters is 1

    Examples:
      | below | level |
      | 0     | 1     |
      | 1     | 2     |
      | 2     | 3     |
      | 3     | 4     |
      | 4     | 5     |
      | 5     | 6     |
      | 6     | 7     |

  @us5 @edge @master-save
  Scenario: FR-006 - a fully trained dog always notices, even with the worst roll
    Given the pawn "Ted" stands at (101, 101)
    And the pawn "Rex" stands at (102, 101)
    And "Rex" has learned 6 steps of Sniffing
    And "Ted" has the condition "GutWorms"
    When the dogs sniff once and every roll is the worst there is
    Then the number of dog alert letters is 0
    Given "Rex" has learned 7 steps of Sniffing
    When the dogs sniff once and every roll is the worst there is
    Then the number of dog alert letters is 1

  # ---------------------------------------------------------------------------------------------
  # The cooldown: 16 hours less 2 for each level. Untrained (16) is US1-14.
  # ---------------------------------------------------------------------------------------------

  @us5 @master-save
  Scenario Outline: US5-3 - at level <level> a dog is ready again after <hours> hours
    Given the pawn "Ted" stands at (101, 101)
    And the pawn "Rex" stands at (102, 101)
    And "Rex" has learned <level> steps of Sniffing
    And "Ted" has the condition "GutWorms"
    When without resting the dogs, a scan runs where every roll succeeds
    Given the pawn "Bram" stands at (101, 102)
    And "Bram" has the condition "GutWorms"
    When the game clock moves on <before> hours without running
    And without resting the dogs, a scan runs where every roll succeeds
    Then the number of dog alert letters is 1
    When the game clock moves on 1 hours without running
    And without resting the dogs, a scan runs where every roll succeeds
    Then the number of dog alert letters is 2
    And the dog alert letter for "Bram" names the dog "Rex"

    Examples:
      | level | before | hours |
      | 1     | 13     | 14    |
      | 3     | 9      | 10    |
      | 6     | 3      | 4     |
      | 7     | 1      | 2     |

  # 13 hours after the find: level 0 needs 16, level 1 needs 14, level 2 needs 12.
  @us5 @edge @master-save
  Scenario: Edge - each level gained during the cooldown shortens it at once
    Given the pawn "Ted" stands at (101, 101)
    And the pawn "Rex" stands at (102, 101)
    And "Ted" has the condition "GutWorms"
    When without resting the dogs, a scan runs where every roll succeeds
    Given the pawn "Bram" stands at (101, 102)
    And "Bram" has the condition "GutWorms"
    When the game clock moves on 13 hours without running
    And without resting the dogs, a scan runs where every roll succeeds
    Then the number of dog alert letters is 1
    Given "Rex" has learned 1 steps of Sniffing
    When without resting the dogs, a scan runs where every roll succeeds
    Then the number of dog alert letters is 1
    Given "Rex" has learned 2 steps of Sniffing
    When without resting the dogs, a scan runs where every roll succeeds
    Then the number of dog alert letters is 2

  @us5 @edge @master-save
  Scenario: Edge - a shortened cooldown counts from the last find, not from the new level
    Given the pawn "Ted" stands at (101, 101)
    And the pawn "Rex" stands at (102, 101)
    And "Ted" has the condition "GutWorms"
    When without resting the dogs, a scan runs where every roll succeeds
    Given the pawn "Bram" stands at (101, 102)
    And "Bram" has the condition "GutWorms"
    When the game clock moves on 3 hours without running
    Given "Rex" has learned 5 steps of Sniffing
    When without resting the dogs, a scan runs where every roll succeeds
    Then the number of dog alert letters is 1
    When the game clock moves on 2 hours without running
    And without resting the dogs, a scan runs where every roll succeeds
    Then the number of dog alert letters is 1
    When the game clock moves on 1 hours without running
    And without resting the dogs, a scan runs where every roll succeeds
    Then the number of dog alert letters is 2

  # At level 2 the dog would be ready after 12 hours, at level 1 after 14.
  @us5 @edge @master-save
  Scenario: Edge - a level lost during the cooldown lengthens it, from the last find
    Given the pawn "Ted" stands at (101, 101)
    And the pawn "Rex" stands at (102, 101)
    And "Rex" has learned 2 steps of Sniffing
    And "Ted" has the condition "GutWorms"
    When without resting the dogs, a scan runs where every roll succeeds
    Given the pawn "Bram" stands at (101, 102)
    And "Bram" has the condition "GutWorms"
    When the game clock moves on 11 hours without running
    Given "Rex" has learned 1 steps of Sniffing
    When the game clock moves on 1 hours without running
    And without resting the dogs, a scan runs where every roll succeeds
    Then the number of dog alert letters is 1
    When the game clock moves on 2 hours without running
    And without resting the dogs, a scan runs where every roll succeeds
    Then the number of dog alert letters is 2

  # ---------------------------------------------------------------------------------------------
  # Who can be trained, and keeping it
  # ---------------------------------------------------------------------------------------------

  @us5 @master-save
  Scenario: US5-4 - an animal not on the dogs list can't be trained in Sniffing
    Then "Cow" cannot be trained in Sniffing
    Given a colony animal of kind "Cat" called "Tom" stands at (120, 101)
    Then "Tom" cannot be trained in Sniffing
    Given a colony animal of kind "Warg" called "Fang" stands at (122, 101)
    Then "Fang" cannot be trained in Sniffing

  @us5 @master-save
  Scenario: US5-5 - a fully trained dog is still trained after saving and loading
    Given "Rex" has been taught Sniffing completely
    When I save and reload the game
    Then "Rex" knows Sniffing completely
    Given the pawn "Ted" stands at (101, 101)
    And the pawn "Rex" stands at (102, 101)
    And the condition "GutWorms" is switched on for the dogs
    And "Ted" has the condition "GutWorms"
    When the dogs sniff once with a roll only Sniffing level 7 or higher can win
    Then the number of dog alert letters is 1
    And the master test save "noses-base" was not changed

  @us5 @master-save
  Scenario: US5-5 - a partly trained dog keeps its level after saving and loading
    Given "Rex" has learned 3 steps of Sniffing
    When I save and reload the game
    Given the pawn "Ted" stands at (101, 101)
    And the pawn "Rex" stands at (102, 101)
    And the condition "GutWorms" is switched on for the dogs
    And "Ted" has the condition "GutWorms"
    When the dogs sniff once with a roll only Sniffing level 4 or higher can win
    Then the number of dog alert letters is 0
    When the dogs sniff once with a roll only Sniffing level 3 or higher can win
    Then the number of dog alert letters is 1
    And the master test save "noses-base" was not changed

  # The game saves training by position in the list of skills. The save file is edited as another mod's
  # skill, coming or going, would leave it.
  # The skill just before Sniffing is whatever the loaded mods and DLCs make it, and may be one Rex has
  # (Tameness). "added": it now sits where Sniffing was, so it must be cleared of Sniffing's values.
  # "removed": nothing moves into it, so it must keep what it had.
  # "added" checks the neighbour only right after the edited load: on the next load the game gives a tamed
  # animal its Tameness back, and without DLCs Tameness is the neighbour.
  @us5 @edge @master-save
  Scenario: Edge - a mod with a training skill is added, and the dogs keep their Sniffing
    Given "Rex" has learned 3 steps of Sniffing
    And "Rex" is marked to learn Sniffing
    When the game is reloaded as if a mod with a training skill had been added
    Then "Rex" knows exactly 3 steps of Sniffing
    And "Rex" is still marked to learn Sniffing
    And "Rex" holds nothing for the training skill before Sniffing
    And "Bella" knows exactly 0 steps of Sniffing
    When I save and reload the game
    Then "Rex" knows exactly 3 steps of Sniffing
    And the master test save "noses-base" was not changed

  @us5 @edge @master-save
  Scenario: Edge - a mod with a training skill is removed, and the dogs keep their Sniffing
    Given "Rex" has learned 3 steps of Sniffing
    And "Rex" is marked to learn Sniffing
    And what "Rex" holds for the training skill before Sniffing is noted
    When the game is reloaded as if a mod with a training skill had been removed
    Then "Rex" knows exactly 3 steps of Sniffing
    And "Rex" is still marked to learn Sniffing
    And "Rex" holds what was noted for the training skill before Sniffing
    And "Bella" knows exactly 0 steps of Sniffing
    When I save and reload the game
    Then "Rex" knows exactly 3 steps of Sniffing
    And "Rex" holds what was noted for the training skill before Sniffing
    And the master test save "noses-base" was not changed
