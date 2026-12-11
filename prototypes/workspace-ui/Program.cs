// PROTOTYPE — wegwerpcode. Draait volledig in de browser (Blazor WebAssembly), zodat het als losse bestanden
// op GitHub Pages kan (zie .github/workflows/prototype-pages.yml en NOTES.md).
// Lokaal: dotnet run --project prototypes/workspace-ui  →  http://localhost:5252
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Microsoft.Extensions.Options;
using Storysoft.Prototype.WorkspaceUi.Components;
using Storysoft.Prototype.WorkspaceUi.Data;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<Routes>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

// Nepdata in de browser. StoreSync bewaart die in IndexedDB en deelt elke wijziging met de andere tabbladen,
// zodat een deellink in een ander tabblad hetzelfde storyboard ziet (zoals eerder met de server).
builder.Services.AddSingleton<MockStore>();
builder.Services.AddSingleton<StoreSync>();

// AI-schets staat uit: zonder server kan de API-sleutel nergens veilig staan (zie NOTES.md).
builder.Services.AddSingleton(Options.Create(new AiImageOptions()));
builder.Services.AddSingleton(new HttpClient { Timeout = TimeSpan.FromMinutes(3) });
builder.Services.AddSingleton<AiImageService>();

var host = builder.Build();
await host.Services.GetRequiredService<StoreSync>().StartAsync();
await host.RunAsync();
