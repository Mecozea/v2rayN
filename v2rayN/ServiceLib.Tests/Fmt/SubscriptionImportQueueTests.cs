namespace ServiceLib.Tests.Fmt;

public class SubscriptionImportQueueTests
{
    [Test]
    public async Task RepeatedActivationCoalescesUntilImportCompletes()
    {
        var queue = new SubscriptionImportQueue();
        var request = new SubscriptionImportUri("https://sub.example/current", "First import");

        await queue.TryEnqueue(request).Should().BeTrue();
        await queue.TryDequeue(out var pending).Should().BeTrue();
        await queue.TryEnqueue(request with { Name = "Repeated activation" }).Should().BeTrue();
        await queue.TryDequeue(out _).Should().BeFalse();

        queue.Complete(pending!);

        await queue.TryEnqueue(request).Should().BeTrue();
        await queue.TryDequeue(out var next).Should().BeTrue();
        await next!.Url.Should().BeEqualTo(request.Url);
    }

    [Test]
    public async Task CapacityIncludesTheImportAlreadyOpenInTheEditor()
    {
        var queue = new SubscriptionImportQueue();
        for (var index = 0; index < 16; index++)
        {
            await queue.TryEnqueue(new SubscriptionImportUri($"https://sub.example/{index}", "Import")).Should().BeTrue();
        }
        await queue.TryDequeue(out var active).Should().BeTrue();
        var overflow = new SubscriptionImportUri("https://sub.example/overflow", "Overflow");

        await queue.TryEnqueue(overflow).Should().BeFalse();
        await queue.TryEnqueue(active!).Should().BeTrue();

        queue.Complete(active!);

        await queue.TryEnqueue(overflow).Should().BeTrue();
    }
}
