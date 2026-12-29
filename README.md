# Kenzie's Pasta Adventure

A side-scrolling platform game for Windows that anyone can play, by eye or by ear. You are Kenzie, an orange tabby cat who has come to Italy for crunchy, uncooked pasta noodles. The Noodle Snatcher, a grumpy chef in a giant colander hat, wants them all for himself.

![Kenzie, an orange tabby cat, leaps at the shouting Noodle Snatcher in front of the Colosseum at sunset, with pasta flying everywhere](<pictures/Kenzie and The Noodle Snatcher face off.png>)

**[Download the latest version](https://github.com/josephlhodge2k/Kenzies-Pasta-Adventure/releases/latest)**, then open `KenziesPastaAdventure.exe`. It is one file and needs nothing installed. If Windows warns about an unrecognized program, choose More info, then Run anyway. Stereo headphones are strongly recommended.

## Start here

1. Choose **Training kitchen**. It teaches every move, one at a time.
2. Every hazard has its own warning sound, then an even beat: **tick, tick, bing**. Act on the bing.
3. If it is too hard, choose **Kitten**, or make **Game speed** slower. If it is too easy, there is **Tiger**.

## Keys

| Key | What it does |
|---|---|
| Left / Right | Run |
| Up or Space | Jump. Keep holding to glide |
| Down | Slide. Hold to stay low |
| Enter | Go through the boss door, or skip a speech |
| F | Throw a noodle, with the Macaroni Blast |
| W / N | What is ahead / nearest noodle |
| C, H, P, L | Noodles, hearts and lives, power ups, where am I |
| R / Q | Repeat / quiet the voices |
| Escape / F1 / F11 | Pause / keys / full screen |

## What you hear, and what you see

| Sound | Meaning |
|---|---|
| Ringing | A noodle. Higher means up in the air |
| Two notes going down | A gap. Jump |
| Three notes going down | A wide gap. Jump and hold to glide |
| Knocking on wood | A crate, barrel or block. Jump |
| A swoosh going down, then a zip | Something low. Slide |
| Squelch, coo, click, honk | Meatball, pigeon, crab, goose. Pounce |
| Deep wobble | Mushroom. Makes Kenzie woozy |
| Squeaky sniffle | Onion. Makes him cry and drop two noodles, which you can grab back |
| Pots and pans | The Noodle Snatcher |

Left is left and right is right. Kenzie's own sound rises as he goes up and falls as he comes down. On screen, signs show the same warnings and turn green when it is time, and everything said has a caption. Settings has a high contrast picture, and switches for signs, captions and screen shake.

## Levels and noodles

| Level | Kitten | Cat | Tiger |
|---|---|---|---|
| 1. The Pasta Shop | 40 | 60 | 80 |
| 2. The Colosseum | 50 | 75 | 100 |
| 3. A Venetian Canal | 60 | 90 | 120 |
| 4. A Tuscan Vineyard | 70 | 105 | 140 |

Collect every noodle in all four levels, on any difficulty, for the best ending.

Noodles earn power ups for the boss fight: **Spaghetti Strength** at 40 percent, two extra hearts. **Penne Shield** at 60 percent, blocks two hits. **Fusilli Fury** at 80 percent, pounces hit twice as hard. **Macaroni Blast** for every noodle, three noodles to throw that make him dizzy.

In the fight: **jump** the rolling pots, **slide** under the flying pans, **run** from pots falling from above, and **jump** when he charges. When he runs out of breath he wobbles and birds tweet. Pounce on his hat.

## Screen readers

Menus are ordinary Windows lists, so JAWS and NVDA read them in your own voice. During a level the game talks with its own Windows voices, because a screen reader stops every time you press a key. The game keys go straight to Kenzie while you play, so you can hold them down with JAWS or NVDA running. This happens only while the game is the window in front.

## Your own sounds

Every sound and tune is made by the program. To use recordings, put WAV files in `Documents\Kenzie's Pasta Adventure\sounds`, named after the sound, such as `meow.wav`, `crunch.wav` or `cry.wav`. A real recording of Kenzie would work well as `meow.wav`.

## Building and testing

`build.bat` makes the game. It needs the .NET 8 SDK. In `tests`, `ear` wins every level by sound alone, `noodles` proves every noodle can be reached, `audio` and `keys` check the sounds and keyboard, `ui menus` and `ui 1` to `ui 4` drive the real screens, and `trailer file.mp4` makes the video. The pictures come from the pages in `art`: `node studio.mjs posters.html`, then `node studio.mjs assets.html`.

To publish a new version, update `RELEASE-NOTES.md` and push a tag such as `v1.0.1`. GitHub builds, tests and posts it.
