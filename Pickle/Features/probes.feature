Feature: The Nose Knows - probes
  Spec 001, research.md, "Probes" (P1 to P6). These are not acceptance tests: each makes the game do
  the thing and writes what it saw to the log, lines starting "[PROBE Pn]". A scenario passes when it
  could observe the answer, whatever the answer is. Removed again after the answers are recorded.

  The probe-opt scenarios need the setup with the optional mods; the probe scenarios only ours.

  Background:
    Given the master test save "noses-base" is up to date
    And the save "noses-base" is loaded
    And the loaded map matches the master test map definition

  @probe @probe-p3 @master-save
  Scenario: P3 - is a special skill offered, and only to the animals that list it
    When probe P3 gives the husky the sniffing skill and asks who is offered it
    And probe P3 opens the Training tab of "Rex"
    Then I take a screenshot "probe-p3-husky-training-tab"
    When probe P3 opens the Training tab of "Cow"
    Then I take a screenshot "probe-p3-cow-training-tab"
    When probe P3 puts the husky's skills back

  @probe @probe-p4 @master-save
  Scenario: P4 - does adding our skill shift the saved training of others
    When probe P4 saves a trained dog without the sniffing skill and loads it with it

  @probe @probe-p5 @master-save
  Scenario: P5 - at which pause settings does our letter pause the game
    When probe P5 sends the dog alert letter at every pause setting

  @probe @probe-p6 @master-save
  Scenario: P6 - does ForceWait hold someone who is walking, and do they go on
    When probe P6 asks a walking colonist, prisoner and cow to wait

  @probe-opt @probe-p1 @master-save @requires:Sinet.AlienXenomorphs
  Scenario: P1 - can a shown embryo be cut out
    When probe P1 shows the xenomorph embryo and neomorph spores and asks for their removal

  @probe-opt @probe-p2 @master-save @requires:Legator.RealisticDiseasesExposure
  Scenario: P2 - does another mod's examination still work after SetVisible
    When probe P2 shows an illness Realistic Diseases and Exposure hides and then examines it
