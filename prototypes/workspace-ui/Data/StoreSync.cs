// PROTOTYPE — wegwerpcode. Bewaart de nepdata in de browser en houdt tabbladen gelijk (zie wwwroot/storysoft-sync.js).
// Laatste wijziging wint; er is geen samenvoegen. Prima voor een demo, niet voor echt gebruik.
using Microsoft.JSInterop;

namespace Storysoft.Prototype.WorkspaceUi.Data;

public sealed class StoreSync(MockStore store, IJSRuntime js) : IDisposable
{
    private DotNetObjectReference<StoreSync>? self;
    private Task? pendingSave;

    private sealed record StartResult(string? State, Dictionary<string, string>? Media);

    /// <summary>Voor de eerste render: bewaarde stand inlezen, of bij het eerste bezoek de seed bewaren.</summary>
    public async Task StartAsync()
    {
        self = DotNetObjectReference.Create(this);
        var r = await js.InvokeAsync<StartResult>("storysoftSync.start", self);
        foreach (var (id, url) in r.Media ?? []) store.MediaUrls[id] = url;
        if (r.State is null || !store.TryImport(r.State)) await SaveAsync();
        store.Edited += OnEdited;
    }

    /// <summary>"Data resetten": opslag leeg, daarna de seed (die via Notify weer bewaard wordt).</summary>
    public async Task ResetAsync()
    {
        await js.InvokeVoidAsync("storysoftSync.reset");
        store.Reset();
    }

    // Wijzigingen kort bundelen (een snelle reeks bewerkingen = één keer bewaren).
    private void OnEdited() => pendingSave ??= SaveSoonAsync();

    private async Task SaveSoonAsync()
    {
        await Task.Delay(80);
        pendingSave = null;
        await SaveAsync();
    }

    private Task SaveAsync() => js.InvokeVoidAsync("storysoftSync.save", store.Export()).AsTask();

    [JSInvokable]
    public void RemoteChanged(string state, Dictionary<string, string> media)
    {
        foreach (var (id, url) in media) store.MediaUrls[id] = url;
        if (store.TryImport(state)) store.RaiseChanged();
    }

    [JSInvokable]
    public void MediaUrl(string id, string url) => store.MediaUrls[id] = url;

    public void Dispose()
    {
        store.Edited -= OnEdited;
        self?.Dispose();
    }
}
