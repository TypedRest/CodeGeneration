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
        widget.Owners.Add("alice");
        return JsonSerializer.Deserialize<Widget>(JsonSerializer.Serialize(widget))!;
    }

    // The oneOf variants are merged into one class, with the discriminator telling them apart
    public static string DescribePet(Pet pet)
        => pet.PetType switch
        {
            PetPetType.Cat => $"A cat with {pet.Lives} lives",
            PetPetType.Dog => pet.Barks == true ? "A barking dog" : "A quiet dog",
            _ => "Unknown"
        };

    // Variants disagree on the type of "toy", so it is untyped
    public static JsonNode? PetToy(Pet pet)
        => pet.Toy;

    public static async Task<IElementEndpoint<Widget>?> CreateWidget(IUntypedClient client, Widget widget, CancellationToken cancellationToken = default)
        => await client.Widgets.CreateAsync(widget, cancellationToken);
}
