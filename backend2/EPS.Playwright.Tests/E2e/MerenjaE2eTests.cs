using EPS.Playwright.Tests.Infrastructure;
using EPS.Playwright.Tests.Pages;

namespace EPS.Playwright.Tests.E2e;

[TestFixture]
[Category("E2E")]
[Category("Merenja")]
public sealed class MerenjaE2eTests : E2eTestBase
{
    [Test]
    public async Task Merenje_NeispravanKomentarPrikazujeGresku_IspravniPodaciKreirajuRacun()
    {
        var (consumerId, serial) = await PrepareLinkedMeterAsync();
        var resource = new EpsResourcePage(Page, "merenja", "/api/merenja");
        var comment = Unique("E2E-merenje");
        await resource.OpenAsync();
        await resource.FillAsync("Serijski broj brojila", serial);
        await FillMeasurementAsync(resource, " ");

        var invalid = await resource.CreateAsync();
        Assert.That(invalid.Status, Is.EqualTo(400));
        await Expect(Page.GetByRole(AriaRole.Alert)).ToBeVisibleAsync();

        await resource.WaitUntilReadyAsync();
        await resource.FillAsync("Komentar", comment);
        var created = await resource.CreateAsync();
        Assert.That(created.Status, Is.EqualTo(201), await created.TextAsync());
        var json = (await created.JsonAsync())!.Value;
        TrackCreated("merenja", json);
        var id = json.GetProperty("id").GetInt64();
        await Expect(resource.Row(serial)).ToHaveCountAsync(1);

        var billResponse = await Api.GetAsync($"/api/merenja/{id}/racun");
        Assert.That(billResponse.Status, Is.EqualTo(200), await billResponse.TextAsync());
        var billNumber = (await billResponse.JsonAsync())!.Value.GetProperty("brojRacuna").GetString()!;
        TrackCreated("racuni", (await billResponse.JsonAsync())!.Value);

        await resource.EditRowAsync(serial);
        await Expect(resource.Field("Validirano")).ToHaveValueAsync("NE");
        await resource.FillAsync("Komentar", comment + "-izmenjen");
        var updated = await resource.SaveEditAsync(id.ToString());
        Assert.That(updated.Status, Is.EqualTo(204), await updated.TextAsync());
        await resource.Row(serial).GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Detalji" }).ClickAsync();
        await Expect(Page.Locator(".detail-modal")).ToContainTextAsync(comment + "-izmenjen");
        await Page.Locator(".detail-modal").GetByRole(AriaRole.Button).ClickAsync();

        var blockedDelete = await resource.DeleteRowAsync(id.ToString(), serial);
        Assert.That(blockedDelete.Status, Is.EqualTo(409));
        await Expect(Page.GetByRole(AriaRole.Alert)).ToContainTextAsync("Merenje ima racune");

        var bills = new EpsResourcePage(Page, "racuni", "/api/racuni");
        await bills.OpenAsync();
        var billDelete = await bills.DeleteRowAsync(billNumber, billNumber);
        Assert.That(billDelete.Status, Is.EqualTo(204), await billDelete.TextAsync());

        await resource.OpenAsync();
        var measurementDelete = await resource.DeleteRowAsync(id.ToString(), serial);
        Assert.That(measurementDelete.Status, Is.EqualTo(204), await measurementDelete.TextAsync());
        await Expect(resource.Row(serial)).ToHaveCountAsync(0);
    }

    private static async Task FillMeasurementAsync(EpsResourcePage resource, string comment)
    {
        await resource.FillAsync("Datum i vreme", DateTime.Now.AddMinutes(-5).ToString("yyyy-MM-ddTHH:mm"));
        await resource.FillAsync("Aktivna potrošnja", "12.5", exact: true);
        await resource.FillAsync("Reaktivna potrošnja", "2.5");
        await resource.FillAsync("Snaga", "1.5");
        await resource.FillAsync("Napon", "230");
        await resource.FillAsync("Struja", "5");
        await resource.FillAsync("Tip merenja", "PERIODICNO");
        await resource.SelectAsync("Tip izvora", "RUCNO_OCITAVANJE");
        await resource.SelectAsync("Validirano", "NE");
        await resource.FillAsync("Komentar", comment);
    }
}
