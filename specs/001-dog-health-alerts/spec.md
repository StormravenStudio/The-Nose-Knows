# Feature Specification: Dog Health Alerts

**Feature Branch**: `001-dog-health-alerts`

**Created**: 2026-12-29

**Status**: Draft

**Input**: User description: "The Nose Knows, the whole v1 mod. Source of truth: docs/PRD.md (Status: Approved by the customer on 2026-12-28). The colony's grown dogs notice listed health conditions on colonists, slaves, prisoners and colony animals close to them. A letter names the dog and the patient, never the condition. Sniffing is a skill on the Training tab that makes dogs faster but isn't required. After an alert, the player can order a doctor to examine the patient; the chance to identify the condition rises with Medical skill, with a cooldown per patient (half a day by default). The options hold the list of conditions (search, filter by mod), the list of animals that count as dogs, and the cooldown. The list starts with the harmful conditions of four optional mods. Our examination never gets in the way of another mod's."

## Clarifications

### Session 2026-12-29

Settled by the dev side, as the PRD's open questions leave these to us. The customer sees them in the scenario review, and the numbers are tuned in the playtest.

- Q: How close does a dog have to be, and how long does it take? → A: Within 5 tiles, in the same room or both outdoors. An untrained dog needs 8 in-game hours close to the patient on average, a trained one 2 (first set at 24 and 6; changed the same day, see "Reading the starter mods"). The time doesn't have to be in one stretch, and every dog has its own chance, so more dogs notice sooner.
- Q: How long does an examination take, and how likely is it to work? → A: One in-game hour, with no medicine and no bed needed. The chance is 20% at Medical 0 and rises evenly to 95% at Medical 20. Nothing but the doctor's Medical skill changes it.
- Q: What does one examination cover when a patient has several unidentified alerts? → A: All of them, with one roll.
- Q: Who counts as a patient in the unusual cases? → A: Children and babies of the colony do, and so do quest lodgers and other temporary colonists while the player controls them. Mechanoids and ghouls don't.
- Q: What if a condition turns into a different one, as some infections do when they progress? → A: The new one is a condition of its own. If it is on the list, dogs can alert to it with its own letter.

### Session 2026-12-29: Reading the starter mods

Also ours, for the customer to check in the scenario review. Read from the four mods and Realistic Diseases & Exposure as downloaded that day. All five load together on RimWorld 1.7 without errors at startup, although two of them (Necroa Archovirus and Gloria A Las Plagas) only list 1.6.

- Q: Which conditions are on the starting list? → A: The nine infections and parasites a colonist or animal can catch and that can still be acted on:

  | Mod | Condition | Hidden by the mod? |
  |---|---|---|
  | Aliens: Xenomorph | xenomorph embryo | Yes, until that mod's own examination finds it |
  | Aliens: Xenomorph | neomorph spores | Yes, in the same way |
  | Aliens: Xenomorph | parasitic fever | No |
  | Necroa Archovirus | necroa | No |
  | The Army Of Fetid Corpses (Continued) | airborne necronoid infection | Only at first |
  | The Army Of Fetid Corpses (Continued) | necronoid infection | Until the game discovers it |
  | Gloria A Las Plagas | las Plagas | No |
  | Gloria A Las Plagas | las Plagas (Superior) | No |
  | Gloria A Las Plagas | las Plagas (Dominant) | No |

- Q: What was left off, and why? → A: Things a dog's warning adds nothing to: a facehugger (it is on the face, and the victim is unconscious), venoms, burns and other effects of a fight, necronoid incubation (it kills within moments), hosts Las Plagas has already taken over, the brain parasite implant (someone puts it in on purpose), and buffs, drugs and traits of the mods' own creatures. The player can add any of them in the options.
- Q: Is the first pace fast enough? → A: No. A xenomorph embryo and neomorph spores grow from nothing to deadly in about 32 hours. At 24 hours close by on average, an untrained dog would usually be too late for the conditions the customer most wants to find. So it is now 8 hours untrained and 2 trained: a patient who spends 8 of those hours near one untrained dog gets a warning about 6 times out of 10, and with a trained dog nearly always.
- Q: Two of these mods have examinations of their own. How does ours fit with them? → A: Aliens: Xenomorph has a painful probe that finds embryos, and only a found embryo can be cut out. Realistic Diseases & Exposure hides illnesses until its own examination and won't have them treated before that. Ours names the condition and shows it on the health tab where that mod lets us. It never marks anything as examined or diagnosed in another mod by itself, and never removes the need for, or the possibility of, that mod's examination. For the embryo we would like ours to count as finding it, so it can be cut out without the probe: the customer decides in the scenario review. If it can't be done cleanly, the probe stays necessary.

### Session 2026-12-29: Building starts before the scenario review is answered

The owner decided to start building with this spec as it stands. The customer has the scenario list and hasn't answered yet, so nothing below is the customer's approval. If they want something different, it is taken in when they answer.

- Q: Which scenarios and choices do we build? → A: User stories 1 to 7, the edge cases and all our own choices in this spec, unchanged.
- Q: Does our examination count as finding a xenomorph embryo or neomorph spores, so they can be cut out without that mod's probe? → A: Yes, if it can be done cleanly; otherwise the probe stays necessary. "Cleanly" is defined in research.md, R7. This is the one exception to "never marks anything as examined in another mod".
- Q: What about the options window? → A: Its look waits for the customer's verdict on the mockup, so the window is built last. The options themselves (lists, cooldown, saving) are built earlier.
- Q: What has to stay easy to change? → A: The distance, the times, the examination's odds and length, and the starting lists. Each is kept in one place in the code.
- Q: What if the player has set the game itself to pause on every letter? → A: Then the game pauses for ours too, as that is the player's own choice. With any other setting our letters never pause (our reading of FR-008).

### Session 2026-12-29: The options window mockup

- Q: Is the mockup's layout and wording of the options window right? → A: Yes. The customer approved mockup round 1 as it is ("Clear and understandable"), with no changes: a conditions list with search by name and by mod, showing only what is ticked at first (the player switches that off to see everything); a red cross on what dogs ignore and one click to turn it on; a list of dogs; and the time between examinations. The window is built to that layout.
- Q: What happens to "Only show ticked" when the player searches? → A: Starting a search or picking a mod switches it off, so unticked rows can be found (as in the mockup's searching picture); the player can switch it back on. "Back to the starting list" drops the player's own additions and removals on that page, at once.

### Session 2026-12-29: Settled while writing the tests

Ours, small points the scenarios left open.

- Q: Who can be told to examine? → A: Everyone the player controls who isn't barred from doctor work, slaves included, whatever their work priorities.
- Q: When is the time left shown? → A: Wherever the order would otherwise be offered. With nothing left to identify there is no order, so no time either. It is written the way the game writes periods. If several reasons grey the order out, one is shown, in this order: cooldown, no path, already being examined.
- Q: Which dog does the letter name when several are close? → A: The first one that notices. Animals are named as the game shows them in short, in the title too.
- Q: Which conditions does the success letter list? → A: Those this examination identified, by name, without body part or stage. Ones identified earlier aren't repeated.

### Session 2026-12-29: The customer's scenario review

The customer approved the scenario list, the embryo question included, and changed how dogs notice. This replaces the first answer under "Session 2026-12-29" and "Is the first pace fast enough?". The first three answers and the table are the customer's or approved by them; the rest she left to us. The numbers can still change in the playtest.

- Q: How does a dog notice something? → A: A patient coming near a dog gives that dog a chance to discover something, even if they only walk past. No time spent together is needed.
- Q: How near? → A: Within 20 tiles, in the same room or both outdoors.
- Q: What limits it, and what does training do? → A: When a dog discovers something, that dog has a cooldown, during which it discovers nothing else. The cooldown is the dog's own, not one per patient, and other dogs aren't affected. Training makes the cooldown shorter and the chance higher.
- Q: How many training levels, how big is the chance, and how long the cooldown? → A: Sniffing has 7 levels, and every level counts, so a partly trained dog is already better than an untrained one. In in-game hours:

  | Sniffing level | Chance | Cooldown after a find |
  |---|---|---|
  | 0 (untrained) | 30% | 16 hours |
  | 1 | 40% | 14 hours |
  | 2 | 50% | 12 hours |
  | 3 | 60% | 10 hours |
  | 4 | 70% | 8 hours |
  | 5 | 80% | 6 hours |
  | 6 | 90% | 4 hours |
  | 7 (fully trained) | 100% | 2 hours |

- Q: What if the dog finds nothing, or the patient stays? → A: The same dog gets another chance with the same patient after 2 hours, whether the patient stayed, left and came back, or walks past again. A failed chance starts no cooldown and doesn't affect the dog's chances with other patients. Near a patient all the time, an untrained dog needs under 5 hours on average, and a fully trained one notices at once.
- Q: Does that work for a dog posted in the kitchen? → A: Yes. A fully trained dog without a cooldown notices a sick colonist the first time they come in to eat. An untrained one catches about two in three within three visits, about a day. With several sick colonists at once, the cooldown spreads one dog's finds out; more dogs, or a trained one, find them sooner.
- Q: What does a dog discover on a patient with several listed conditions? → A: One of them. The next one takes another dog, or the same dog after its cooldown.
- Q: Does it stay light with many dogs and patients? → A: Only patients with a listed condition nobody has reported are compared with dogs, dogs on cooldown are skipped, and each dog and patient roll at most once in 2 hours. SC-010 measures it.

### Session 2026-12-29: Change request C1, the dog's button (playtest)

- Q: Where does the Sniffing picture go? → A: Off the Training tab (the Sniffing row itself stays) and onto the button bar of the selected dog, as a cooldown indicator.
- Q: What does it show? → A: Normal when the dog is ready. On cooldown it is greyed out and shows the time left. Pointing at it shows the dog's chance and cooldown at its present Sniffing level.
- Q: What does clicking it do? → A: Nothing. It only informs; dogs still sniff by themselves.
- Q: Which dogs have it? → A: Untrained ones too. Ours: only the colony's grown dogs that are on the Dogs list and on the map, as puppies don't sniff; an asleep or downed dog keeps it. With several dogs selected, each has its own.
- Q: Does "ready" cover the 2 hours between tries? → A: No. It means the dog is not on cooldown. The hover text says that a dog which finds nothing waits 2 hours before trying the same patient again.

### Session 2026-12-29: Change requests C2 to C4 and the first playtest verdict

C2 to C4 were asked for by the customer and approved by the owner on the same day, for the same test version as C1. Answers marked "ours" can still change in the playtest.

- Q: C2, what does the operation do? → A: After an alert the player can add the examination on the patient's Operations tab. A doctor then does it as ordinary doctor work, as soon as the cooldown is over. After a failure it stays on the list and a doctor tries again after the next cooldown, until the condition is identified or gone, or the player removes it. The right-click order stays.
- Q: C2, can it be added during the cooldown? → A: Yes, that is what it is for. It can be on the list once per patient (ours).
- Q: C2, does the patient go to bed? → A: No (ours; the customer is fine with either). The patient carries on with their day and is only asked to wait during the examination itself, as with the order. Nobody lies in bed through a cooldown.
- Q: C2, does this change "doctors never start one on their own"? → A: Only so far: a doctor starts one by themselves only while the player has it on that patient's list, and not suspended.
- Q: C2, which doctors? → A: Colonists and slaves assigned to doctor work, like the game's own operations. Mechanoids don't (ours: they have no Medical skill to roll with). It comes after tending, feeding, operating on and rescuing people, and before tending animals (ours).
- Q: C3, what is "Dog Medical Alerted"? → A: A line on the health tab of any patient with an unidentified alert, colony animals included. One line, however many alerts. It is only a note: no effect, and nothing that hints at the condition. It goes away when everything alerted is identified or gone, or when the patient stops being one. Patients with an open alert in a running colony get it too.
- Q: C3, can dogs react to it? → A: No. It isn't in the options list, and isn't treated as an illness (ours).
- Q: C4, can a doctor examine themselves? → A: Yes, at 70% of the chance they would have with someone else: 14% at Medical 0, 66.5% at Medical 20. Everything else is the same. This replaces "The doctor examining themselves: not possible".
- Q: C4, does the game's "self-tend" setting matter? → A: No (ours). The player orders it or puts it on the list, which is permission enough, and the setting starts switched off.
- Q: C4 with C2, when does a doctor do their own operation? → A: Only when no other colonist or slave on the map could: assigned to doctor work, able to use their hands, not downed, not in a mental state, and with a way there (a patient outside their allowed area, or forbidden to them, is no way there). One who is asleep, busy or drafted counts as able, so the better chance is waited for (ours).
- Q: What is the button in the options called? → A: "Return to Default" instead of "Back to the starting list". It still works at once, without asking.
- Q: Are the numbers and texts right? → A: Yes. The wording is clear and the wait for an alert feels right, so chances and times stay.
- Q: C2, what if the patient is drafted, fleeing or fighting a fire? (ours, from the review) → A: No doctor goes to them by themselves, and one already on the way because of the list stops, with no result and no cooldown. The entry stays. The right-click order still works on a drafted patient, as the player's own choice.
- Q: C2, does the entry survive recruiting or enslaving the patient? (ours, from the review) → A: No. The game clears every operation when a pawn's faction or guest status changes. The alert and the health tab line stay, and the player can add the examination again.

## User Scenarios & Testing *(mandatory)*

In every scenario, "listed" means the condition is on the player's conditions list, "dog" means a grown colony animal of a kind on the player's dogs list, and "patient" means a colonist, slave, prisoner or colony animal. "Near" means as FR-005 says, and a dog's "chance" is the one of FR-006.

### User Story 1 - A dog warns you (Priority: P1)

A colonist is carrying a parasite that nothing on the screen shows yet. They walk past the colony's husky on the way to the kitchen, and a letter arrives: "Rex is alerting to an unknown health condition on Ted." The player clicks it and the camera goes to Ted. The letter doesn't say what is wrong, only that something is.

**Why this priority**: This is the heart of the mod. A hidden condition no longer catches the player completely by surprise, even without training, examinations or changed options.

**Independent Test**: Let a colonist with a listed hidden condition walk past an untrained grown husky until its chance succeeds, and confirm that one letter arrives naming the dog and the colonist but not the condition.

**Acceptance Scenarios**:

1. **Given** a colonist with a listed condition the player can't see yet, **When** they come near an untrained dog and its chance succeeds, **Then** a letter says which dog is alerting to an unknown health condition, and on whom.
2. **Given** a listed condition that already shows on the patient's health tab, **When** a dog's chance succeeds, **Then** the dog alerts in the same way.
3. **Given** any alert, **When** the player reads the letter's title and text, **Then** neither contains the condition's name, its description or the mod it comes from.
4. **Given** the game is running, **When** an alert letter arrives, **Then** the game doesn't pause.
5. **Given** an alert letter, **When** the player follows it, **Then** the camera goes to the patient.
6. **Given** a slave, a prisoner or a colony animal with a listed condition, **When** a dog near them has its chance succeed, **Then** the dog alerts; an animal without a name of its own is given as the game shows it, for example "Cow #2".
7. **Given** a visitor, a raider or a wild animal with a listed condition, **When** a dog spends any amount of time close to them, **Then** there is no alert.
8. **Given** a patient whose conditions are all unlisted, **When** a dog spends any amount of time close to them, **Then** there is no alert.
9. **Given** a patient with a listed condition and no dog near them, **When** time passes, **Then** there is no alert.
10. **Given** a puppy of a kind on the dogs list, **When** it spends any amount of time close to a patient with a listed condition, **Then** it doesn't alert; once grown, it can.
11. **Given** a dog that has a listed condition itself, **When** it is alone, **Then** it doesn't alert on itself; **and when** another dog is near it, **Then** that dog can alert on it.
12. **Given** a wild dog, or a dog belonging to someone else, **When** it is close to a patient with a listed condition, **Then** it doesn't alert.
13. **Given** a dog in a room such as a kitchen, **When** a patient with a listed condition comes in, fetches something and leaves again, **Then** the dog has had its chance to notice.
14. **Given** a dog that has just discovered something, **When** its chance with another patient, or for another condition, would succeed during its cooldown, **Then** it doesn't alert; other dogs still can, and so can this one when its cooldown is over.
15. **Given** a dog whose chance with a patient has failed, **When** the patient stays near or comes back within 2 hours, **Then** that dog gets no new chance with them until the 2 hours are over; it still gets its chances with other patients, and other dogs get theirs with this one.

---

### User Story 2 - One letter, not a stream (Priority: P1)

Three dogs live with the same sick colonist. The player gets one letter about it, not one per dog and not one every day. If the colonist is cured and catches it again months later, the dogs warn again.

**Why this priority**: An alert that repeats gets ignored, or gets the mod removed. Story 1 isn't usable without this.

**Independent Test**: Keep several dogs next to a patient who has already been alerted on and confirm no second letter arrives; then cure the condition, give it again and confirm a new letter arrives.

**Acceptance Scenarios**:

1. **Given** a dog has alerted to a condition on a patient, **When** that dog or any other stays close to the patient, **Then** no further letter arrives for that condition.
2. **Given** a patient with two different listed conditions, **When** dogs notice both, **Then** the player gets two letters, one for each; one dog's chance gives at most one of them.
3. **Given** a patient with the same listed condition on several body parts, **When** dogs notice it, **Then** the player gets one letter.
4. **Given** an alerted condition that is gone and later returns on the same patient, **When** a dog notices it, **Then** a new letter arrives.
5. **Given** an alert has been given, **When** the game is saved and loaded, **Then** no second letter arrives for the same condition on that patient.
6. **Given** two patients with the same listed condition, **When** dogs notice both, **Then** the player gets one letter for each patient.

---

### User Story 3 - A doctor finds out what it is (Priority: P2)

After the letter about Ted, the player orders a doctor to examine him. The doctor walks over and takes a little time. A good doctor will probably find the answer, and a poor one may not. When it works, the player is told what the condition is and it shows on Ted's health tab from then on. When it doesn't, Ted can be examined again half a day later.

**Why this priority**: It turns the warning into something to act on. The alert already has value alone, so it comes second.

**Independent Test**: With an outstanding alert on a patient, order an examination with a guaranteed success and confirm the condition is named and visible; repeat with a guaranteed failure and confirm nothing is revealed and the cooldown runs.

**Acceptance Scenarios**:

1. **Given** a patient with an alert that hasn't been identified, **When** the player selects a colonist who can do doctor work and right-clicks the patient, **Then** there is an order for our examination, under its own name.
2. **Given** a patient no dog has alerted on, **When** the player looks at the orders for them, **Then** our examination isn't offered.
3. **Given** the order is given, **When** the doctor reaches the patient, **Then** the examination takes a little time, and the result comes only when it is finished.
4. **Given** a successful examination, **When** it finishes, **Then** the player is told what the condition is, and it shows on the patient's health tab from then on, also after saving and loading.
5. **Given** a failed examination, **When** it finishes, **Then** the player is told the doctor couldn't identify it, and nothing about the condition is given away.
6. **Given** two doctors with different Medical skill, **When** their chances are compared, **Then** the more skilled one's is higher, at every skill level up to the highest chance.
7. **Given** a patient who has just been examined, **When** the same or another doctor is told to examine them during the cooldown, **Then** it isn't possible, and the player can see how long is left.
8. **Given** the cooldown is over and there is still something unidentified, **When** the player looks at the orders, **Then** the examination is offered again.
9. **Given** an examination that is interrupted before it finishes, **When** the doctor leaves, **Then** there is no result and no cooldown.
10. **Given** a colony animal, a slave or a prisoner with an alert, **When** a doctor examines them, **Then** it works the same as for a colonist.
11. **Given** any examination, successful or not, **When** it finishes, **Then** the condition itself is unchanged: not treated, slowed, worsened or cured.
12. **Given** an alert on a patient, **When** the player gives no order and the examination isn't on the patient's Operations tab, **Then** no doctor starts our examination on their own.
13. **Given** a condition that can't be made to show on the health tab, **When** an examination succeeds, **Then** the player is still told its name.
14. **Given** a colonist who can do doctor work and has an unidentified alert themselves, **When** the player selects them and right-clicks them, **Then** the order is there, and it takes the same time, gives the same kind of result and starts the same cooldown.
15. **Given** the same doctor, **When** their chance on themselves is compared with their chance on someone else, **Then** it is 70% of it at every skill level.
16. **Given** a colonist who can't do doctor work, **When** they have an alert themselves, **Then** they aren't offered the order on themselves.

---

### User Story 4 - Choosing what dogs react to (Priority: P2)

The player opens the options and sees the conditions their dogs react to. With hundreds of mods there are thousands of conditions, so they type part of a name or pick a mod, and switch on the ones they care about.

**Why this priority**: The starting list covers the customer's four mods. Everyone else, and every other mod, needs the options.

**Independent Test**: Search for a base game disease in the options, add it, restart, and confirm it is still listed and that dogs alert to it.

**Acceptance Scenarios**:

1. **Given** one or more of the four starter mods is active and the options haven't been changed, **When** the player opens the conditions list, **Then** the chosen harmful conditions of each active starter mod are on it, and nothing else.
2. **Given** none of the four starter mods is active, **When** the game starts with unchanged options, **Then** the list is empty, there are no errors, and conditions can be added.
3. **Given** the conditions page, **When** the player types part of a name, **Then** only conditions whose name contains it are shown, whether typed in capitals or not.
4. **Given** the conditions page, **When** the player picks a mod, **Then** only that mod's conditions are shown, and a search applies within them.
5. **Given** an unlisted condition, such as a base game disease, **When** the player adds it, **Then** dogs can alert to it without a restart.
6. **Given** a listed condition, **When** the player removes it, **Then** dogs no longer alert to it.
7. **Given** a starter condition the player has removed, **When** the game is restarted or the mod is updated, **Then** it stays removed.
8. **Given** changed options, **When** the game is restarted, **Then** all of them are as the player left them.
9. **Given** the examination cooldown option, **When** it hasn't been changed, **Then** it is half a day; **and when** the player changes it, **Then** the new length applies to every patient.

---

### User Story 5 - Training makes a dog better at it (Priority: P2)

A handler teaches Rex to sniff, through the Training tab like any other skill. With each of the 7 levels Rex notices things more often, and is ready again sooner after each find.

**Why this priority**: It makes investing in a dog worthwhile, but the mod works without it.

**Independent Test**: Compare how long trained and untrained dogs take, over many trials, to alert on the same condition at the same distance.

**Acceptance Scenarios**:

1. **Given** a colony dog, **When** the player opens its Training tab, **Then** Sniffing is there as a skill, and a handler teaches it the way other skills are taught.
2. **Given** a fully trained and an untrained dog in the same situation, **When** many trials are compared, **Then** the trained dog's average time to alert is at most a third of the untrained dog's, and its cooldown after a find is shorter.
3. **Given** a dog that is partly trained, **When** it is near a patient with a listed condition, **Then** it has the chance and the cooldown of the level it has reached: better than the level before, not as good as the next.
4. **Given** an animal whose kind isn't on the dogs list, **When** the player opens its Training tab, **Then** Sniffing can't be trained.
5. **Given** a trained dog, **When** the game is saved and loaded, **Then** it is still trained.

---

### User Story 6 - Dogs from other mods (Priority: P3)

The player has a mod that adds more breeds. They add those breeds to the dogs list in the options, and from then on the breeds sniff and can be trained like the base game's dogs.

**Why this priority**: The base game's dogs cover most colonies.

**Independent Test**: Add an animal to the dogs list and confirm it alerts and can be trained; remove it and confirm it does neither.

**Acceptance Scenarios**:

1. **Given** unchanged options, **When** the player opens the dogs list, **Then** it holds the husky, the labrador retriever and the Yorkshire terrier.
2. **Given** an animal from another mod, **When** the player adds it to the list, **Then** grown colony animals of that kind can alert and can be trained in Sniffing.
3. **Given** a kind on the list, base game dogs included, **When** the player removes it, **Then** animals of that kind no longer alert.
4. **Given** the dogs page, **When** the player searches by name, **Then** only matching animals are shown.

---

### User Story 7 - Getting along with other mods and saves (Priority: P1)

The player runs a very large mod list, including one where a doctor has to examine a patient before treating them. Our mod goes into their running colony and nothing else changes: that mod's examination still works on the same patient, right after ours.

**Why this priority**: The customer made this a condition of their approval, and a mod that breaks others or a save can't be released.

**Independent Test**: With Realistic Diseases & Exposure active, do our examination and then that mod's on the same patient during our cooldown, and confirm both work.

**Acceptance Scenarios**:

1. **Given** Realistic Diseases & Exposure is active and our examination has just finished, successful or not, **When** the player orders that mod's examination on the same patient, **Then** it can be done at once and treatment goes on as usual in that mod.
2. **Given** that mod's examination has just been done on a patient with one of our alerts, **When** the player orders ours, **Then** it is available, and only our own cooldown can prevent it.
3. **Given** all, some or none of the four starter mods, **When** the game starts, **Then** there are no errors or warnings from our mod.
4. **Given** a colony started without the mod, **When** the mod is added and the save is loaded, **Then** there are no errors, and dogs and conditions already there work as described.
5. **Given** listed conditions or animals from a mod that is then removed, **When** the game starts and the save is loaded, **Then** there are no errors, and they work again if that mod comes back.
6. **Given** a colony with many dogs, patients and conditions, **When** the game runs, **Then** the dogs cause no slowdown the player would notice.
7. **Given** Aliens: Xenomorph is active and our examination has just finished on a patient, successful or not, **When** the player orders that mod's own probe on the same patient, **Then** it can be done at once and works as usual.
8. **Given** an illness Realistic Diseases & Exposure keeps hidden, **When** our examination identifies it, **Then** the player is told its name, and that mod's own examination and treatment go on as if ours hadn't happened.

---

### User Story 9 - The examination as an operation (Priority: P2, change request C2)

Ted's examination failed. Instead of remembering to order it again in 12 hours, the player opens Ted's Operations tab and adds "Examine after a dog's alert". Half a day later a doctor walks up to Ted by themselves and tries again.

(User Story 8 is the dog's button, change request C1: FR-032 to FR-034.)

**Why this priority**: Without it the player has to watch the cooldown, which is what the customer asked to be rid of.

**Independent Test**: Put the examination on the list of a patient during the cooldown, let time run, and confirm that no doctor comes before the cooldown is over and that one comes after it.

**Acceptance Scenarios**:

1. **Given** a patient with an unidentified alert, **When** the player opens the list of operations to add, **Then** the examination is there, during the cooldown too.
2. **Given** a patient without an unidentified alert, **When** the player opens that list, **Then** it isn't there.
3. **Given** it is on the list and there is no cooldown, **When** a colonist assigned to doctor work is free, **Then** they go and examine the patient without an order.
4. **Given** it is on the list and the cooldown runs, **When** time passes, **Then** no doctor comes until it is over, and one comes after that. The list entry shows the time left.
5. **Given** the doctor's examination from the list fails, **When** it finishes, **Then** the entry stays, and a doctor tries again after the next cooldown.
6. **Given** the entry is on the list, **When** the last alert is identified, by the list or by an order, or its condition is gone, **Then** the entry leaves the list.
7. **Given** the entry is on the list, **When** the player removes or suspends it, **Then** no doctor comes; one already on it stops, with no result and no cooldown.
8. **Given** the entry is on the list, **When** the patient isn't in bed, **Then** they aren't sent or carried to bed for it and carry on with what they were doing until the doctor examines them.
9. **Given** it is already on the list, **When** the player opens the list of operations to add, **Then** it can't be added a second time.
10. **Given** a colony animal, a slave or a prisoner with an unidentified alert, **When** the examination is added for them, **Then** it works the same.
11. **Given** the entry is on the list, **When** the game is saved and loaded, **Then** it is still there and still works.
12. **Given** a colonist alone on the map who is assigned to doctor work and has the entry on their own list, **When** the cooldown is over, **Then** they examine themselves; **and given** another colonist could do it, **Then** they leave it to that one.
13. **Given** other operations on the same patient, from the game or another mod, **When** ours is on the list too, **Then** they go on as they would without it.

---

### User Story 10 - A note on the health tab (Priority: P3, change request C3)

The player opens a colonist's health tab and sees "Dog Medical Alerted": a dog has alerted to them and nobody has found out why yet.

**Why this priority**: It shows at a glance who still needs an examination, but the letter has already said so once.

**Independent Test**: Let a dog alert on a patient and confirm the line is there; identify the condition and confirm it is gone.

**Acceptance Scenarios**:

1. **Given** a patient of any kind, **When** a dog alerts on them, **Then** their health tab shows "Dog Medical Alerted", and its description says that a dog alerted to them and a doctor needs to examine them to find out why.
2. **Given** several unidentified alerts on one patient, **When** the player looks at the health tab, **Then** there is one such line.
3. **Given** the line, **When** the player reads it and its description, **Then** nothing gives the condition away.
4. **Given** the line, **When** an examination fails, **Then** it stays; **when** one succeeds, or the condition is gone, **Then** it goes away.
5. **Given** the line, **When** the patient stops being one (released, sold, left, dead), **Then** it no longer shows on them.
6. **Given** a running colony with an unidentified alert from before this version, **When** the save is loaded, **Then** the patient gets the line.
7. **Given** the line, **When** the game is saved and loaded, **Then** there is still exactly one.
8. **Given** the line on a patient, **When** dogs are near them, **Then** no dog alerts to it; it isn't in the options list either.
9. **Given** the line, **When** the patient's abilities, mood, pain and need of treatment are compared with before, **Then** nothing has changed.

### Edge Cases

- **The condition goes away before the examination:** if nothing alerted and unidentified is left on the patient, our examination is no longer offered. If it goes away during the examination, the doctor stops, with no result and no cooldown.
- **Several unidentified alerts on one patient:** one examination covers all of them, with one roll. Success identifies them all.
- **A new alert during the cooldown:** the letter still arrives. The examination waits until the cooldown is over.
- **A condition the player can already see:** the dog still alerts without naming it. The examination then tells the player which condition the dog meant.
- **A condition becomes visible by itself after the alert:** no new letter. The examination stays available until it has been identified.
- **A condition is removed from the list after an alert:** the alert already given stands and can still be examined.
- **The patient stops being one** (a prisoner is released, an animal is sold): no new alerts. The examination is offered only while they are a patient.
- **The patient dies:** no alerts and no examination on corpses.
- **The dog is asleep, downed or being carried:** it doesn't notice anything until it is up and awake. It gets its chance then, if the patient is still near.
- **A dog gains a Sniffing level during its cooldown:** the shorter length counts at once, from the last find. If it loses a level, the longer length counts in the same way.
- **The game is saved during a dog's cooldown:** the time left is the same after loading. Chances that failed aren't remembered: after loading, a dog may get a new chance before the 2 hours are over.
- **A patient is near for less than about a second at normal speed:** this may go unnoticed, for example when someone only clips the edge of the 20 tiles.
- **A wall between the dog and the patient:** the dog has to be in the same room, or both outdoors.
- **Travelling caravans:** dogs only sniff on a map, not while a caravan is on the road.
- **The cooldown is changed while one is running:** the new length counts from the last examination.
- **The game is saved during a cooldown:** the time left is the same after loading.
- **The doctor examining themselves:** possible, at 70% of their chance (User Story 3, scenarios 14 to 16). A colonist who is down can't, so someone alone and collapsed still needs help.
- **An order while the operation is on the list:** both can be used. Whoever comes second is told the patient is already being examined, or finds the cooldown running.
- **A doctor on the way when the cooldown starts** (another doctor finished first): they stop, with no result.
- **A new alert after everything was identified:** the operation left the list then, so the player adds it again.
- **A patient outside the doctor's allowed area, attacking, hostile, drafted, fleeing or fighting a fire:** no doctor goes there by themselves; the player can still order it as before.
- **A patient recruited or enslaved while listed:** the game clears their operations; the player adds it again.
- **A condition turns into a different one:** the new one is treated as a new condition, with its own letter if it is on the list. An unidentified alert on the old one ends with it.
- **A quest lodger leaves the colony:** they stop being a patient.
- **Mechanoids and ghouls:** never patients, even when the player controls them.

## Requirements *(mandatory)*

### Functional Requirements

**Noticing**

- **FR-001**: Any grown animal that belongs to the colony and whose kind is on the dogs list MUST be able to notice listed conditions, without training or orders.
- **FR-002**: Animals that aren't grown, are wild, or belong to someone else MUST NOT notice conditions.
- **FR-003**: Dogs MUST be able to notice conditions on colonists, slaves, prisoners and colony animals, other dogs included, and MUST NOT notice them on themselves, visitors, raiders or wild animals. Colonists include children, babies, and quest lodgers while the player controls them; mechanoids and ghouls are never patients.
- **FR-004**: Dogs MUST react only to conditions on the player's list, whether or not the condition is visible on the health tab.
- **FR-005**: A dog MUST be near the patient (within 20 tiles), awake and up, and in the same room or both outdoors, to notice anything.
- **FR-006**: When a patient with a listed condition nobody has alerted to comes near a dog, that dog MUST get one chance to notice one such condition: 30% for an untrained dog and 10 points more for each Sniffing level, up to 100% at level 7. Walking past, or a short visit to a room, MUST be enough. The same dog MUST get no further chance with the same patient for 2 in-game hours, and then another one if they are near. Each dog MUST have its own chances. Whatever the playtest changes, a dog fully trained in Sniffing MUST on average need at most a third of the time an untrained one needs.
- **FR-031**: A dog that has noticed something MUST notice nothing more, on any patient, until its own cooldown is over: 16 in-game hours for an untrained dog and 2 fewer for each Sniffing level, down to 2 at level 7. A chance that fails MUST NOT start the cooldown. Other dogs MUST NOT be affected.

**The alert**

- **FR-007**: When a dog notices a condition, the player MUST get a letter naming the dog and the patient and saying it is an unknown health condition.
- **FR-008**: The letter MUST NOT name, describe or hint at the condition or its mod, MUST NOT pause the game, and MUST lead to the patient.
- **FR-009**: There MUST be one letter for each kind of condition on each patient, however many dogs notice it and however many body parts it is on, until the condition is gone. If it returns, dogs MUST be able to alert again.

**Training**

- **FR-010**: Sniffing MUST be a skill on the Training tab of animals on the dogs list, taught by a handler like the other skills, and not offered for other animals.
- **FR-011**: Sniffing MUST have 7 levels, shown on the Training tab like those of other skills, and each level MUST improve both the chance and the cooldown.

**The dog's button** (change request C1)

- **FR-032**: A selected dog of the colony that is grown, on the dogs list and on the map MUST have a button on its button bar with the Sniffing picture, labelled "Sniffing". No other pawn or animal has it. Clicking it MUST do nothing. Several selected dogs each have their own.
- **FR-033**: While the dog's cooldown (FR-031) runs, the button MUST be greyed out and show the time left. Otherwise it looks normal. Pointing at it MUST show the dog's Sniffing level, its chance and its cooldown at that level, whether it is ready, and that a dog which finds nothing waits 2 hours before trying the same patient again. The wording is in contracts/player-facing.md.
- **FR-034**: The Training tab MUST show Sniffing as the game shows any skill, with no picture added by the mod.

**The examination**

- **FR-012**: The player MUST be able to order a colonist who can do doctor work to examine a patient who has an alert that hasn't been identified, themselves included. It MUST NOT be offered otherwise, and doctors MUST NOT start it on their own unless the player has put it on the patient's Operations tab (FR-035).
- **FR-013**: The examination MUST take a little time at the patient (one in-game hour), and MUST NOT need medicine or a bed. An interrupted one MUST have no result and no cooldown.
- **FR-014**: The chance of success MUST rise evenly with the doctor's Medical skill, from 20% at skill 0 to 95% at skill 20. For a doctor examining themselves it MUST be 70% of that. It MUST depend on nothing else. One examination MUST make one roll for all of the patient's unidentified alerts.
- **FR-015**: On success, the player MUST be told the name of every alerted condition on the patient, and each one that can be shown MUST show on the health tab from then on.
- **FR-016**: On failure, the player MUST be told that it wasn't identified, with nothing given away.
- **FR-017**: After a finished examination, successful or not, the patient MUST NOT be examined our way again by any doctor until the cooldown is over. The player MUST be able to see the time left.
- **FR-018**: Neither the alert nor the examination may treat, cure, slow, worsen or otherwise change a condition, apart from making it visible.
- **FR-019**: Our examination MUST have its own name and cooldown, and MUST NOT use up, replace, block or answer another mod's examination.

**The examination as an operation** (change request C2)

- **FR-035**: While a patient has an unidentified alert, the player MUST be able to add our examination on their Operations tab, during the cooldown too, and at most once. While it is there and not suspended, a colonist or slave assigned to doctor work MUST do it as ordinary work whenever the cooldown is over. All rules of the examination (FR-013 to FR-018) apply unchanged.
- **FR-036**: The entry MUST stay after a failure, MUST leave the list when nothing unidentified is left or the patient stops being one, and MUST be kept when saving and loading. Removing or suspending it MUST stop a doctor who is doing it because of the list, with no result and no cooldown. It MUST show the time left while the cooldown runs.
- **FR-037**: The entry MUST NOT send anyone to bed, use medicine or anaesthetic, or hold up other operations on the patient. A doctor MUST do their own entry only when nobody else on the map could (Clarifications, C4 with C2).

**The note on the health tab** (change request C3)

- **FR-038**: Every patient with an unidentified alert MUST have exactly one line "Dog Medical Alerted" on the health tab, and nobody else. It MUST come and go with the alerts, also for alerts from before this version.
- **FR-039**: The line MUST NOT have any effect, hint at the condition, count as an illness or need treatment. Dogs MUST NOT react to it, and the options MUST NOT list it.

**Options**

- **FR-020**: The options MUST show every condition in the game (except our own note, FR-039) with the mod it comes from, and let the player add and remove them, search by name and filter by mod.
- **FR-021**: The options MUST show the animals that count as dogs, and let the player add, remove and search animals from the base game and other mods.
- **FR-022**: The options MUST let the player set the examination cooldown, from none to 5 days. It starts at half a day (12 in-game hours).
- **FR-023**: Changed options MUST apply without a restart and MUST be kept after a restart and after an update of the mod.
- **FR-024**: The conditions list MUST start with the nine harmful conditions of Aliens: Xenomorph, Necroa Archovirus, The Army Of Fetid Corpses (Continued) and Gloria A Las Plagas listed in Clarifications ("Reading the starter mods"), each only when that mod is active. Every other condition MUST start off.
- **FR-025**: The dogs list MUST start with the husky, the labrador retriever and the Yorkshire terrier.

**Compatibility and saves**

- **FR-026**: The mod MUST load without errors or warnings of its own, with all, some or none of the four starter mods and with no DLC.
- **FR-027**: The mod MUST be safe to add to a running colony.
- **FR-028**: Listed conditions and animals whose mod is missing MUST be skipped without errors and kept on the list for when it returns.
- **FR-029**: Alerts already given, identified conditions, the cooldowns of patients and dogs, and training MUST be kept when saving and loading.
- **FR-030**: The dogs MUST NOT slow the game down noticeably, and the options MUST stay quick to search, with a very large mod list.

### Key Entities

- **Conditions list**: the conditions dogs react to: the starting ones plus the player's additions, minus their removals. The same for all saves.
- **Dogs list**: the kinds of animals that count as dogs. The same for all saves.
- **Alert**: one kind of condition on one patient that a dog has reported. It is unidentified until an examination succeeds, and ends when the condition is gone.
- **Examination record**: when a patient was last examined our way, which the cooldown counts from.
- **Dog's cooldown**: when a dog last noticed something, which its own cooldown counts from.
- **Sniffing**: the trained skill, held by each dog.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: The game starts, and a save made without the mod loads, with 0 errors or warnings from this mod, with none of the four starter mods, with each one alone and with all four.
- **SC-002**: In 100% of tests, a dog kept close to a patient with a listed condition ends up alerting, for colonists, slaves, prisoners and colony animals alike, and no letter contains the condition's name.
- **SC-003**: There are 0 alerts for unlisted conditions, visitors, raiders and wild animals.
- **SC-004**: Over many trials, fully trained dogs take on average at most a third of the time untrained dogs take.
- **SC-005**: With 5 dogs next to one patient for 10 in-game days, each condition gives exactly 1 letter.
- **SC-006**: A doctor with Medical 15 identifies conditions at least twice as often as one with Medical 3.
- **SC-007**: After an examination, 0 further ones of ours are possible on that patient until the cooldown is over, while Realistic Diseases & Exposure's own examination works on the same patient straight away.
- **SC-008**: All options are unchanged after a restart, including entries whose mod was missing for one session.
- **SC-009**: With 5,000 conditions to choose from, search results update with no visible delay as the player types, and a known condition can be found and added in under 30 seconds.
- **SC-010**: With 20 dogs and 100 patients on a map, game speed is within 2% of the same colony without the mod.
- **SC-011**: A sick colonist who comes into a room with one waiting dog three times, more than 2 hours apart, is alerted on more often than not with an untrained dog. With a fully trained dog that has no cooldown, one visit is always enough.

## Assumptions

Approved by the customer on 2026-12-28: only grown dogs sniff; a dog can alert on another dog but not on itself; an examination needs an alert first; the player orders it; the cooldown is per patient; the mod is for everyone on the Workshop.

Ours, shown to the customer in the scenario review (see also Clarifications):

- **The numbers** in FR-013 and FR-014, and the 2 hours between chances in FR-006, are starting values, tuned in the playtest. The 20 tiles, the 7 levels, and their chances and cooldowns are approved by the customer.
- **Removing a kind from the dogs list** stops its alerts at once. Training already learned isn't erased, so it counts again if the kind is added back.
- **The starting conditions** are the nine in Clarifications. The customer checks them in the scenario review.
- **Showing a condition on the health tab** is tried in the running game early in the build, for the two hidden ones of Aliens: Xenomorph first. Where one can't be shown, the examination still names it (User Story 3, scenario 13).

Out of scope: treating or slowing conditions, new conditions (the note of FR-038 is not one: it has no effect), new animals, changes to other mods, and dogs checking visitors, raiders or wild animals.
