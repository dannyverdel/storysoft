// PROTOTYPE — wegwerpcode. Wordt door de werkruimte naar alle schermen gecascadeerd:
// de werkruimte (gebruiker, organisatie, data) plus links tussen de schermen.
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using Storysoft.Prototype.WorkspaceUi.Data;

namespace Storysoft.Prototype.WorkspaceUi.Components.Studio;

public sealed class StudioContext(Workspace ws, NavigationManager nav)
{
    public Workspace Ws => ws;
    public string T(string key) => ws.T(key);
    public string T(string key, params object[] args) => ws.T(key, args);

    /// <summary>Link binnen de werkruimte. view: home | customer | project | storyboard | team.</summary>
    public string Href(string? view = null, string? id = null, string? org = null)
    {
        var url = $"prototype/workspace?user={Uri.EscapeDataString(ws.User.Id)}&org={Uri.EscapeDataString(org ?? ws.Org.Id)}";
        if (view is not null and not "home") url += $"&view={view}";
        if (id is not null) url += $"&id={Uri.EscapeDataString(id)}";
        return url;
    }

    public string HrefFor(Customer c) => Href("customer", c.Id);
    public string HrefFor(Project p) => Href("project", p.Id);
    public string HrefFor(Storyboard sb) => Href("storyboard", sb.Id);

    public void Go(string href) => nav.NavigateTo(href);

    public string ShareUrl(ShareInfo share) => nav.BaseUri + "s/" + share.Code;
}

/// <summary>Ontvangt aanroepen uit storysoft.js (upload klaar, shot versleept, fout).</summary>
public sealed class SheetBridge(
    Func<string?, string, bool, MediaKind, Task> onMedia,
    Func<string, int, Task> onMove,
    Func<string?, bool, Task> onBusy,
    Func<string, Task> onFailed,
    Func<string, double, double, double, Task> onReframe)
{
    /// <summary>Na slepen of zoomen in de shot-editor (storysoft.js): nieuwe kadrering bewaren.</summary>
    [JSInvokable] public Task Reframe(string frameId, double x, double y, double zoom) => onReframe(frameId, x, y, zoom);

    [JSInvokable]
    public Task MediaAdded(string? frameId, string src, bool isVideo, string kind) =>
        onMedia(frameId, src, isVideo, kind == "link" ? MediaKind.Link : MediaKind.Upload);

    [JSInvokable] public Task MoveFrame(string frameId, int toIndex) => onMove(frameId, toIndex);
    [JSInvokable] public Task Busy(string? frameId, bool busy) => onBusy(frameId, busy);
    [JSInvokable] public Task Failed(string message) => onFailed(message);
}
