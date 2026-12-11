// PROTOTYPE — wegwerpcode. Datavormen voor de werkruimte; geen echt domeinmodel.
// Beslissingen (zie NOTES.md): één accounttype, klanten optioneel, meerdere organisaties per gebruiker,
// geen rechtenverschil tussen leden, klant bekijkt via deellink, taal kies je bij het delen.
namespace Storysoft.Prototype.WorkspaceUi.Data;

public enum Role { Owner, Member }

public enum StoryboardStatus { Draft, InReview, Shared, ChangesRequested, Approved }

/// <summary>Productiefase van een project. Geldt voor klantwerk én eigen content.</summary>
public enum ProjectPhase { Idea, PreProduction, Shoot, Edit, Done }

public enum ShareDecision { Pending, Approved, ChangesRequested }

public enum MediaKind { Upload, Link, Ai }

public sealed record Organization(string Id, string Name, string Color);

public sealed record User(string Id, string Name, string Initials, string Language, string Color, bool Selectable = true);

public sealed record Membership(string UserId, string OrgId, Role Role);

public sealed record Invite(string OrgId, string Email, DateTime At, string InvitedBy);

public sealed class Customer
{
    public required string Id { get; init; }
    public required string OrgId { get; init; }
    public required string Name { get; set; }
    public string Contact { get; set; } = "";
    public string Email { get; set; } = "";
    /// <summary>Voorkeurstaal; alleen de standaardkeuze bij het delen.</summary>
    public string Language { get; set; } = "nl";
    public string Color { get; set; } = "#577590";
}

public sealed class Project
{
    public required string Id { get; init; }
    public required string OrgId { get; init; }
    /// <summary>Null = eigen project (geen klant).</summary>
    public string? CustomerId { get; init; }
    public required string Name { get; set; }
    public DateOnly? Date { get; set; }
    public string? Platform { get; set; }
    public ProjectPhase Phase { get; set; }
    /// <summary>Ideeën, research en afspraken (opgemaakte tekst, opgeschoond HTML). Alleen voor het team.</summary>
    public string Notes { get; set; } = "";
}

public sealed class Media
{
    public MediaKind Kind { get; init; }
    /// <summary>"media/{id}" voor uploads (in de browser bewaard), een data-URL voor AI, of een externe URL.</summary>
    public required string Src { get; init; }
    public bool IsVideo { get; init; }

    // ── Kadrering (instelbaar in de shot-editor) ──
    /// <summary>Het hele beeld tonen (met balken) in plaats van het kader te vullen en bij te snijden.</summary>
    public bool Whole { get; set; }
    /// <summary>Bij vullen: 1 = precies passend, tot 4 = ingezoomd.</summary>
    public double Zoom { get; set; } = 1;
    /// <summary>Bij vullen: welk punt van het beeld vast blijft staan, in procent (50/50 = midden).</summary>
    public double X { get; set; } = 50;
    public double Y { get; set; } = 50;

    public bool Adjusted => Zoom != 1 || X != 50 || Y != 50;

    /// <summary>Alles wat bepaalt hoe het beeld eruitziet; ongewijzigd = niet opnieuw tekenen.</summary>
    public string Look => $"{Kind}|{Src}|{IsVideo}|{Whole}|{Zoom:0.###}|{X:0.##}|{Y:0.##}";
}

/// <summary>
/// Eén shot. Onderwerp/kader/standpunt/camera zijn sleutels uit <see cref="ShotCatalog"/>; die bepalen de automatische schets.
/// Media (upload/link/AI) vervangt de schets; verwijder je de media, dan komt de schets terug.
/// </summary>
public sealed class Frame
{
    public string Id { get; init; } = Guid.NewGuid().ToString("N")[..8];
    public string Subject { get; set; } = "person";
    public string Framing { get; set; } = "ws";
    public string Angle { get; set; } = "front";
    public string Camera { get; set; } = "static";
    public int Seconds { get; set; } = 4;
    public string Description { get; set; } = "";
    public string Audio { get; set; } = "";
    public int Hue { get; set; } = 35;
    public Media? Media { get; set; }
}

/// <summary>Opmerkingen van het team zijn intern, tenzij <paramref name="ToRecipient"/>: dan ziet de ontvanger van de deellink ze ook.</summary>
public sealed record Comment(string Author, bool FromRecipient, string? FrameId, string Text, DateTime At, bool ToRecipient = false)
{
    public bool VisibleToRecipient => FromRecipient || ToRecipient;

    /// <summary>Feedback van de klant die het team heeft opgepakt. De klant ziet dat bij zijn opmerking.</summary>
    public DateTime? ResolvedAt { get; set; }
    public string? ResolvedBy { get; set; }

    /// <summary>Openstaande feedback: van de klant en nog niet opgepakt. Alleen die telt als "wacht op jou".</summary>
    public bool IsOpen => FromRecipient && ResolvedAt is null;
}

public sealed class ShareInfo
{
    public required string Code { get; init; }
    public DateTime SharedAt { get; set; }
    public string SharedBy { get; set; } = "";
    public string RecipientName { get; set; } = "";
    public string RecipientEmail { get; set; } = "";
    /// <summary>Gekozen bij het delen; bepaalt de taal van de klantweergave.</summary>
    public string Language { get; set; } = "nl";
    public DateTime? ViewedAt { get; set; }
    public ShareDecision Decision { get; set; } = ShareDecision.Pending;
    public DateTime? DecidedAt { get; set; }
}

public sealed class Storyboard
{
    public required string Id { get; init; }
    public required string ProjectId { get; init; }
    public required string Title { get; set; }
    public StoryboardStatus Status { get; set; }
    public bool Vertical { get; set; }
    public List<Frame> Frames { get; init; } = [];
    public ShareInfo? Share { get; set; }
    public List<Comment> Comments { get; init; } = [];
    public DateTime UpdatedAt { get; set; }
    public string UpdatedBy { get; set; } = "";
    /// <summary>Het concept achter de film: idee, toon, verhaallijn (opgemaakte tekst, opgeschoond HTML).</summary>
    public string Concept { get; set; } = "";
    /// <summary>Concept ook tonen op de deellink.</summary>
    public bool ConceptShared { get; set; }

    public int TotalSeconds => Frames.Sum(f => f.Seconds);
    public string Duration => $"{TotalSeconds / 60}:{TotalSeconds % 60:00}";
    public int NumberOf(string? frameId) => Frames.FindIndex(f => f.Id == frameId) + 1;
}
