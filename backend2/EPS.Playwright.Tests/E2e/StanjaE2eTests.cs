using EPS.Playwright.Tests.Infrastructure;
using EPS.Playwright.Tests.Pages;

namespace EPS.Playwright.Tests.E2e;

[TestFixture]
[Category("E2E")]
[Category("Stanja")]
public sealed class StanjaE2eTests : E2eTestBase
{
    [Test]
    public async Task Stanje_NegativanNaponPrikazujeGresku_IspravniPodaciOmogucavajuCrud()
    {
        var resource = new EpsResourcePage(Page, "stanja", "/api/stanja");
        var location = Unique("E2E-stanica");
        await resource.OpenAsync();
        await FillValidStateAsync(resource, location);
        await resource.FillAsync("Naponski nivo", "-1");

        var invalid = await resource.CreateAsync();
        Assert.That(invalid.Status, Is.EqualTo(400));
        await Expect(Page.GetByRole(AriaRole.Alert)).ToBeVisibleAsync();

        await resource.WaitUntilReadyAsync();
        await resource.FillAsync("Naponski nivo", "110");
        var created = await resource.CreateAsync();
        Assert.That(created.Status, Is.EqualTo(201), await created.TextAsync());
        var json = (await created.JsonAsync())!.Value;
        TrackCreated("stanja", json);
        var id = json.GetProperty("id").GetInt64();
        await Expect(resource.Row(location)).ToHaveCountAsync(1);

        await resource.EditRowAsync(location);
        await resource.FillAsync("Lokacija", location + "-izmenjena");
        var updated = await resource.SaveEditAsync(id.ToString());
        Assert.That(updated.Status, Is.EqualTo(204), await updated.TextAsync());
        await Expect(resource.Row(location + "-izmenjena")).ToHaveCountAsync(1);

        var deleted = await resource.DeleteRowAsync(id.ToString(), location + "-izmenjena");
        Assert.That(deleted.Status, Is.EqualTo(204), await deleted.TextAsync());
        await Expect(resource.Row(location + "-izmenjena")).ToHaveCountAsync(0);
    }

    private static async Task FillValidStateAsync(EpsResourcePage resource, string location)
    {
        var now = DateTime.Now;
        await resource.FillAsync("Datum i vreme", now.ToString("yyyy-MM-ddTHH:mm"));
        await resource.FillAsync("Lokacija", location);
        await resource.FillAsync("Naponski nivo", "110");
        await resource.FillAsync("Status", "STABILNO");
        await resource.FillAsync("Transformator", Unique("E2E-transformator"));
        await resource.FillAsync("Ukupna potrošnja", "10");
        await resource.FillAsync("Gubitak", "1");
        await resource.FillAsync("Distribuirana energija", "9");
        await resource.FillAsync("Proizvedena energija", "10");
    }
}
