using app.DTO;
using EPS.Playwright.Tests.Infrastructure;

namespace EPS.Playwright.Tests.Api;

[TestFixture]
[Category("API")]
[Category("Merenja")]
public sealed class MerenjaApiTests : ApiTestBase
{
    [Test]
    public async Task Crud_IspravniPodaci_KreiraRacunMenjaIbriseMerenje()
    {
        var scenario = await CreateMeasurementScenarioAsync();
        var consumerId = scenario.ConsumerId;
        var serial = scenario.Serial;
        var dto = ValidMeasurement(serial);
        var id = scenario.MeasurementId;

        var get = await Api.GetAsync($"/api/merenja/{id}");
        var data = (await get.JsonAsync())!.Value;
        var invoiceResponse = await Api.GetAsync($"/api/merenja/{id}/racun");
        Assert.That(invoiceResponse.Status, Is.EqualTo(200));
        var invoice = (await invoiceResponse.JsonAsync())!.Value;
        var invoiceNumber = invoice.GetProperty("brojRacuna").GetString()!;

        using (Assert.EnterMultipleScope())
        {
            Assert.That(get.Status, Is.EqualTo(200));
            Assert.That(data.GetProperty("serijskiBroj").GetString(), Is.EqualTo(serial));
            Assert.That(data.GetProperty("potrosnjaAktivna").GetDecimal(), Is.EqualTo(dto.PotrosnjaAktivna));
            Assert.That(invoice.GetProperty("potrosacId").GetInt64(), Is.EqualTo(consumerId));
        }

        var invoiceDelete = await Api.DeleteAsync($"/api/racuni/{Uri.EscapeDataString(invoiceNumber)}");
        Assert.That(invoiceDelete.Status, Is.EqualTo(204));
        var delete = await Api.DeleteAsync($"/api/merenja/{id}");
        Assert.That(delete.Status, Is.EqualTo(204));
        Assert.That((await Api.GetAsync($"/api/merenja/{id}")).Status, Is.EqualTo(404));
    }

    [Test]
    public async Task GetAll_SadrziKreiranoMerenje()
    {
        var scenario = await CreateMeasurementScenarioAsync();

        var response = await Api.GetAsync("/api/merenja");

        Assert.That(response.Status, Is.EqualTo(200));
        Assert.That((await response.JsonAsync())!.Value.EnumerateArray().Any(x => x.GetProperty("id").GetInt64() == scenario.MeasurementId), Is.True);
    }

    [Test]
    public async Task Put_PostojeciZapis_MenjaMerenje()
    {
        var scenario = await CreateMeasurementScenarioAsync();
        var dto = ValidMeasurement(scenario.Serial);
        dto.PotrosnjaAktivna = 25m;
        dto.Komentar = "Izmenjeno preko API-ja";

        var put = await PutAsync($"/api/merenja/{scenario.MeasurementId}", dto);
        var get = await Api.GetAsync($"/api/merenja/{scenario.MeasurementId}");
        var saved = (await get.JsonAsync())!.Value;

        Assert.That(put.Status, Is.EqualTo(204));
        Assert.That(saved.GetProperty("potrosnjaAktivna").GetDecimal(), Is.EqualTo(25m));
        Assert.That(saved.GetProperty("komentar").GetString(), Is.EqualTo("Izmenjeno preko API-ja"));
    }

    [Test]
    public async Task Delete_MerenjeSaRacunom_Vraca409()
    {
        var scenario = await CreateMeasurementScenarioAsync();

        var response = await Api.DeleteAsync($"/api/merenja/{scenario.MeasurementId}");

        Assert.That(response.Status, Is.EqualTo(409));
    }

    [Test]
    public async Task Crud_NepostojeciId_Vraca404()
    {
        var id = long.MaxValue;
        var get = await Api.GetAsync($"/api/merenja/{id}");
        var put = await PutAsync($"/api/merenja/{id}", ValidMeasurement(Unique("EPS-MISSING")));
        var delete = await Api.DeleteAsync($"/api/merenja/{id}");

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
        var invalidPost = await PostAsync("/api/merenja", InvalidMeasurement(field, Unique("EPS-MISSING")));
        var scenario = await CreateMeasurementScenarioAsync();
        var invalidPut = await PutAsync($"/api/merenja/{scenario.MeasurementId}", InvalidMeasurement(field, scenario.Serial));

        Assert.That(invalidPost.Status, Is.EqualTo(400), $"POST field={field}: {await invalidPost.TextAsync()}");
        Assert.That(invalidPut.Status, Is.EqualTo(400), $"PUT field={field}: {await invalidPut.TextAsync()}");
    }

    [Test]
    public async Task Post_NepostojeceBrojilo_Vraca404()
    {
        var response = await PostAsync("/api/merenja", ValidMeasurement(Unique("EPS-MISSING")));

        Assert.That(response.Status, Is.EqualTo(404));
    }

    [Test]
    public async Task Post_BrojiloBezPotrosaca_Vraca409()
    {
        var serial = await CreateMeterAsync();

        var response = await PostAsync("/api/merenja", ValidMeasurement(serial));

        Assert.That(response.Status, Is.EqualTo(409));
    }

    [Test]
    public async Task Post_BrojiloSaDvaAktivnaPotrosaca_Vraca409()
    {
        var serial = await CreateMeterAsync();
        var first = await CreateConsumerAsync();
        var second = await CreateConsumerAsync();
        foreach (var consumerId in new[] { first, second })
        {
            var link = await PostAsync($"/api/potrosaci/{consumerId}/brojila", new { serijskiBroj = serial });
            Assert.That(link.Status, Is.EqualTo(204));
        }

        var response = await PostAsync("/api/merenja", ValidMeasurement(serial));

        Assert.That(response.Status, Is.EqualTo(409));
    }

    private static readonly string[] InvalidFields = ["serial", "date", "active", "reactive", "power", "voltage", "current", "type", "source", "validated", "comment"];

    private static MerenjeSaveDto InvalidMeasurement(string field, string serial)
    {
        var dto = ValidMeasurement(serial);
        switch (field)
        {
            case "serial": dto.SerijskiBroj = " "; break;
            case "date": dto.DatumVremeMerenja = default; break;
            case "active": dto.PotrosnjaAktivna = null; break;
            case "reactive": dto.PotrosnjaReaktivna = null; break;
            case "power": dto.Snaga = null; break;
            case "voltage": dto.Napon = null; break;
            case "current": dto.Struja = null; break;
            case "type": dto.TipMerenja = " "; break;
            case "source": dto.TipIzvora = "NEPOSTOJI"; break;
            case "validated": dto.IsValidirano = "MAYBE"; break;
            case "comment": dto.Komentar = " "; break;
        }
        return dto;
    }
}
