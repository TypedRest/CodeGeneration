using System.Text.Json;
using System.Text.Json.Nodes;
using SmokeTest.CSharp.UntypedClient;
using TypedRest.Endpoints.Generic;

namespace SmokeTest.CSharp;

public static class UntypedUsage
{
    // Generated for System.Text.Json, so untyped schemas have to use its JsonObject rather than Newtonsoft's JObject
    public static Widget RoundTrip()
    {
        var widget = new Widget
        {
            Name = "Test",
            Metadata = new JsonObject {["owner"] = "alice"},
            Settings = new Dictionary<string, JsonObject> {["build"] = new() {["parallel"] = true}}
        };
        return JsonSerializer.Deserialize<Widget>(JsonSerializer.Serialize(widget))!;
    }

    public static async Task<IElementEndpoint<Widget>?> CreateWidget(IUntypedClient client, Widget widget, CancellationToken cancellationToken = default)
        => await client.Widgets.CreateAsync(widget, cancellationToken);
}
