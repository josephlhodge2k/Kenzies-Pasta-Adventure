namespace KenziesPasta.UI;
internal static class Guide
{
    public static readonly string[] Story =
    {
        "Kenzie is an orange tabby cat with one great love: crunchy, uncooked pasta noodles.",
        "So he has come to the best place in the world to find them. Italy!",
        "But a villain wants all the pasta for himself: the Noodle Snatcher, a grumpy chef in a giant colander hat.",
        "He is snatching every noodle in the country, and he would love to trap one crunchy, fluffy cat in a pot.",
        "Run, jump, slide and glide. Grab every noodle. And when you hear pots and pans, get ready to pounce.",
    };
    public static readonly string[] Ending = { "The Noodle Snatcher runs off over the hills, clattering all the way.", "Kenzie curls up in the vineyard with a big pile of uncooked noodles. Crunch, crunch, purr.", };
    public static readonly string[] Best = { "The Noodle Snatcher drops his biggest pot, and out pours every last noodle in Italy.", "Kenzie saved all the pasta! The whole country cheers. Bells ring in Rome, and gondolas toot in Venice.", "Even the Noodle Snatcher sniffles. Nobody ever invited me to dinner, he says.", "Kenzie pushes one noodle over to him with a paw. Just one. The rest are for Kenzie.", "Crunch, crunch, purr. You found the best ending. Thank you for playing!" };
    public static readonly string[] HowTo =
    {
        "Hold Right arrow to run. Stereo headphones make everything easier: left is left and right is right.",
        "Every hazard has its own warning sound, then an even beat: tick, tick, bing. Act on the bing.",
        "Two notes going down: a gap. Jump on the bing.",
        "Three notes going down: a wide gap. Jump on the bing and keep holding, and Kenzie glides.",
        "Knocking on wood: a crate, barrel or block. Jump over it.",
        "A swoosh from high to low: something low. Slide with Down arrow. The last beat is a zip, not a bing.",
        "Creatures make their own noises: meatballs squelch, pigeons coo, crabs click and geese honk. Jump on the bing to pounce on them.",
        "A deep wobble is a mushroom. It makes Kenzie woozy and slow. A squeaky sniffle is an onion. It makes him cry and drop two noodles, which you can grab back.",
        "Ringing is a noodle. A higher ring means it is up in the air. Some sit on shelves you can jump onto.",
        "Kenzie's own sound rises as he goes up and falls as he comes down.",
        "Collecting noodles earns power ups for the boss fight. Harder games have more noodles to find. Press C to hear how many more.",
        "A bell is a checkpoint. If you run out of hearts, you lose one of your nine lives and go back to the last bell.",
        "At the end of a level is the Noodle Snatcher's door. You can go back for noodles you missed. Press Enter to go in.",
        "In the fight: a pot rumbling along the ground, jump. A pan whirling through the air, slide. A whistle falling from above, run out of the way. Stamping feet mean he is charging, jump over him.",
        "When he runs out of breath he wobbles and birds tweet. Run to the sound and jump on his hat.",
        "Collect every noodle in all four levels to find the best ending.",
    };
    public static readonly string[] Keys =
    {
        "Left and Right arrow: run.", "Up arrow or Space: jump. Keep holding to glide.", "Down arrow: slide. Hold it to stay low.", "Enter: go through the boss door, or skip a speech.", "F: throw a noodle, if you have the Macaroni Blast.",
        "W: what is ahead.", "N: find the nearest noodle.", "C: count noodles.", "H: hearts and lives.", "P: power ups.", "L: which level, and how far along.", "R: repeat the last thing said.", "Q: quiet the voices.", "Escape: pause.", "F1: this list.", "F11: full screen on or off.",
    };
    public static readonly (string Name, string Sound, double Pan, double Pitch)[] Sounds =
    {
        ("A noodle ahead, on the right", "ting", .6, 1), ("A noodle up in the air", "ting", .6, 1.6), ("Grabbing a noodle", "crunch", 0, 1), ("A power up", "power", 0, 1), ("Checkpoint bell", "bell", 0, 1),
        ("The beat before a hazard", "tick", 0, 1), ("Jump now", "now_jump", 0, 1), ("Slide now", "now_slide", 0, 1), ("Gap ahead", "warn_gap", .5, 1), ("Wide gap ahead, glide", "warn_wide", .5, 1), ("Crate, barrel or block ahead", "warn_crate", .5, 1), ("Something low ahead, slide", "warn_beam", .5, 1),
        ("Mushroom, do not touch", "mushroom", .4, 1), ("Onion, do not touch", "onion", .4, 1), ("Kenzie crying over an onion", "cry", 0, 1), ("Meatball", "mob_shop", .4, 1), ("Pigeon", "mob_rome", .4, 1), ("Crab", "mob_venice", .4, 1), ("Goose", "mob_tuscany", .4, 1), ("Pouncing", "pounce", 0, 1),
        ("The Noodle Snatcher's pots and pans", "clatter", .5, 1), ("He is about to roll a pot", "aim_roll", .5, 1), ("A pot rolling, jump", "rumble", .3, 1), ("He is about to fling a pan", "aim_fling", .5, 1), ("A pan flying, slide", "whirl", .3, 1), ("A pot is going to drop on you, move", "aim_drop", 0, 1), ("He is about to charge", "aim_charge", .5, 1), ("He is dizzy, pounce", "dizzy", .4, 1), ("Landing on his hat", "bong", 0, 1),
        ("Kenzie says hello", "meow", 0, 1), ("Kenzie purring", "purr", 0, 1),
    };
}
