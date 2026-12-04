using EPS.Playwright.Tests.Infrastructure;
using EPS.Playwright.Tests.Pages;

namespace EPS.Playwright.Tests.E2e;

[TestFixture]
[Category("E2E")]
[Category("Brojila")]
public sealed class BrojilaE2eTests : E2eTestBase
{
    [Test]
    public async Task Brojilo_NeispravanSerijskiBrojPrikazujeGresku_IspravniPodaciOmogucavajuCrud()
    {
        var resource = new EpsResourcePage(Page, "brojila", "/api/brojila");
        var serial = Unique("E2E-BROJILO");
        await resource.OpenAsync();
        await resource.FillAsync("Serijski broj", " ");
        await resource.FillAsync("Datum instalacije", DateTime.Today.AddDays(-5).ToString("yyyy-MM-ddTHH:mm"));
        await resource.FillAsync("Status", "AKTIVNO");
        await resource.SelectManyAsync("Tipovi brojila", "JEDNOFAZNO");

        var invalid = await resource.CreateAsync();
        Assert.That(invalid.Status, Is.EqualTo(400));
        await Expect(Page.GetByRole(AriaRole.Alert)).ToBeVisibleAsync();

        await resource.WaitUntilReadyAsync();
        await resource.FillAsync("Serijski broj", serial);
        await resource.FillAsync("Lokacija", "E2E lokacija");
        var created = await resource.CreateAsync();
        Assert.That(created.Status, Is.EqualTo(201), await created.TextAsync());
        var json = (await created.JsonAsync())!.Value;
        TrackCreated("brojila", json);
        await Expect(resource.Row(serial)).ToHaveCountAsync(1);

        await resource.EditRowAsync(serial);
        await resource.FillAsync("Status", "SERVISIRANO");
        var updated = await resource.SaveEditAsync(serial);
        Assert.That(updated.Status, Is.EqualTo(204), await updated.TextAsync());
        await Expect(resource.Row(serial)).ToContainTextAsync("SERVISIRANO");

        var deleted = await resource.DeleteRowAsync(serial, serial);
        Assert.That(deleted.Status, Is.EqualTo(204), await deleted.TextAsync());
        await Expect(resource.Row(serial)).ToHaveCountAsync(0);
    }
}
