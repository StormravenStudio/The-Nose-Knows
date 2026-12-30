Feature: The Nose Knows - the examination as an operation
  Spec 001, User Story 9 (change request C2, FR-035 to FR-037) and its edge cases. The wording is in
  contracts/player-facing.md, "The operation". See us1-dog-warns.feature for the test map.

  "Added on the Operations tab" runs the line the game itself offers behind "Add bill". A "goes to
  examine" step looks after every tick at who has our examination job for the patient. "... doctors
  carry out roll R" replaces the dice of the examination job, so a doctor's own visit succeeds (0.0)
  or fails (0.999). "... finishes examining ..." ends an examination at once, as in us3.

  Background: Ted, Rex, Ada and Bram are shut in the sickbay. Ada is the only one doing doctor work.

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
    And the pawn "Bram" stands at (103, 102)
    And "Ada" has "Medicine" at level 20 with 0 flames
    And "Ada" is ready to work as a doctor
    And "Bram" has doctor work switched off in the Work tab
    # Ted too: left on, he counts as somebody who could, and may examine himself.
    And "Ted" has doctor work switched off in the Work tab

  # ---------------------------------------------------------------------------------------------
  # Adding it
  # ---------------------------------------------------------------------------------------------

  @us9 @master-save
  Scenario: US9-1 - after an alert it can be added, during the cooldown too
    Given "Ted" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    Then the operations to add for "Ted" include the examination
    When "Ada" finishes examining "Ted" with a roll of 0.999
    Then the operations to add for "Ted" include the examination
    When the examination is added on the Operations tab of "Ted"
    Then the Operations tab of "Ted" lists the examination
    And no message about a missing medical bed was shown
    And no errors were logged

  @us9 @master-save
  Scenario: US9-2 - without an unidentified alert it isn't there
    Given "Ted" has the condition "GutWorms"
    Then the operations to add for "Ted" do not include the examination
    When the dogs sniff once and every roll succeeds
    Then the operations to add for "Ted" include the examination
    And the operations to add for "Bram" do not include the examination
    When "Ada" finishes examining "Ted" with a roll of 0.0
    Then the operations to add for "Ted" do not include the examination

  @us9 @master-save
  Scenario: US9-9 - it can be on the list only once
    Given "Ted" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    And the examination is added on the Operations tab of "Ted"
    Then the operations to add for "Ted" show the examination greyed out with "already on the list"
    And the Operations tab of "Ted" lists the examination

  # ---------------------------------------------------------------------------------------------
  # The doctor comes
  # ---------------------------------------------------------------------------------------------

  @us9 @master-save @slow @timeout:600
  Scenario: US9-3 - with no cooldown a free doctor goes without an order
    Given "Ted" has the condition "GutWorms"
    And the examinations doctors carry out roll 0.0
    When the dogs sniff once and every roll succeeds
    And the examination is added on the Operations tab of "Ted"
    Then the examination entry of "Ted" reads "Waiting for a doctor"
    When the game runs until "Ada" starts examining "Ted", for at most 3000 ticks
    Then the examination entry of "Ted" reads "Being examined"
    And the activity of "Ada" reads "examining Ted after a dog's alert"
    When the game runs until "Ted" has 1 examination results, for at most 3000 ticks
    Then there is a success letter for "Ted" by "Ada" naming "GutWorms"
    And no errors were logged

  # 12 hours of cooldown: at most 11.6 have passed when the last "nobody goes" ends.
  @us9 @master-save @slow @timeout:600
  Scenario: US9-4 - nobody comes during the cooldown, one comes after it, and the entry shows the time
    Given "Ted" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    And "Ada" finishes examining "Ted" with a roll of 0.999
    And the examination is added on the Operations tab of "Ted"
    Then the examination entry of "Ted" shows 12 hours left
    When the game runs for 3000 ticks and no doctor goes to examine "Ted"
    And the game clock moves on 10 hours without running
    And the game runs for 1000 ticks and no doctor goes to examine "Ted"
    And the game clock moves on 1 hours without running
    And the game runs until "Ada" starts examining "Ted", for at most 3000 ticks
    Then no errors were logged

  @us9 @master-save @slow @timeout:900
  Scenario: US9-5 - after a failure the entry stays and a doctor tries again after the next cooldown
    Given "Ted" has the condition "GutWorms"
    And the examinations doctors carry out roll 0.999
    When the dogs sniff once and every roll succeeds
    And the examination is added on the Operations tab of "Ted"
    And the game runs until "Ted" has 1 examination results, for at most 6000 ticks
    Then there is a failure message for "Ted" by "Ada"
    And the Operations tab of "Ted" lists the examination
    And "Ted" has 12 hours of examination cooldown left
    When the game runs for 1000 ticks and no doctor goes to examine "Ted"
    Given the examinations doctors carry out roll 0.0
    When the game clock moves on 12 hours without running
    And the game runs until "Ted" has 2 examination results, for at most 6000 ticks
    Then there is a success letter for "Ted" by "Ada" naming "GutWorms"
    And the Operations tab of "Ted" does not list the examination

  # ---------------------------------------------------------------------------------------------
  # Leaving the list
  # ---------------------------------------------------------------------------------------------

  @us9 @master-save
  Scenario: US9-6 - identified by an order, the entry leaves the list
    Given "Ted" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    And the examination is added on the Operations tab of "Ted"
    And "Ada" finishes examining "Ted" with a roll of 0.0
    Then the Operations tab of "Ted" does not list the examination

  @us9 @master-save
  Scenario: US9-6 - the condition gone, the entry leaves the list
    Given "Ted" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    And the examination is added on the Operations tab of "Ted"
    And "Ted" is cured of "GutWorms"
    And the dogs sniff once and every roll succeeds
    Then the Operations tab of "Ted" does not list the examination

  @us9 @edge @master-save
  Scenario: US9-6 - with one of two conditions gone, the entry stays
    Given "Ted" has the condition "GutWorms"
    And "Ted" has the condition "LungRotExposure" at severity 0.1
    When the dogs sniff once and every roll succeeds
    And the dogs sniff once and every roll succeeds
    And the examination is added on the Operations tab of "Ted"
    And "Ted" is cured of "GutWorms"
    And the dogs sniff once and every roll succeeds
    Then the Operations tab of "Ted" lists the examination

  @us9 @edge @master-save
  Scenario: Edge - after everything was identified, a new alert needs the entry added again
    Given "Ted" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    And the examination is added on the Operations tab of "Ted"
    And "Ada" finishes examining "Ted" with a roll of 0.0
    And "Ted" has the condition "LungRotExposure" at severity 0.1
    And the dogs sniff once and every roll succeeds
    Then the number of dog alert letters is 2
    And the Operations tab of "Ted" does not list the examination
    And the operations to add for "Ted" include the examination

  @us9 @edge @master-save
  Scenario: FR-036 - the entry leaves the list when the patient stops being one
    Given the pawn "Rex" stands at (92, 91)
    And the pawn "Ada" stands at (90, 90)
    And "Pim" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    And the examination is added on the Operations tab of "Pim"
    And "Pim" is released from the colony
    And the dogs sniff once and every roll succeeds
    Then the Operations tab of "Pim" does not list the examination

  # ---------------------------------------------------------------------------------------------
  # Removing and suspending
  # ---------------------------------------------------------------------------------------------

  @us9 @master-save @slow @timeout:600
  Scenario Outline: US9-7 - <done> before a doctor comes, nobody comes
    Given "Ted" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    And the examination is added on the Operations tab of "Ted"
    And the examination entry of "Ted" is <done>
    And the game runs for 3000 ticks and no doctor goes to examine "Ted"
    Then there is no examination result for "Ted"

    Examples:
      | done      |
      | removed   |
      | suspended |

  @us9 @master-save @slow @timeout:600
  Scenario Outline: US9-7 - <done> while the doctor is on it, they stop without result or cooldown
    Given "Ted" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    And the examination is added on the Operations tab of "Ted"
    And the game runs until "Ada" starts examining "Ted", for at most 3000 ticks
    And the game runs for 1000 ticks
    And the examination entry of "Ted" is <done>
    And the game runs for 3000 ticks and no doctor goes to examine "Ted"
    Then there is no examination result for "Ted"
    And "Ted" has no examination cooldown
    And "Ada" can order the examination of "Ted"

    Examples:
      | done      |
      | removed   |
      | suspended |

  @us9 @master-save @slow @timeout:600
  Scenario: US9-7 - a suspended entry that is resumed is worked again
    Given "Ted" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    And the examination is added on the Operations tab of "Ted"
    And the examination entry of "Ted" is suspended
    And the game runs for 600 ticks and no doctor goes to examine "Ted"
    And the examination entry of "Ted" is resumed
    And the game runs until "Ada" starts examining "Ted", for at most 3000 ticks
    Then no errors were logged

  # "Because of the list" (FR-036): an examination the player ordered goes on.
  @us9 @edge @master-save @slow @timeout:600
  Scenario: FR-036 - removing the entry doesn't stop an examination the player ordered
    Given "Ted" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    And the examination is added on the Operations tab of "Ted"
    And "Ada" is ordered to examine "Ted"
    And the game runs until "Ada" starts examining "Ted", for at most 600 ticks
    And the examination entry of "Ted" is removed
    And the game runs until "Ted" has 1 examination results, for at most 3000 ticks
    Then there is an examination result for "Ted"

  # ---------------------------------------------------------------------------------------------
  # No bed, other doctors, other operations
  # ---------------------------------------------------------------------------------------------

  # LungRotExposure needs no tending, so nothing but the entry could send Ted to the bed.
  @us9 @master-save @slow @timeout:600
  Scenario: US9-8 - the patient isn't sent or carried to bed, during the cooldown or at the examination
    Given a medical bed stands at (101, 103)
    And "Ted" has the condition "LungRotExposure" at severity 0.1
    When the dogs sniff once and every roll succeeds
    And "Ada" finishes examining "Ted" with a roll of 0.999
    And the examination is added on the Operations tab of "Ted"
    And the game runs for 2000 ticks and no doctor goes to examine "Ted"
    Then "Ted" is neither in bed nor on the way to one
    And the game does not count "Ted" as waiting for surgery
    When the game clock moves on 12 hours without running
    And the game runs until "Ada" starts examining "Ted", for at most 3000 ticks
    Then "Ted" is neither in bed nor on the way to one

  @us9 @master-save @slow @timeout:600
  Scenario: US9-10 - a colony animal is examined from its list
    Given the pawn "Cow" stands at (101, 103)
    And the pawn "Rex" stands at (102, 103)
    And "Cow" has the condition "GutWorms"
    And the examinations doctors carry out roll 0.0
    When the dogs sniff once and every roll succeeds
    And the examination is added on the Operations tab of "Cow"
    And the game runs until "Cow" has 1 examination results, for at most 6000 ticks
    Then there is a success letter for "Cow" by "Ada" naming "GutWorms"

  @us9 @master-save @slow @timeout:600
  Scenario: US9-10 - a prisoner is examined from their list
    Given the pawn "Rex" stands at (92, 91)
    And the pawn "Ada" stands at (90, 90)
    And "Pim" has the condition "GutWorms"
    And the examinations doctors carry out roll 0.0
    When the dogs sniff once and every roll succeeds
    And the examination is added on the Operations tab of "Pim"
    And the game runs until "Pim" has 1 examination results, for at most 6000 ticks
    Then there is a success letter for "Pim" by "Ada" naming "GutWorms"

  @us9 @master-save @slow @timeout:600 @requires:Ideology
  Scenario: US9-10 / FR-035 - a slave is examined from their list, and a slave doctor does the work
    Given a slave "Sol" stands at (103, 103)
    And the pawn "Rex" stands at (102, 103)
    And "Sol" has the condition "GutWorms"
    And the examinations doctors carry out roll 0.0
    When the dogs sniff once and every roll succeeds
    And the examination is added on the Operations tab of "Sol"
    And the game runs until "Sol" has 1 examination results, for at most 6000 ticks
    Then there is a success letter for "Sol" by "Ada" naming "GutWorms"
    Given "Sol" is ready to work as a doctor
    And "Ada" has doctor work switched off in the Work tab
    And "Ted" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    And the examination is added on the Operations tab of "Ted"
    And the game runs until "Sol" starts examining "Ted", for at most 3000 ticks
    Then no errors were logged

  @us9 @edge @master-save @slow @timeout:600
  Scenario: FR-035 - a colonist who isn't assigned to doctor work doesn't come
    Given "Ada" has doctor work switched off in the Work tab
    And "Ted" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    And the examination is added on the Operations tab of "Ted"
    And the game runs for 3000 ticks and no doctor goes to examine "Ted"
    Then "Ada" can order the examination of "Ted"

  @us9 @edge @master-save
  Scenario: Clarifications - its place among the doctor's work
    Then the examination from the list comes after tending, feeding, operating on and rescuing people, and before tending animals
    And the examination from the list is not work for mechanoids

  @us9 @master-save @slow @timeout:600
  Scenario: US9-11 - the entry is still there and works after saving and loading
    Given "Ted" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    And "Ada" finishes examining "Ted" with a roll of 0.999
    And the examination is added on the Operations tab of "Ted"
    And I save and reload the game
    Then the Operations tab of "Ted" lists the examination
    And the examination entry of "Ted" shows 12 hours left
    When the game clock moves on 12 hours without running
    And the game runs until "Ada" starts examining "Ted", for at most 3000 ticks
    Then no errors were logged
    And the master test save "noses-base" was not changed

  @us9 @master-save @slow @timeout:600
  Scenario: US9-13 - an operation of the game on the same patient goes on as without ours
    Given "Ted" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    And the examination is added on the Operations tab of "Ted"
    Then the game does not count "Ted" as waiting for surgery
    When the game's operation "Anesthetize" is added for "Ted"
    Then the game counts "Ted" as waiting for surgery
    Given the examinations doctors carry out roll 0.0
    When the game runs until "Ted" has 1 examination results, for at most 6000 ticks
    Then the Operations tab of "Ted" does not list the examination
    And the operation "Anesthetize" of "Ted" is still listed and due

  # ---------------------------------------------------------------------------------------------
  # A doctor's own entry (US9-12, C4 with C2)
  # ---------------------------------------------------------------------------------------------

  # The others do doctor work, but are outside the sealed sickbay, so have no way there.
  @us9 @master-save @slow @timeout:600
  Scenario: US9-12 - with nobody else who could, a doctor examines themselves
    Given the pawn "Ted" stands at (80, 112)
    And the pawn "Bram" stands at (80, 88)
    And "Ted" is ready to work as a doctor
    And "Bram" is ready to work as a doctor
    And "Ada" has self-tend switched off
    And "Ada" has the condition "GutWorms"
    And the examinations doctors carry out roll 0.0
    When the dogs sniff once and every roll succeeds
    And the examination is added on the Operations tab of "Ada"
    And the game runs until "Ada" starts examining "Ada", for at most 3000 ticks
    Then the activity of "Ada" reads "doing a self-examination after a dog's alert"
    When the game runs until "Ada" has 1 examination results, for at most 3000 ticks
    Then there is a success letter for "Ada" by "Ada" naming "GutWorms"

  @us9 @master-save @slow @timeout:600
  Scenario: US9-12 - with another doctor who could, it is left to them
    Given "Bram" is ready to work as a doctor
    And "Ada" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    And the examination is added on the Operations tab of "Ada"
    And the game runs until "Bram" starts examining "Ada", for at most 3000 ticks
    Then no errors were logged

  # Bram may wake and come himself; only Ada must not start.
  @us9 @edge @master-save @slow @timeout:600
  Scenario: US9-12 - a sleeping doctor counts as able, so the better chance is waited for
    Given "Bram" is ready to work as a doctor
    And "Ada" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    And the examination is added on the Operations tab of "Ada"
    And "Bram" falls asleep
    Then the game runs for 300 ticks and "Ada" does not go to examine "Ada"

  @us9 @edge @master-save @slow @timeout:600
  Scenario: US9-12 - a doctor who is down doesn't count
    Given "Bram" is ready to work as a doctor
    And "Ada" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    And the examination is added on the Operations tab of "Ada"
    And "Bram" is knocked down
    And the game runs until "Ada" starts examining "Ada", for at most 3000 ticks
    Then no errors were logged

  @us9 @edge @master-save @slow @timeout:600
  Scenario: US9-12 - a doctor whose allowed area leaves the patient out doesn't count
    Given "Bram" is ready to work as a doctor
    And "Bram" is only allowed in the area from (90, 90) to (93, 93)
    And "Ada" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    And the examination is added on the Operations tab of "Ada"
    And the game runs until "Ada" starts examining "Ada", for at most 3000 ticks
    Then no errors were logged

  @us9 @edge @master-save @slow @timeout:600
  Scenario: US9-12 - a doctor in a mental state doesn't count
    Given "Bram" is ready to work as a doctor
    And "Ada" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    And the examination is added on the Operations tab of "Ada"
    And "Bram" goes into the mental state "Wander_Sad"
    And the game runs until "Ada" starts examining "Ada", for at most 3000 ticks
    Then no errors were logged

  @us9 @edge @master-save @slow @timeout:600
  Scenario: US9-12 - a doctor without hands doesn't count
    Given "Bram" is ready to work as a doctor
    And "Bram" has the condition "MissingBodyPart" on the "left hand"
    And "Bram" has the condition "MissingBodyPart" on the "right hand"
    And "Ada" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    And the examination is added on the Operations tab of "Ada"
    And the game runs until "Ada" starts examining "Ada", for at most 3000 ticks
    Then no errors were logged

  # ---------------------------------------------------------------------------------------------
  # Edge cases
  # ---------------------------------------------------------------------------------------------

  @us9 @edge @master-save @slow @timeout:600
  Scenario: Edge - an order while the entry is there, the second doctor doesn't come
    Given "Bram" has "Medicine" at level 0 with 0 flames
    And "Ted" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    And "Bram" is ordered to examine "Ted"
    And the examination is added on the Operations tab of "Ted"
    Then the game runs for 1000 ticks and "Ada" does not go to examine "Ted"

  @us9 @edge @master-save @slow @timeout:600
  Scenario: Edge - a doctor on the way stops when another finished first
    Given "Ted" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    And the examination is added on the Operations tab of "Ted"
    And the game runs until "Ada" starts examining "Ted", for at most 3000 ticks
    And "Bram" finishes examining "Ted" with a roll of 0.999
    And the game runs for 120 ticks
    Then there is a failure message for "Ted" by "Bram"
    And "Ted" has 12 hours of examination cooldown left
    And the game runs for 3000 ticks and no doctor goes to examine "Ted"

  @us9 @edge @master-save @slow @timeout:600
  Scenario: Edge - no doctor goes to a drafted patient, one comes once they are undrafted
    Given "Ted" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    And the examination is added on the Operations tab of "Ted"
    And "Ted" has been drafted
    And the game runs for 2000 ticks and no doctor goes to examine "Ted"
    Then the Operations tab of "Ted" lists the examination
    When "Ted" has been undrafted
    And the game runs until "Ada" starts examining "Ted", for at most 3000 ticks
    Then no errors were logged

  @us9 @edge @master-save @slow @timeout:600
  Scenario: Edge - drafting the patient mid-examination from the list stops it, no result or cooldown
    Given "Ted" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    And the examination is added on the Operations tab of "Ted"
    And the game runs until "Ada" starts examining "Ted", for at most 3000 ticks
    And the game runs for 1000 ticks
    And "Ted" has been drafted
    And the game runs for 3000 ticks and no doctor goes to examine "Ted"
    Then there is no examination result for "Ted"
    And "Ted" has no examination cooldown
    And the Operations tab of "Ted" lists the examination

  @us9 @edge @master-save @slow @timeout:600
  Scenario: Edge - the order still works on a drafted patient who has the entry
    Given "Ted" has the condition "GutWorms"
    And the examinations doctors carry out roll 0.0
    When the dogs sniff once and every roll succeeds
    And the examination is added on the Operations tab of "Ted"
    And "Ted" has been drafted
    Then "Ada" can order the examination of "Ted"
    When "Ada" is ordered to examine "Ted"
    And the game runs until "Ted" has 1 examination results, for at most 3000 ticks
    Then there is a success letter for "Ted" by "Ada" naming "GutWorms"
    And the Operations tab of "Ted" does not list the examination

  @us9 @edge @master-save @slow @timeout:600
  Scenario: Edge - no doctor goes to a patient outside their allowed area, the order still works
    Given "Ada" is only allowed in the area from (90, 90) to (93, 93)
    And "Ted" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    And the examination is added on the Operations tab of "Ted"
    And the game runs for 2000 ticks and no doctor goes to examine "Ted"
    Then "Ada" can order the examination of "Ted"
