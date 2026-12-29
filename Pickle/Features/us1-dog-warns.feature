Feature: The Nose Knows - a dog warns you
  Spec 001, User Story 1 and the edge cases about noticing. Phase 4. Nothing here saves, trains or
  examines.

  The master test save "noses-base" is built by the test code and is paused. The test map:
  - the area (70..140, 70..130) is bare, unroofed soil; no incidents, no wild animals on it;
  - the sickbay: a sealed, roofed, walled room with no door, inside cells (100..103, 100..103);
  - the next room: a second sealed, roofed room sharing the wall x = 104, inside (105..108, 100..103);
  - the prison: a sealed, roofed room with a prisoner bed, inside (90..93, 90..93);
  - the yard: the open ground around (120, 101);
  - colonists "Ada" (80, 80), "Bram" (80, 88), "Nora" (80, 96, cannot do doctor work), "Ted" (80, 112);
  - prisoner "Pim" (91, 91);
  - grown, untrained colony dogs "Rex" husky (120, 80), "Bella" labrador (126, 80), "Pepper"
    Yorkshire terrier (132, 80); "Pup", a husky puppy (138, 80);
  - one colony cow with no given name, at (108, 80), called "Cow" in the steps.
  Nobody has any health condition. Everyone starts far further apart than a dog can sniff.

  "The dogs sniff once and every roll succeeds" is the mod's one-scan entry with a roll of 0. The
  game stays paused, so nobody moves. Conditions of the base game stand in for listed ones:
  "GutWorms" shows on the health tab; "LungRotExposure" at severity 0.1 does not.

  Background:
    Given the master test save "noses-base" is up to date
    And the save "noses-base" is loaded
    And the loaded map matches the master test map definition
    And the mod's options are at their starting values
    And the condition "GutWorms" is switched on for the dogs
    And the condition "LungRotExposure" is switched on for the dogs

  # ---------------------------------------------------------------------------------------------
  # The alert
  # ---------------------------------------------------------------------------------------------

  @us1 @master-save
  Scenario: US1-1 - a dog alerts to a condition the player can't see yet
    Given the pawn "Ted" stands at (101, 101)
    And the pawn "Rex" stands at (102, 101)
    And "Ted" has the condition "LungRotExposure" at severity 0.1
    Then the health tab of "Ted" does not show "LungRotExposure"
    When the dogs sniff once and every roll succeeds
    Then the number of dog alert letters is 1
    And the dog alert letter for "Ted" names the dog "Rex"
    And no letter or message gives away the condition "LungRotExposure"
    And the health tab of "Ted" does not show "LungRotExposure"

  # The ordinary game loop, no forced roll: three untrained dogs shut in with Ted. Expected within
  # about 7,000 ticks; the limit is a full day.
  @us1 @master-save @slow @timeout:900
  Scenario: US1-1 - the dogs notice by themselves while the game runs
    Given the pawn "Ted" stands at (101, 101)
    And the pawn "Rex" stands at (102, 101)
    And the pawn "Bella" stands at (101, 102)
    And the pawn "Pepper" stands at (102, 102)
    And "Ted" has the condition "GutWorms"
    When the game runs until the number of dog alert letters is 1, for at most 60000 ticks
    Then no errors were logged

  # Every dog has its own roll, and the letter names the first dog whose roll succeeds.
  @us1 @master-save
  Scenario Outline: FR-006 - every dog has its own roll, and the letter names <dog> when only its roll succeeds
    Given the pawn "Ted" stands at (101, 101)
    And the pawn "Rex" stands at (102, 101)
    And the pawn "Bella" stands at (101, 102)
    And the pawn "Pepper" stands at (102, 102)
    And "Ted" has the condition "GutWorms"
    When the dogs sniff once and only the roll of "<dog>" succeeds
    Then the number of dog alert letters is 1
    And the dog alert letter for "Ted" names the dog "<dog>"

    Examples:
      | dog    |
      | Rex    |
      | Bella  |
      | Pepper |

  @us1 @master-save
  Scenario: US1-2 - a condition already on the health tab is alerted the same way
    Given the pawn "Ted" stands at (101, 101)
    And the pawn "Rex" stands at (102, 101)
    And "Ted" has the condition "GutWorms"
    Then the health tab of "Ted" shows "GutWorms"
    When the dogs sniff once and every roll succeeds
    Then the number of dog alert letters is 1
    And the dog alert letter for "Ted" names the dog "Rex"

  @us1 @master-save
  Scenario: US1-3 - no letter names the condition, its description or its mod
    Given the pawn "Ted" stands at (101, 101)
    And the pawn "Rex" stands at (102, 101)
    And "Ted" has the condition "GutWorms"
    And "Ted" has the condition "LungRotExposure" at severity 0.1
    When the dogs sniff once and every roll succeeds
    Then the number of dog alert letters is 2
    And no letter or message gives away the condition "GutWorms"
    And no letter or message gives away the condition "LungRotExposure"

  @us1 @master-save
  Scenario Outline: US1-4 - the alert does not pause the game (pause setting <setting>)
    Given the pawn "Ted" stands at (101, 101)
    And the pawn "Rex" stands at (102, 101)
    And "Ted" has the condition "GutWorms"
    And the game's pause on letters is set to "<setting>"
    And the game is running at normal speed
    When the dogs sniff once and every roll succeeds
    And the game runs for 30 ticks
    Then the number of dog alert letters is 1
    And the game is still running

    Examples:
      | setting     |
      | Never       |
      | MajorThreat |
      | AnyThreat   |

  # Clarifications: a player who pauses on every letter gets a pause for ours too.
  @us1 @edge @master-save
  Scenario: US1-4 - with the game set to pause on every letter, it pauses for ours too
    Given the pawn "Ted" stands at (101, 101)
    And the pawn "Rex" stands at (102, 101)
    And "Ted" has the condition "GutWorms"
    And the game's pause on letters is set to "AnyLetter"
    And the game is running at normal speed
    When the dogs sniff once and every roll succeeds
    Then the game is paused

  @us1 @master-save
  Scenario: US1-5 - following the letter takes the camera to the patient
    Given the pawn "Ted" stands at (101, 101)
    And the pawn "Rex" stands at (102, 101)
    And "Ted" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    And I move the camera to (80, 80)
    And I follow the dog alert letter for "Ted"
    Then the camera is on "Ted"

  # ---------------------------------------------------------------------------------------------
  # Who is a patient
  # ---------------------------------------------------------------------------------------------

  @us1 @master-save
  Scenario: US1-6 - a prisoner is alerted on
    Given the pawn "Rex" stands at (92, 91)
    And "Pim" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    Then the number of dog alert letters is 1
    And the dog alert letter for "Pim" names the dog "Rex"

  @us1 @master-save
  Scenario: US1-6 - a colony animal without a name is named as the game shows it
    Given the pawn "Cow" stands at (120, 101)
    And the pawn "Rex" stands at (122, 101)
    And "Cow" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    Then the number of dog alert letters is 1
    And the dog alert letter for "Cow" names the dog "Rex"

  @us1 @master-save @requires:Ideology
  Scenario: US1-6 - a slave is alerted on
    Given a slave "Sol" stands at (120, 101)
    And the pawn "Rex" stands at (122, 101)
    And "Sol" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    Then the number of dog alert letters is 1
    And the dog alert letter for "Sol" names the dog "Rex"

  @us1 @edge @master-save @requires:Biotech
  Scenario: US1-6 - a child of the colony is a patient
    Given a child colonist "Kit" stands at (120, 101)
    And the pawn "Rex" stands at (122, 101)
    And "Kit" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    Then the number of dog alert letters is 1
    And the dog alert letter for "Kit" names the dog "Rex"

  @us1 @edge @master-save @requires:Biotech
  Scenario: US1-6 - a baby of the colony is a patient
    Given a baby colonist "Bibi" lies at (120, 101)
    And the pawn "Rex" stands at (122, 101)
    And "Bibi" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    Then the number of dog alert letters is 1
    And the dog alert letter for "Bibi" names the dog "Rex"

  @us1 @edge @master-save
  Scenario: Edge - a quest lodger is a patient, and stops being one when leaving the colony
    Given a temporary colonist "Tam" joins on a quest at (120, 101)
    And the pawn "Rex" stands at (122, 101)
    And "Tam" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    Then the number of dog alert letters is 1
    When the temporary colonist "Tam" leaves
    And "Tam" has the condition "LungRotExposure" at severity 0.1
    And the dogs sniff once and every roll succeeds
    Then the number of dog alert letters is 1

  @us1 @master-save
  Scenario: US1-7 - a visitor is never alerted on, until the colony takes them prisoner
    Given a visitor "Vic" stands at (120, 101)
    And the pawn "Rex" stands at (122, 101)
    And "Vic" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    Then the number of dog alert letters is 0
    When "Vic" is taken prisoner by the colony
    And the dogs sniff once and every roll succeeds
    Then the number of dog alert letters is 1

  @us1 @master-save
  Scenario: US1-7 - a raider is never alerted on, until the colony takes them prisoner
    Given a raider "Ragna" stands at (120, 101)
    And the pawn "Rex" stands at (122, 101)
    And "Ragna" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    Then the number of dog alert letters is 0
    When "Ragna" is taken prisoner by the colony
    And the dogs sniff once and every roll succeeds
    Then the number of dog alert letters is 1

  @us1 @master-save
  Scenario: US1-7 - a wild animal is never alerted on, until it joins the colony
    Given a wild "Muffalo" called "Moss" stands at (120, 101)
    And the pawn "Rex" stands at (122, 101)
    And "Moss" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    Then the number of dog alert letters is 0
    When "Moss" joins the colony
    And the dogs sniff once and every roll succeeds
    Then the number of dog alert letters is 1

  @us1 @master-save
  Scenario: US1-8 - unlisted conditions cause no alert
    Given the pawn "Ted" stands at (101, 101)
    And the pawn "Rex" stands at (102, 101)
    And "Ted" has the condition "Flu"
    And "Ted" has the condition "Malaria"
    When the dogs sniff once and every roll succeeds
    Then the number of dog alert letters is 0
    When the condition "Flu" is switched on for the dogs
    And the dogs sniff once and every roll succeeds
    Then the number of dog alert letters is 1

  @us1 @master-save
  Scenario: US1-9 - with no dog close there is no alert
    Given the pawn "Ted" stands at (120, 101)
    And "Ted" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    Then the number of dog alert letters is 0
    When the pawn "Rex" stands at (122, 101)
    And the dogs sniff once and every roll succeeds
    Then the number of dog alert letters is 1

  # ---------------------------------------------------------------------------------------------
  # Which animals sniff
  # ---------------------------------------------------------------------------------------------

  @us1 @master-save
  Scenario: US1-10 - a puppy doesn't alert, and can once grown
    Given the pawn "Ted" stands at (120, 101)
    And the pawn "Pup" stands at (122, 101)
    And "Ted" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    Then the number of dog alert letters is 0
    When "Pup" grows up
    And the dogs sniff once and every roll succeeds
    Then the number of dog alert letters is 1
    And the dog alert letter for "Ted" names the dog "Pup"

  @us1 @master-save
  Scenario: US1-11 - a dog doesn't alert on itself, but another dog alerts on it
    Given the pawn "Bella" stands at (120, 101)
    And "Bella" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    Then the number of dog alert letters is 0
    When the pawn "Rex" stands at (122, 101)
    And the dogs sniff once and every roll succeeds
    Then the number of dog alert letters is 1
    And the dog alert letter for "Bella" names the dog "Rex"

  @us1 @master-save
  Scenario: US1-12 - a wild dog doesn't alert
    Given the pawn "Ted" stands at (120, 101)
    And a wild "Husky" called "Ash" stands at (122, 101)
    And "Ted" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    Then the number of dog alert letters is 0
    When "Ash" joins the colony
    And the dogs sniff once and every roll succeeds
    Then the number of dog alert letters is 1

  @us1 @master-save
  Scenario: US1-12 - someone else's dog doesn't alert
    Given the pawn "Ted" stands at (120, 101)
    And an outsider's "Husky" called "Ash" stands at (122, 101)
    And "Ted" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    Then the number of dog alert letters is 0
    When "Ash" joins the colony
    And the dogs sniff once and every roll succeeds
    Then the number of dog alert letters is 1

  # ---------------------------------------------------------------------------------------------
  # Close: 5 tiles, same room or both outdoors (FR-005, today's distance)
  # ---------------------------------------------------------------------------------------------

  @us1 @edge @master-save
  Scenario Outline: FR-005 - a dog at the edge of the distance (<x>, <z>) alerts <letters> times
    Given the pawn "Ted" stands at (120, 101)
    And the pawn "Rex" stands at (<x>, <z>)
    And "Ted" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    Then the number of dog alert letters is <letters>

    Examples:
      | x   | z   | letters |
      | 125 | 101 | 1       |
      | 123 | 105 | 1       |
      | 126 | 101 | 0       |
      | 124 | 105 | 0       |

  @us1 @edge @master-save
  Scenario: Edge - a wall between the dog and the patient stops the alert
    Given the pawn "Ted" stands at (103, 101)
    And the pawn "Rex" stands at (105, 101)
    And "Ted" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    Then the number of dog alert letters is 0
    When the pawn "Rex" stands at (101, 101)
    And the dogs sniff once and every roll succeeds
    Then the number of dog alert letters is 1

  @us1 @edge @master-save
  Scenario: Edge - one indoors and one outdoors is not close enough
    Given the pawn "Ted" stands at (100, 101)
    And the pawn "Rex" stands at (97, 101)
    And "Ted" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    Then the number of dog alert letters is 0
    When the pawn "Rex" stands at (102, 101)
    And the dogs sniff once and every roll succeeds
    Then the number of dog alert letters is 1

  # ---------------------------------------------------------------------------------------------
  # A dog that can't sniff just now
  # ---------------------------------------------------------------------------------------------

  @us1 @edge @master-save
  Scenario: Edge - a sleeping dog notices nothing until it wakes
    Given the pawn "Ted" stands at (101, 101)
    And the pawn "Rex" stands at (102, 101)
    And "Ted" has the condition "GutWorms"
    And "Rex" falls asleep
    When the dogs sniff once and every roll succeeds
    Then the number of dog alert letters is 0
    When "Rex" wakes up
    And the dogs sniff once and every roll succeeds
    Then the number of dog alert letters is 1

  @us1 @edge @master-save
  Scenario: Edge - a downed dog notices nothing until it is up
    Given the pawn "Ted" stands at (101, 101)
    And the pawn "Rex" stands at (102, 101)
    And "Ted" has the condition "GutWorms"
    And "Rex" is knocked down
    When the dogs sniff once and every roll succeeds
    Then the number of dog alert letters is 0
    When "Rex" gets back up
    And the dogs sniff once and every roll succeeds
    Then the number of dog alert letters is 1

  @us1 @edge @master-save
  Scenario: Edge - a dog being carried notices nothing until it is put down
    Given the pawn "Ted" stands at (101, 101)
    And the pawn "Ada" stands at (103, 101)
    And the pawn "Rex" stands at (102, 101)
    And "Ted" has the condition "GutWorms"
    And "Rex" is picked up by "Ada"
    When the dogs sniff once and every roll succeeds
    Then the number of dog alert letters is 0
    When "Rex" is put down
    And the dogs sniff once and every roll succeeds
    Then the number of dog alert letters is 1

  @us1 @edge @master-save
  Scenario: Edge - no sniffing in a travelling caravan
    Given the pawn "Ted" stands at (120, 101)
    And the pawn "Rex" stands at (122, 101)
    And "Ted" has the condition "GutWorms"
    When "Ted" and "Rex" leave the map as a caravan
    And the dogs sniff once and every roll succeeds
    Then the number of dog alert letters is 0
    When "Ted" and "Rex" come back from the caravan
    And the pawn "Ted" stands at (120, 101)
    And the pawn "Rex" stands at (122, 101)
    And the dogs sniff once and every roll succeeds
    Then the number of dog alert letters is 1

  # ---------------------------------------------------------------------------------------------
  # Never patients, or no longer
  # ---------------------------------------------------------------------------------------------

  # Bram is the control: the same dog, the same condition, the same scan.
  @us1 @edge @master-save
  Scenario: Edge - no alert on a corpse
    Given the pawn "Ted" stands at (120, 101)
    And the pawn "Bram" stands at (120, 103)
    And the pawn "Rex" stands at (122, 102)
    And "Ted" has the condition "GutWorms"
    And "Bram" has the condition "GutWorms"
    And "Ted" dies
    When the dogs sniff once and every roll succeeds
    Then the number of dog alert letters is 1
    And the dog alert letter for "Bram" names the dog "Rex"

  @us1 @edge @master-save @requires:Biotech
  Scenario: Edge - a colony mechanoid is never a patient
    Given a colony mechanoid "Bolt" stands at (120, 101)
    And the pawn "Bram" stands at (120, 103)
    And the pawn "Rex" stands at (122, 102)
    And "Bolt" has the condition "GutWorms"
    And "Bram" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    Then the number of dog alert letters is 1
    And the dog alert letter for "Bram" names the dog "Rex"

  @us1 @edge @master-save @requires:Anomaly
  Scenario: Edge - a colony ghoul is never a patient
    Given a colony ghoul "Grim" stands at (120, 101)
    And the pawn "Bram" stands at (120, 103)
    And the pawn "Rex" stands at (122, 102)
    And "Grim" has the condition "GutWorms"
    And "Bram" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    Then the number of dog alert letters is 1
    And the dog alert letter for "Bram" names the dog "Rex"

  @us1 @edge @master-save
  Scenario: Edge - a released prisoner gets no new alerts
    Given the pawn "Rex" stands at (92, 91)
    And "Pim" is released from the colony
    And "Pim" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    Then the number of dog alert letters is 0
    When "Pim" is taken prisoner by the colony
    And the dogs sniff once and every roll succeeds
    Then the number of dog alert letters is 1

  @us1 @edge @master-save
  Scenario: Edge - a sold animal gets no new alerts
    Given the pawn "Cow" stands at (120, 101)
    And the pawn "Rex" stands at (122, 101)
    And "Cow" is released from the colony
    And "Cow" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    Then the number of dog alert letters is 0
    When "Cow" joins the colony
    And the dogs sniff once and every roll succeeds
    Then the number of dog alert letters is 1
