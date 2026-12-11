// PROTOTYPE — wegwerpcode. Wat de werkruimte nodig heeft: wie is ingelogd, in welke organisatie,
// vertalingen in de accounttaal, queries op de nepdata en stub-mutaties (alleen in geheugen).
using System.Globalization;

namespace Storysoft.Prototype.WorkspaceUi.Data;

public sealed class Workspace(MockStore store, User user, Organization org)
{
    public MockStore Store => store;
    public User User => user;
    public Organization Org => org;

    /// <summary>De UI-taal volgt de taal van het gebruikersaccount.</summary>
    public string Lang => user.Language;
    public CultureInfo Culture => CultureFor(Lang);

    public string T(string key) => Texts.Get(Lang, key);
    public string T(string key, params object[] args) => string.Format(Culture, Texts.Get(Lang, key), args);

    // ── Organisaties en leden ────────────────────────────────────────────
    public static List<Organization> OrgsOf(MockStore s, User u) =>
        s.Memberships.Where(m => m.UserId == u.Id).Select(m => s.Orgs.First(o => o.Id == m.OrgId)).ToList();

    public List<Organization> MyOrgs => OrgsOf(store, user);
    public List<(User User, Role Role)> Members =>
        store.Memberships.Where(m => m.OrgId == org.Id).Select(m => (store.Users.First(u => u.Id == m.UserId), m.Role)).ToList();
    public List<Invite> Invites => store.Invites.Where(i => i.OrgId == org.Id).ToList();
    public int MemberCount(Organization o) => store.Memberships.Count(m => m.OrgId == o.Id);

    // ── Klanten, projecten, storyboards ──────────────────────────────────
    public List<Customer> Customers => store.Customers.Where(c => c.OrgId == org.Id).ToList();
    public List<Project> ProjectsOf(Customer c) => store.Projects.Where(p => p.CustomerId == c.Id).OrderBy(p => p.Date).ToList();
    public List<Project> OwnProjects => store.Projects.Where(p => p.OrgId == org.Id && p.CustomerId is null).OrderBy(p => p.Date).ToList();
    public List<Project> AllProjects => store.Projects.Where(p => p.OrgId == org.Id).ToList();
    public List<Storyboard> StoryboardsOf(Project p) => store.Storyboards.Where(s => s.ProjectId == p.Id).ToList();
    public List<Storyboard> StoryboardsOf(Customer c) => ProjectsOf(c).SelectMany(StoryboardsOf).ToList();
    public List<Storyboard> AllStoryboards => AllProjects.SelectMany(StoryboardsOf).ToList();
    public Project ProjectOf(Storyboard sb) => store.Projects.First(p => p.Id == sb.ProjectId);
    public Customer? CustomerOf(Project p) => p.CustomerId is null ? null : store.Customers.First(c => c.Id == p.CustomerId);
    public Customer? CustomerOf(Storyboard sb) => CustomerOf(ProjectOf(sb));
    public User? UserByName(string name) => store.Users.FirstOrDefault(u => u.Name == name);

    /// <summary>Wat op jou wacht: gevraagde wijzigingen en nieuwe reacties van ontvangers.</summary>
    public List<(Storyboard Sb, string Reason)> Attention =>
        AllStoryboards.Select(sb => sb.Status == StoryboardStatus.ChangesRequested
                ? (sb, T("att.changes", sb.Share?.RecipientName ?? ""))
                : sb.Comments.Any(c => c.IsOpen)
                    ? (sb, T("att.comments", sb.Comments.Count(c => c.IsOpen)))
                    : (sb, ""))
            .Where(x => x.Item2 != "")
            .ToList();

    // ── Opmaak ───────────────────────────────────────────────────────────
    public string Date(DateOnly? d) => d?.ToString("d MMM yyyy", Culture) ?? "—";
    public string Ago(DateTime t) => AgoIn(Lang, t);

    public static string AgoIn(string lang, DateTime t)
    {
        var span = MockStore.Now - t;
        if (span.TotalMinutes < 1) return Texts.Get(lang, "ago.now");
        if (span.TotalMinutes < 60) return string.Format(Texts.Get(lang, "ago.minutes"), (int)span.TotalMinutes);
        if (span.TotalHours < 24) return string.Format(Texts.Get(lang, "ago.hours"), (int)span.TotalHours);
        if ((int)span.TotalDays == 1) return Texts.Get(lang, "ago.day");
        return string.Format(Texts.Get(lang, "ago.days"), (int)span.TotalDays);
    }

    public string Greeting => T(DateTime.Now.Hour switch { < 12 => "home.morning", < 18 => "home.afternoon", _ => "home.evening" }, user.Name.Split(' ')[0]);

    public static CultureInfo CultureFor(string lang) => CultureInfo.GetCultureInfo(lang switch
    {
        "nl" => "nl-NL",
        "de" => "de-DE",
        _ => "en-GB",
    });

    public static readonly string[] Languages = ["nl", "en", "de"];

    public static string LanguageName(string lang) => lang switch
    {
        "nl" => "Nederlands",
        "de" => "Deutsch",
        _ => "English",
    };

    public static string InitialsOf(string name) =>
        string.Concat(name.Split(' ', StringSplitOptions.RemoveEmptyEntries).Where(p => char.IsUpper(p[0])).Take(2).Select(p => p[0]));

    public static string StatusClass(StoryboardStatus s) => s switch
    {
        StoryboardStatus.Draft => "st-draft",
        StoryboardStatus.InReview => "st-review",
        StoryboardStatus.Shared => "st-shared",
        StoryboardStatus.ChangesRequested => "st-changes",
        _ => "st-approved",
    };

    public string Status(StoryboardStatus s) => T("status." + s);
    public string Phase(ProjectPhase p) => T("phase." + p);
    public string RoleName(Role r) => T("role." + r);
    public string Subject(string k) => T("subject." + k);
    public string Framing(string k) => T("framing." + k);
    public string Angle(string k) => T("angle." + k);
    public string Camera(string k) => T("cam." + k);
    public string ShotLine(Frame f) => $"{Subject(f.Subject)} · {Framing(f.Framing)} · {Angle(f.Angle)}";

    /// <summary>Eén regel over de deelstatus: gedeeld/bekeken/goedgekeurd/wijzigingen gevraagd.</summary>
    public string ShareLine(ShareInfo s) => s.Decision switch
    {
        ShareDecision.Approved => T("shareline.approved", s.RecipientName, Ago(s.DecidedAt ?? s.SharedAt)),
        ShareDecision.ChangesRequested => T("shareline.changes", s.RecipientName, Ago(s.DecidedAt ?? s.SharedAt)),
        _ => s.ViewedAt is { } v ? T("shareline.viewed", s.RecipientName, Ago(v)) : T("shareline.notViewed", s.RecipientName),
    };

    // ── Stub-mutaties (alleen in geheugen) ───────────────────────────────
    private static readonly string[] Palette = ["#d4a017", "#f77f00", "#2a9d8f", "#577590", "#ef476f", "#264653", "#8338ec", "#06a77d"];

    public void Touch(Storyboard sb)
    {
        sb.UpdatedAt = MockStore.Now;
        sb.UpdatedBy = user.Name;
        store.Notify();
    }

    public Customer AddCustomer(string name, string contact, string email, string lang)
    {
        var c = new Customer
        {
            Id = "c-" + Guid.NewGuid().ToString("N")[..6], OrgId = org.Id, Name = name.Trim(), Contact = contact.Trim(),
            Email = email.Trim(), Language = lang, Color = Palette[store.Customers.Count % Palette.Length],
        };
        store.Customers.Add(c);
        store.Notify();
        return c;
    }

    public Project AddProject(Customer? c, string name, DateOnly? date, string? platform)
    {
        var p = new Project
        {
            Id = "p-" + Guid.NewGuid().ToString("N")[..6], OrgId = org.Id, CustomerId = c?.Id, Name = name.Trim(),
            Date = date, Platform = string.IsNullOrWhiteSpace(platform) ? null : platform, Phase = ProjectPhase.Idea,
        };
        store.Projects.Add(p);
        store.Notify();
        return p;
    }

    public Storyboard AddStoryboard(Project p, string title, bool vertical)
    {
        var sb = new Storyboard
        {
            Id = "sb-" + Guid.NewGuid().ToString("N")[..6], ProjectId = p.Id, Title = title.Trim(), Vertical = vertical,
            Status = StoryboardStatus.Draft, UpdatedAt = MockStore.Now, UpdatedBy = user.Name,
            Frames = [new Frame { Subject = "place", Framing = "ews", Angle = "front", Camera = "drone", Hue = ShotCatalog.HueFor("place") }],
        };
        store.Storyboards.Add(sb);
        store.Notify();
        return sb;
    }

    public Frame AddFrame(Storyboard sb)
    {
        var last = sb.Frames.LastOrDefault();
        var f = new Frame
        {
            Subject = last?.Subject ?? "person", Framing = "ws", Angle = "front", Camera = "static",
            Hue = ShotCatalog.HueFor(last?.Subject ?? "person"),
        };
        sb.Frames.Add(f);
        Touch(sb);
        return f;
    }

    public void RemoveFrame(Storyboard sb, Frame f)
    {
        sb.Frames.Remove(f);
        sb.Comments.RemoveAll(c => c.FrameId == f.Id);
        Touch(sb);
    }

    public void MoveFrame(Storyboard sb, string frameId, int toIndex)
    {
        var f = sb.Frames.FirstOrDefault(x => x.Id == frameId);
        if (f is null) return;
        sb.Frames.Remove(f);
        sb.Frames.Insert(Math.Clamp(toIndex, 0, sb.Frames.Count), f);
        Touch(sb);
    }

    public void SetStatus(Storyboard sb, StoryboardStatus s)
    {
        sb.Status = s;
        Touch(sb);
    }

    public void SetPhase(Project p, ProjectPhase phase)
    {
        if (p.Phase == phase) return;
        p.Phase = phase;
        store.Notify();
    }

    public void SetNotes(Project p, string html)
    {
        if (p.Notes == html) return;
        p.Notes = html;
        store.Notify();
    }

    public void SetConcept(Storyboard sb, string html)
    {
        if (sb.Concept == html) return;
        sb.Concept = html;
        Touch(sb);
    }

    public void ShareConcept(Storyboard sb, bool on)
    {
        sb.ConceptShared = on;
        Touch(sb);
    }

    public void Share(Storyboard sb, string name, string email, string lang)
    {
        sb.Share = new ShareInfo
        {
            Code = MockStore.NewShareCode(), SharedAt = MockStore.Now, SharedBy = user.Name,
            RecipientName = name.Trim(), RecipientEmail = email.Trim(), Language = lang,
        };
        sb.Status = StoryboardStatus.Shared;
        Touch(sb);
    }

    /// <summary>Na gevraagde wijzigingen: dezelfde link, opnieuw ter beoordeling.</summary>
    public void Reshare(Storyboard sb)
    {
        if (sb.Share is null) return;
        sb.Share.SharedAt = MockStore.Now;
        sb.Share.SharedBy = user.Name;
        sb.Share.Decision = ShareDecision.Pending;
        sb.Share.DecidedAt = null;
        sb.Share.ViewedAt = null;
        sb.Status = StoryboardStatus.Shared;
        Touch(sb);
    }

    public void StopSharing(Storyboard sb)
    {
        sb.Share = null;
        sb.Status = StoryboardStatus.InReview;
        Touch(sb);
    }

    public void AddComment(Storyboard sb, string? frameId, string text, bool toRecipient)
    {
        if (string.IsNullOrWhiteSpace(text)) return;
        sb.Comments.Add(new Comment(user.Name, false, frameId, text.Trim(), MockStore.Now, toRecipient && sb.Share is not null));
        store.Notify();
    }

    /// <summary>Feedback van de klant markeren als opgepakt; de klant ziet dat via de deellink.</summary>
    public void Resolve(Comment c)
    {
        if (!c.FromRecipient) return;
        c.ResolvedAt = MockStore.Now;
        c.ResolvedBy = user.Name;
        store.Notify();
    }

    public void Reopen(Comment c)
    {
        c.ResolvedAt = null;
        c.ResolvedBy = null;
        store.Notify();
    }

    public void UpdateCustomer(Customer c, string name, string contact, string email, string lang)
    {
        if (!string.IsNullOrWhiteSpace(name)) c.Name = name.Trim();
        c.Contact = contact.Trim();
        c.Email = email.Trim();
        c.Language = lang;
        store.Notify();
    }

    public Frame Duplicate(Storyboard sb, Frame f)
    {
        var copy = new Frame
        {
            Subject = f.Subject, Framing = f.Framing, Angle = f.Angle, Camera = f.Camera, Seconds = f.Seconds,
            Description = f.Description, Audio = f.Audio, Hue = f.Hue, Media = f.Media,
        };
        sb.Frames.Insert(sb.Frames.IndexOf(f) + 1, copy);
        Touch(sb);
        return copy;
    }

    public void InviteMember(string email)
    {
        if (string.IsNullOrWhiteSpace(email)) return;
        store.Invites.Add(new Invite(org.Id, email.Trim(), MockStore.Now, user.Name));
        store.Notify();
    }
}

/// <summary>Wat de ontvanger via de deellink kan doen (zonder account).</summary>
public static class ShareActions
{
    public static void MarkViewed(MockStore store, Storyboard sb)
    {
        if (sb.Share is null || sb.Share.ViewedAt is not null) return;
        sb.Share.ViewedAt = MockStore.Now;
        store.Notify();
    }

    public static void Comment(MockStore store, Storyboard sb, string? frameId, string text)
    {
        if (sb.Share is null || string.IsNullOrWhiteSpace(text)) return;
        sb.Comments.Add(new Comment(sb.Share.RecipientName, true, frameId, text.Trim(), MockStore.Now));
        store.Notify();
    }

    public static void Decide(MockStore store, Storyboard sb, ShareDecision decision)
    {
        if (sb.Share is null) return;
        sb.Share.Decision = decision;
        sb.Share.DecidedAt = decision == ShareDecision.Pending ? null : MockStore.Now;
        sb.Status = decision switch
        {
            ShareDecision.Approved => StoryboardStatus.Approved,
            ShareDecision.ChangesRequested => StoryboardStatus.ChangesRequested,
            _ => StoryboardStatus.Shared,
        };
        store.Notify();
    }
}
