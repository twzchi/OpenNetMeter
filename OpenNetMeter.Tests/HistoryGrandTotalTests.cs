using OpenNetMeter.PlatformAbstractions;
using OpenNetMeter.Services;
using OpenNetMeter.Utilities;
using OpenNetMeter.ViewModels;

namespace OpenNetMeter.Tests;

[Collection(ApplicationDbCollection.Name)]
public class HistoryGrandTotalTests
{
    private sealed class NoLinks : IExternalLinkService
    {
        public void Open(string uri) { }
    }

    [Fact]
    public async Task AllTimeTotals_IncludeEveryAdapterAndDate_WhileFilteredTotalsFollowTheFilter()
    {
        using var db = new TestUsageDb();
        db.AddUsage(DateTime.Today, "Wi-Fi", "chrome", 100, 10);
        db.AddUsage(DateTime.Today, "Ethernet", "teams", 300, 30);
        db.AddUsage(DateTime.Today.AddDays(-30), "Wi-Fi", "old-app", 50, 5);
        var history = Create(db);
        history.PreferredProfile = "Wi-Fi";

        history.Activate();
        await history.PendingLoad;

        Assert.Equal(100, history.TotalDownload);
        Assert.Equal(10, history.TotalUpload);
        Assert.Equal(ByteSizeFormatter.FormatBytes(450), history.AllTimeDownloadText);
        Assert.Equal(ByteSizeFormatter.FormatBytes(45), history.AllTimeUploadText);
        Assert.Equal(ByteSizeFormatter.FormatBytes(495), history.AllTimeTotalText);

        history.SelectedProfile = "Ethernet";
        history.FilterCommand.Execute(null);
        await history.PendingLoad;

        Assert.Equal(300, history.TotalDownload);
        Assert.Equal(30, history.TotalUpload);
        Assert.Equal(ByteSizeFormatter.FormatBytes(450), history.AllTimeDownloadText);
        Assert.Equal(ByteSizeFormatter.FormatBytes(45), history.AllTimeUploadText);
    }

    [Fact]
    public async Task DeleteAllDbFiles_ClearsFilteredAndAllTimeTotals()
    {
        using var db = new TestUsageDb();
        db.AddUsage(DateTime.Today, "Wi-Fi", "chrome", 100, 10);
        var history = Create(db);
        history.Activate();
        await history.PendingLoad;
        // Windows cannot delete the SQLite file while the seed connection is still open.
        db.Dispose();

        history.DeleteAllDbFiles();

        Assert.Equal(0, history.TotalDownload);
        Assert.Equal(0, history.TotalUpload);
        Assert.Equal(ByteSizeFormatter.FormatBytes(0), history.AllTimeDownloadText);
        Assert.Equal(ByteSizeFormatter.FormatBytes(0), history.AllTimeUploadText);
        Assert.Equal(ByteSizeFormatter.FormatBytes(0), history.AllTimeTotalText);
    }

    private static HistoryViewModel Create(TestUsageDb db) =>
        new(db.Path, new PlaceholderProcessIconService(), new NoLinks(),
            new PlaceholderFileSaveDialogService(), new PlaceholderFileRevealService(), action => action());
}
