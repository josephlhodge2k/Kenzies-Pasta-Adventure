namespace KenziesPasta.Game;

public enum Skill { Kitten, Cat, Tiger }
/// <summary>Who is talking. Info and Call cut in; Coach and the characters wait their turn, and are dropped if they get old.</summary>
public enum Say { Info, Call, Coach, Story, Kenzie, Snatcher }
public enum Key { Enter, Noodle, Count, Hearts, Ahead, Nearest, Powers, Where }
public enum Move { Idle, Run, Jump, Fall, Glide, Slide, Hurt }
public enum Hazard { Gap, WideGap, Crate, Beam, Mob, Mushroom, Onion }
public enum Phase { Running, AtDoor, Boss, Won, Lost }

/// <summary>Everything the game needs from the sound system. Tests use a stand-in that only listens.</summary>
public interface IGameAudio
{
    void Play(string name, double pan = 0, double gain = 1, double pitch = 1);
    /// <summary>A steady sound attached to something that moves. Call it every tick; it stops when the calls stop.</summary>
    void Loop(string id, string sound, double pan, double gain, double pitch = 1);
    void Speak(string text, Say who);
    bool Talking { get; }
    /// <summary>0 is normal; 1 makes the whole world wobble, for mushrooms.</summary>
    double Woozy { set; }
}

public sealed class Input { public bool Left, Right, Jump, Down; public bool JumpHit, DownHit; public readonly List<Key> Pressed = new(); public void Clear() { JumpHit = DownHit = false; Pressed.Clear(); } }

public sealed class Options
{
    public Skill Skill = Skill.Cat; public bool EdgeHelp = true, AutoRun; public int Hints = 1; /* 0 sounds only, 1 words the first few times, 2 always */ public int Seed = 1; public double Speed = 1; public bool Quips = true;
}

public sealed class Gap { public double X0, X1; public bool Wide => X1 - X0 > 4; }
public sealed class Crate { public double X, W = 1.1, H = 1.1; }
public sealed class Beam { public double X0, X1; public const double Bottom = .62; }
public sealed class Shelf { public double X0, X1, Y; }
public sealed class Noodle { public double X, Y; public int Shape; public bool Got, Dropped; public double Age; }
public sealed class Mob { public double X, Home, Range, V = -.8; public bool Out; public double OutFor; }
public sealed class Yuck { public double X, Y; public bool Onion, Out; public double Sleep; }
public sealed class Bell { public double X; public bool Rung; }
public sealed class Ambush { public double X; public bool Done; }
public sealed class Sign { public double X; public string Text = ""; public bool Read; }
public sealed class Shot { public string Kind = "pot"; public double X, Y, V, T, Land; public bool Gone, Mine; public int Ticks; }
/// <summary>A little burst for the eyes: sparkles, crumbs, stars or floating words.</summary>
public sealed class Puff { public double X, Y, VX, VY, T, Life = .6; public string Kind = "spark", Text = ""; }
