using System.Text.Json; using KenziesPasta.Game;
namespace KenziesPasta.Data;

public sealed class Settings
{
    public Skill Skill { get; set; } = Skill.Cat;
    public int Speed { get; set; } = 2;           // 0 slowest to 4 fastest, 2 normal
    public bool EdgeHelp { get; set; } = true;
    public bool AutoRun { get; set; }
    public int Hints { get; set; } = 1;           // 0 sounds only, 1 words the first few times, 2 always
    public bool Quips { get; set; } = true;
    public bool Captions { get; set; } = true;
    public bool Signs { get; set; } = true;
    public bool Contrast { get; set; }
    public bool Shake { get; set; } = true;
    public bool FullScreen { get; set; }
    public int MusicVolume { get; set; } = 4;
    public int PlaceVolume { get; set; } = 5;
    public int CueVolume { get; set; } = 8;
    public int EffectsVolume { get; set; } = 7;
    public int VoiceVolume { get; set; } = 9;
    public int VoiceRate { get; set; } = 3;
    public bool SelfVoice { get; set; }
    public string MainVoice { get; set; } = "";
    public string KenzieVoice { get; set; } = "";
    public string SnatcherVoice { get; set; } = "";
    public bool Played { get; set; }
    public static readonly double[] Speeds = { .65, .8, 1, 1.12, 1.25 };
}
/// <summary>How far Kenzie has got: levels beaten and the most noodles brought home from each.</summary>
public sealed class Progress
{
    public int Beaten { get; set; } public int[] Best { get; set; } = new int[4]; /* and how many there were to find that time */ public int[] Of { get; set; } = new int[4]; public bool SeenEnding { get; set; } public bool SeenBest { get; set; }
    public int Noodles => Best.Sum(); public int All(Skill s) => Enumerable.Range(0, 4).Sum(i => Of[i] > 0 ? Of[i] : Level.Count(i + 1, s));
    /// <summary>Every noodle in every level, on any difficulty.</summary>
    public bool Everything => Beaten >= 4 && Enumerable.Range(0, 4).All(i => Of[i] > 0 && Best[i] >= Of[i]);
    /// <summary>Keeps the try that found the bigger share, or as big a share of more noodles. True if this one is a new best.</summary>
    public bool Keep(int level, int got, int of) { int i = level - 1; double was = Of[i] == 0 ? -1 : Best[i] / (double)Of[i], now = got / (double)of; if (now < was || now == was && of <= Of[i]) return false; Best[i] = got; Of[i] = of; return true; }
}
/// <summary>Saved progress and settings, as plain JSON in Documents\Kenzie's Pasta Adventure.</summary>
public static class Store
{
    public static string Folder { get; set; } = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Kenzie's Pasta Adventure");
    private static readonly JsonSerializerOptions Opt = new() { WriteIndented = true };
    public static T? Load<T>(string name) where T : class
    {
        string f = Path.Combine(Folder, name + ".json"); try { return File.Exists(f) ? JsonSerializer.Deserialize<T>(File.ReadAllText(f)) : null; }
        catch { try { File.Move(f, f + ".damaged", true); } catch { } return null; } // keep the unreadable file so nothing is lost, but let the game start
    }
    public static void Save<T>(string name, T value) { Directory.CreateDirectory(Folder); string f = Path.Combine(Folder, name + ".json"), tmp = f + ".tmp"; File.WriteAllText(tmp, JsonSerializer.Serialize(value, Opt)); File.Move(tmp, f, true); }
}
