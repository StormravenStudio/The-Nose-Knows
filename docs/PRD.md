# The Nose Knows — Product Requirements Document

**Status:** Approved by the customer on 2026-12-28.

_Written 2026-12-28. Product level only: what the player experiences and why. Technical decisions belong in the specs. The customer chose the name._

## 1. Summary

Your colony's dogs can smell when something is wrong. When a dog comes close to someone carrying a condition on your list, a letter tells you the dog is alerting to an unknown health condition, and on whom: "pawn Ted" or "Cow #2". It doesn't say what the condition is. A doctor can then examine the patient to find out. Every grown dog can do this from the start, and training makes them faster. You decide in the options which conditions dogs react to, and which animals count as dogs. For RimWorld 1.7.

## 2. Goals

- Hidden infections and parasites from other mods no longer catch you completely by surprise.
- Dogs get a useful job in the colony, from day one.
- Training a dog is worth it, but never required.
- With a huge number of possible conditions, setting up the list stays easy.

## 3. Non-Goals (v1)

- Dogs don't treat, cure or slow down anything.
- No new conditions and no new animals. ("Dog Medical Alerted" on the health tab is a note, not a condition.)
- No changes to the conditions themselves, or to the mods they come from.
- Dogs don't check visitors, raiders or wild animals.

## 4. Target Platform & Dependencies

| Item | Decision |
|---|---|
| RimWorld version | 1.7 only (studio policy) |
| Hard dependency | Harmony |
| Soft dependency | The four mods in section 6. The mod must work with all, some or none of them |
| DLC dependency | None required |

## 5. Core Mechanic

### 5.1 Which dogs
- Any grown dog that belongs to your colony.
- The base game's dogs count: husky, labrador retriever and Yorkshire terrier.
- In the options you can add animals from other mods to the list of dogs.

### 5.2 Who they sniff
- Colonists, slaves, prisoners and your colony's animals.
- Not visitors, raiders or wild animals.

### 5.3 Finding something
- When someone comes near a dog, even just walking past, the dog has a chance to notice a condition on them. You don't have to give an order. Near means within 20 tiles, in the same room or both outdoors.
- After a dog has noticed something, it needs a while before it can notice anything else. Other dogs still can.
- It works for conditions you can't see yet, and for ones already on the health tab, as long as they're on your list.
- Training gives a dog a better chance, and it needs less time after a find.
- A dog posted in the kitchen should catch most sick colonists as they come in to eat.

### 5.4 Training
- Sniffing is a new skill on the dog's Training tab, taught by an animal handler like the other skills. It has 7 levels, and every level counts: an untrained dog has a 30% chance and needs 16 hours after a find, a fully trained one has a 100% chance and needs 2 hours.
- A dog without the training can still find things, only not as well.
- Select a grown dog of your colony to see its Sniffing button. It shows whether the dog is ready or how long its cooldown still lasts, and pointing at it shows its chance and cooldown at its level. Clicking it does nothing.

### 5.5 The alert
- A letter says which dog is alerting, and to whom, for example: "Rex is alerting to an unknown health condition on Ted."
- It never names the condition.
- It doesn't pause the game.
- Clicking the letter takes you to the patient.
- You get one letter per condition on each patient, however many dogs notice it. If the condition is cured and comes back, the dogs can alert again.

### 5.6 The doctor's examination
- After an alert, you can send a doctor to examine the patient. It works for people and for animals.
- Until a doctor has found out what it is, the patient's health tab says "Dog Medical Alerted". It's only a note, with no effect, and it never hints at the condition.
- You can also add the examination on the patient's Operations tab. A doctor then does it by themselves as soon as the cooldown is over, and tries again after a failure, until the condition is identified or you take it off the list. The patient doesn't have to go to bed for it.
- A doctor can examine themselves, with 70% of their usual chance, so it works for a colony of one. From the Operations tab they do that only when nobody else can.
- It takes a little time. The doctor's chance of finding the answer goes up with their Medical skill.
- Once examined, a patient can be examined again, but only after a cooldown: half a day, unless you change it in the options. It's the same whichever doctor does it.
- When it works, you're told what the condition is, and it shows on the patient's health tab from then on.
- Examining doesn't treat the condition. What you do next is up to you.
- This examination is separate from any examination another mod adds. It has its own name in the menu and its own cooldown, and it never uses up, replaces or blocks the other mod's examination. See section 7.

### 5.7 The options menu
- **Conditions:** the list dogs react to. You can add and remove conditions, search by name, and filter by the mod they come from.
- **Dogs:** the list of animals that count as dogs, where you can add animals from other mods.
- **Examination cooldown:** how long before a patient can be examined again. Starts at half a day.

## 6. Starter Content (v1)

_Draft for review. The exact conditions are picked from each mod during development._

The list starts with the harmful conditions (infections, parasites and so on) from these mods, each only when you have that mod:

| Mod | Workshop |
|---|---|
| Aliens: Xenomorph | https://steamcommunity.com/sharedfiles/filedetails/?id=3833622650 |
| Necroa Archovirus | https://steamcommunity.com/sharedfiles/filedetails/?id=3531035748 |
| The Army Of Fetid Corpses (Continued) | https://steamcommunity.com/sharedfiles/filedetails/?id=3597124120 |
| Gloria A Las Plagas | https://steamcommunity.com/sharedfiles/filedetails/?id=3708476081 |

Everything else starts switched off, including the base game's own diseases. You can add any of it in the options.

## 7. Compatibility

- **Mods with their own patient examinations** keep working as they do now. For example, Realistic Diseases & Exposure (https://steamcommunity.com/sharedfiles/filedetails/?id=3792494753) needs a doctor to examine a patient before they know how to treat them. After our examination, or during its cooldown, a doctor can still examine the same patient for injuries and illnesses the other mod's way.
- Works with a very large mod list: the options stay quick to search, and the dogs don't slow the game down.
- If you remove a mod whose conditions or animals were on your lists, nothing breaks.
- It can be added to a save you're already playing.

## 8. Success Criteria

- Loads cleanly with no errors in the dev console, with and without the four mods.
- A dog near a colonist with a listed hidden condition alerts, and the letter names the patient but not the condition.
- The same works for slaves, prisoners and colony animals, and never for visitors, raiders or wild animals.
- A condition that isn't on the list never causes an alert.
- A trained dog finds a condition clearly faster than an untrained one.
- The same condition on the same patient gives one letter, not a stream of them.
- A doctor's examination can reveal the condition, and it then shows on the health tab. Skilled doctors succeed more often than unskilled ones.
- A patient who was just examined after a dog's alert can't be examined that way again until the cooldown is over.
- With Realistic Diseases & Exposure installed, a doctor can still do that mod's examination on a patient right after ours, and treat them as usual.
- Conditions and dogs you add in the options, and the cooldown you set, are still there after a restart.

## 9. Open Questions

- **How soon again?** How soon a dog that found nothing may try the same patient again. We decide (2 hours), then tune it in the playtest. (The distance, the chances and the time after a find are settled with the customer.)
- **How hard is the examination?** How much each skill level adds to the chance. We decide, then tune it in the playtest.
- **Can every condition be revealed?** Some mods hide their conditions in their own way. We check the four mods first. If one can't be shown on the health tab, the examination at least tells you its name.
- **Which conditions exactly?** We go through the four mods and make the starting list.

**Assumptions we're running with (flag any you disagree with):**
- Puppies don't sniff until they're grown.
- A dog can alert on another dog, but not on itself.
- Examining only becomes possible after a dog has alerted, so it isn't a free check-up for everyone.
- You order the examination yourself. Doctors don't start one on their own, unless you've put it on the patient's Operations tab.
- The cooldown is per patient, so a second doctor can't try straight away either.
- The mod goes on the Workshop for everyone.

## 10. Out of Scope / Future Considerations

- 2026-12-28: Idea clarified with the customer: hidden and visible conditions, training as a speed boost instead of a requirement, the four starting mods, options with search by mod, and the doctor's examination in the first version.
- 2026-12-28: The customer agreed with our listed assumptions and added one requirement: our examination must not get in the way of examinations from other mods (sections 5.6 and 7).
- 2026-12-28: Approved, with that requirement included.
- 2026-12-29: In the scenario review the customer changed how dogs notice (section 5.3): a chance when someone comes within 20 tiles, then a cooldown for that dog, instead of time spent close by. The customer also gave Sniffing 7 training levels (section 5.4). Everything else was approved as it was.
- 2026-12-29: From the first playtest, at the customer's request: a button on the dog that shows its cooldown (section 5.4), the examination on the Operations tab, a note on the health tab, and doctors examining themselves (section 5.6).
