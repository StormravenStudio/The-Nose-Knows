Feature: The Nose Knows - look states
  One scenario per thing the feature puts on screen, each ending in a named screenshot, for the
  Lead Developer's look check. Run with -Filter @looks. The pictures are the point; the steps
  before them only reach the state. The mod has one picture of its own, the Sniffing icon, shown on
  the dog's button and not on the Training tab (change request C1). See us1-dog-warns.feature for the
  test map.

  The options pages are @window; their layout is compared with the approved mockup by eye.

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
    And I move the camera to (101, 101)
    And I set the camera size to 11

  @looks @master-save
  Scenario: Look - the alert letter waiting at the side of the screen
    Given "Ted" has the condition "LungRotExposure" at severity 0.1
    When the dogs sniff once and every roll succeeds
    And the game runs for 30 ticks
    Then the number of dog alert letters is 1
    And I take a screenshot "alert-letter-in-stack"

  @looks @master-save
  Scenario: Look - the alert letter opened
    Given "Ted" has the condition "LungRotExposure" at severity 0.1
    When the dogs sniff once and every roll succeeds
    And I open the newest letter titled "Dog alert: Ted"
    And the game runs for 5 ticks
    Then I take a screenshot "alert-letter-open"
    And I close all dialogs

  @looks @master-save
  Scenario: Look - the order, clickable
    Given "Ted" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    Then "Ada" can order the examination of "Ted"
    When I open the right-click menu of "Ada" on "Ted"
    Then I take a screenshot "order-clickable"

  @looks @master-save
  Scenario: Look - the order during the cooldown, with the time left
    Given "Ted" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    And "Ada" finishes examining "Ted" with a roll of 0.999
    And the game clock moves on 5 hours without running
    Then the examination order of "Bram" for "Ted" is greyed out with "can be examined again in"
    When I open the right-click menu of "Bram" on "Ted"
    Then I take a screenshot "order-cooldown"

  @looks @master-save
  Scenario: Look - the order with no path
    Given "Ted" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    And the pawn "Ada" stands at (97, 101)
    Then the examination order of "Ada" for "Ted" is greyed out with "no path"
    When I open the right-click menu of "Ada" on "Ted"
    Then I take a screenshot "order-no-path"

  @looks @master-save
  Scenario: Look - the order while another doctor is examining
    Given "Ted" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    And "Ada" is ordered to examine "Ted"
    And the game runs for 60 ticks
    Then the examination order of "Bram" for "Ted" is greyed out with "already being examined"
    When I open the right-click menu of "Bram" on "Ted"
    Then I take a screenshot "order-already-being-examined"

  @looks @master-save
  Scenario: Look - a doctor at work, progress bar and activity text
    Given "Ted" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    And "Ada" is ordered to examine "Ted"
    And the game runs until "Ada" starts examining "Ted", for at most 2000 ticks
    And the game runs for 1200 ticks
    And I select the pawn "Ada"
    Then the activity of "Ada" reads "examining Ted after a dog's alert"
    And I take a screenshot "doctor-examining"

  @looks @master-save
  Scenario: Look - the success letter opened, two conditions
    Given "Ted" has the condition "GutWorms"
    And "Ted" has the condition "LungRotExposure" at severity 0.1
    When the dogs sniff once and every roll succeeds
    And the dogs sniff once and every roll succeeds
    Then the number of dog alert letters is 2
    When "Ada" finishes examining "Ted" with a roll of 0.0
    And I open the newest letter titled "Identified: Ted"
    And the game runs for 5 ticks
    Then I take a screenshot "identified-letter-open"
    And I close all dialogs

  @looks @master-save
  Scenario: Look - the failure message
    Given "Ted" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    And "Ada" finishes examining "Ted" with a roll of 0.999
    And the game runs for 10 ticks
    Then there is a failure message for "Ted" by "Ada"
    And I take a screenshot "failure-message"

  @looks @master-save
  Scenario: Look - the health tab after a success
    Given "Ted" has the condition "LungRotExposure" at severity 0.1
    When the dogs sniff once and every roll succeeds
    And "Ada" finishes examining "Ted" with a roll of 0.0
    And I close all dialogs
    And I select the pawn "Ted"
    And I open the "Health" inspect tab
    And the game runs for 5 ticks
    Then the health tab of "Ted" shows "LungRotExposure"
    And I take a screenshot "health-tab-identified"

  @looks @master-save
  Scenario: Look - the Training tab of a dog, with Sniffing
    When I select the pawn "Rex"
    And I open the "Training" inspect tab
    And the game runs for 5 ticks
    Then "Rex" can be trained in Sniffing
    And I take a screenshot "training-tab-dog"

  @looks @master-save
  Scenario: Look - the Training tab of a dog partly trained in Sniffing, 3 of 7 levels
    Given "Rex" has learned 3 steps of Sniffing
    When I select the pawn "Rex"
    And I open the "Training" inspect tab
    And the game runs for 5 ticks
    Then "Rex" can be trained in Sniffing
    And I take a screenshot "training-tab-dog-level-3"

  @looks @master-save
  Scenario: Look - the Training tab of a dog that has learned Sniffing
    Given "Rex" has been taught Sniffing completely
    When I select the pawn "Rex"
    And I open the "Training" inspect tab
    And the game runs for 5 ticks
    Then "Rex" knows Sniffing completely
    And I take a screenshot "training-tab-dog-learned"

  @looks @master-save
  Scenario: Look - the Training tab of another animal, without Sniffing
    Given the pawn "Cow" stands at (101, 103)
    When I select the pawn "Cow"
    And I open the "Training" inspect tab
    And the game runs for 5 ticks
    Then "Cow" cannot be trained in Sniffing
    And I take a screenshot "training-tab-cow"

  @looks @master-save
  Scenario: Look - the dog's button, ready
    When I select the pawn "Rex"
    And the game runs for 5 ticks
    Then the Sniffing button of "Rex" looks ready
    And I take a screenshot "button-ready"

  @looks @master-save
  Scenario: Look - the dog's button on cooldown, greyed with the time left
    Given "Ted" has the condition "GutWorms"
    When without resting the dogs, a scan runs where every roll succeeds
    And the game clock moves on 5 hours without running
    Then the Sniffing button of "Rex" is greyed out with 11 hours left
    When I select the pawn "Rex"
    And the game runs for 5 ticks
    Then I take a screenshot "button-cooldown"

  @looks @master-save
  Scenario: Look - the hover text of a ready button
    When I select the pawn "Rex"
    And I hold the hover text of the Sniffing button of "Rex" open
    And the game runs for 5 ticks
    Then I take a screenshot "button-hover-ready"

  @looks @master-save
  Scenario: Look - the hover text of a button on cooldown
    Given "Ted" has the condition "GutWorms"
    When without resting the dogs, a scan runs where every roll succeeds
    And the game clock moves on 5 hours without running
    And I select the pawn "Rex"
    And I hold the hover text of the Sniffing button of "Rex" open
    And the game runs for 5 ticks
    Then I take a screenshot "button-hover-cooldown"

  @looks @master-save
  Scenario: Look - two dogs selected, one ready and one on cooldown
    Given "Ted" has the condition "GutWorms"
    When without resting the dogs, a scan runs where every roll succeeds
    Given the pawn "Bella" stands at (101, 102)
    When I select the pawns "Rex" and "Bella"
    And the game runs for 5 ticks
    Then the Sniffing buttons of "Rex" and "Bella" are not merged into one
    And I take a screenshot "button-two-dogs"

  # ---------------------------------------------------------------------------------------------
  # The operation (C2)
  # ---------------------------------------------------------------------------------------------

  @looks @master-save
  Scenario: Look - the examination in the list of operations to add
    Given "Ted" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    And I open the operations to add for "Ted"
    And the game runs for 5 ticks
    Then I take a screenshot "operation-add-list"

  @looks @master-save
  Scenario: Look - the list of operations to add, already on the list
    Given "Ted" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    And the examination is added on the Operations tab of "Ted"
    And I open the operations to add for "Ted"
    And the game runs for 5 ticks
    Then the operations to add for "Ted" show the examination greyed out with "already on the list"
    And I take a screenshot "operation-add-list-already"

  @looks @master-save
  Scenario: Look - the entry waiting for a doctor
    # Nobody may take it while the page draws: all who could, Ted himself too (Nora can't).
    Given "Ada" has doctor work switched off in the Work tab
    And "Bram" has doctor work switched off in the Work tab
    And "Ted" has doctor work switched off in the Work tab
    And "Ted" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    And the examination is added on the Operations tab of "Ted"
    And I open the Operations page of the health tab of "Ted"
    And the game runs for 5 ticks
    Then the examination entry of "Ted" reads "Waiting for a doctor"
    And I take a screenshot "operation-entry-waiting"

  @looks @master-save
  Scenario: Look - the entry on cooldown, with the time left
    Given "Ted" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    And "Ada" finishes examining "Ted" with a roll of 0.999
    And the examination is added on the Operations tab of "Ted"
    And the game clock moves on 5 hours without running
    And I open the Operations page of the health tab of "Ted"
    And the game runs for 5 ticks
    Then the examination entry of "Ted" shows 7 hours left
    And I take a screenshot "operation-entry-cooldown"

  @looks @master-save @slow @timeout:600
  Scenario: Look - the entry while the doctor is examining
    Given "Ada" is ready to work as a doctor
    And "Bram" has doctor work switched off in the Work tab
    And "Ted" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    And the examination is added on the Operations tab of "Ted"
    And the game runs until "Ada" starts examining "Ted", for at most 3000 ticks
    And I open the Operations page of the health tab of "Ted"
    And the game runs for 5 ticks
    Then the examination entry of "Ted" reads "Being examined"
    And I take a screenshot "operation-entry-being-examined"

  @looks @master-save
  Scenario: Look - the entry suspended
    Given "Ted" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    And the examination is added on the Operations tab of "Ted"
    And the examination entry of "Ted" is suspended
    And I open the Operations page of the health tab of "Ted"
    And the game runs for 5 ticks
    Then I take a screenshot "operation-entry-suspended"

  # ---------------------------------------------------------------------------------------------
  # The note on the health tab (C3)
  # ---------------------------------------------------------------------------------------------

  @looks @master-save
  Scenario: Look - the note on a colonist's health tab
    Given "Ted" has the condition "LungRotExposure" at severity 0.1
    When the dogs sniff once and every roll succeeds
    And I close all dialogs
    And I open the Overview page of the health tab of "Ted"
    And the game runs for 5 ticks
    Then "Ted" has exactly one dog alert note
    And I take a screenshot "health-tab-note"

  @looks @master-save
  Scenario: Look - the note's hover text
    Given "Ted" has the condition "LungRotExposure" at severity 0.1
    When the dogs sniff once and every roll succeeds
    And I open the Overview page of the health tab of "Ted"
    And I hold the hover text of the dog alert note of "Ted" open
    And the game runs for 5 ticks
    Then I take a screenshot "health-tab-note-hover"

  @looks @master-save
  Scenario: Look - the note on an animal's health tab
    Given the pawn "Cow" stands at (101, 103)
    And "Cow" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    And I open the Overview page of the health tab of "Cow"
    And the game runs for 5 ticks
    Then "Cow" has exactly one dog alert note
    And I take a screenshot "health-tab-note-animal"

  # ---------------------------------------------------------------------------------------------
  # A doctor examining themselves (C4)
  # ---------------------------------------------------------------------------------------------

  @looks @master-save
  Scenario: Look - the self-examination order
    Given "Ada" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    Then "Ada" can order the examination of "Ada"
    When I open the right-click menu of "Ada" on "Ada"
    Then I take a screenshot "self-order-clickable"

  @looks @master-save
  Scenario: Look - the self-examination order during the cooldown
    Given "Ada" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    And "Ada" finishes examining "Ada" with a roll of 0.999
    And I open the right-click menu of "Ada" on "Ada"
    Then I take a screenshot "self-order-cooldown"

  @looks @master-save
  Scenario: Look - a doctor examining themselves, progress bar and activity text
    Given "Ada" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    And "Ada" is ordered to examine "Ada"
    And the game runs until "Ada" starts examining "Ada", for at most 600 ticks
    And the game runs for 1200 ticks
    And I select the pawn "Ada"
    Then the activity of "Ada" reads "doing a self-examination after a dog's alert"
    And I take a screenshot "self-examining"

  @looks @master-save
  Scenario: Look - the success letter of a self-examination
    Given "Ada" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    And "Ada" finishes examining "Ada" with a roll of 0.0
    And I open the newest letter titled "Identified: Ada"
    And the game runs for 5 ticks
    Then I take a screenshot "self-identified-letter-open"
    And I close all dialogs

  @looks @master-save
  Scenario: Look - the failure message of a self-examination
    Given "Ada" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    And "Ada" finishes examining "Ada" with a roll of 0.999
    And the game runs for 10 ticks
    Then there is a failure message for "Ada" by "Ada"
    And I take a screenshot "self-failure-message"

  # ---------------------------------------------------------------------------------------------
  # The options
  # ---------------------------------------------------------------------------------------------

  @looks @window @master-save
  Scenario: Look - the Return to Default button on the Conditions page with a change made
    Given the condition "Malaria" is switched on for the dogs
    When I open the options of The Nose Knows on the "Conditions" page
    And the game runs for 5 ticks
    Then I take a screenshot "options-return-to-default-conditions"
    And I close all dialogs

  @looks @window @master-save
  Scenario: Look - the Return to Default button on the Dogs page with a change made
    Given the animal "Cat" is switched on for the dogs
    When I open the options of The Nose Knows on the "Dogs" page
    And the game runs for 5 ticks
    Then I take a screenshot "options-return-to-default-dogs"
    And I close all dialogs

  @looks @window @master-save
  Scenario: Look - the Conditions options page
    When I open the options of The Nose Knows on the "Conditions" page
    And the game runs for 5 ticks
    Then I take a screenshot "options-conditions"
    And I close all dialogs

  @looks @window @master-save
  Scenario: Look - the Conditions page while searching, ticked and unticked rows
    When I open the options of The Nose Knows on the "Conditions" page
    And I type "ut" into the options search
    And the game runs for 5 ticks
    Then the shown conditions include "GutWorms"
    And the shown conditions include "Cut"
    And I take a screenshot "options-conditions-search"
    And I close all dialogs

  @looks @window @master-save
  Scenario: Look - the Conditions page with nothing ticked
    Given the condition "GutWorms" is switched off for the dogs
    And the condition "LungRotExposure" is switched off for the dogs
    When I open the options of The Nose Knows on the "Conditions" page
    And the game runs for 5 ticks
    Then no conditions are shown
    And I take a screenshot "options-conditions-none-ticked"
    And I close all dialogs

  @looks @window @master-save
  Scenario: Look - the Dogs options page
    When I open the options of The Nose Knows on the "Dogs" page
    And the game runs for 5 ticks
    Then I take a screenshot "options-dogs"
    And I close all dialogs

  @looks @window @master-save
  Scenario: Look - the Examination options page
    When I open the options of The Nose Knows on the "Examination" page
    And the game runs for 5 ticks
    Then I take a screenshot "options-examination"
    And I close all dialogs

  @looks @window @master-save
  Scenario: Look - the Examination page with no time between examinations
    When I open the options of The Nose Knows on the "Examination" page
    And I set the cooldown in the options to 0 hours
    And the game runs for 5 ticks
    Then the examination cooldown setting is 0 hours
    And I take a screenshot "options-examination-none"
    And I close all dialogs
