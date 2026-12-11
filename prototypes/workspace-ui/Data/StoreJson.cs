// PROTOTYPE — wegwerpcode. De bewaarde stand (IndexedDB, zie StoreSync) als JSON.
// Met source generation: de (de)serialisatiecode wordt bij het bouwen gemaakt. Via reflectie kostte één keer
// bewaren in de browser (WebAssembly) tot ruim 200 ms, kort na elke klik, en dat voelde als haperen.
using System.Text.Json.Serialization;

namespace Storysoft.Prototype.WorkspaceUi.Data;

internal sealed record StoreSnapshot(
    int Version, List<Organization> Orgs, List<User> Users, List<Membership> Memberships, List<Invite> Invites,
    List<Customer> Customers, List<Project> Projects, List<Storyboard> Storyboards);

// Afgeleide eigenschappen (zoals Duration, IsOpen) niet opslaan: ze worden toch opnieuw berekend.
[JsonSourceGenerationOptions(IgnoreReadOnlyProperties = true)]
[JsonSerializable(typeof(StoreSnapshot))]
internal sealed partial class StoreJson : JsonSerializerContext;
