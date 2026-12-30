# Test support: Dog Health Alerts

**Date**: 2026-12-29 | **Tasks**: [tasks.md](./tasks.md)

What the tests written before the code need from the developer: the master test save and the custom Pickle steps. The step texts are in `Pickle/Features/`; this page says what each must do. Only the QA Analyst changes the feature files and `Tests/Rules/cases.md`.

**CNP** = take it from ColonistNamePlates' `Pickle/Steps/`. Every step does its game access on the main thread.

## Running

| What | How |
|---|---|
| One build phase | `-Filter us1-dog-warns` (or its file), plus `loads-cleanly` |
| `@lists` scenarios of `us4-options` and `us6-other-dogs` | After phase 7: they use alerts, training and (US4-9) the examination |
| `@window` scenarios | Phase 9. They are `@wip` (skipped) until then; the QA Analyst takes the tag off |
| `optional-mods` | Only in the separate setup with the optional mods, with `loads-cleanly`. Skipped in the normal run. The other files expect an empty starting list and are not run there |

## Entry points the tests call

- **One scan of a map**, with the roll given per dog instead of drawn. A hit is `SniffRules.Notices(roll, level)` with the dog's present level. It also ends alerts whose condition is gone, as every scan does. It keeps to the dogs' cooldowns and the 2 hours between rolls, as in the game.
- **Rested dogs**: clears every dog's cooldown and all last rolls, as if nothing had happened yet. The "dogs sniff" steps call it before every scan; the "without resting the dogs" steps never do.
- **The tracker's own dice**: the roll the game's own scans use can be replaced while the game runs.
- **Finishing an examination**, with the roll given. Success is `roll < chance`.
- **Rules**: the cooldown repair on loading (R53 to R55) and the examination length in `ExamRules` (R38) must be callable without a running game.

## Master save `noses-base`

Paused, fixed seed, no incidents, no wild animals, bare unroofed soil over (70..140, 70..130). Nobody has a health condition. The rooms are walled, roofed and sealed, without a door.

Building it also strips all gear from world pawns, and destroys any item elsewhere that has more than one biocoding comp: some mods give a weapon two, and a save holding one logs "the same load ID twice".

| Place | Cells |
|---|---|
| Sickbay | inside (100..103, 100..103) |
| Next room, sharing the wall x = 104 | inside (105..108, 100..103) |
| Prison, with a prisoner bed | inside (90..93, 90..93) |
| Yard, open ground | around (120, 101) |

| Who | Where |
|---|---|
| Colonists Ada, Bram, Nora (can't do doctor work), Ted | (80, 80), (80, 88), (80, 96), (80, 112) |
| Prisoner Pim | (91, 91) |
| Grown, untrained colony dogs Rex (husky), Bella (labrador), Pepper (Yorkshire terrier) | (120, 80), (126, 80), (132, 80) |
| Pup, a husky puppy | (138, 80) |
| A colony cow without a given name, "Cow" in the steps | (108, 80) |

Slaves, children, ghouls and mechanoids are spawned by the scenarios that need them, as they need a DLC.

Stand-ins for listed conditions: `GutWorms` shows on the health tab; `LungRotExposure` is hidden below severity 0.15.

**Reach is 20 tiles.** At their starting places the dogs are within reach of each other and of the cow, which does no harm while nobody has a condition. The yard (120, 101) is 21 tiles from Rex's starting place, and Bella's and Pepper's are further; scenarios that expect no alert there rely on this, so the dogs' places and the yard must not move closer. A scenario that gives a pawn a condition outdoors has to check the distance to every dog.

## Custom steps

### Phase 1
- `the master test save {string} is up to date`, `the loaded map matches the master test map definition`, `the master test save {string} was not changed`, `the game runs for {int} ticks`, `the texture {string} exists`: CNP
- `The Nose Knows has a translated text containing {string}`: searches the mod's English Keyed texts
- `no warnings involving The Nose Knows were logged while the game started`

### Phase 4 (US1)

Setup and scanning
- `the mod's options are at their starting values`: resets them; the real settings file is backed up and put back
- `the condition {string} is switched {word} for the dogs`: on or off, through the settings
- `the pawn {string} stands at \({int}, {int}\)`: moves the pawn there and stops its job
- `{string} has the condition {string}`, `{string} has the condition {string} at severity {float}`: adds it, or sets the severity of the one already there
- `the health tab of {string} shows {string}`, `the health tab of {string} does not show {string}`: the condition is present, and visible or not
- `the dogs sniff once and every roll succeeds`: rests the dogs, then one scan in which every roll is 0
- `the dogs sniff once and only the roll of {string} succeeds`: rests the dogs, then 0 for that dog, 0.999 for every other

Letters and the game
- `the number of dog alert letters is {int}`: all `TNK_DogAlert` letters in the archive
- `the dog alert letter for {string} names the dog {string}`: exact title and text of the contract with `LabelShort`; its target is the patient
- `no letter or message gives away the condition {string}`: none holds its label, description or mod name, ignoring case
- `the game's pause on letters is set to {string}`: put back afterwards
- `the game is running at normal speed`, `the game is still running`, `the game is paused`
- `I follow the dog alert letter for {string}`: the letter's own jump
- `the camera is on {string}`
- `the game runs until the number of dog alert letters is {int}, for at most {int} ticks`: the tracker's own scans, nothing forced

Pawns
- `a slave {string} stands at \({int}, {int}\)` (always one able to do doctor work), `a visitor ...`, `a raider ...`, `a child colonist ...`, `a colony mechanoid ...`, `a colony ghoul ...`; `a baby colonist {string} lies at \({int}, {int}\)`
- `a temporary colonist {string} joins on a quest at \({int}, {int}\)`, `the temporary colonist {string} leaves`: stops being a colonist but stays on the map
- `a wild {string} called {string} stands at \({int}, {int}\)`, `an outsider's {string} called {string} stands at \({int}, {int}\)`: the first value is the PawnKindDef
- `{string} is taken prisoner by the colony`, `{string} joins the colony`, `{string} is released from the colony`: the last one stays on the map
- `{string} dies`, `{string} grows up` (last life stage), `{string} falls asleep`, `{string} wakes up`
- `{string} is knocked down`, `{string} gets back up`: downs the pawn and gets it up again, without adding a listed condition (anaesthetic). `{string} is downed` is Pickle's own check, not an action
- `{string} is picked up by {string}`, `{string} is put down`
- `{string} and {string} leave the map as a caravan`, `{string} and {string} come back from the caravan`

### Phase 5 (US2)
- `I save and reload the game`: CNP
- `{string} is cured of {string}`: removes every instance
- `{string} has the condition {string} on the {string}`: body part by its label
- `the dogs sniff {int} times and every roll succeeds`: rests the dogs before every one of the scans
- `{int} more dogs stand around {string}`: grown, untrained colony huskies within 3 tiles, in the same room

### Phase 6 (US5)
- `{string} can be trained in Sniffing`, `{string} cannot be trained in Sniffing`: offered and shown on the Training tab, or not
- `{string} has been taught Sniffing completely`, `{string} knows Sniffing completely`, `{string} has learned {int} steps of Sniffing`: see "The 7 levels"
- `the dogs sniff once with a roll only Sniffing level {int} or higher can win`, `the dogs sniff once and every roll is the worst there is`: see "The 7 levels"
- `the handler {string} is set to teach {string} Sniffing`: Sniffing wanted, tameness full, kibble at hand
- `the game runs until {string} has learned a step of Sniffing, for at most {int} ticks`
- `{string} has {string} at level {int} with {int} flames`: CNP
- `a colony animal of kind {string} called {string} stands at \({int}, {int}\)`

### Phase 7 (US3)

The order
- `{string} can order the examination of {string}`: the real right-click options hold the contract's exact line, enabled
- `{string} has no examination order for {string}`
- `the examination order of {string} for {string} is greyed out with {string}`: disabled, and the line holds the text
- `the examination order of {string} for {string} shows {int} hours left`: compared with the game's own period text for that many hours
- `{string} is ordered to examine {string}`: runs the option's action
- `the examination order of {string} for {string} does not mention {string}`: our line is there, without that text
- `{string} has been drafted`: drafts the pawn (`{string} is drafted` is Pickle's own check, not an action)
- `{string} has doctor work switched off in the Work tab`: priority 0, on a pawn who isn't barred from it

The work and its result
- `the game runs until {string} starts examining {string}, for at most {int} ticks`: checked every tick, stops at the first tick of the progress bar
- `the activity of {string} reads {string}`
- `{string} finishes examining {string} with a roll of {float}`
- `there is a success letter for {string} by {string} naming {string}`: exact title and sentence, holding the condition's label
- `the newest success letter for {string} names {string}`, `the newest success letter for {string} does not name {string}`: by Def label, no part or stage
- `there is a failure message for {string} by {string}`
- `there is an examination result for {string}`, `there is no examination result for {string}`

Cooldown and conditions
- `{string} has {int} hours of examination cooldown left`: rounded up to hours
- `{string} has no examination cooldown`
- `the examination cooldown is set to {int} hours`
- `the game clock moves on {int} hours without running`
- `the condition {string} on {string} is noted`, `the condition {string} on {string} is as noted`: severity, part, tending and immunity
- `{string} has a test condition that can never show, switched on for the dogs`: a Def made at runtime, labelled `TestNeverShown`, whose `Visible` stays false

### Lists, without the starter mods
- `the missing mod's starting condition {string} is switched off for the dogs`: the name must be one of the nine of the spec's table and have no Def loaded (both required, so a typo fails); switches it off through the settings, like the step for loaded conditions

### Phase 8 (US7)
- `the game is reloaded from a save stripped of The Nose Knows`: takes our component, mod id and data out of the save
- `the options list the missing condition {string} and the missing animal {string} switched on`
- `the options are written to disk and read back as at a game start`
- `the options still list {string} switched {word}`
- `the animal {string} is switched {word} for the dogs`
- `the game is reloaded with the saved alert condition {string} renamed to {string}`
- `the colony has {int} dogs and {int} patients with conditions of the base game`: and switches those conditions on
- `scans with every roll due and with none due each cost at most {int} percent of the colony's tick time`: see "Phase 8b"

With the optional mods
- `the conditions list holds exactly the starting conditions of the active starter mods`: the step holds the spec's table, not the mod's list
- `{string} can do another mod's examination {string} on {string}`, `{string} does another mod's examination {string} on {string}`: the second runs it to its end
- `{string} has an illness that the disease mod keeps hidden, switched on for the dogs`
- `there is a success letter for {string} by {string} naming the hidden illness`
- `the disease mod has found the hidden illness of {string} through its own examination`
- `{string} of {string} can be cut out without the probe`
- `the health tab of {string} does not show the hidden illness`: the illness picked above is still on the pawn, and not visible

### Phase 8b (noticing, as the customer changed it)

Changed. Each rests the dogs (entry point "Rested dogs") before **every** scan it runs, so that scenarios about who, where and what don't depend on cooldowns or the 2 hours:
- `the dogs sniff once and every roll succeeds`
- `the dogs sniff once and only the roll of {string} succeeds`
- `the dogs sniff once with a roll only Sniffing level {int} or higher can win` and `the dogs sniff once and every roll is the worst there is` ("The 7 levels")
- `the dogs sniff {int} times and every roll succeeds`

New, for the cooldown and the 2 hours. Neither rests the dogs:
- `without resting the dogs, a scan runs where every roll succeeds`: one scan of the map, every roll 0
- `without resting the dogs, a scan runs where every roll fails`: one scan of the map, every roll 0.999. The failed rolls count for the 2 hours, as in the game

New, for US1-13 (the ordinary game loop):
- `a door stands in the wall at \({int}, {int}\)`: replaces that wall of a test room with a wooden door of the colony, neither forbidden nor held open, and rebuilds the rooms. Requires that the room behind it is still a room of its own, roofed and not outdoors
- `{string} is told to stay put`: a wait job long enough for the scenario, for a colonist or a dog; the pawn stays where it is and awake
- `the game's own rolls succeed for {string} only`: replaces the tracker's own dice (0 for that dog, 0.999 for every other) until the scenario ends, then puts them back, also when it fails. It calls no scan and rests nobody
- `{string} goes on foot to \({int}, {int}\) and straight back to \({int}, {int}\), within {int} ticks`: a real walk, no teleporting. Runs the game tick by tick, orders the way back as soon as the pawn reaches the first cell, stops when it is at the second. Fails when it doesn't get there in time. Requires that the pawn was in the room of the first cell for at least `SniffRules.ScanIntervalTicks` ticks, so that the visit is long enough to count
- `{string} goes on foot to \({int}, {int}\), within {int} ticks`: the same, one way

Changed, SC-010. `scans with every roll due and with none due each cost at most {int} percent of the colony's tick time` replaces `one scan's time, shared over the ticks between scans, ...`. Every roll of every scan fails, so no dog is ever on cooldown and no patient alerted: each scan compares all carriers with all dogs. Two measurements of one scan's time, each shared over `ScanIntervalTicks` and each held to the limit against the tick time (measured as before, lists empty):
- every roll due (the upper bound): all last rolls are cleared before each scan, outside the timing. Require that the scans roll
- none due (the usual case): one untimed scan after clearing, then the timed scans at the same tick. Require that they roll nothing

Both figures are attached and logged.

### The 7 levels

A dog's level is the number of training steps of Sniffing it has, 0 to 7.

Changed:
- `{string} has learned {int} steps of Sniffing`: sets the dog to **exactly** that level, 0 to 7, upwards or downwards (a lost level, as when training decays). The skill counts as learned at 7 only. Requires that the table of steps reads the wanted number afterwards. It was limited to a part of the steps before
- `{string} has been taught Sniffing completely`, `{string} knows Sniffing completely`: level 7. Require or check that the steps read 7, not only the learned flag

Replaced: `the dogs sniff once with rolls only a trained dog can win` is gone.
- `the dogs sniff once with a roll only Sniffing level {int} or higher can win`: rests the dogs, then one scan in which every roll is halfway between `NoticeChance(level - 1)` and `NoticeChance(level)`. The level is 1 to 7; requires that the two chances differ

New:
- `the dogs sniff once and every roll is the worst there is`: rests the dogs, then one scan in which every roll is exactly 1

**Losing rolls.** At level 7 every roll is a hit, also 0.999 and 1. No scenario relies on a level 7 dog losing. The steps that give a losing roll (`... only the roll of {string} succeeds`, `... a scan runs where every roll fails`, `the game's own rolls succeed for {string} only`, the SC-010 step) require that no dog meant to lose is at level 7, so that a mistake shows as such.

`loads-cleanly` checks the 7 steps of `TNK_Sniffing` with Pickle's own step for a Def's field.

### Lists (after phase 7) and the window (phase 9)
- `the dogs react to no conditions`, `the conditions the dogs react to include {string}`, `the conditions the dogs react to do not include {string}`
- `the animals that count as dogs are exactly {string}`
- `the examination cooldown setting is {int} hours`
- `I open the options of The Nose Knows on the {string} page`
- `the options offer every condition in the game, each with its mod`
- `I type {string} into the options search`, `I pick the mod {string} in the options filter`
- `every shown condition has {string} in its name`, `every shown condition is from the mod {string}`, `every shown animal has {string} in its name`
- `the shown conditions include {string}`, `the shown conditions do not include {string}`, `no conditions are shown`, `the shown animals include {string}`, `the shown animals do not include {string}`
- `I switch {string} {word} in the options`
- `I set the cooldown in the options to {int} hours`: through the window's own limit
- `searching {int} condition rows takes at most {int} milliseconds per keystroke`: 50 ms is our limit, not the spec's

### Looks
- `I set the camera size to {int}`: CNP
- `I select the pawn {string}`
- `I open the newest letter titled {string}`
- `I open the right-click menu of {string} on {string}`: must not close because the mouse is far away

### Phase 12 (change requests C2 to C4), from the QA Analyst

Operations tab. "Added" runs the option the game itself offers; "removed", "suspended" and "resumed" do what the entry's buttons do.

- `the operations to add for {string} include the examination`
- `the operations to add for {string} do not include the examination`
- `the operations to add for {string} show the examination greyed out with {string}`
- `the examination is added on the Operations tab of {string}` (exactly one entry afterwards)
- `the Operations tab of {string} lists the examination` (exactly one)
- `the Operations tab of {string} does not list the examination`
- `the examination entry of {string} reads {string}` (the small status line)
- `the examination entry of {string} shows {int} hours left` ("Can be examined again in {the game's period text}")
- `the examination entry of {string} is {word}` (`removed`, `suspended`, `resumed`)
- `no message about a missing medical bed was shown`
- `the game's operation {string} is added for {string}`
- `the operation {string} of {string} is still listed and due`
- `the game counts {string} as waiting for surgery` (`HealthAIUtility.ShouldHaveSurgeryDoneNow`)
- `the game does not count {string} as waiting for surgery`

Doctors at work

- `{string} is ready to work as a doctor` (doctor work priority 1, other work off, schedule allows work, needs full, not drafted)
- `{string} has been undrafted` (sets the pawn's draft off and requires it; `{string} has been drafted` is listed above)
- `the examinations doctors carry out roll {float}` (needs a replaceable roll in the job driver, which uses `Rand.Value` directly now; restored after the scenario)
- `the game runs until {string} has {int} examination results, for at most {int} ticks` (success letters plus failure messages about the patient)
- `the game runs for {int} ticks and no doctor goes to examine {string}` (checked every tick)
- `the game runs for {int} ticks and {string} does not go to examine {string}`
- `{string} has self-tend switched off` (set it and require it)
- `{string} can't be given the self-examination order` (no enabled line; must not require that the pawn can take orders)
- `{string} goes into the mental state {string}`
- `{string} is only allowed in the area from \({int}, {int}\) to \({int}, {int}\)`
- `a medical bed stands at \({int}, {int}\)`
- `{string} is neither in bed nor on the way to one`
- `the examination from the list comes after tending, feeding, operating on and rescuing people, and before tending animals`
- `the examination from the list is not work for mechanoids`

Health note

- `{string} has exactly one dog alert note` (one `TNK_DogMedicalAlerted`, visible)
- `{string} has no dog alert note` (none visible; none at all on a living pawn)
- `the dog alert note of {string} reads as the contract says` (label, description; no part, severity or stage)
- `the dog alert note of {string} does not give away {string}` (label and tooltip)
- `the dog alert note is taken off {string} by hand`
- `the abilities, mood, pain and need of treatment of {string} are noted`
- `the abilities, mood, pain and need of treatment of {string} are as noted`
- `the options do not offer the condition {string}` (no row, though the Def exists)

Looks

- `I open the operations to add for {string}` (menu held open)
- `I open the Operations page of the health tab of {string}`
- `I open the Overview page of the health tab of {string}` (reset to Overview after each scenario)
- `I hold the hover text of the dog alert note of {string} open`

Existing code to change

- With doctor and patient the same, `Option`, `SuccessLetter`, `FailureMessage` and `Results` in `ExaminationSteps.cs`, and the line check in `LookSteps.OpenRightClickMenu`, use the self texts.
- `the options offer every condition in the game, each with its mod` leaves out `TNK_DogMedicalAlerted`.
- `the game is reloaded from a save stripped of The Nose Knows` also removes the note and the entry.
- The rule tests call `ExamRules.Chance(n)` with one argument: give the new parameter a default or update them.

More manual checks for the playtest

- Add the examination and leave the colony a day: a doctor comes by themselves, and the patient isn't sent to bed.
- Add it for a prisoner, then make them berserk (dev mode): no doctor walks up to them.
- Remove and suspend the entry with its buttons: both respond like any other operation.

## Depends on the probes

Answers in research.md, "Probes".

| Probe | Scenarios | What the answer means |
|---|---|---|
| P1 | `optional-mods`, `@p1`: cut out without the probe | Holds through that mod's `Reveal()`, except for neomorph spores at severity 0.01 (the severity a new one starts with), which stay hidden and can't be cut out, so `@p1` uses severity 0.5 |
| P2 | `optional-mods`, `@p2`: US7-8 | The illness is named but stays hidden until that mod's own examination |
| P6 | US3-3, US3-9 | The doctor need not follow; the job ends the patient's wait itself |

P3 to P5 change how it is built, not what the tests expect.

## Manual checks (for the playtest instructions)

1. Add the mod to a colony already played without it. No red errors; dogs warn and can be trained.
2. Change a few options and the cooldown, quit the game and start it again. Everything is as you left it.
3. In the options, find a disease you know by name and switch it on. It takes under 30 seconds, and typing doesn't stutter.
4. Take out a mod whose condition or animal you listed, load the save, then put the mod back. No errors, and the entry works again.
5. Play without any DLC. A husky's Training tab offers Sniffing, a cow's doesn't.
6. Before adding the mod, train other skills on a dog, one of them from another mod. They are unchanged afterwards.
7. Add a dog breed from another mod. It warns and can be trained.
8. With Realistic Diseases & Exposure, do its examination after ours and treat the patient. Treatment goes as before.
9. Keep a dog in the dining room (an allowed area) and let the colony live for a few days with one sick colonist, at normal and at the fastest speed. The warning comes while they pass or eat there.
