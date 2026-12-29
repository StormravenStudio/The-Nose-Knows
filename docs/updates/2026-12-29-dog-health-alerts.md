# The Nose Knows: first test version

## What we're building
Dogs that can smell when something is wrong with your people and animals. A letter tells you which dog is alerting and to whom, a doctor examines the patient to find out what it is, and training makes dogs better at it. You choose which conditions they react to.

## What we tested today
- The whole set of in-game tests, with the expansions: 200 passed, none failed. 24 need other mods and were run separately.
- With the four mods you named and Realistic Diseases & Exposure, and without any expansion.
- 20 dogs with 100 sick patients used less than 1% of the game's time.
- We looked at every screen the mod changes: the letters, the right-click order, the health tab, the Training tab and the options window.

## Issues we found (and fixed)
- Adding another training mod to a colony could have wiped the dogs' Sniffing training.
- Your Sniffing icon did not show anywhere, because the game draws no picture for a skill like this one. It now sits beside the word "Sniffing" on a dog's Training tab, on a small pale square so the black scent lines can be seen. The picture itself is unchanged. It is your own, made with an AI image generator.

## Decisions you made today
- A dog has a chance to notice when someone comes within 20 tiles, in the same room or both outdoors, and then rests.
- 7 training levels. Fully trained means every time, with a 2-hour rest.
- A dog that finds nothing may try the same patient again after 2 hours.
- The options window, as in the mockup.

## Where this leaves The Nose Knows
The test version is ready for you. Once you're happy with it, it goes on the Workshop. The picture for its Steam page is still to be decided.
