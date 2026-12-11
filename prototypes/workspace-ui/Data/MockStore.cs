// PROTOTYPE — wegwerpcode. Nepdata in de browser. StoreSync bewaart die (IndexedDB) en deelt elke wijziging met
// de andere tabbladen, zodat een deellink in een ander tabblad hetzelfde storyboard ziet. "Data resetten" = opnieuw beginnen.
using System.Text.Json;

namespace Storysoft.Prototype.WorkspaceUi.Data;

public sealed class MockStore
{
    public static DateTime Now => DateTime.Now;

    /// <summary>Verhoog als de seed of de datavorm verandert: bewaarde data van een oudere versie wordt dan vervangen.</summary>
    private const int DataVersion = 1;

    /// <summary>Gaat af na elke wijziging, ook uit een ander tabblad: open schermen tekenen opnieuw.</summary>
    public event Action? Changed;
    /// <summary>Alleen wijzigingen in dít tabblad: die worden bewaard en naar de andere tabbladen gestuurd.</summary>
    public event Action? Edited;

    public void Notify()
    {
        Changed?.Invoke();
        Edited?.Invoke();
    }

    /// <summary>Na het inlezen van een wijziging uit een ander tabblad: alleen opnieuw tekenen, niet terugsturen.</summary>
    public void RaiseChanged() => Changed?.Invoke();

    public List<Organization> Orgs { get; private set; } = [];
    public List<User> Users { get; private set; } = [];
    public List<Membership> Memberships { get; private set; } = [];
    public List<Invite> Invites { get; private set; } = [];
    public List<Customer> Customers { get; private set; } = [];
    public List<Project> Projects { get; private set; } = [];
    public List<Storyboard> Storyboards { get; private set; } = [];

    /// <summary>Geüploade bestanden: id → object-URL in dit tabblad (het bestand zelf staat in IndexedDB).</summary>
    public Dictionary<string, string> MediaUrls { get; } = [];

    /// <summary>Waar de browser het beeld vandaan haalt: "media/{id}" wordt de object-URL, een link blijft een link.</summary>
    public string Url(Media m) =>
        m.Src.StartsWith("media/", StringComparison.Ordinal) && MediaUrls.TryGetValue(m.Src["media/".Length..], out var url) ? url : m.Src;

    public MockStore() => Seed();

    public void Reset()
    {
        MediaUrls.Clear();
        Seed();
        Notify();
    }

    // ── Bewaren en inlezen (StoreSync) ───────────────────────────────────

    public string Export() =>
        JsonSerializer.Serialize(new StoreSnapshot(DataVersion, Orgs, Users, Memberships, Invites, Customers, Projects, Storyboards),
            StoreJson.Default.StoreSnapshot);

    /// <summary>Vervangt alle data door de bewaarde stand. False bij een oudere versie of onleesbare data.</summary>
    public bool TryImport(string json)
    {
        StoreSnapshot? s;
        try { s = JsonSerializer.Deserialize(json, StoreJson.Default.StoreSnapshot); }
        catch (JsonException) { return false; }
        if (s is null || s.Version != DataVersion) return false;
        (Orgs, Users, Memberships, Invites, Customers, Projects, Storyboards) =
            (s.Orgs, s.Users, s.Memberships, s.Invites, s.Customers, s.Projects, s.Storyboards);
        return true;
    }

    public Storyboard? ByShareCode(string code) => Storyboards.FirstOrDefault(s => s.Share?.Code == code);

    public static string NewShareCode() => Guid.NewGuid().ToString("N")[..4] + "-" + Guid.NewGuid().ToString("N")[..4];

    // ── Seed ─────────────────────────────────────────────────────────────

    private static DateTime Ago(double hours) => Now.AddHours(-hours);

    private static Frame F(string subject, string framing, string angle, string camera, int sec, string desc, string audio) => new()
    {
        Subject = subject, Framing = framing, Angle = angle, Camera = camera, Seconds = sec,
        Description = desc, Audio = audio, Hue = ShotCatalog.HueFor(subject) + desc.Length % 13 - 6,
    };

    private static Storyboard Sb(string id, string project, string title, StoryboardStatus status, double hoursAgo, string by, bool vertical, params Frame[] frames) => new()
    {
        Id = id, ProjectId = project, Title = title, Status = status, Vertical = vertical,
        UpdatedAt = Ago(hoursAgo), UpdatedBy = by, Frames = [.. frames],
    };

    private void Seed()
    {
        Orgs =
        [
            new("org-noord", "Studio Noorderlicht", "#e4572e"),
            new("org-lisa", "Lisa on Location", "#9b5de5"),
            new("org-daan", "Daan de Vries", "#2a9d8f"),
        ];

        Users =
        [
            new("daan", "Daan de Vries", "DV", "nl", "#e4572e"),
            new("sophie", "Sophie Martin", "SM", "en", "#3d8bfd"),
            new("jesse", "Jesse Kok", "JK", "nl", "#20a39e", Selectable: false),
            new("lisa", "Lisa Bakker", "LB", "nl", "#9b5de5"),
            new("tom", "Tom Becker", "TB", "de", "#f4a259"),
        ];

        Memberships =
        [
            new("daan", "org-noord", Role.Owner),
            new("daan", "org-daan", Role.Owner),
            new("sophie", "org-noord", Role.Member),
            new("jesse", "org-noord", Role.Member),
            new("tom", "org-noord", Role.Member),
            new("lisa", "org-lisa", Role.Owner),
            new("tom", "org-lisa", Role.Member),
        ];

        Invites = [new("org-noord", "anouk@freelance.example", Ago(30), "Daan de Vries")];

        Customers =
        [
            new() { Id = "c-gans", OrgId = "org-noord", Name = "Brouwerij De Gouden Gans", Contact = "Marieke Smit", Email = "marieke@goudengans.example", Language = "nl", Color = "#d4a017" },
            new() { Id = "c-oranje", OrgId = "org-noord", Name = "Fietsfabriek Oranje", Contact = "Ruben de Jong", Email = "ruben@fietsfabriekoranje.example", Language = "nl", Color = "#f77f00" },
            new() { Id = "c-stride", OrgId = "org-noord", Name = "Stride Lab", Contact = "Jonas Weber", Email = "jonas@stridelab.example", Language = "de", Color = "#ef476f" },
            new() { Id = "c-northwind", OrgId = "org-noord", Name = "Northwind Hotels", Contact = "Emma Clarke", Email = "emma.clarke@northwind.example", Language = "en", Color = "#2a9d8f" },
            new() { Id = "c-linden", OrgId = "org-noord", Name = "Gemeente Lindenburg", Contact = "Fatima El Amrani", Email = "f.elamrani@lindenburg.example", Language = "nl", Color = "#577590" },
            new() { Id = "c-nomad", OrgId = "org-lisa", Name = "Nomad Bags", Contact = "Chloe Martin", Email = "chloe@nomadbags.example", Language = "en", Color = "#264653" },
        ];

        Projects =
        [
            new() { Id = "p-merk", OrgId = "org-noord", CustomerId = "c-gans", Name = "Merkfilm 2027", Date = new(2027, 2, 14), Phase = ProjectPhase.PreProduction },
            new() { Id = "p-proef", OrgId = "org-noord", CustomerId = "c-gans", Name = "Opening proeflokaal", Date = new(2027, 1, 20), Phase = ProjectPhase.Done },
            new() { Id = "p-cargo", OrgId = "org-noord", CustomerId = "c-oranje", Name = "Productvideo E-Cargo", Date = new(2027, 3, 5), Phase = ProjectPhase.PreProduction },
            new() { Id = "p-stride", OrgId = "org-noord", CustomerId = "c-stride", Name = "Voorjaarscampagne 2027", Date = new(2027, 3, 20), Phase = ProjectPhase.PreProduction },
            new() { Id = "p-recruit", OrgId = "org-noord", CustomerId = "c-northwind", Name = "Recruitment campaign 2027", Date = new(2027, 2, 1), Phase = ProjectPhase.PreProduction },
            new() { Id = "p-wijk", OrgId = "org-noord", CustomerId = "c-linden", Name = "Documentaire wijkvernieuwing", Date = new(2027, 4, 30), Phase = ProjectPhase.Idea },
            new() { Id = "p-reel", OrgId = "org-noord", Name = "Showreel 2027", Date = new(2027, 1, 31), Platform = "Vimeo", Phase = ProjectPhase.Idea },

            new() { Id = "p-porto", OrgId = "org-lisa", Name = "Street food Porto", Date = new(2026, 12, 18), Platform = "Instagram", Phase = ProjectPhase.Shoot },
            new() { Id = "p-lisbon", OrgId = "org-lisa", Name = "Lisbon in 48 hours", Date = new(2027, 1, 8), Platform = "YouTube", Phase = ProjectPhase.Edit },
            new() { Id = "p-bag", OrgId = "org-lisa", CustomerId = "c-nomad", Name = "Sponsored: camera bag review", Date = new(2027, 1, 15), Platform = "YouTube", Phase = ProjectPhase.PreProduction },
            new() { Id = "p-packing", OrgId = "org-lisa", Name = "5 packing tips", Date = new(2027, 1, 22), Platform = "TikTok", Phase = ProjectPhase.Idea },
            new() { Id = "p-lapland", OrgId = "org-lisa", Name = "Winter in Lapland", Date = new(2026, 11, 30), Platform = "YouTube", Phase = ProjectPhase.Done },

            new() { Id = "p-marathon", OrgId = "org-daan", Name = "Marathon Rotterdam 2027", Date = new(2027, 4, 11), Platform = "YouTube", Phase = ProjectPhase.PreProduction },
            new() { Id = "p-tri", OrgId = "org-daan", Name = "Triatlon trainingsweek", Date = new(2027, 2, 20), Platform = "Instagram", Phase = ProjectPhase.Idea },
        ];

        var merk = Sb("sb-merk-60", "p-merk", "Hoofdfilm 60s", StoryboardStatus.Shared, 19, "Daan de Vries", false,
            F("place", "ews", "front", "drone", 8, "Polders bij zonsopkomst, mist boven het water. Brouwerij klein aan de horizon.", "Muziek: piano, zacht"),
            F("place", "ws", "front", "track", 7, "Brouwerij van buiten, deuren gaan open, medewerkers lopen naar binnen.", "Muziek bouwt op"),
            F("person", "ms", "side", "handheld", 9, "Brouwmeester bij de koperen ketel, controleert de temperatuur.", "VO: 'Sinds 1897 brouwen we met geduld.'"),
            F("food", "ecu", "front", "static", 5, "Gerst glijdt door handen.", "Geluid: graan ritselt"),
            F("person", "cu", "front", "gimbal", 7, "Gezicht van de brouwmeester, ruikt aan de hop.", "VO: 'Elke batch proeven we zelf.'"),
            F("food", "ws", "top", "static", 9, "Tafel in het proeflokaal van boven: glazen, bitterballen, handen die proosten.", "Geluid: glazen tikken, gelach"),
            F("person", "ms", "ots", "static", 7, "Over de schouder van een gast: bier wordt getapt, schuimkraag.", "VO: 'De Gouden Gans. Tijd voor iets goeds.'"),
            F("product", "ws", "front", "static", 8, "Logo-eindshot op houten achtergrond, gans vliegt over.", "Muziek eindigt, jingle"));
        merk.Share = new() { Code = "gg7k-merk", SharedAt = Ago(19), SharedBy = "Daan de Vries", RecipientName = "Marieke Smit", RecipientEmail = "marieke@goudengans.example", Language = "nl", ViewedAt = Ago(3) };
        merk.Comments.AddRange(
        [
            new("Marieke Smit", true, merk.Frames[2].Id, "Kunnen we hier de oude brouwketel laten zien in plaats van de nieuwe?", Ago(3)) { ResolvedAt = Ago(.6), ResolvedBy = "Daan de Vries" },
            new("Marieke Smit", true, merk.Frames[7].Id, "Mooi! Het logo-eindshot graag iets langer.", Ago(2.8)),
            new("Sophie Martin", false, merk.Frames[2].Id, "The old kettle is in the basement, I can arrange that.", Ago(1)),
            new("Daan de Vries", false, merk.Frames[2].Id, "Goed idee! We filmen de oude ketel in de kelder.", Ago(.6), ToRecipient: true),
        ]);

        var cutdown = Sb("sb-merk-15", "p-merk", "Cutdown 15s", StoryboardStatus.Draft, 5, "Daan de Vries", false,
            F("person", "ms", "side", "handheld", 5, "Brouwmeester bij de ketel.", "VO: 'Sinds 1897…'"),
            F("food", "ws", "top", "static", 5, "Proosten in het proeflokaal.", "Glazen tikken"),
            F("product", "ws", "front", "static", 5, "Logo-eindshot.", "Jingle"));

        var after = Sb("sb-proef-after", "p-proef", "Aftermovie opening", StoryboardStatus.Approved, 24 * 10.9, "Daan de Vries", false,
            F("place", "ews", "front", "drone", 6, "Proeflokaal van bovenaf bij schemer, lichtjes aan.", "Muziek: swing"),
            F("group", "ms", "front", "handheld", 5, "Lint wordt doorgeknipt door de burgemeester.", "Applaus"),
            F("product", "cu", "front", "gimbal", 4, "Eerste glas wordt getapt.", "Geluid: tap, schuim"),
            F("group", "ws", "front", "handheld", 6, "Volle zaal, de band speelt.", "Muziek live"));
        after.Share = new() { Code = "gg2p-open", SharedAt = Ago(24 * 12), SharedBy = "Daan de Vries", RecipientName = "Marieke Smit", RecipientEmail = "marieke@goudengans.example", Language = "nl", ViewedAt = Ago(24 * 11.5), Decision = ShareDecision.Approved, DecidedAt = Ago(24 * 11) };
        after.Comments.Add(new("Marieke Smit", true, null, "Top, goedgekeurd! 🍺", Ago(24 * 11)) { ResolvedAt = Ago(24 * 10.8), ResolvedBy = "Daan de Vries" });

        var demo = Sb("sb-cargo-demo", "p-cargo", "Productdemo 90s", StoryboardStatus.InReview, 2, "Sophie Martin", false,
            F("place", "ews", "front", "drone", 10, "Stad in de ochtend, fietspaden vol.", "Muziek: upbeat elektronisch"),
            F("bike", "ws", "side", "gimbal", 15, "Ouder laadt twee kinderen in de E-Cargo.", "VO: 'Ruimte voor alles wat ertoe doet.'"),
            F("bike", "ecu", "side", "static", 8, "Detail: aandrijving en accu.", "Geluid: klik"),
            F("bike", "ws", "pov", "handheld", 20, "POV van de fietser door de binnenstad.", "Muziek, stadsgeluid"),
            F("product", "cu", "front", "static", 17, "Display toont actieradius 120 km.", "VO: '120 kilometer op één lading.'"),
            F("bike", "ws", "side", "pan", 20, "Fiets parkeert voor de school, logo in beeld.", "VO: 'Fietsfabriek Oranje. Rij mee.'"));
        demo.Comments.Add(new("Jesse Kok", false, demo.Frames[3].Id, "POV-shot misschien met een helmcamera?", Ago(1.5)));

        var teaser = Sb("sb-cargo-teaser", "p-cargo", "Social teaser 9:16", StoryboardStatus.ChangesRequested, 24 * 3, "Daan de Vries", true,
            F("bike", "cu", "front", "handheld", 3, "Fietser kijkt in de lens, wind in het gezicht.", "Muziek: drop"),
            F("bike", "ms", "side", "track", 4, "Fiets rijdt langs de grachten, camera rijdt mee.", "Muziek"),
            F("bike", "ecu", "side", "static", 2, "Oranje kettingblad glinstert in de zon.", "Swoosh"),
            F("product", "ws", "front", "static", 3, "Tekst: 'Rij mee.' + logo.", "Muziek eindigt"));
        teaser.Share = new() { Code = "fo9t-tsr", SharedAt = Ago(24 * 4), SharedBy = "Daan de Vries", RecipientName = "Ruben de Jong", RecipientEmail = "ruben@fietsfabriekoranje.example", Language = "nl", ViewedAt = Ago(24 * 3.3), Decision = ShareDecision.ChangesRequested, DecidedAt = Ago(24 * 3) };
        teaser.Comments.AddRange(
        [
            new("Ruben de Jong", true, teaser.Frames[1].Id, "Graag de oranje kleur van ons logo duidelijker in beeld.", Ago(24 * 3.1)),
            new("Ruben de Jong", true, null, "Verder heel tof. Kan hij voor vrijdag klaar zijn?", Ago(24 * 3.05)) { ResolvedAt = Ago(24 * 2.9), ResolvedBy = "Sophie Martin" },
        ]);

        var tri = Sb("sb-stride-tri", "p-stride", "Triatlon 45s", StoryboardStatus.InReview, 6, "Daan de Vries", false,
            F("place", "ews", "front", "droneReveal", 5, "Zonsopkomst boven het meer, atleten bij de start.", "Muziek: spanning bouwt op"),
            F("swim", "ws", "split", "track", 5, "Zwemmer half boven, half onder water.", "Geluid: water, ademhaling"),
            F("swim", "ws", "top", "droneFollow", 5, "Drone recht boven: zwemmer in open water.", "Muziek"),
            F("bike", "ws", "side", "droneFollow", 6, "Fietser op de dijk, drone volgt.", "Wind, freewheel"),
            F("bike", "ws", "pov", "handheld", 4, "POV over het stuur.", "Hijgen, wind"),
            F("run", "ws", "low", "static", 5, "Loper komt laag in beeld op de weg.", "Voetstappen"),
            F("run", "ecu", "side", "static", 3, "Schoen raakt het asfalt.", "Klap van de zool"),
            F("run", "cu", "front", "gimbal", 5, "Gezicht bij de finish.", "Muziek piek"),
            F("product", "ws", "front", "static", 7, "Logo en de nieuwe schoen.", "VO: 'Stride Lab. Go further.'"));

        var day = Sb("sb-nw-day", "p-recruit", "Day in the life: front desk", StoryboardStatus.Shared, 20, "Sophie Martin", false,
            F("place", "ews", "front", "drone", 6, "Hotel exterior at dawn, the city waking up.", "Music: warm acoustic guitar"),
            F("person", "ms", "front", "handheld", 8, "Receptionist Aisha arrives and greets the night shift.", "Aisha (VO): 'Every day starts with a handover.'"),
            F("person", "ms", "ots", "static", 7, "Over Aisha's shoulder: checking in a family with kids.", "Dialogue, lobby ambience"),
            F("person", "cu", "front", "gimbal", 5, "Aisha smiles and hands over the room keys.", "Aisha (VO): 'You make someone's trip.'"),
            F("group", "ws", "front", "static", 6, "Team photo in the lobby, title 'Join us'.", "Music swells, title card"));
        day.Share = new() { Code = "nw4d-life", SharedAt = Ago(20), SharedBy = "Sophie Martin", RecipientName = "Emma Clarke", RecipientEmail = "emma.clarke@northwind.example", Language = "en" };

        var wijk = Sb("sb-wijk-1", "p-wijk", "Interviews deel 1", StoryboardStatus.Draft, 24 * 6, "Jesse Kok", false,
            F("person", "ms", "front", "static", 40, "Interview bewoner aan de keukentafel.", "Interview, origineel geluid"),
            F("place", "ws", "front", "handheld", 15, "Wandeling door de straat, oude gevels.", "Straatgeluid"),
            F("person", "cu", "front", "static", 25, "Wethouder over de plannen.", "Interview"));

        var porto = Sb("sb-porto-reel", "p-porto", "Reel 30s", StoryboardStatus.InReview, 4, "Lisa Bakker", true,
            F("person", "ms", "front", "handheld", 5, "Lisa at the Mercado do Bolhão entrance.", "Lisa: 'Porto, let's eat!'"),
            F("food", "ecu", "front", "static", 4, "Francesinha sauce being poured.", "Sizzle"),
            F("person", "cu", "front", "handheld", 6, "First bite, big reaction.", "Trending audio"),
            F("food", "ws", "top", "static", 7, "Table full of dishes, overhead.", "Trending audio"),
            F("place", "ws", "front", "gimbal", 8, "Ribeira at night, text: 'Save this for your trip'.", "Trending audio"));
        porto.Comments.AddRange(
        [
            new("Tom Becker", false, porto.Frames[1].Id, "Brauchen wir hier das Makro-Objektiv?", Ago(3)),
            new("Lisa Bakker", false, porto.Frames[1].Id, "Yes, bring the 100mm!", Ago(2)),
        ]);

        var lisMain = Sb("sb-lis-main", "p-lisbon", "Main vlog", StoryboardStatus.Approved, 48, "Lisa Bakker", false,
            F("place", "ews", "front", "drone", 8, "Sunrise over the Alfama rooftops.", "Music: chill lo-fi"),
            F("person", "ms", "front", "handheld", 12, "Lisa walks into frame: 'Bom dia from Lisbon!'", "Lisa to camera"),
            F("food", "ws", "top", "static", 6, "Pastéis de nata on a café table, overhead.", "Café ambience"),
            F("place", "ws", "pov", "handheld", 10, "Riding tram 28 up the hill.", "Tram bell, street sounds"),
            F("person", "cu", "side", "gimbal", 7, "Lisa reacts to the view at the miradouro.", "Lisa: 'Unreal.'"),
            F("place", "ws", "front", "static", 9, "Sunset at the river, outro and subscribe.", "Music, outro VO"));
        lisMain.Comments.Add(new("Tom Becker", false, lisMain.Frames[3].Id, "Den Tram-Shot habe ich in 4K, auch in Zeitlupe.", Ago(47)));

        var shorts = Sb("sb-lis-shorts", "p-lisbon", "Shorts cutdown", StoryboardStatus.Draft, 24, "Tom Becker", true,
            F("person", "cu", "front", "handheld", 3, "'48 hours in Lisbon. Go!'", "Lisa to camera"),
            F("food", "ms", "top", "static", 3, "Pastel de nata, first bite.", "Crunch"),
            F("place", "ws", "pov", "handheld", 4, "Tram 28 rush.", "Tram bell"));

        var bag = Sb("sb-bag", "p-bag", "Gear walkthrough", StoryboardStatus.Shared, 30, "Lisa Bakker", false,
            F("product", "ws", "front", "static", 10, "Desk setup, camera bag in the centre.", "Lisa intro"),
            F("product", "ws", "top", "static", 20, "Flat lay of all the gear.", "Lisa VO"),
            F("product", "ecu", "front", "static", 8, "Logo and zipper details.", "Lisa VO"),
            F("person", "ms", "front", "static", 12, "Lisa to camera: her top 3 picks.", "Lisa to camera"));
        bag.Share = new() { Code = "nb3x-bag", SharedAt = Ago(26), SharedBy = "Lisa Bakker", RecipientName = "Chloe Martin", RecipientEmail = "chloe@nomadbags.example", Language = "en", ViewedAt = Ago(5) };
        bag.Comments.Add(new("Chloe Martin", true, bag.Frames[1].Id, "Love the flat lay! Can the bag be open in this shot?", Ago(5)));

        var lap = Sb("sb-lap", "p-lapland", "Full episode", StoryboardStatus.Approved, 24 * 12, "Lisa Bakker", false,
            F("place", "ews", "front", "drone", 10, "Snowy forest from above, northern lights.", "Music: ambient"),
            F("group", "ws", "side", "static", 8, "Husky sled departs.", "Dogs barking, snow"),
            F("person", "cu", "front", "handheld", 6, "Lisa with frosted eyelashes, laughing.", "Lisa laughing"),
            F("person", "ms", "front", "static", 9, "Inside the glass igloo, sky above.", "Lisa VO"),
            F("place", "ews", "front", "static", 12, "Aurora time-lapse, outro.", "Music, outro"));

        var race = Sb("sb-race", "p-marathon", "Race day vlog", StoryboardStatus.Draft, 8, "Daan de Vries", false,
            F("place", "ews", "front", "drone", 6, "Erasmusbrug bij zonsopkomst, startvak vol lopers.", "Muziek: opbouw"),
            F("group", "ws", "front", "static", 5, "Startschot: duizenden lopers komen in beweging.", "Startschot, gejuich"),
            F("run", "ms", "side", "track", 6, "Ik loop mee in het peloton, camera fietst mee.", "VO: 'Kilometer 1. Rustig blijven.'"),
            F("run", "ecu", "side", "static", 3, "Schoenen op de kasseien.", "Voetstappen"),
            F("run", "ws", "pov", "handheld", 5, "POV over de Erasmusbrug.", "Ademhaling, publiek"),
            F("run", "ws", "back", "droneFollow", 6, "Drone volgt van achteren over de Coolsingel.", "Muziek"),
            F("run", "cu", "front", "gimbal", 5, "Gezicht bij kilometer 35: de man met de hamer.", "VO: 'Hier begint de marathon pas.'"),
            F("run", "ws", "low", "static", 6, "Finish, armen omhoog.", "Muziek piek, gejuich"));

        var trireel = Sb("sb-tri-reel", "p-tri", "Reel: swim, bike, run", StoryboardStatus.Draft, 30, "Daan de Vries", true,
            F("swim", "ws", "uw", "static", 3, "Onder water: borstcrawl in het zwembad.", "Beat"),
            F("swim", "cu", "front", "static", 2, "Ademhaling, recht van voren.", "Beat"),
            F("bike", "ws", "top", "droneFollow", 3, "Drone recht boven op de fietsroute.", "Beat"),
            F("bike", "ms", "back", "gimbal", 3, "Van achteren op de klim.", "Beat"),
            F("run", "ws", "side", "track", 4, "Interval op de baan.", "Beat drop"));

        Storyboards = [merk, cutdown, after, demo, teaser, tri, day, wijk, porto, lisMain, shorts, bag, lap, race, trireel];

        // Notities en concepten (alleen in de seed; bestaande bewaarde data krijgt ze niet, zie NOTES.md).
        merk.ConceptShared = true;
        merk.Concept =
            "<h2>Geduld als smaak</h2>" +
            "<p>Zestig seconden over vakmanschap dat zich niet laat haasten. We volgen de brouwmeester door één dag: van de koude koperen ketel in de ochtend tot het eerste glas in het proeflokaal.</p>" +
            "<h3>Toon</h3>" +
            "<ul><li>Warm en rustig, veel natuurlijk licht</li><li>Close-ups van handen en materiaal: koper, gerst, hop</li><li>Pas muziek vanaf het eerste glas, daarvoor alleen de geluiden van de brouwerij</li></ul>" +
            "<blockquote>Sinds 1897 brouwen we met geduld.</blockquote>" +
            "<h3>Opbouw</h3>" +
            "<ol><li><strong>Ochtend.</strong> De polder en de lege brouwerij komen tot leven.</li><li><strong>Het werk.</strong> Ketel, gerst, proeven: niets gaat snel.</li><li><strong>Avond.</strong> Het proeflokaal loopt vol, er wordt geproost.</li></ol>";
        Projects.First(p => p.Id == "p-merk").Notes =
            "<h2>Merkfilm 2027</h2>" +
            "<p>Doel: het verhaal van De Gouden Gans vertellen voor de nieuwe website en social. Eén hoofdfilm van 60 seconden, plus korte versies voor Instagram.</p>" +
            "<h3>Afspraken met Marieke</h3>" +
            "<ul class=\"todo\"><li data-done=\"\">Moodboard sturen</li><li data-done=\"\">Draaidagen vastleggen: 3 en 4 februari</li><li>Toestemming voor opnames in het proeflokaal (vrijdagavond)</li><li>Muziekrechten regelen</li></ul>" +
            "<h3>Ideeën</h3>" +
            "<ul><li>Timelapse van de ketel, van koud naar kokend</li><li>Oude etiketten uit het archief als overgang tussen de delen</li><li>Laatste shot: het logo op een glas, niet als losse titel</li></ul>";
        Projects.First(p => p.Id == "p-marathon").Notes =
            "<h2>Twaalf weken naar de start</h2>" +
            "<p>Vlogserie over de laatste twaalf weken richting Rotterdam. De race zelf is de finale.</p>" +
            "<ul class=\"todo\"><li data-done=\"\">Route verkennen langs de Erasmusbrug</li><li>Dronevergunning aanvragen voor de Maas</li><li>Borstmount voor de GoPro testen op de lange duurloop</li></ul>" +
            "<blockquote>Hier begint de marathon pas.</blockquote>";
    }
}
