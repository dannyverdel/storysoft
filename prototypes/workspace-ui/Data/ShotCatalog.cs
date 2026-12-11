// PROTOTYPE — wegwerpcode. De shotbibliotheek: vier keuzelijsten per shot.
// Uitbreiden = sleutel hier toevoegen, vertaling in Texts.cs, en (voor onderwerpen) een tekening in Sketch.cs.
namespace Storysoft.Prototype.WorkspaceUi.Data;

public static class ShotCatalog
{
    public static readonly string[] Subjects = ["run", "bike", "swim", "person", "group", "product", "food", "place"];

    public static readonly string[] Framings = ["ews", "ws", "ms", "cu", "ecu"];

    private static readonly string[] BaseAngles = ["front", "side", "back", "low", "high", "top", "pov"];

    public static readonly string[] Cameras =
        ["static", "pan", "tilt", "track", "handheld", "gimbal", "zoom", "drone", "droneFollow", "droneOrbit", "droneReveal"];

    /// <summary>Standpunten die bij een onderwerp passen (zwemmen heeft onder water en half-half).</summary>
    public static string[] AnglesFor(string subject) => subject switch
    {
        "swim" => [.. BaseAngles, "uw", "split"],
        "person" or "group" => [.. BaseAngles, "ots"],
        _ => BaseAngles,
    };

    public static int HueFor(string subject) => subject switch
    {
        "run" => 22,
        "bike" => 210,
        "swim" => 195,
        "person" => 32,
        "group" => 40,
        "product" => 265,
        "food" => 14,
        _ => 150,
    };

    public static bool IsDrone(string camera) => camera.StartsWith("drone", StringComparison.Ordinal);

    /// <summary>Snelkeuzes: veelgebruikte combinaties, vooral voor sport. Eén klik zet alle vier de keuzes.</summary>
    public sealed record Preset(string Key, string Subject, string Framing, string Angle, string Camera);

    public static readonly Preset[] Presets =
    [
        new("droneBike", "bike", "ws", "side", "droneFollow"),
        new("povBike", "bike", "ws", "pov", "handheld"),
        new("chainring", "bike", "ecu", "side", "static"),
        new("lowRun", "run", "ws", "low", "static"),
        new("trackRun", "run", "ms", "side", "track"),
        new("shoe", "run", "ecu", "side", "static"),
        new("finish", "run", "cu", "front", "gimbal"),
        new("uwSwim", "swim", "ws", "uw", "static"),
        new("splitSwim", "swim", "ws", "split", "track"),
        new("droneSwim", "swim", "ws", "top", "droneFollow"),
        new("orbit", "place", "ews", "front", "droneOrbit"),
        new("interview", "person", "ms", "front", "static"),
        new("flatlay", "food", "ws", "top", "static"),
    ];

    /// <summary>Prompt voor een AI-schets, in het Engels (werkt het best), opgebouwd uit dezelfde keuzes als de automatische schets.</summary>
    public static string AiPrompt(Frame f, bool vertical)
    {
        string En(string key) => Texts.Get("en", key).ToLowerInvariant();
        var scene = string.IsNullOrWhiteSpace(f.Description) ? "" : $" Scene: {f.Description.Trim()}";
        return "Single storyboard frame for a film shoot, drawn as a loose black pencil sketch on off-white paper, " +
               "simple light grey shading, clean composition, no text, no captions, no frame border. " +
               $"Shot: {En("framing." + f.Framing)} of {En("subject." + f.Subject)}, camera angle: {En("angle." + f.Angle)}, " +
               $"camera movement: {En("cam." + f.Camera)} (indicate the movement with one thin red arrow).{scene} " +
               $"Aspect ratio {(vertical ? "9:16, vertical" : "16:9, horizontal")}.";
    }
}
