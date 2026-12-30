Feature: The Nose Knows - with the optional mods
  Spec 001, US7-1, 2, 3, 7 and 8, US4-1, FR-024, and the xenomorph embryo. These run in the
  separate setup that has the optional mods; in the normal run every scenario here is skipped
  (@requires). Run there with -Filter optional-mods, and loads-cleanly once with all, once with
  each starter mod alone and once with none. Mods are named by package id and Def name only.

  Starter mods: Sinet.AlienXenomorphs, Ushanka.NecroaArchovirus, zal.taofc,
  CCDevelopment.GloriaLasPlagas.0003 (needs Biotech). Examinations of other mods:
  Legator.RealisticDiseasesExposure and Sinet.AlienXenomorphs.

  Background:
    Given the master test save "noses-base" is up to date
    And the save "noses-base" is loaded
    And the loaded map matches the master test map definition
    And the mod's options are at their starting values
    And the pawn "Ted" stands at (101, 101)
    And the pawn "Rex" stands at (102, 101)
    And the pawn "Ada" stands at (100, 102)
    And "Ada" has "Medicine" at level 20 with 0 flames

  # ---------------------------------------------------------------------------------------------
  # The starting list (US4-1, FR-024, US7-3)
  # ---------------------------------------------------------------------------------------------

  @us7 @optional @master-save @requires:Sinet.AlienXenomorphs
  Scenario: US4-1 - starting list with Sinet.AlienXenomorphs
    Then the conditions list holds exactly the starting conditions of the active starter mods
    And no errors were logged while the game started
    And no warnings involving The Nose Knows were logged while the game started

  @us7 @optional @master-save @requires:Ushanka.NecroaArchovirus
  Scenario: US4-1 - starting list with Ushanka.NecroaArchovirus
    Then the conditions list holds exactly the starting conditions of the active starter mods
    And no errors were logged while the game started
    And no warnings involving The Nose Knows were logged while the game started

  @us7 @optional @master-save @requires:zal.taofc
  Scenario: US4-1 - starting list with zal.taofc
    Then the conditions list holds exactly the starting conditions of the active starter mods
    And no errors were logged while the game started
    And no warnings involving The Nose Knows were logged while the game started

  @us7 @optional @master-save @requires:CCDevelopment.GloriaLasPlagas.0003
  Scenario: US4-1 - starting list with CCDevelopment.GloriaLasPlagas.0003
    Then the conditions list holds exactly the starting conditions of the active starter mods
    And no errors were logged while the game started
    And no warnings involving The Nose Knows were logged while the game started

  @us4 @optional @master-save @requires:Sinet.AlienXenomorphs
  Scenario: US4-7 - a removed starting condition stays removed after a restart, with its mod active
    Given the condition "AvP_ParasiteFever" is switched off for the dogs
    When the options are written to disk and read back as at a game start
    Then the options still list "AvP_ParasiteFever" switched off
    And the conditions the dogs react to do not include "AvP_ParasiteFever"
    Given "Ted" has the condition "AvP_ParasiteFever"
    When the dogs sniff once and every roll succeeds
    Then the number of dog alert letters is 0

  @us4 @window @optional @master-save @requires:Sinet.AlienXenomorphs
  Scenario: Return to Default - a removed starting condition is back, an added one is gone
    Given the condition "AvP_ParasiteFever" is switched off for the dogs
    And the condition "GutWorms" is switched on for the dogs
    When I open the options of The Nose Knows on the "Conditions" page
    And I go back to the starting list in the options
    Then the conditions list holds exactly the starting conditions of the active starter mods
    And the shown conditions include "AvP_ParasiteFever"
    And the shown conditions do not include "GutWorms"
    When I close all dialogs
    Given "Ted" has the condition "AvP_ParasiteFever"
    When the dogs sniff once and every roll succeeds
    Then the number of dog alert letters is 1

  # ---------------------------------------------------------------------------------------------
  # Every starting condition is alerted on, and never named
  # ---------------------------------------------------------------------------------------------

  @us7 @optional @master-save @requires:Sinet.AlienXenomorphs
  Scenario Outline: US1-1 - a dog alerts to <condition>
    Given "Ted" has the condition "<condition>"
    When the dogs sniff once and every roll succeeds
    Then the number of dog alert letters is 1
    And no letter or message gives away the condition "<condition>"

    Examples:
      | condition                 |
      | AvP_XenomorphImpregnation |
      | AvP_NeomorphImpregnation  |
      | AvP_ParasiteFever         |

  @us7 @optional @master-save @requires:Ushanka.NecroaArchovirus
  Scenario: US1-1 - a dog alerts to USH_Necroa
    Given "Ted" has the condition "USH_Necroa"
    When the dogs sniff once and every roll succeeds
    Then the number of dog alert letters is 1
    And no letter or message gives away the condition "USH_Necroa"

  @us7 @optional @master-save @requires:zal.taofc
  Scenario Outline: US1-1 - a dog alerts to <condition>
    Given "Ted" has the condition "<condition>"
    When the dogs sniff once and every roll succeeds
    Then the number of dog alert letters is 1
    And no letter or message gives away the condition "<condition>"

    Examples:
      | condition              |
      | Necronoid_Infection    |
      | Necronoid_InfectionOne |

  @us7 @optional @master-save @requires:CCDevelopment.GloriaLasPlagas.0003
  Scenario Outline: US1-1 - a dog alerts to <condition>
    Given "Ted" has the condition "<condition>"
    When the dogs sniff once and every roll succeeds
    Then the number of dog alert letters is 1
    And no letter or message gives away the condition "<condition>"

    Examples:
      | condition                                     |
      | CCDevelopment_LasPlagas_Infection_Subordinate |
      | CCDevelopment_LasPlagas_Infection_Superior    |
      | CCDevelopment_LasPlagas_Infection_Dominant    |

  # ---------------------------------------------------------------------------------------------
  # Legator.RealisticDiseasesExposure
  # ---------------------------------------------------------------------------------------------

  @us7 @sc-007 @optional @master-save @requires:Legator.RealisticDiseasesExposure
  Scenario Outline: US7-1 - its examination can be done right after ours (roll <roll>)
    Given the condition "GutWorms" is switched on for the dogs
    And "Ted" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    And "Ada" finishes examining "Ted" with a roll of <roll>
    Then "Ada" can do another mod's examination "RDE_AssessPatient" on "Ted"
    When "Ada" does another mod's examination "RDE_AssessPatient" on "Ted"
    Then no errors were logged

    Examples:
      | roll  |
      | 0.0   |
      | 0.999 |

  @us7 @optional @master-save @requires:Legator.RealisticDiseasesExposure
  Scenario: US7-2 - ours is available right after its examination
    Given the condition "GutWorms" is switched on for the dogs
    And "Ted" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    And "Ada" does another mod's examination "RDE_AssessPatient" on "Ted"
    Then "Ted" has no examination cooldown
    And "Ada" can order the examination of "Ted"

  # Its reservation must never refuse ours, and ours never its (research R8).
  @us7 @optional @edge @master-save @requires:Legator.RealisticDiseasesExposure
  Scenario: FR-019 - its examination is not refused while ours is running
    Given the condition "GutWorms" is switched on for the dogs
    And the pawn "Bram" stands at (103, 102)
    And "Ted" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    And "Ada" is ordered to examine "Ted"
    And the game runs until "Ada" starts examining "Ted", for at most 2000 ticks
    Then "Bram" can do another mod's examination "RDE_AssessPatient" on "Ted"

  # Probe P2: SetVisible() does not show an illness that mod hides, so ours only names it (US3-13).
  # Its own examination still works afterwards.
  @us7 @optional @p2 @master-save @requires:Legator.RealisticDiseasesExposure
  Scenario: US7-8 - a hidden illness is named, and its own examination goes on as before
    Given "Ted" has an illness that the disease mod keeps hidden, switched on for the dogs
    When the dogs sniff once and every roll succeeds
    And "Ada" finishes examining "Ted" with a roll of 0.0
    Then there is a success letter for "Ted" by "Ada" naming the hidden illness
    And the health tab of "Ted" does not show the hidden illness
    And "Ada" can do another mod's examination "RDE_AssessPatient" on "Ted"
    When "Ada" does another mod's examination "RDE_AssessPatient" on "Ted"
    Then the disease mod has found the hidden illness of "Ted" through its own examination
    And no errors were logged

  # research.md, R12: both operations on one list, and its one is done while ours waits.
  @us9 @optional @master-save @requires:Legator.RealisticDiseasesExposure
  Scenario: US9-13 - its operation and ours on the same patient's list
    Given the condition "GutWorms" is switched on for the dogs
    And "Ted" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    And "Ada" finishes examining "Ted" with a roll of 0.999
    And the examination is added on the Operations tab of "Ted"
    Then "Ada" can do another mod's examination "RDE_HeadToToeAssessment" on "Ted"
    When "Ada" does another mod's examination "RDE_HeadToToeAssessment" on "Ted"
    Then the Operations tab of "Ted" lists the examination
    And no errors were logged

  # research.md, R13: if that mod hides the note, this fails; report it, don't patch that mod.
  @us10 @optional @master-save @requires:Legator.RealisticDiseasesExposure
  Scenario: US10-1 - the health tab note shows with the disease mod
    Given the condition "GutWorms" is switched on for the dogs
    And "Ted" has the condition "GutWorms"
    When the dogs sniff once and every roll succeeds
    Then "Ted" has exactly one dog alert note

  # ---------------------------------------------------------------------------------------------
  # Sinet.AlienXenomorphs
  # ---------------------------------------------------------------------------------------------

  # A failed examination of ours and a success on a condition that isn't hidden, so that the probe
  # still has something to do either way.
  @us7 @optional @master-save @requires:Sinet.AlienXenomorphs
  Scenario: US7-7 - its probe can be done right after our failed examination
    Given "Ted" has the condition "AvP_XenomorphImpregnation"
    When the dogs sniff once and every roll succeeds
    And "Ada" finishes examining "Ted" with a roll of 0.999
    Then the health tab of "Ted" does not show "AvP_XenomorphImpregnation"
    And "Ada" can do another mod's examination "AvP_XenoExamination" on "Ted"
    When "Ada" does another mod's examination "AvP_XenoExamination" on "Ted"
    Then no errors were logged

  @us7 @optional @master-save @requires:Sinet.AlienXenomorphs
  Scenario: US7-7 - its probe can be done right after our successful examination
    Given "Ted" has the condition "AvP_ParasiteFever"
    When the dogs sniff once and every roll succeeds
    And "Ada" finishes examining "Ted" with a roll of 0.0
    Then "Ada" can do another mod's examination "AvP_XenoExamination" on "Ted"

  # Probe P1: it can be done cleanly, through that mod's public Reveal(). Exception: neomorph
  # spores still "incubating" (severity 0.01) are never visible, not even after that mod's own
  # examination, so the severity here is set past that stage (0.5, as probed).
  @us7 @optional @p1 @master-save @requires:Sinet.AlienXenomorphs
  Scenario Outline: Clarifications - after our examination <condition> can be cut out without the probe
    Given "Ted" has the condition "<condition>" at severity 0.5
    When the dogs sniff once and every roll succeeds
    And "Ada" finishes examining "Ted" with a roll of 0.0
    Then there is a success letter for "Ted" by "Ada" naming "<condition>"
    And the health tab of "Ted" shows "<condition>"
    And "<condition>" of "Ted" can be cut out without the probe

    Examples:
      | condition                 |
      | AvP_XenomorphImpregnation |
      | AvP_NeomorphImpregnation  |
