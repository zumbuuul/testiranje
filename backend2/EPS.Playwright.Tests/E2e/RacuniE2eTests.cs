using EPS.Playwright.Tests.Infrastructure;
using EPS.Playwright.Tests.Pages;

namespace EPS.Playwright.Tests.E2e;

[TestFixture]
[Category("E2E")]
[Category("Racuni")]
public sealed class RacuniE2eTests : E2eTestBase
{
    [Test]
    public async Task Racun_NegativanIznosPrikazujeGresku_IspravniPodaciOmogucavajuCrud()
    {
        var scenario = await PrepareMeasurementWithoutBillAsync();
        var resource = new EpsResourcePage(Page, "racuni", "/api/racuni");
        var number = Unique("E2E-RACUN");
        await resource.OpenAsync();
        await FillValidBillAsync(resource, scenario.ConsumerId, scenario.MeasurementId, number);
        await resource.FillAsync("Iznos bez PDV-a", "-1");

        var invalid = await resource.CreateAsync();
        Assert.That(invalid.Status, Is.EqualTo(400));
        await Expect(Page.GetByRole(AriaRole.Alert)).ToBeVisibleAsync();

        await resource.WaitUntilReadyAsync();
        await resource.FillAsync("Iznos bez PDV-a", "100");
        var created = await resource.CreateAsync();
        Assert.That(created.Status, Is.EqualTo(201), await created.TextAsync());
        var json = (await created.JsonAsync())!.Value;
        TrackCreated("racuni", json);
        await Expect(resource.Row(number)).ToHaveCountAsync(1);

        await resource.EditRowAsync(number);
        await resource.FillAsync("Status", "PLACEN");
        var updated = await resource.SaveEditAsync(number);
        Assert.That(updated.Status, Is.EqualTo(204), await updated.TextAsync());
        await Expect(resource.Row(number)).ToContainTextAsync("PLACEN");

        var deleted = await resource.DeleteRowAsync(number, number);
        Assert.That(deleted.Status, Is.EqualTo(204), await deleted.TextAsync());
        await Expect(resource.Row(number)).ToHaveCountAsync(0);
    }

    private static async Task FillValidBillAsync(EpsResourcePage resource, long consumerId, long measurementId, string number)
    {
        var today = DateTime.Today;
        await resource.FillAsync("Broj računa", number);
        await resource.FillAsync("ID potrošača", consumerId.ToString());
        await resource.FillAsync("ID merenja", measurementId.ToString());
        await resource.FillAsync("Datum izdavanja", today.ToString("yyyy-MM-dd"));
        await resource.FillAsync("Rok plaćanja", today.AddDays(20).ToString("yyyy-MM-dd"));
        await resource.FillAsync("Period potrošnje od", new DateTime(today.Year, today.Month, 1).ToString("yyyy-MM-dd"));
        await resource.FillAsync("Period potrošnje do", today.ToString("yyyy-MM-dd"));
        await resource.FillAsync("PDV *", "20", exact: true);
        await resource.FillAsync("Status", "POSLAT");
        await resource.FillAsync("Način plaćanja", "UPLATNICA");
    }
}
