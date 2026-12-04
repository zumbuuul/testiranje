using EPS.Playwright.Tests.Infrastructure;
using EPS.Playwright.Tests.Pages;

namespace EPS.Playwright.Tests.E2e;

[TestFixture]
[Category("E2E")]
[Category("Potrosaci")]
public sealed class PotrosaciE2eTests : E2eTestBase
{
    [Test]
    public async Task Domacinstvo_NeispravanJmbgPrikazujeGresku_IspravniPodaciOmogucavajuCrud()
    {
        var resource = new EpsResourcePage(Page, "potrosaci", "/api/potrosaci");
        var surname = Unique("E2E-Potrosac");
        var email = $"{Guid.NewGuid():N}@example.test";
        var jmbg = UniqueDigits(13);
        await resource.OpenAsync();
        await resource.SelectAsync("Tip potrošača", "DOMACINSTVO");
        await resource.FillAsync("E-pošta", email);
        await resource.FillAsync("Telefon", "06" + UniqueDigits(8));
        await resource.FillAsync("Adresa", "E2E adresa 1");
        await resource.FillAsync("Grad", "Beograd");
        await resource.FillAsync("Status", "AKTIVAN");
        await resource.FillAsync("Kategorija tarife", "PLAVA");
        await resource.FillAsync("Ime", "E2E", exact: true);
        await resource.FillAsync("Prezime", surname);
        await resource.FillAsync("JMBG", "12A");

        var invalid = await resource.CreateAsync();
        Assert.That(invalid.Status, Is.EqualTo(400));
        await Expect(Page.GetByRole(AriaRole.Alert)).ToBeVisibleAsync();

        await resource.WaitUntilReadyAsync();
        await resource.FillAsync("JMBG", jmbg);
        var created = await resource.CreateAsync();
        Assert.That(created.Status, Is.EqualTo(201), await created.TextAsync());
        var json = (await created.JsonAsync())!.Value;
        TrackCreated("potrosaci", json);
        var id = json.GetProperty("id").GetInt64();
        await Expect(resource.Row(surname)).ToHaveCountAsync(1);

        await resource.EditRowAsync(surname);
        await resource.FillAsync("Grad", "Novi Sad");
        var updated = await resource.SaveEditAsync(id.ToString());
        Assert.That(updated.Status, Is.EqualTo(204), await updated.TextAsync());
        await Expect(resource.Row(surname)).ToContainTextAsync("Novi Sad");

        var deleted = await resource.DeleteRowAsync(id.ToString(), surname);
        Assert.That(deleted.Status, Is.EqualTo(204), await deleted.TextAsync());
        await Expect(resource.Row(surname)).ToHaveCountAsync(0);
    }
}
