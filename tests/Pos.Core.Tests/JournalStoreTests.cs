using Pos.Core.Data;

namespace Pos.Core.Tests;

public sealed class JournalStoreTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "pos-tests-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_dir)) Directory.Delete(_dir, recursive: true);
    }

    [Fact]
    public void Journals_replay_into_the_same_state()
    {
        var t = new TestStore(new JournalStore(_dir)).Stocked();
        var sale = t.Sell((TestStore.Rice, 3));
        t.Returns.Return(sale.ReceiptNo, new Dictionary<string, int> { ["RICE"] = 1 });

        var reopened = new TestStore(new JournalStore(_dir));
        Assert.Equal(18, reopened.Inventory.OnHand("RICE"));
        Assert.Equal(70m, reopened.Inventory.AverageCost("RICE"));
        Assert.NotNull(reopened.Store.ByReceipt(sale.ReceiptNo));
        Assert.Single(reopened.Store.ReturnsFor(sale.ReceiptNo));
        Assert.Equal(2, reopened.Store.LastSequence(new DateOnly(2025, 7, 14)));
    }

    [Fact]
    public void A_torn_last_line_is_skipped()
    {
        new TestStore(new JournalStore(_dir)).Stocked();
        File.AppendAllText(Path.Combine(_dir, "movements.jsonl"), "{\"Sku\":\"RICE\",\"Quan");
        var reopened = new TestStore(new JournalStore(_dir));
        Assert.Equal(20, reopened.Inventory.OnHand("RICE"));
    }
}
