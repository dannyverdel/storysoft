// PROTOTYPE — wegwerpcode. Automatische storyboard-schets, opgebouwd uit bouwstenen:
// een figuur per onderwerp (loper, fietser, zwemmer, persoon, groep, product, eten, locatie) in een pose
// voor het standpunt, geschaald naar het kader, met een omgeving eromheen en rode markeringen voor de camera.
// Figuren worden getekend in een eigen assenstelsel (voeten op y=0, omhoog is negatief) en daarna geplaatst.
using System.Globalization;
using System.Text;
using Microsoft.AspNetCore.Components;

namespace Storysoft.Prototype.WorkspaceUi.Data;

public static class Sketch
{
    private const string Ink = "#2b2b2b";
    private const string Skin = "rgba(255,255,255,.62)";
    private const string Dark = "rgba(40,36,32,.62)";
    private const string Shade = "rgba(40,36,32,.14)";
    private const string Red = "#c0392b";

    private static string N(double v) => v.ToString("0.##", CultureInfo.InvariantCulture);

    // Een schets hangt alleen af van deze velden. Opbouwen kost in de browser (WebAssembly) al snel een paar ms per stuk,
    // en een pagina tekent er tientallen bij elke wijziging; daarom één keer opbouwen en daarna hergebruiken.
    // Dezelfde string-instantie helpt Blazor ook: die ziet meteen dat er niets veranderd is.
    private static readonly Dictionary<(string Id, int Hue, string Subject, string Angle, string Framing, string Camera, bool Vertical), MarkupString> Cache = [];

    public static MarkupString Svg(Frame f, bool vertical)
    {
        var key = (f.Id, f.Hue, f.Subject, f.Angle, f.Framing, f.Camera, vertical);
        if (Cache.TryGetValue(key, out var svg)) return svg;
        if (Cache.Count >= 600) Cache.Clear(); // de shotbibliotheek toont er duizenden; geheugen begrenzen
        return Cache[key] = new MarkupString(Render(f, vertical));
    }

    public static string Render(Frame f, bool vertical)
    {
        // Stabiel id per shot + kleur: dezelfde schets levert dezelfde markup op, dus Blazor hoeft niets te vervangen.
        var c = new Canvas(vertical ? 90 : 160, vertical ? 160 : 90, $"k{f.Id}{f.Hue}", f.Hue);
        var subject = ShotCatalog.Subjects.Contains(f.Subject) ? f.Subject : "person";
        var angle = ShotCatalog.AnglesFor(subject).Contains(f.Angle) ? f.Angle : "front";

        if (angle == "top") Top(c, subject, f.Framing);
        else if (angle == "pov") Pov(c, subject);
        else if (f.Framing == "ecu") Detail(c, subject);
        else if (angle == "ots") OverShoulder(c, subject);
        else Scene(c, subject, f.Framing, angle);

        CameraMarks(c, f.Camera, angle);
        return c.Close();
    }

    // ═══ Tekenvlak ═══════════════════════════════════════════════════════

    private static string Style(string? fill, double sw, bool dash, double op, bool noStroke)
    {
        var s = $" fill=\"{fill ?? "none"}\"";
        if (noStroke) return s + " stroke=\"none\"";
        s += $" stroke-width=\"{N(sw)}\"";
        if (dash) s += $" stroke-dasharray=\"{N(sw * 2.2)} {N(sw * 2)}\"";
        if (op < 1) s += $" stroke-opacity=\"{N(op * .78)}\"";
        return s;
    }

    private sealed class Canvas
    {
        public readonly double W, H, M;
        public readonly string Id;
        private readonly StringBuilder sb = new();

        public Canvas(double w, double h, string id, int hue)
        {
            W = w; H = h; M = Math.Min(w, h); Id = id;
            sb.Append($"<svg viewBox=\"0 0 {N(w)} {N(h)}\" xmlns=\"http://www.w3.org/2000/svg\" preserveAspectRatio=\"xMidYMid slice\" role=\"img\">");
            sb.Append($"<defs><linearGradient id=\"{id}g\" x1=\"0\" y1=\"0\" x2=\"0\" y2=\"1\"><stop offset=\"0\" stop-color=\"hsl({hue},48%,91%)\"/><stop offset=\"1\" stop-color=\"hsl({hue},34%,75%)\"/></linearGradient>");
            sb.Append($"<marker id=\"{id}a\" viewBox=\"0 0 10 10\" refX=\"8\" refY=\"5\" markerWidth=\"5\" markerHeight=\"5\" orient=\"auto-start-reverse\"><path d=\"M0,0 L10,5 L0,10 z\" fill=\"{Red}\"/></marker></defs>");
            sb.Append($"<rect width=\"{N(w)}\" height=\"{N(h)}\" fill=\"url(#{id}g)\"/>");
            sb.Append($"<g fill=\"none\" stroke=\"{Ink}\" stroke-opacity=\".78\" stroke-width=\"1.1\" stroke-linecap=\"round\" stroke-linejoin=\"round\">");
        }

        public void Line(double x1, double y1, double x2, double y2, double w = 1.1, double op = 1, bool dash = false) =>
            sb.Append($"<line x1=\"{N(x1)}\" y1=\"{N(y1)}\" x2=\"{N(x2)}\" y2=\"{N(y2)}\"{Style(null, w, dash, op, false)}/>");

        public void Path(string d, string? fill = null, double w = 1.1, double op = 1, bool dash = false, bool noStroke = false) =>
            sb.Append($"<path d=\"{d}\"{Style(fill, w, dash, op, noStroke)}/>");

        public void Circle(double x, double y, double r, string? fill = null, double w = 1.1, bool noStroke = false) =>
            sb.Append($"<circle cx=\"{N(x)}\" cy=\"{N(y)}\" r=\"{N(r)}\"{Style(fill, w, false, 1, noStroke)}/>");

        public void Ellipse(double x, double y, double rx, double ry, string? fill = null, double w = 1.1, bool noStroke = false) =>
            sb.Append($"<ellipse cx=\"{N(x)}\" cy=\"{N(y)}\" rx=\"{N(rx)}\" ry=\"{N(ry)}\"{Style(fill, w, false, 1, noStroke)}/>");

        public void Rect(double x, double y, double w, double h, string? fill = null, double sw = 1.1, bool noStroke = false, double op = 1) =>
            sb.Append($"<rect x=\"{N(x)}\" y=\"{N(y)}\" width=\"{N(w)}\" height=\"{N(h)}\"{Style(fill, sw, false, op, noStroke)}/>");

        public void Arrow(string d, double w = 1.5) =>
            sb.Append($"<path d=\"{d}\" fill=\"none\" stroke=\"{Red}\" stroke-opacity=\"1\" stroke-width=\"{N(w)}\" marker-end=\"url(#{Id}a)\"/>");

        public void RedPath(string d, string? fill = null, double w = 1.2) =>
            sb.Append($"<path d=\"{d}\" fill=\"{fill ?? "none"}\" stroke=\"{Red}\" stroke-opacity=\"1\" stroke-width=\"{N(w)}\"/>");

        public void Place(Fig f, double tx, double ty, double sc) =>
            sb.Append($"<g transform=\"translate({N(tx)} {N(ty)}) scale({N(sc)})\">{f.Render(1.1 / sc)}</g>");

        /// <summary>Golvende waterlijn met water eronder.</summary>
        public void WaterBelow(double y, double opacity = .3)
        {
            Rect(0, y, W, H - y, $"hsla(198,70%,42%,{N(opacity)})", noStroke: true);
            Path(Waves(0, W, y, M * .05, M * .018), w: 1);
        }

        public string Close()
        {
            sb.Append("</g></svg>");
            return sb.ToString();
        }
    }

    private static string Waves(double x0, double x1, double y, double step, double amp)
    {
        var sb = new StringBuilder($"M {N(x0)},{N(y)}");
        for (var x = x0; x < x1; x += step)
            sb.Append($" q {N(step / 2)},{N(-amp)} {N(step)},0");
        return sb.ToString();
    }

    /// <summary>Een figuur in eigen coördinaten; lijndikte wordt bij plaatsen gecorrigeerd zodat alle lijnen even dik ogen.</summary>
    private sealed class Fig
    {
        private readonly List<Func<double, string>> els = [];
        public double X0, Y0, X1, Y1;
        public double HeadX, HeadY, HeadR = 8, WaistY, FocusX;
        public double? WaterY;

        public Fig Box(double x0, double y0, double x1, double y1) { X0 = x0; Y0 = y0; X1 = x1; Y1 = y1; return this; }
        public Fig Head(double x, double y, double r) { HeadX = x; HeadY = y; HeadR = r; FocusX = x; return this; }
        public Fig Waist(double y) { WaistY = y; return this; }
        public Fig Focus(double x) { FocusX = x; return this; }
        public Fig Water(double y) { WaterY = y; return this; }

        public void P(string d, string? fill = null, double w = 1.15, bool dash = false, double op = 1) =>
            els.Add(u => $"<path d=\"{d}\"{Style(fill, w * u, dash, op, false)}/>");

        public void C(double x, double y, double r, string? fill = null, double w = 1.15, bool noStroke = false) =>
            els.Add(u => $"<circle cx=\"{N(x)}\" cy=\"{N(y)}\" r=\"{N(r)}\"{Style(fill, w * u, false, 1, noStroke)}/>");

        public void E(double x, double y, double rx, double ry, string? fill = null, double w = 1.15, bool noStroke = false) =>
            els.Add(u => $"<ellipse cx=\"{N(x)}\" cy=\"{N(y)}\" rx=\"{N(rx)}\" ry=\"{N(ry)}\"{Style(fill, w * u, false, 1, noStroke)}/>");

        public void R(double x, double y, double w, double h, string? fill = null, double sw = 1.15) =>
            els.Add(u => $"<rect x=\"{N(x)}\" y=\"{N(y)}\" width=\"{N(w)}\" height=\"{N(h)}\"{Style(fill, sw * u, false, 1, false)}/>");

        public void Sub(Fig child, double dx, double dy, double s) =>
            els.Add(u => $"<g transform=\"translate({N(dx)} {N(dy)}) scale({N(s)})\">{child.Render(u / s)}</g>");

        public string Render(double u) => string.Concat(els.Select(e => e(u)));
    }

    // ═══ Figuren (zijaanzicht kijkt naar rechts) ═════════════════════════

    private static Fig PersonFront(bool face)
    {
        var f = new Fig();
        f.C(0, -91, 8, Skin);
        if (face)
        {
            f.C(-3, -92, .9, Ink, noStroke: true); f.C(3, -92, .9, Ink, noStroke: true);
            f.P("M -3,-87.5 Q 0,-85.5 3,-87.5");
            f.P("M -8,-93 Q -7,-100 0,-100 Q 7,-100 8,-93 Q 4,-97 0,-97 Q -4,-97 -8,-93 Z", Dark);
        }
        else f.P("M -8,-91 Q -8,-100 0,-100 Q 8,-100 8,-91 Q 8,-86 0,-85 Q -8,-86 -8,-91 Z", Dark);
        f.P("M -12,-79 L 12,-79 L 9,-46 L -9,-46 Z", Skin);
        f.P("M -12,-78 L -16,-61 L -15,-47"); f.P("M 12,-78 L 16,-61 L 15,-47");
        f.P("M -6,-46 L -7,-23 L -7,-1 L -11,0"); f.P("M 6,-46 L 7,-23 L 7,-1 L 11,0");
        return f.Box(-17, -100, 17, 0).Head(0, -91, 8).Waist(-46);
    }

    private static Fig PersonSide()
    {
        var f = new Fig();
        f.C(1, -91, 8, Skin);
        f.C(5, -92, .9, Ink, noStroke: true);
        f.P("M 8.7,-93 L 11.3,-89.6 L 8.4,-88.6");
        f.P("M -7,-93 Q -5,-101 5,-99.5 Q 1,-96 -7,-93 Z", Dark);
        f.P("M -6,-79 L 6,-79 L 5,-46 L -5,-46 Z", Skin);
        f.P("M 0,-77 L 3,-61 L 2,-47");
        f.P("M 1,-46 L 2,-23 L 1,0 L 7,0"); f.P("M -2,-46 L -4,-23 L -3,0 L 3,0");
        return f.Box(-8, -100, 12, 0).Head(1, -91, 8).Waist(-46);
    }

    private static Fig Group(string pose)
    {
        var f = new Fig();
        Fig One() => pose == "side" ? PersonSide() : PersonFront(pose != "back");
        f.Sub(One(), -24, 0, .92);
        f.Sub(One(), 24, 0, .95);
        f.Sub(One(), 0, 0, 1);
        return f.Box(-40, -100, 40, 0).Head(0, -91, 8).Waist(-46);
    }

    private static Fig RunSide()
    {
        var f = new Fig();
        f.E(0, 0, 16, 2, Shade, noStroke: true);
        f.P("M -32,-72 L -44,-72 M -34,-62 L -48,-62 M -36,-52 L -46,-52", op: .45);
        f.P("M -2,-48 L -10,-26 L -27,-19 L -25,-14");
        f.P("M 5,-76 L -6,-64 L -13,-56");
        f.P("M 3,-80 L 12,-79 L 5,-48 L -4,-49 Z", Skin);
        f.P("M 3,-49 L 19,-35 L 13,-15 L 19,-13");
        f.P("M 9,-76 L 18,-63 L 26,-70");
        f.C(10, -90, 8, Skin);
        f.C(14, -91, .9, Ink, noStroke: true);
        f.P("M 17.6,-92 L 19.8,-88.6 L 17.2,-88");
        f.P("M 3,-93 Q 6,-100.5 13,-99 Q 9,-95.5 3,-93 Z", Dark);
        return f.Box(-48, -99, 27, 1).Head(10, -90, 8).Waist(-48).Focus(6);
    }

    private static Fig RunFront(bool face)
    {
        var f = new Fig();
        f.E(0, 0, 14, 2, Shade, noStroke: true);
        f.P("M -5,-48 L -6,-25 L -6,-1 L -10,0");
        f.P("M 5,-48 L 10,-33 L 8,-17 L 12,-16");
        f.P("M -11,-79 L 11,-79 L 8,-48 L -8,-48 Z", Skin);
        f.R(-5, -70, 10, 8, "rgba(255,255,255,.9)", .9);
        f.P("M -3,-66 L 3,-66", w: .8);
        f.P("M -11,-78 L -18,-65 L -12,-56");
        f.P("M 11,-78 L 16,-67 L 10,-73");
        f.C(0, -91, 8, Skin);
        if (face)
        {
            f.C(-3, -92, .9, Ink, noStroke: true); f.C(3, -92, .9, Ink, noStroke: true);
            f.E(0, -87, 1.5, 1.1);
            f.P("M -8,-94 Q -6,-101 0,-100.5 Q 6,-101 8,-94 Q 4,-97 0,-97 Q -4,-97 -8,-94 Z", Dark);
        }
        else f.P("M -8,-91 Q -8,-100 0,-100 Q 8,-100 8,-91 Q 8,-86 0,-85 Q -8,-86 -8,-91 Z", Dark);
        return f.Box(-19, -100, 17, 1).Head(0, -91, 8).Waist(-48);
    }

    private static Fig BikeSide()
    {
        var f = new Fig();
        f.C(-26, -15, 15); f.C(26, -15, 15);
        f.P("M -26,-29 L -26,-1 M -40,-15 L -12,-15 M 12,-15 L 40,-15 M 26,-29 L 26,-1", op: .35);
        f.C(-26, -15, 1.3, Ink, noStroke: true); f.C(26, -15, 1.3, Ink, noStroke: true);
        f.P("M -26,-15 L -2,-15 L -8,-42 Z");
        f.P("M -8,-42 L 17,-42 L 19,-34 L -2,-15");
        f.P("M 19,-34 L 26,-15");
        f.P("M 17,-42 L 20,-46 L 25,-45 Q 28,-41 24,-38");
        f.P("M -13,-45 L -3,-45", w: 2.2);
        f.C(-2, -15, 4);
        f.P("M -8,-48 L 2,-30 L -7,-20 L -11,-20", op: .7);
        f.P("M -9,-49 L 12,-63", w: 3.4);
        f.P("M 12,-61 L 18,-52 L 23,-45");
        f.P("M -8,-48 L 8,-35 L 4,-10 L 8,-10");
        f.C(19, -67, 7, Skin);
        f.P("M 11.5,-68.5 Q 18,-79 27.5,-68 Q 19,-71.5 11.5,-68.5 Z", Dark);
        f.P("M 21,-67.5 L 26,-67.5", w: 1.8);
        return f.Box(-41, -78, 41, 0).Head(19, -67, 7).Waist(-38).Focus(8);
    }

    private static Fig BikeFront(bool face)
    {
        var f = new Fig();
        f.E(0, -15, 2.6, 15, Dark);
        f.P("M -3,-30 L 0,-16 M 3,-30 L 0,-16");
        f.P("M 0,-44 L 0,-30");
        f.P("M -6,-45 L -10,-31 L -3,-12"); f.P("M 6,-45 L 10,-28 L 3,-21");
        f.P("M -12,-57 L 12,-57 L 7,-45 L -7,-45 Z", Skin);
        f.P("M -15,-44 L 15,-44", w: 1.6);
        f.P("M -15,-44 Q -17,-38 -13,-36"); f.P("M 15,-44 Q 17,-38 13,-36");
        f.P("M -12,-56 L -15,-44"); f.P("M 12,-56 L 15,-44");
        f.C(0, -66, 7, Skin);
        f.P("M -7.5,-67 Q 0,-79 7.5,-67 Q 0,-71 -7.5,-67 Z", Dark);
        if (face) f.P("M -5,-66 L 5,-66", w: 2.2);
        else f.P("M -7,-66 Q 0,-59 7,-66", Dark);
        return f.Box(-18, -76, 18, 0).Head(0, -66, 7).Waist(-38);
    }

    private static Fig SwimSide()
    {
        var f = new Fig();
        f.P("M 24,-6 L 14,5 L 2,8", dash: true);
        f.P("M 26,-10 Q 0,-3 -34,-6 L -34,-1 Q 0,4 24,0 Z", Skin);
        f.P("M -34,-4 L -50,-9", dash: true); f.P("M -34,-2 L -50,3", dash: true);
        f.P("M -53,-10 q 2,-4 4,0 q 2,-4 4,0", op: .6);
        f.C(30, -10, 7, Skin);
        f.P("M 23.5,-12 Q 28,-19.5 36.5,-13.5 Q 30,-15.5 23.5,-12 Z", Dark);
        f.P("M 33,-11 L 36.6,-11", w: 2);
        f.P("M 22,-10 L 14,-26 L 33,-20");
        f.P("M 34,-21 l 1.5,-4 M 37,-20 l 3,-3 M 31,-21 l -1,-4", op: .6);
        return f.Box(-54, -28, 40, 9).Head(30, -10, 7).Waist(4).Focus(22).Water(-8);
    }

    private static Fig SwimFront(bool face)
    {
        var f = new Fig();
        f.P("M 9,-6 L 18,4 L 24,10", dash: true);
        f.P("M -12,-7 Q 0,-4 12,-7", Skin);
        f.C(0, -12, 8, Skin);
        f.P("M -8,-13 Q 0,-25 8,-13 Q 0,-17.5 -8,-13 Z", Dark);
        if (face)
        {
            f.C(-3.2, -11.5, 2.2, "rgba(40,36,32,.35)"); f.C(3.2, -11.5, 2.2, "rgba(40,36,32,.35)");
            f.P("M -1,-11.5 L 1,-11.5 M -8,-11.5 L -5.4,-11.5 M 5.4,-11.5 L 8,-11.5");
        }
        f.P("M -9,-9 L -20,-27 L -33,-14");
        f.P("M -36,-12 l -2,-4 M -33,-12 l 0,-5 M -30,-12 l 2,-4 M -14,-8 q 2,-3 4,0 M 11,-8 q 2,-3 4,0", op: .6);
        return f.Box(-38, -28, 26, 11).Head(0, -12, 8).Waist(4).Water(-8);
    }

    private static Fig SwimUnder()
    {
        var f = new Fig();
        f.P("M 20,4 L 4,8 L -6,6");
        f.P("M 24,-4 Q 0,-7 -30,-3 L -30,3 Q 0,5 22,5 Z", Skin);
        f.P("M -30,-1 L -50,-6"); f.P("M -30,2 L -50,7");
        f.C(29, 0, 7, Skin);
        f.P("M 22.5,-2 Q 27,-9.5 35.5,-3.5 Q 29,-5.5 22.5,-2 Z", Dark);
        f.P("M 32,-1 L 35.6,-1", w: 2);
        f.P("M 26,-3 L 38,-5 L 48,-6");
        f.C(38, -10, 1.6); f.C(41, -16, 1.1); f.C(36, -21, 2); f.C(-53, -8, 1.2); f.C(-56, -3, .9);
        return f.Box(-57, -23, 49, 9).Head(29, 0, 7).Waist(9).Focus(18);
    }

    private static Fig Product()
    {
        var f = new Fig();
        f.R(18, -26, 22, 26, Skin);
        f.P("M 18,-26 L 24,-31 L 46,-31 L 40,-26 M 40,0 L 46,-5 L 46,-31");
        f.P("M -6,-62 L -6,-54 Q -14,-48 -14,-38 L -14,0 L 14,0 L 14,-38 Q 14,-48 6,-54 L 6,-62 Z", Skin);
        f.R(-6.5, -68, 13, 6, Dark);
        f.R(-14, -31, 28, 17, "rgba(255,255,255,.85)");
        f.P("M -9,-25 L 9,-25 M -7,-20 L 7,-20", op: .6);
        return f.Box(-15, -68, 47, 0).Head(0, -24, 11).Waist(-28).Focus(6);
    }

    private static Fig Food()
    {
        var f = new Fig();
        f.P("M -36,-12 Q -36,0 -22,0 Q -8,0 -8,-12 Z", Skin);
        f.P("M -34,-12 Q -28,-20 -22,-14 Q -16,-21 -10,-12");
        f.E(10, -2, 16, 3, Skin);
        f.E(10, -6, 8, 4, "hsla(25,60%,60%,.45)");
        f.P("M 30,-26 L 32,0 L 40,0 L 42,-26 Z", "rgba(255,255,255,.45)");
        f.P("M 30.8,-18 L 41.2,-18");
        return f.Box(-37, -27, 43, 0).Head(10, -6, 9).Waist(-6).Focus(2);
    }

    private static Fig Place()
    {
        var f = new Fig();
        f.P("M -70,-6 Q -45,-30 -20,-14 T 30,-18 T 70,-8 L 70,0 L -70,0 Z", "rgba(80,110,70,.2)");
        f.R(-18, -44, 30, 44, Skin);
        f.P("M -21,-44 L -3,-58 L 15,-44 Z", Skin);
        f.R(-7, -16, 8, 16);
        f.R(-14, -36, 7, 7); f.R(3, -36, 7, 7); f.R(-14, -25, 5, 5);
        foreach (var (x, r) in new[] { (30.0, 8.0), (44.0, 6.0), (-34.0, 7.0) })
        {
            f.P($"M {N(x)},{N(-r * 1.6)} L {N(x)},0");
            f.C(x, -r * 2.4, r, "rgba(80,120,70,.35)");
        }
        return f.Box(-70, -58, 70, 0).Head(-3, -30, 14).Waist(-14).Focus(-3);
    }

    private static Fig FigureFor(string subject, string pose) => subject switch
    {
        "run" => pose == "side" ? RunSide() : RunFront(pose != "back"),
        "bike" => pose == "side" ? BikeSide() : BikeFront(pose != "back"),
        "swim" => pose == "side" ? SwimSide() : SwimFront(pose != "back"),
        "person" => pose == "side" ? PersonSide() : PersonFront(pose != "back"),
        "group" => Group(pose),
        "product" => Product(),
        "food" => Food(),
        _ => Place(),
    };

    // ═══ Scène: voor / zij / achter / laag / hoog / half-half ═════════════

    private static void Scene(Canvas c, string subject, string framing, string angle)
    {
        if (subject == "swim" && angle == "uw") { Underwater(c, framing); return; }

        var mover = subject is "run" or "bike" or "swim";
        var pose = angle switch
        {
            "low" => subject == "swim" ? "side" : "front",
            "high" or "split" => mover ? "side" : "front",
            _ => angle,
        };
        var fig = FigureFor(subject, pose);
        double W = c.W, H = c.H;
        double fh = fig.Y1 - fig.Y0, fw = fig.X1 - fig.X0, cx = (fig.X0 + fig.X1) / 2;
        var side = pose == "side";
        var wide = framing is "ws" or "ews";
        double sc, tx, ty;

        switch (framing)
        {
            case "ews":
                sc = Math.Min(.17 * H / fh, .32 * W / fw);
                tx = W * (side ? .42 : .55) - cx * sc;
                ty = H * .8 - fig.Y1 * sc;
                break;
            case "ms":
                {
                    var top = fig.Y0 - fh * .05;
                    sc = H / (fig.WaistY - top);
                    tx = W * (side ? .44 : .5) - fig.FocusX * sc;
                    ty = -top * sc;
                    break;
                }
            case "cu":
                sc = H / (fig.HeadR * 5.4);
                tx = W * .5 - fig.HeadX * sc;
                ty = -(fig.HeadY - fig.HeadR * 1.8) * sc;
                break;
            default:
                sc = Math.Min(.6 * H / fh, .8 * W / fw);
                tx = W * (side ? .46 : .5) - cx * sc;
                ty = H * .9 - fig.Y1 * sc;
                break;
        }

        if (wide && angle == "low") { sc *= 1.12; tx = W * .5 - cx * sc; ty = H * .98 - fig.Y1 * sc; }
        if (wide && angle == "high") { sc *= .8; tx = W * .5 - cx * sc; ty = H * .84 - fig.Y1 * sc; }

        // Zwemmers: plaats op de waterlijn in plaats van op de grond.
        if (fig.WaterY is { } wy && (wide || angle == "split"))
        {
            var target = angle == "split" ? H * .5 : framing == "ews" ? H * .72 : H * .56;
            ty = target - wy * sc;
        }

        var groundY = ty + fig.Y1 * sc;
        var figTop = ty + fig.Y0 * sc;
        var figH = fh * sc;
        var horizon = framing switch
        {
            "ews" => H * .6,
            "ws" => groundY - figH * .6,
            _ => H * .55,
        };
        if (angle == "low") horizon = wide ? Math.Max(groundY - figH * .08, H * .82) : H * .88;
        if (angle == "high") horizon = framing == "ews" ? H * .22 : framing == "ws" ? Math.Max(H * .06, figTop - H * .08) : H * .1;
        horizon = Math.Clamp(horizon, H * .05, H * .95);

        double? waterY = fig.WaterY is { } w2 ? ty + w2 * sc : null;
        Environment(c, subject, pose, framing, angle, groundY, horizon, tx + cx * sc, waterY);
        c.Place(fig, tx, ty, sc);
        if (waterY is { } wl) c.WaterBelow(wl, angle == "split" ? .2 : .32);
    }

    private static void Environment(Canvas c, string subject, string pose, string framing, string angle,
                                    double groundY, double horizon, double figX, double? waterY)
    {
        double W = c.W, H = c.H, M = c.M;
        var wide = framing is "ws" or "ews";

        if (framing == "ews" || (subject == "place" && wide))
        {
            if (horizon > H * .2) c.Circle(W * .8, horizon - H * .22, M * .07, "rgba(255,255,255,.7)");
            if (subject != "place")
            {
                c.Path($"M 0,{N(horizon)} Q {N(W * .22)},{N(horizon - H * .12)} {N(W * .45)},{N(horizon - H * .02)} T {N(W)},{N(horizon - H * .05)} L {N(W)},{N(horizon)} Z", "rgba(80,110,70,.16)", op: .6);
                foreach (var x in new[] { .08, .14, .7, .9 })
                {
                    c.Line(W * x, horizon, W * x, horizon - H * .05, .8);
                    c.Circle(W * x, horizon - H * .07, M * .03, "rgba(80,120,70,.3)", .8);
                }
            }
        }

        if (subject == "swim")
        {
            if (waterY is { } wy)
            {
                var shore = Math.Max(H * .08, wy - (framing == "ews" ? H * .2 : H * .14));
                c.Rect(0, shore, W, wy - shore, "hsla(198,60%,62%,.22)", noStroke: true);
                c.Line(0, shore, W, shore, op: .6);
                if (pose != "side")
                {
                    c.Path($"M {N(W * .05)},{N(wy)} L {N(W * .4)},{N(shore)} M {N(W * .95)},{N(wy)} L {N(W * .6)},{N(shore)}", op: .5, dash: true);
                }
                else c.Line(0, wy - H * .035, W, wy - H * .035, .9, .5, dash: true);
            }
            return;
        }

        c.Line(0, horizon, W, horizon, op: .45);

        if (angle == "high" && framing != "ews")
            foreach (var t in new[] { .2, .45, .75 })
                c.Line(0, horizon + (H - horizon) * t, W, horizon + (H - horizon) * t, .8, .35);

        switch (subject)
        {
            case "run":
            case "bike":
                if (framing == "ews")
                {
                    c.Path($"M {N(W * .25)},{N(H)} Q {N(W * .7)},{N(H * .9)} {N(figX)},{N(groundY)} T {N(W * .52)},{N(horizon)}", w: 1);
                    c.Path($"M {N(W * .45)},{N(H)} Q {N(W * .85)},{N(H * .92)} {N(figX + W * .05)},{N(groundY + H * .02)} T {N(W * .54)},{N(horizon)}", w: 1);
                }
                else if (pose == "side" && groundY < H)
                {
                    c.Line(0, groundY, W, groundY);
                    c.Line(0, Math.Min(H - 1, groundY + H * .07), W, Math.Min(H - 1, groundY + H * .07), op: .6);
                    c.Line(0, groundY + H * .035, W, groundY + H * .035, .9, .5, dash: true);
                }
                else if (pose != "side")
                {
                    c.Path($"M {N(W * .04)},{N(H)} L {N(W * .47)},{N(horizon)} M {N(W * .96)},{N(H)} L {N(W * .53)},{N(horizon)}");
                    if (subject == "bike") c.Line(W * .5, H, W * .5, horizon, .9, .6, dash: true);
                    else c.Path($"M {N(W * .27)},{N(H)} L {N(W * .49)},{N(horizon)} M {N(W * .73)},{N(H)} L {N(W * .51)},{N(horizon)}", w: .8, op: .4);
                }
                break;
            case "person":
            case "group":
                if (framing == "ws")
                {
                    var wall = groundY - H * .07;
                    c.Line(0, wall, W, wall, op: .5);
                    c.Rect(W * .08, Math.Max(2, wall - H * .5), W * .16, H * .3, "rgba(255,255,255,.35)", op: .6);
                }
                else if (framing == "ews" && groundY < H) c.Line(0, groundY, W, groundY, op: .5);
                break;
            case "product":
            case "food":
                if (groundY < H)
                {
                    c.Line(0, groundY, W, groundY);
                    c.Rect(0, groundY, W, Math.Min(H * .08, H - groundY), Shade, noStroke: true);
                }
                break;
        }
    }

    private static void Underwater(Canvas c, string framing)
    {
        double W = c.W, H = c.H;
        c.Rect(0, 0, W, H, "hsla(198,70%,45%,.3)", noStroke: true);
        c.Path(Waves(0, W, H * .09, c.M * .05, c.M * .018));
        foreach (var x in new[] { .2, .45, .75 })
            c.Line(W * x, H * .1, W * (x - .12), H * .75, .9, .3);
        c.Line(0, H * .9, W, H * .9, op: .5);
        c.Rect(0, H * .93, W, H * .03, Dark, noStroke: true);

        var fig = SwimUnder();
        double fh = fig.Y1 - fig.Y0, fw = fig.X1 - fig.X0, cx = (fig.X0 + fig.X1) / 2, cy = (fig.Y0 + fig.Y1) / 2;
        double sc = framing switch
        {
            "ews" => Math.Min(.4 * W / fw, .2 * H / fh),
            "ms" => H / (fh * 1.6),
            "cu" => H / (fig.HeadR * 5),
            _ => Math.Min(.82 * W / fw, .4 * H / fh),
        };
        var focusX = framing is "ms" or "cu" ? fig.FocusX : cx;
        if (framing == "cu") focusX = fig.HeadX;
        c.Place(fig, W * .5 - focusX * sc, H * .5 - (framing == "cu" ? fig.HeadY : cy) * sc, sc);
    }

    private static void OverShoulder(Canvas c, string subject)
    {
        double W = c.W, H = c.H, M = c.M;
        c.Line(0, H * .58, W, H * .58, op: .4);
        c.Rect(W * .74, H * .1, W * .18, H * .3, "rgba(255,255,255,.35)", op: .6);
        var fig = subject == "group" ? Group("front") : PersonFront(true);
        var top = fig.Y0 - (fig.Y1 - fig.Y0) * .05;
        var sc = H / ((fig.WaistY - top) * 1.15);
        c.Place(fig, W * .64 - fig.FocusX * sc, -top * sc + H * .08, sc);
        c.Path($"M 0,{N(H)} L 0,{N(H * .3)} Q {N(W * .2)},{N(H * .18)} {N(W * .34)},{N(H * .46)} L {N(W * .42)},{N(H)} Z", "rgba(30,28,26,.55)");
        c.Circle(W * .1, H * .26, M * .2, "rgba(30,28,26,.6)");
    }

    // ═══ Recht van boven ═════════════════════════════════════════════════

    private static void Top(Canvas c, string subject, string framing)
    {
        double W = c.W, H = c.H;
        switch (subject)
        {
            case "run":
                foreach (var lane in new[] { .1, .3, .5, .7, .9 }) c.Line(W * lane, 0, W * lane, H, .9, .55);
                c.Rect(0, 0, W, H, "hsla(10,55%,55%,.12)", noStroke: true);
                break;
            case "bike":
                c.Rect(W * .2, 0, W * .6, H, "rgba(40,36,32,.1)", noStroke: true);
                c.Line(W * .2, 0, W * .2, H); c.Line(W * .8, 0, W * .8, H);
                c.Line(W * .62, 0, W * .62, H, 1.2, .6, dash: true);
                break;
            case "swim":
                c.Rect(0, 0, W, H, "hsla(198,70%,48%,.32)", noStroke: true);
                c.Line(W * .15, 0, W * .15, H, 1.2, .7, dash: true);
                c.Line(W * .85, 0, W * .85, H, 1.2, .7, dash: true);
                c.Rect(W * .48, H * .05, W * .04, H * .9, "rgba(40,36,32,.22)", noStroke: true);
                break;
            case "person":
            case "group":
                foreach (var t in new[] { .25, .5, .75 }) { c.Line(0, H * t, W, H * t, .7, .3); c.Line(W * t, 0, W * t, H, .7, .3); }
                break;
            case "food":
            case "product":
                c.Rect(W * .05, H * .06, W * .9, H * .88, "rgba(150,110,70,.18)", op: .7);
                foreach (var t in new[] { .3, .55, .8 }) c.Line(W * .05, H * t, W * .95, H * t, .7, .3);
                break;
        }

        var fig = TopFigure(subject);
        double fh = fig.Y1 - fig.Y0, fw = fig.X1 - fig.X0, cx = (fig.X0 + fig.X1) / 2, cy = (fig.Y0 + fig.Y1) / 2;
        var ratio = framing switch { "ews" => .22, "ws" => .48, "ms" => .7, "cu" => .95, _ => 1.3 };
        var sc = subject == "place"
            ? Math.Max(W / fw, H / fh) * (framing == "ews" ? 1 : 1.5)
            : ratio * Math.Min(H / fh, W * 1.1 / fw);
        var x = subject == "swim" ? W * .5 : subject == "bike" ? W * .42 : W * .5;
        c.Place(fig, x - cx * sc, H * .5 - cy * sc, sc);
    }

    private static Fig TopFigure(string subject)
    {
        var f = new Fig();
        switch (subject)
        {
            case "run":
                f.E(5, 6, 14, 6, Shade, noStroke: true);
                f.P("M -4,3 L -5,22"); f.P("M 4,3 L 5,-14");
                f.P("M -12,1 L -15,12"); f.P("M 12,1 L 16,-9");
                f.E(0, 0, 13, 5, Skin);
                f.C(0, -2, 6, Dark);
                return f.Box(-20, -24, 20, 28);
            case "bike":
                f.R(-1.8, -44, 3.6, 20, Dark); f.R(-1.8, 24, 3.6, 20, Dark);
                f.P("M 0,-30 L 0,30", w: 1.8);
                f.P("M -12,-26 L 12,-26", w: 1.8);
                f.P("M -4,6 L -6,16"); f.P("M 4,6 L 6,12");
                f.E(0, -2, 7, 12, Skin);
                f.P("M -11,-12 L -11,-26"); f.P("M 11,-12 L 11,-26");
                f.E(0, -12, 12, 5, Skin);
                f.E(0, -19, 5.5, 6.5, Dark);
                return f.Box(-14, -44, 14, 44);
            case "swim":
                f.P("M -2,20 L -4,38"); f.P("M 2,20 L 4,36");
                f.P("M -4,-8 L -10,10");
                f.E(0, 4, 6, 18, Skin);
                f.P("M 4,-12 L 9,-40");
                f.C(0, -16, 5.5, Dark);
                f.C(11, -43, 2); f.C(-12, 13, 1.6); f.C(-6, 40, 1.4);
                return f.Box(-14, -46, 14, 42);
            case "person":
                f.E(3, 3, 15, 7, Shade, noStroke: true);
                f.E(-15, 2, 3, 5, Skin); f.E(15, 2, 3, 5, Skin);
                f.E(0, 0, 14, 6, Skin);
                f.C(0, 0, 7, Dark);
                return f.Box(-18, -8, 18, 10);
            case "group":
                foreach (var (dx, dy) in new[] { (-22.0, -6.0), (0.0, 8.0), (22.0, -4.0) })
                {
                    var p = TopFigure("person");
                    f.Sub(p, dx, dy, 1);
                }
                return f.Box(-40, -14, 40, 18);
            case "food":
                f.C(-14, -6, 11, "rgba(255,255,255,.8)"); f.C(-14, -6, 6.5); f.E(-15, -7, 4, 3, "hsla(25,60%,60%,.5)");
                f.C(14, -10, 9, "rgba(255,255,255,.8)"); f.C(14, -10, 5); f.E(13, -10, 3, 2.5, "hsla(90,40%,50%,.5)");
                f.C(4, 12, 12, "rgba(255,255,255,.8)"); f.C(4, 12, 7); f.E(4, 12, 5, 3.5, "hsla(15,60%,55%,.5)");
                f.C(27, 9, 4.5, "rgba(255,255,255,.5)");
                f.P("M -30,14 L -30,26 M -27,14 L -27,26", op: .7);
                return f.Box(-31, -18, 32, 26);
            case "product":
                f.E(4, 4, 24, 14, Shade, noStroke: true);
                f.C(-8, 0, 10, Skin); f.C(-8, 0, 4, Dark);
                f.R(6, -10, 22, 20, Skin); f.P("M 6,-10 L 28,10 M 28,-10 L 6,10", op: .3);
                return f.Box(-20, -12, 30, 12);
            default:
                f.P("M -50,8 L 50,-4", w: 6, op: .25);
                f.P("M -50,8 L 50,-4");
                foreach (var (x, y, w, h) in new[] { (-40.0, -26.0, 18.0, 14.0), (-14.0, -28.0, 22.0, 16.0), (16.0, -24.0, 14.0, 12.0), (-30.0, 16.0, 20.0, 12.0), (4.0, 14.0, 24.0, 14.0) })
                    f.R(x, y, w, h, Skin);
                foreach (var (x, y) in new[] { (36.0, 16.0), (42.0, 24.0), (-46.0, 0.0), (38.0, -26.0) })
                    f.C(x, y, 4, "rgba(80,120,70,.35)");
                return f.Box(-50, -30, 50, 30);
        }
    }

    // ═══ POV ═════════════════════════════════════════════════════════════

    private static void Pov(Canvas c, string subject)
    {
        double W = c.W, H = c.H, M = c.M;
        switch (subject)
        {
            case "run":
                {
                    var hz = H * .42;
                    c.Line(0, hz, W, hz, op: .5);
                    c.Path($"M {N(W * .02)},{N(H)} L {N(W * .47)},{N(hz)} M {N(W * .98)},{N(H)} L {N(W * .53)},{N(hz)}");
                    foreach (var x in new[] { .1, .2, .8, .9 })
                    {
                        c.Line(W * x, hz, W * x, hz - H * .08, .8);
                        c.Circle(W * x, hz - H * .1, M * .04, "rgba(80,120,70,.3)", .8);
                    }
                    c.Path($"M {N(W * .03)},{N(H * .55)} L {N(W * .12)},{N(H * .55)} M {N(W * .02)},{N(H * .65)} L {N(W * .1)},{N(H * .65)} M {N(W * .88)},{N(H * .55)} L {N(W * .97)},{N(H * .55)}", op: .45);
                    c.Ellipse(W * .08, H * .95, M * .1, M * .07, Skin);
                    c.Ellipse(W * .92, H * .9, M * .1, M * .07, Skin);
                    break;
                }
            case "bike":
                {
                    var hz = H * .38;
                    c.Line(0, hz, W, hz, op: .5);
                    c.Path($"M {N(W * .02)},{N(H)} L {N(W * .47)},{N(hz)} M {N(W * .98)},{N(H)} L {N(W * .53)},{N(hz)}");
                    c.Line(W * .5, H, W * .5, hz, 1.1, .6, dash: true);
                    c.Line(W * .5, H * .82, W * .5, H, 2.6);
                    c.Rect(W * .45, H * .72, W * .1, H * .07, Dark, .8);
                    c.Path($"M {N(W * .06)},{N(H * .92)} Q {N(W * .5)},{N(H * .76)} {N(W * .94)},{N(H * .92)}", w: 3);
                    c.Ellipse(W * .12, H * .9, M * .06, M * .04, Skin);
                    c.Ellipse(W * .88, H * .9, M * .06, M * .04, Skin);
                    break;
                }
            case "swim":
                c.Rect(0, 0, W, H, "hsla(198,70%,45%,.32)", noStroke: true);
                c.Path($"M {N(W * .47)},{N(H * .3)} L {N(W * .53)},{N(H * .3)} L {N(W * .64)},{N(H)} L {N(W * .36)},{N(H)} Z", Dark, noStroke: true);
                c.Line(W * .42, H * .3, W * .58, H * .3, 2);
                c.Path($"M {N(W * .85)},{N(H)} L {N(W * .62)},{N(H * .48)}", w: 3);
                c.Ellipse(W * .6, H * .44, M * .06, M * .04, Skin);
                foreach (var (x, y, r) in new[] { (.3, .3, .02), (.25, .22, .014), (.7, .25, .018), (.74, .18, .012) })
                    c.Circle(W * x, H * y, M * r);
                break;
            case "food":
                c.Rect(0, H * .35, W, H * .65, "rgba(150,110,70,.18)", noStroke: true);
                c.Line(0, H * .35, W, H * .35, op: .5);
                c.Ellipse(W * .5, H * .72, W * .34, H * .2, "rgba(255,255,255,.8)");
                c.Ellipse(W * .5, H * .72, W * .22, H * .12);
                c.Ellipse(W * .48, H * .7, W * .14, H * .07, "hsla(25,60%,60%,.5)");
                c.Path($"M {N(W * .9)},{N(H)} L {N(W * .78)},{N(H * .62)} M {N(W * .1)},{N(H)} L {N(W * .22)},{N(H * .62)}", w: 1.6);
                break;
            case "product":
                c.Line(0, H * .5, W, H * .5, op: .45);
                c.Rect(W * .38, H * .3, W * .24, H * .5, Skin);
                c.Rect(W * .38, H * .46, W * .24, H * .16, "rgba(255,255,255,.9)");
                c.Ellipse(W * .34, H * .62, M * .09, M * .14, Skin);
                c.Ellipse(W * .66, H * .62, M * .09, M * .14, Skin);
                break;
            default:
                {
                    var hz = H * .45;
                    c.Line(0, hz, W, hz, op: .5);
                    c.Path($"M 0,{N(H * .05)} L {N(W * .36)},{N(hz - H * .12)} L {N(W * .36)},{N(hz + H * .08)} L 0,{N(H * .82)} Z", Shade);
                    c.Path($"M {N(W)},{N(H * .05)} L {N(W * .64)},{N(hz - H * .12)} L {N(W * .64)},{N(hz + H * .08)} L {N(W)},{N(H * .82)} Z", Shade);
                    c.Path($"M {N(W * .1)},{N(H)} L {N(W * .45)},{N(hz + H * .08)} M {N(W * .9)},{N(H)} L {N(W * .55)},{N(hz + H * .08)}");
                    foreach (var t in new[] { .25, .5 })
                    {
                        c.Line(W * .08 + W * .2 * t, H * .2 + H * .2 * t, W * .08 + W * .2 * t, H * .5 + H * .1 * t, .8, .5);
                        c.Line(W * .92 - W * .2 * t, H * .2 + H * .2 * t, W * .92 - W * .2 * t, H * .5 + H * .1 * t, .8, .5);
                    }
                    break;
                }
        }
    }

    // ═══ Detail (extreme close-up) ═══════════════════════════════════════

    private static void Detail(Canvas c, string subject)
    {
        double W = c.W, H = c.H, M = c.M, cx = W * .5, cy = H * .52;
        switch (subject)
        {
            case "run":
                c.Line(0, H * .82, W, H * .82);
                c.Path($"M {N(cx - M * .62)},{N(H * .8)} Q {N(cx - M * .66)},{N(H * .55)} {N(cx - M * .4)},{N(H * .42)} L {N(cx + M * .05)},{N(H * .34)} Q {N(cx + M * .3)},{N(H * .36)} {N(cx + M * .45)},{N(H * .58)} Q {N(cx + M * .7)},{N(H * .66)} {N(cx + M * .66)},{N(H * .8)} Z", Skin);
                c.Path($"M {N(cx - M * .64)},{N(H * .8)} L {N(cx + M * .68)},{N(H * .8)}", w: 3.2);
                foreach (var t in new[] { 0.0, .1, .2 })
                    c.Line(cx - M * (.2 - t), H * (.42 + t * .3), cx + M * (.05 + t), H * (.38 + t * .4), .9);
                c.Path($"M {N(W * .04)},{N(H * .55)} L {N(W * .18)},{N(H * .55)} M {N(W * .02)},{N(H * .66)} L {N(W * .14)},{N(H * .66)}", op: .45);
                break;
            case "bike":
                {
                    double r = M * .3, x = W * .44, y = H * .55;
                    var teeth = new StringBuilder();
                    for (var i = 0; i < 48; i++)
                    {
                        var a = i * Math.PI / 24;
                        var rr = i % 2 == 0 ? r : r + M * .035;
                        teeth.Append(i == 0 ? "M " : " L ").Append($"{N(x + rr * Math.Cos(a))},{N(y + rr * Math.Sin(a))}");
                    }
                    c.Path(teeth + " Z", Skin);
                    c.Circle(x, y, r * .55);
                    for (var i = 0; i < 5; i++)
                    {
                        var a = i * 2 * Math.PI / 5 - Math.PI / 2;
                        c.Line(x, y, x + r * .55 * Math.Cos(a), y + r * .55 * Math.Sin(a));
                    }
                    c.Circle(x, y, M * .04, Dark);
                    c.Line(x, y - r - M * .035, W, y - r - M * .06, 1.6);
                    c.Line(x, y + r + M * .035, W, y + r * .6, 1.6, .7);
                    c.Line(x, y, x + r * .8, y + r * 1.1, 3);
                    c.Rect(x + r * .65, y + r * 1.05, M * .16, M * .05, Dark);
                    break;
                }
            case "swim":
                c.WaterBelow(H * .72, .3);
                c.Path($"M 0,{N(cy - M * .02)} L {N(cx - M * .38)},{N(cy)} M {N(cx + M * .38)},{N(cy)} L {N(W)},{N(cy - M * .02)}", w: 2.4);
                c.Ellipse(cx - M * .2, cy, M * .17, M * .12, "rgba(40,36,32,.35)", 1.6);
                c.Ellipse(cx + M * .2, cy, M * .17, M * .12, "rgba(40,36,32,.35)", 1.6);
                c.Path($"M {N(cx - M * .04)},{N(cy)} Q {N(cx)},{N(cy - M * .05)} {N(cx + M * .04)},{N(cy)}", w: 1.6);
                c.Path($"M {N(cx - M * .27)},{N(cy - M * .05)} q {N(M * .05)},{N(-M * .04)} {N(M * .1)},0", "none", .9, .6);
                foreach (var (x, y) in new[] { (.2, .3), (.75, .25), (.82, .62), (.3, .8) })
                    c.Path($"M {N(W * x)},{N(H * y)} q {N(M * .02)},{N(M * .03)} 0,{N(M * .045)} q {N(-M * .02)},{N(-M * .015)} 0,{N(-M * .045)} Z", "rgba(255,255,255,.6)", .7);
                break;
            case "person":
            case "group":
                c.Path($"M {N(cx - M * .42)},{N(cy)} Q {N(cx)},{N(cy - M * .32)} {N(cx + M * .42)},{N(cy)} Q {N(cx)},{N(cy + M * .28)} {N(cx - M * .42)},{N(cy)} Z", "rgba(255,255,255,.7)", 1.4);
                c.Circle(cx, cy, M * .15, "hsla(30,45%,45%,.45)");
                c.Circle(cx, cy, M * .06, Ink, noStroke: true);
                c.Circle(cx + M * .04, cy - M * .04, M * .018, "#fff", noStroke: true);
                c.Path($"M {N(cx - M * .45)},{N(cy - M * .3)} Q {N(cx)},{N(cy - M * .48)} {N(cx + M * .45)},{N(cy - M * .3)}", w: 2.4, op: .8);
                foreach (var t in new[] { -.3, -.15, 0, .15, .3 })
                    c.Line(cx + M * t, cy - M * (.2 - Math.Abs(t) * .25), cx + M * t * 1.15, cy - M * (.28 - Math.Abs(t) * .25), .9);
                break;
            case "product":
                c.Path($"M {N(cx - M * .38)},{N(H)} L {N(cx - M * .38)},{N(H * .25)} Q {N(cx - M * .38)},{N(H * .08)} {N(cx - M * .15)},{N(H * .02)} L {N(cx + M * .15)},{N(H * .02)} Q {N(cx + M * .38)},{N(H * .08)} {N(cx + M * .38)},{N(H * .25)} L {N(cx + M * .38)},{N(H)}", Skin);
                c.Rect(cx - M * .38, H * .38, M * .76, H * .4, "rgba(255,255,255,.9)");
                c.Line(cx - M * .26, H * .5, cx + M * .26, H * .5, 2.4);
                c.Line(cx - M * .2, H * .6, cx + M * .2, H * .6, 1, .6);
                c.Line(cx - M * .22, H * .67, cx + M * .14, H * .67, 1, .6);
                break;
            case "food":
                c.Path($"M 0,{N(H * .3)} Q {N(W * .5)},{N(H * .05)} {N(W)},{N(H * .3)}", w: 1.4);
                c.Rect(0, H * .3, W, H * .7, "rgba(255,255,255,.55)", noStroke: true);
                foreach (var (x, y, rx, ry, hue) in new[] { (.35, .6, .16, .1, 25), (.58, .55, .12, .09, 90), (.5, .75, .14, .08, 12), (.25, .78, .08, .06, 45) })
                    c.Ellipse(W * x, H * y, M * rx * 1.6, M * ry * 1.6, $"hsla({hue},55%,55%,.5)");
                c.Path($"M {N(W * .95)},{N(H * .2)} L {N(W * .7)},{N(H * .62)} M {N(W * .92)},{N(H * .17)} L {N(W * .67)},{N(H * .6)} M {N(W * .98)},{N(H * .23)} L {N(W * .73)},{N(H * .64)}", w: 1.3);
                break;
            default:
                for (var row = 0; row < 7; row++)
                {
                    var y = row * H / 7;
                    c.Line(0, y, W, y, .8, .5);
                    var off = row % 2 == 0 ? 0 : W / 10;
                    for (var x = off; x < W; x += W / 5) c.Line(x, y, x, y + H / 7, .8, .5);
                }
                c.Rect(W * .55, H * .2, W * .35, H * .55, "rgba(255,255,255,.6)", 1.4);
                c.Line(W * .725, H * .2, W * .725, H * .75); c.Line(W * .55, H * .47, W * .9, H * .47);
                break;
        }
    }

    // ═══ Camera: rode pijlen, drone- en standpuntmarkering ═══════════════

    private static void CameraMarks(Canvas c, string camera, string angle)
    {
        double W = c.W, H = c.H, M = c.M;
        switch (camera)
        {
            case "pan": c.Arrow($"M {N(W * .28)},{N(H * .08)} L {N(W * .72)},{N(H * .08)}"); break;
            case "tilt": c.Arrow($"M {N(W * .93)},{N(H * .72)} L {N(W * .93)},{N(H * .28)}"); break;
            case "track":
                c.RedPath($"M {N(W * .2)},{N(H * .955)} L {N(W * .8)},{N(H * .955)} M {N(W * .2)},{N(H * .98)} L {N(W * .8)},{N(H * .98)}", w: .8);
                c.Arrow($"M {N(W * .28)},{N(H * .92)} L {N(W * .72)},{N(H * .92)}");
                break;
            case "handheld": c.RedPath($"M {N(W * .05)},{N(H * .1)} l {N(M * .03)},{N(-M * .03)} l {N(M * .03)},{N(M * .03)} l {N(M * .03)},{N(-M * .03)} l {N(M * .03)},{N(M * .03)}", w: 1.3); break;
            case "gimbal": c.Arrow($"M {N(W * .06)},{N(H * .88)} Q {N(W * .2)},{N(H * .76)} {N(W * .3)},{N(H * .84)} T {N(W * .44)},{N(H * .82)}"); break;
            case "zoom":
                c.Arrow($"M {N(W * .1)},{N(H * .12)} L {N(W * .24)},{N(H * .26)}");
                c.Arrow($"M {N(W * .9)},{N(H * .88)} L {N(W * .76)},{N(H * .74)}");
                break;
            case "drone": c.Arrow($"M {N(W * .18)},{N(H * .24)} Q {N(W * .5)},{N(H * .02)} {N(W * .78)},{N(H * .2)}"); break;
            case "droneFollow": c.Arrow($"M {N(W * .06)},{N(H * .18)} L {N(W * .34)},{N(H * .18)}"); break;
            case "droneOrbit":
                c.Arrow($"M {N(W * .2)},{N(H * .22)} A {N(W * .32)},{N(H * .09)} 0 1 0 {N(W * .74)},{N(H * .16)}");
                break;
            case "droneReveal": c.Arrow($"M {N(W * .1)},{N(H * .9)} Q {N(W * .12)},{N(H * .45)} {N(W * .3)},{N(H * .16)}"); break;
        }

        if (ShotCatalog.IsDrone(camera))
        {
            double x = W - M * .12, y = M * .12, a = M * .055;
            c.RedPath($"M {N(x - a)},{N(y - a)} L {N(x + a)},{N(y + a)} M {N(x + a)},{N(y - a)} L {N(x - a)},{N(y + a)}", w: 1.1);
            foreach (var (dx, dy) in new[] { (-1, -1), (1, -1), (-1, 1), (1, 1) })
                c.RedPath($"M {N(x + dx * a + M * .025)},{N(y + dy * a)} a {N(M * .025)},{N(M * .025)} 0 1 0 {N(-M * .05)},0 a {N(M * .025)},{N(M * .025)} 0 1 0 {N(M * .05)},0", "rgba(255,255,255,.7)", .9);
        }

        if (angle is "low" or "high")
        {
            double x = M * .1, y = angle == "low" ? H - M * .12 : M * .12, rot = angle == "low" ? -28 : 28;
            c.RedPath($"M {N(x - M * .05)},{N(y - M * .03)} h {N(M * .07)} v {N(M * .06)} h {N(-M * .07)} Z M {N(x + M * .02)},{N(y)} l {N(M * .04)},{N(-M * .025)} v {N(M * .05)} Z", "rgba(192,57,43,.25)", 1);
            c.Arrow($"M {N(x + M * .08)},{N(y)} L {N(x + M * .08 + Math.Cos(rot * Math.PI / 180) * M * .1)},{N(y + Math.Sin(rot * Math.PI / 180) * M * .1)}", 1.1);
        }
    }
}
