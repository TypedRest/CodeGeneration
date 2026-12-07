using SmokeTest.CSharp.InlineClient;

namespace SmokeTest.CSharp;

public static class InlineUsage
{
    // Inline request and response bodies get types named after their endpoint, with nested inline schemas named after those
    public static async Task<InviteResponseStatus?> Invite(IInlineClient client, string id, CancellationToken cancellationToken = default)
    {
        var request = new InviteRequest {Message = "Let's share contacts", Delivery = new InviteRequestDelivery {Channel = InviteRequestDeliveryChannel.Email}};
        var response = await client.Contacts[id].Invite.InvokeAsync(request, cancellationToken);
        return response.Status;
    }

    // Arrays of inline objects get a type for their items, named after the singular of the property
    public static async Task<List<DuplicatesResponseMatch>> FindDuplicates(IInlineClient client, int threshold, CancellationToken cancellationToken = default)
        => (await client.Duplicates.InvokeAsync(new DuplicatesRequest {Threshold = threshold}, cancellationToken)).Matches ?? [];
}
