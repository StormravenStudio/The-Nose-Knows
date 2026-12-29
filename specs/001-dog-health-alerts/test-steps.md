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

- **One scan of a map**, with the roll given per dog instead of drawn. A hit is `roll < chance`. It also ends alerts whose condition is gone, as every scan does. It keeps to the dogs' cooldowns and the 2 hours between rolls, as in the game.
- **Rested dogs**: clears every dog's cooldown and all last rolls, as if nothing had happened yet.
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
- `the dogs sniff once and every roll succeeds`: every roll is 0
- `the dogs sniff once and only the roll of {string} succeeds`: 0 for that dog, 0.999 for every other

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
- `the dogs sniff {int} times and every roll succeeds`
- `{int} more dogs stand around {string}`: grown, untrained colony huskies within reach

### Phase 6 (US5)
- `{string} can be trained in Sniffing`, `{string} cannot be trained in Sniffing`: offered and shown on the Training tab, or not
- `{string} has been taught Sniffing completely`, `{string} knows Sniffing completely`, `{string} has learned {int} steps of Sniffing`
- `the dogs sniff once with rolls only a trained dog can win`: a roll between the two chances of `SniffRules`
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
- `one scan's time, shared over the ticks between scans, is at most {int} percent of the colony's tick time`: tick time measured with the lists empty; every roll of the scans fails

With the optional mods
- `the conditions list holds exactly the starting conditions of the active starter mods`: the step holds the spec's table, not the mod's list
- `{string} can do another mod's examination {string} on {string}`, `{string} does another mod's examination {string} on {string}`: the second runs it to its end
- `{string} has an illness that the disease mod keeps hidden, switched on for the dogs`
- `there is a success letter for {string} by {string} naming the hidden illness`
- `the disease mod has found the hidden illness of {string} through its own examination`
- `{string} of {string} can be cut out without the probe`
- `the health tab of {string} does not show the hidden illness`: the illness picked above is still on the pawn, and not visible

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
