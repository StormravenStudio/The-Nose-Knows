Feature: The Nose Knows - a doctor finds out what it is
  Spec 001, User Story 3, SC-007 (our half) and the edge cases about examinations. Phase 7.
  See us1-dog-warns.feature for the test map.

  "... finishes examining ... with a roll of R" is the mod's examination-finishing entry: the roll
  succeeds when it is below the doctor's chance. 0.0 always succeeds, 0.999 always fails, 0.5
  fails at Medical 0 and succeeds at Medical 20.

  The order's line is "Examine <patient> after the dog's alert" (contracts/player-facing.md).

  Background: Ted, Rex and both doctors are shut in the sickbay.

  Background:
    Given the master test save "noses-base" is up to date
    And the save "noses-base" is loaded
    And the loaded map matches the master test map definition
    And the mod's options are at their starting values
    And the condition "GutWorms" is switched on for the dogs
    And the condition "Plague" is switched on for the dogs
    And the condition "LungRotExposure" is switched on for the dogs
    And the pawn "Ted" stands at (101, 101)
    And the pawn "Rex" stands at (102, 101)
    And the pawn "Ada" stands at (100, 102)
    And the pawn "Bram" stands at (103, 102)
    And "Ada" has "Medicine" at level 20 with 0 flames
    And "Bram" has "Medicine" at level 0 with 0 flames

  # ---------------------------------------------------------------------------------------------
  # The order
  # ---------------------------------------------------------------------------------------------

  @us3 @master-save
  Scenario: US3-1 - after an alert, a doctor is offered our examination under its own name
    Given "Ted" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    Then "Ada" can order the examination of "Ted"
    And "Bram" can order the examination of "Ted"
    Given "Ada" has been drafted
    Then "Ada" can order the examination of "Ted"

  @us3 @master-save
  Scenario: US3-2 - no alert, no examination
    Given "Ted" has the condition "GutWorms"
    Then "Ada" has no examination order for "Ted"
    When the dogs sniff once and every roll succeeds
    Then "Ada" can order the examination of "Ted"
    And "Ada" has no examination order for "Bram"

  @us3 @edge @master-save
  Scenario: Edge - a doctor can't examine themselves
    Given "Ada" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    Then the number of dog alert letters is 1
    And "Ada" has no examination order for "Ada"
    And "Bram" can order the examination of "Ada"

  @us3 @edge @master-save
  Scenario: FR-012 - a colonist who can't do doctor work gets no line
    Given the pawn "Nora" stands at (100, 100)
    And "Ted" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    Then "Nora" has no examination order for "Ted"
    And "Ada" can order the examination of "Ted"

  @us3 @edge @master-save
  Scenario: FR-012 - a colonist with doctor work switched off can still order it
    Given "Bram" has doctor work switched off in the Work tab
    And "Ted" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    Then "Bram" can order the examination of "Ted"

  @us3 @edge @master-save @requires:Ideology
  Scenario: FR-012 - a slave who can do doctor work can order it
    Given a slave "Sol" stands at (103, 103)
    And "Ted" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    Then "Sol" can order the examination of "Ted"

  @us3 @edge @master-save
  Scenario: Order state - cooldown and no path at once show the cooldown line
    Given "Ted" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    And "Ada" finishes examining "Ted" with a roll of 0.999
    And the pawn "Ada" stands at (80, 80)
    Then the examination order of "Ada" for "Ted" is greyed out with "can be examined again in"
    And the examination order of "Ada" for "Ted" does not mention "no path"

  @us3 @edge @master-save
  Scenario: Order state - no way there
    Given "Ted" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    And the pawn "Ada" stands at (80, 80)
    Then the examination order of "Ada" for "Ted" is greyed out with "no path"

  @us3 @edge @master-save
  Scenario: Order state - another doctor is already examining
    Given "Ted" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    And "Ada" is ordered to examine "Ted"
    And the game runs for 60 ticks
    Then the examination order of "Bram" for "Ted" is greyed out with "already being examined"

  # ---------------------------------------------------------------------------------------------
  # The doctor at work (the ordinary game loop)
  # ---------------------------------------------------------------------------------------------

  # Today's length is 2,500 ticks (FR-013).
  @us3 @master-save @slow @timeout:600
  Scenario: US3-3 - the doctor walks over, takes an hour and only then there is a result
    Given the pawn "Ted" stands at (120, 101)
    And the pawn "Rex" stands at (122, 101)
    And "Ted" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    And the pawn "Ada" stands at (135, 101)
    And "Ada" is ordered to examine "Ted"
    Then there is no examination result for "Ted"
    When the game runs until "Ada" starts examining "Ted", for at most 3000 ticks
    Then the activity of "Ada" reads "examining Ted after a dog's alert"
    When the game runs for 2400 ticks
    Then there is no examination result for "Ted"
    And "Ted" has no examination cooldown
    When the game runs for 200 ticks
    Then there is an examination result for "Ted"
    And "Ted" has 12 hours of examination cooldown left
    And no errors were logged

  @us3 @master-save @slow @timeout:600
  Scenario: US3-9 - an interrupted examination has no result and no cooldown
    Given "Ted" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    And "Ada" is ordered to examine "Ted"
    And the game runs until "Ada" starts examining "Ted", for at most 2000 ticks
    And the game runs for 1500 ticks
    And "Ada" has been drafted
    And the game runs for 2000 ticks
    Then there is no examination result for "Ted"
    And "Ted" has no examination cooldown
    And "Bram" can order the examination of "Ted"

  @us3 @master-save @slow @timeout:900
  Scenario: US3-12 - doctors never start the examination on their own
    Given "Ted" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    And the game runs for 10000 ticks
    Then there is no examination result for "Ted"
    And "Ted" has no examination cooldown
    And "Ada" can order the examination of "Ted"

  # ---------------------------------------------------------------------------------------------
  # Results
  # ---------------------------------------------------------------------------------------------

  @us3 @master-save
  Scenario: US3-4 - success names the condition and shows it, also after saving and loading
    Given "Ted" has the condition "LungRotExposure" at severity 0.1
    When the dogs sniff once and every roll succeeds
    Then the health tab of "Ted" does not show "LungRotExposure"
    When "Ada" finishes examining "Ted" with a roll of 0.0
    Then there is a success letter for "Ted" by "Ada" naming "LungRotExposure"
    And the health tab of "Ted" shows "LungRotExposure"
    And "Ada" has no examination order for "Ted"
    When I save and reload the game
    Then the health tab of "Ted" shows "LungRotExposure"
    And "Ada" has no examination order for "Ted"

  @us3 @master-save
  Scenario: US3-5 - failure says so and gives nothing away
    Given "Ted" has the condition "LungRotExposure" at severity 0.1
    When the dogs sniff once and every roll succeeds
    And "Ada" finishes examining "Ted" with a roll of 0.999
    Then there is a failure message for "Ted" by "Ada"
    And no letter or message gives away the condition "LungRotExposure"
    And the health tab of "Ted" does not show "LungRotExposure"

  # The numbers are rule cases R30 to R37; this shows that the doctor's skill is what is used.
  @us3 @master-save
  Scenario: US3-6 - the more skilled doctor succeeds where the unskilled one fails
    Given "Ted" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    And "Bram" finishes examining "Ted" with a roll of 0.5
    Then there is a failure message for "Ted" by "Bram"
    Given the game clock moves on 12 hours without running
    When "Ada" finishes examining "Ted" with a roll of 0.5
    Then there is a success letter for "Ted" by "Ada" naming "GutWorms"

  @us3 @master-save
  Scenario: FR-015 - the success letter lists only what this examination identified
    Given "Ted" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    And "Ada" finishes examining "Ted" with a roll of 0.0
    Then the newest success letter for "Ted" names "GutWorms"
    Given the game clock moves on 12 hours without running
    And "Ted" has the condition "Plague"
    When the dogs sniff once and every roll succeeds
    And "Ada" finishes examining "Ted" with a roll of 0.0
    Then the newest success letter for "Ted" names "Plague"
    And the newest success letter for "Ted" does not name "GutWorms"

  @us3 @sc-007 @master-save
  Scenario: US3-7 - during the cooldown nobody can examine, and the time left shows
    Given "Ted" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    And "Ada" finishes examining "Ted" with a roll of 0.999
    Then the examination order of "Ada" for "Ted" is greyed out with "can be examined again in"
    And the examination order of "Bram" for "Ted" is greyed out with "can be examined again in"
    And the examination order of "Ada" for "Ted" shows 12 hours left
    Given the game clock moves on 5 hours without running
    Then the examination order of "Bram" for "Ted" shows 7 hours left

  @us3 @master-save
  Scenario: US3-8 - after the cooldown the examination is offered again
    Given "Ted" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    And "Ada" finishes examining "Ted" with a roll of 0.999
    And the game clock moves on 11 hours without running
    Then the examination order of "Ada" for "Ted" shows 1 hours left
    Given the game clock moves on 1 hours without running
    Then "Ada" can order the examination of "Ted"

  @us3 @master-save
  Scenario: US3-10 - a colony animal is examined like a colonist
    Given the pawn "Cow" stands at (101, 103)
    And "Cow" has the condition "LungRotExposure" at severity 0.1
    And the pawn "Rex" stands at (102, 103)
    When the dogs sniff once and every roll succeeds
    Then "Ada" can order the examination of "Cow"
    When "Ada" finishes examining "Cow" with a roll of 0.0
    Then there is a success letter for "Cow" by "Ada" naming "LungRotExposure"
    And the health tab of "Cow" shows "LungRotExposure"

  @us3 @master-save
  Scenario: US3-10 - a prisoner is examined like a colonist
    Given the pawn "Rex" stands at (92, 91)
    And the pawn "Ada" stands at (90, 90)
    And "Pim" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    Then "Ada" can order the examination of "Pim"
    When "Ada" finishes examining "Pim" with a roll of 0.0
    Then there is a success letter for "Pim" by "Ada" naming "GutWorms"

  @us3 @master-save @requires:Ideology
  Scenario: US3-10 - a slave is examined like a colonist
    Given a slave "Sol" stands at (103, 103)
    And the pawn "Rex" stands at (102, 103)
    And "Sol" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    Then "Ada" can order the examination of "Sol"
    When "Ada" finishes examining "Sol" with a roll of 0.0
    Then there is a success letter for "Sol" by "Ada" naming "GutWorms"

  @us3 @master-save
  Scenario Outline: US3-11 - the examination leaves the condition as it was (roll <roll>)
    Given "Ted" has the condition "LungRotExposure" at severity 0.1
    When the dogs sniff once and every roll succeeds
    And the condition "LungRotExposure" on "Ted" is noted
    And "Ada" finishes examining "Ted" with a roll of <roll>
    Then the condition "LungRotExposure" on "Ted" is as noted

    Examples:
      | roll  |
      | 0.0   |
      | 0.999 |

  @us3 @master-save
  Scenario: US3-13 - a condition that can't be shown is still named
    Given "Ted" has a test condition that can never show, switched on for the dogs
    When the dogs sniff once and every roll succeeds
    And "Ada" finishes examining "Ted" with a roll of 0.0
    Then there is a success letter for "Ted" by "Ada" naming "TestNeverShown"
    And the health tab of "Ted" does not show "TestNeverShown"
    And "Ada" has no examination order for "Ted"
    And no errors were logged

  # ---------------------------------------------------------------------------------------------
  # Edge cases
  # ---------------------------------------------------------------------------------------------

  @us3 @edge @master-save
  Scenario: Edge - several unidentified alerts are covered by one examination
    Given "Ted" has the condition "GutWorms"
    And "Ted" has the condition "LungRotExposure" at severity 0.1
    When the dogs sniff once and every roll succeeds
    And the dogs sniff once and every roll succeeds
    Then the number of dog alert letters is 2
    When "Ada" finishes examining "Ted" with a roll of 0.0
    Then there is a success letter for "Ted" by "Ada" naming "GutWorms"
    And there is a success letter for "Ted" by "Ada" naming "LungRotExposure"
    And the health tab of "Ted" shows "LungRotExposure"
    And "Ada" has no examination order for "Ted"

  @us3 @edge @master-save
  Scenario: Edge - a failed examination identifies none of several
    Given "Ted" has the condition "GutWorms"
    And "Ted" has the condition "LungRotExposure" at severity 0.1
    When the dogs sniff once and every roll succeeds
    And the dogs sniff once and every roll succeeds
    Then the number of dog alert letters is 2
    When "Ada" finishes examining "Ted" with a roll of 0.999
    Then there is a failure message for "Ted" by "Ada"
    And the health tab of "Ted" does not show "LungRotExposure"
    When the game clock moves on 12 hours without running
    And "Ada" finishes examining "Ted" with a roll of 0.0
    Then there is a success letter for "Ted" by "Ada" naming "GutWorms"
    And there is a success letter for "Ted" by "Ada" naming "LungRotExposure"

  @us3 @edge @master-save
  Scenario: Edge - the condition goes away before the examination
    Given "Ted" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    Then "Ada" can order the examination of "Ted"
    Given "Ted" is cured of "GutWorms"
    Then "Ada" has no examination order for "Ted"

  @us3 @edge @master-save @slow @timeout:600
  Scenario: Edge - the condition goes away during the examination
    Given "Ted" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    And "Ada" is ordered to examine "Ted"
    And the game runs until "Ada" starts examining "Ted", for at most 2000 ticks
    And "Ted" is cured of "GutWorms"
    And the game runs for 3000 ticks
    Then there is no examination result for "Ted"
    And "Ted" has no examination cooldown

  @us3 @edge @master-save
  Scenario: Edge - a new alert during the cooldown arrives, the examination waits
    Given "Ted" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    And "Ada" finishes examining "Ted" with a roll of 0.0
    And "Ted" has the condition "Plague"
    And the dogs sniff once and every roll succeeds
    Then the number of dog alert letters is 2
    And the examination order of "Ada" for "Ted" is greyed out with "can be examined again in"
    Given the game clock moves on 12 hours without running
    Then "Ada" can order the examination of "Ted"

  @us3 @edge @master-save
  Scenario: Edge - a condition that was visible all along is still examined and named
    Given "Ted" has the condition "GutWorms"
    Then the health tab of "Ted" shows "GutWorms"
    When the dogs sniff once and every roll succeeds
    And "Ada" finishes examining "Ted" with a roll of 0.0
    Then there is a success letter for "Ted" by "Ada" naming "GutWorms"

  @us3 @edge @master-save
  Scenario: Edge - a condition that shows by itself gives no new letter and can still be examined
    Given "Ted" has the condition "LungRotExposure" at severity 0.1
    When the dogs sniff once and every roll succeeds
    And "Ted" has the condition "LungRotExposure" at severity 0.2
    Then the health tab of "Ted" shows "LungRotExposure"
    When the dogs sniff once and every roll succeeds
    Then the number of dog alert letters is 1
    And "Ada" can order the examination of "Ted"

  @us3 @edge @master-save
  Scenario: Edge - a condition taken off the list after the alert can still be examined
    Given "Ted" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    And the condition "GutWorms" is switched off for the dogs
    And the dogs sniff once and every roll succeeds
    Then "Ada" can order the examination of "Ted"
    When "Ada" finishes examining "Ted" with a roll of 0.0
    Then there is a success letter for "Ted" by "Ada" naming "GutWorms"

  @us3 @edge @master-save
  Scenario: Edge - a released prisoner is no longer offered an examination
    Given the pawn "Rex" stands at (92, 91)
    And the pawn "Ada" stands at (90, 90)
    And "Pim" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    Then "Ada" can order the examination of "Pim"
    Given "Pim" is released from the colony
    Then "Ada" has no examination order for "Pim"

  @us3 @edge @master-save
  Scenario: Edge - a sold animal is no longer offered an examination
    Given the pawn "Cow" stands at (101, 103)
    And the pawn "Rex" stands at (102, 103)
    And "Cow" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    Then "Ada" can order the examination of "Cow"
    Given "Cow" is released from the colony
    Then "Ada" has no examination order for "Cow"

  @us3 @edge @master-save
  Scenario: Edge - a quest lodger who has left is no longer offered an examination
    Given a temporary colonist "Tam" joins on a quest at (103, 103)
    And the pawn "Rex" stands at (102, 103)
    And "Tam" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    Then "Ada" can order the examination of "Tam"
    Given the temporary colonist "Tam" leaves
    Then "Ada" has no examination order for "Tam"

  @us3 @edge @master-save
  Scenario: Edge - no examination of a corpse
    Given "Ted" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    And "Ted" dies
    Then "Ada" has no examination order for "Ted"

  @us3 @edge @master-save
  Scenario: Edge - a condition that turns into another ends the unidentified alert on the old one
    Given "Ted" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    And "Ted" is cured of "GutWorms"
    And "Ted" has the condition "Flu"
    Then "Ada" has no examination order for "Ted"

  @us3 @edge @master-save
  Scenario: Edge - a changed cooldown counts from the last examination
    Given "Ted" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    And "Ada" finishes examining "Ted" with a roll of 0.999
    And the game clock moves on 6 hours without running
    And the examination cooldown is set to 24 hours
    Then the examination order of "Ada" for "Ted" shows 18 hours left
    Given the examination cooldown is set to 4 hours
    Then "Ada" can order the examination of "Ted"

  @us3 @edge @master-save
  Scenario: FR-022 - with no cooldown the patient can be examined again at once
    Given the examination cooldown is set to 0 hours
    And "Ted" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    And "Ada" finishes examining "Ted" with a roll of 0.999
    Then "Ada" can order the examination of "Ted"

  @us3 @edge @master-save
  Scenario: Edge - saving during a cooldown keeps the time left
    Given "Ted" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    And "Ada" finishes examining "Ted" with a roll of 0.999
    And the game clock moves on 5 hours without running
    And I save and reload the game
    Then "Ted" has 7 hours of examination cooldown left
    And the examination order of "Ada" for "Ted" shows 7 hours left
    And the master test save "noses-base" was not changed
