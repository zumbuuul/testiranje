using EPS.Playwright.Tests.Infrastructure;
using EPS.Playwright.Tests.Pages;

namespace EPS.Playwright.Tests.E2e;

[TestFixture]
[Category("E2E")]
[Category("Kvarovi")]
public sealed class KvaroviE2eTests : E2eTestBase
{
    [Test]
    public async Task Kvar_NeispravanTipPrikazujeGresku_IspravniPodaciOmogucavajuCrudIOtklanjanje()
    {
        var (consumerId, serial) = await PrepareLinkedMeterAsync();
        var resource = new EpsResourcePage(Page, "kvarovi", "/api/kvarovi");
        var faultType = Unique("E2E-KVAR");
        await resource.OpenAsync();
        await FillFaultAsync(resource, consumerId, serial, " ");

        var invalid = await resource.CreateAsync();
        Assert.That(invalid.Status, Is.EqualTo(400));
        await Expect(Page.GetByRole(AriaRole.Alert)).ToBeVisibleAsync();

        await resource.WaitUntilReadyAsync();
        await resource.FillAsync("Tip kvara", faultType);
        var created = await resource.CreateAsync();
        Assert.That(created.Status, Is.EqualTo(201), await created.TextAsync());
        var json = (await created.JsonAsync())!.Value;
        TrackCreated("kvarovi", json);
        var id = json.GetProperty("id").GetInt64();
        await Expect(resource.Row(faultType)).ToHaveCountAsync(1);

        await resource.EditRowAsync(faultType);
        await resource.SelectAsync("Status", "U_OBRADI");
        await resource.FillAsync("Nadležni tim", "E2E tim izmena");
        var updated = await resource.SaveEditAsync(id.ToString());
        Assert.That(updated.Status, Is.EqualTo(204), await updated.TextAsync());

        var resolved = await resource.ResolveFaultAsync(id, DateTime.Now);
        Assert.That(resolved.Status, Is.EqualTo(204), await resolved.TextAsync());
        await Expect(resource.Row(faultType)).ToContainTextAsync("OTKLONJEN");

        var deleted = await resource.DeleteRowAsync(id.ToString(), faultType);
        Assert.That(deleted.Status, Is.EqualTo(204), await deleted.TextAsync());
        await Expect(resource.Row(faultType)).ToHaveCountAsync(0);
    }

    private static async Task FillFaultAsync(EpsResourcePage resource, long consumerId, string serial, string type)
    {
        await resource.FillAsync("Serijski broj brojila", serial);
        await resource.FillAsync("ID potrošača", consumerId.ToString());
        await resource.FillAsync("Datum prijave", DateTime.Now.AddHours(-2).ToString("yyyy-MM-ddTHH:mm"));
        await resource.FillAsync("Tip kvara", type);
        await resource.SelectAsync("Status", "PRIJAVLJEN");
        await resource.SelectAsync("Prioritet", "VISOK");
        await resource.FillAsync("Opis problema", "E2E opis problema");
    }
}
