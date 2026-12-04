using app.DTO;
using EPS.Playwright.Tests.Infrastructure;

namespace EPS.Playwright.Tests.Api;

[TestFixture]
[Category("API")]
[Category("Stanja")]
public sealed class StanjaApiTests : ApiTestBase
{
    [Test]
    public async Task Crud_IspravniPodaci_KreiraVracaMenjaIBriseStanje()
    {
        var id = await CreateStateAsync();
        var get = await Api.GetAsync($"/api/stanja/{id}");
        var saved = (await get.JsonAsync())!.Value;
        Assert.That(get.Status, Is.EqualTo(200));
        Assert.That(saved.GetProperty("lokacija").GetString(), Does.StartWith("EPS API lokacija"));

        var dto = ValidState();
        dto.Lokacija = "Izmenjena lokacija API";
        dto.NaponskiNivo = 220m;
        dto.Gubitak = 3m;
        var put = await PutAsync($"/api/stanja/{id}", dto);
        var updated = (await (await Api.GetAsync($"/api/stanja/{id}")).JsonAsync())!.Value;
        Assert.That(put.Status, Is.EqualTo(204));
        Assert.That(updated.GetProperty("lokacija").GetString(), Is.EqualTo("Izmenjena lokacija API"));
        Assert.That(updated.GetProperty("naponskiNivo").GetDecimal(), Is.EqualTo(220m));
        Assert.That(updated.GetProperty("gubitak").GetDecimal(), Is.EqualTo(3m));

        var delete = await Api.DeleteAsync($"/api/stanja/{id}");
        Assert.That(delete.Status, Is.EqualTo(204));
        Assert.That((await Api.GetAsync($"/api/stanja/{id}")).Status, Is.EqualTo(404));
    }

    [Test]
    public async Task GetAll_SadrziKreiranoStanje()
    {
        var id = await CreateStateAsync();

        var response = await Api.GetAsync("/api/stanja");

        Assert.That(response.Status, Is.EqualTo(200));
        Assert.That((await response.JsonAsync())!.Value.EnumerateArray().Any(x => x.GetProperty("id").GetInt64() == id), Is.True);
    }

    [Test]
    public async Task Crud_NepostojeciId_Vraca404()
    {
        var id = long.MaxValue;
        var get = await Api.GetAsync($"/api/stanja/{id}");
        var put = await PutAsync($"/api/stanja/{id}", ValidState());
        var delete = await Api.DeleteAsync($"/api/stanja/{id}");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(get.Status, Is.EqualTo(404));
            Assert.That(put.Status, Is.EqualTo(404));
            Assert.That(delete.Status, Is.EqualTo(404));
        }
    }

    [Test]
    public async Task PostAndPut_NeispravanPodatak_Vracaju400([ValueSource(nameof(InvalidFields))] string field)
    {
        var invalidPost = await PostAsync("/api/stanja", InvalidState(field));
        var id = await CreateStateAsync();
        var invalidPut = await PutAsync($"/api/stanja/{id}", InvalidState(field));

        Assert.That(invalidPost.Status, Is.EqualTo(400), $"POST field={field}: {await invalidPost.TextAsync()}");
        Assert.That(invalidPut.Status, Is.EqualTo(400), $"PUT field={field}: {await invalidPut.TextAsync()}");
    }

    private static readonly string[] InvalidFields = ["date", "location", "transformer", "status", "voltage", "production", "distribution", "loss", "consumption"];

    private static StanjeSaveDto InvalidState(string field)
    {
        var dto = ValidState();
        switch (field)
        {
            case "date": dto.DatumIVreme = default; break;
            case "location": dto.Lokacija = " "; break;
            case "transformer": dto.Transformator = " "; break;
            case "status": dto.Status = " "; break;
            case "voltage": dto.NaponskiNivo = -1m; break;
            case "production": dto.ProizvedenaEnergija = -1m; break;
            case "distribution": dto.DistribuiranaEnergija = -1m; break;
            case "loss": dto.Gubitak = -1m; break;
            case "consumption": dto.UkupnaPotrosnja = -1m; break;
        }
        return dto;
    }
}
