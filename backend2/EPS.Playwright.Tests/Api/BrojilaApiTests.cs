using app.DTO;
using EPS.Playwright.Tests.Infrastructure;

namespace EPS.Playwright.Tests.Api;

[TestFixture]
[Category("API")]
[Category("Brojila")]
public sealed class BrojilaApiTests : ApiTestBase
{
    [Test]
    public async Task Crud_IspravniPodaci_CuvaMenjaVracaIBriseBrojilo()
    {
        var dto = ValidMeter();
        var serial = await CreateMeterAsync(dto);
        var get = await Api.GetAsync($"/api/brojila/{Uri.EscapeDataString(serial)}");
        var saved = (await get.JsonAsync())!.Value;

        Assert.That(get.Status, Is.EqualTo(200));
        Assert.That(saved.GetProperty("serijskiBroj").GetString(), Is.EqualTo(serial));
        Assert.That(saved.GetProperty("tipoviBrojila").EnumerateArray().Select(x => x.GetString()), Does.Contain("JEDNOFAZNO"));

        dto.Status = "SERVISIRANO";
        dto.TipoviBrojila = ["MEHANICKO"];
        dto.Mehanicko = new MehanickoBrojiloDto { Preciznost = "0.2", MaxGreska = 0.2m };
        var put = await PutAsync($"/api/brojila/{Uri.EscapeDataString(serial)}", dto);
        var updated = (await (await Api.GetAsync($"/api/brojila/{Uri.EscapeDataString(serial)}")).JsonAsync())!.Value;
        Assert.That(put.Status, Is.EqualTo(204));
        Assert.That(updated.GetProperty("status").GetString(), Is.EqualTo("SERVISIRANO"));
        Assert.That(updated.GetProperty("mehanicko").GetProperty("preciznost").GetString(), Is.EqualTo("0.2"));

        var delete = await Api.DeleteAsync($"/api/brojila/{Uri.EscapeDataString(serial)}");
        var missing = await Api.GetAsync($"/api/brojila/{Uri.EscapeDataString(serial)}");
        Assert.That(delete.Status, Is.EqualTo(204));
        Assert.That(missing.Status, Is.EqualTo(404));
    }

    [Test]
    public async Task Post_TipoviPodbrojila_CuvaSveVarijante()
    {
        var cases = new (string Type, Action<BrojiloSaveDto> Configure)[]
        {
            ("MEHANICKO", dto => dto.Mehanicko = new MehanickoBrojiloDto { Preciznost = "0.5", MaxGreska = 0.5m }),
            ("PAMETNO", dto => dto.Pametno = new PametnoBrojiloDto { Protokol = "GSM", Frekvencija = 50m, IsDaljinskoIskljucenje = "D", NivoBaterije = 90m }),
            ("TROFAZNO", dto => dto.Trofazno = new TrofaznoBrojiloDto { MaxSnaga = 10m, MogucnostMerenjaPoZonama = "D", UgovorenaSnaga = 8m }),
            ("RASVETNO", dto => dto.Rasvetno = new RasvetnoBrojiloDto { VremeUkljucenja = "18:00", VremeIskljucenja = "06:00", StatusSenzora = "AKTIVAN", RadnoVreme = 12m })
        };

        foreach (var item in cases)
        {
            var dto = ValidMeter();
            dto.TipoviBrojila = [item.Type];
            item.Configure(dto);
            var serial = await CreateMeterAsync(dto);
            var get = await Api.GetAsync($"/api/brojila/{Uri.EscapeDataString(serial)}");
            var saved = (await get.JsonAsync())!.Value;
            Assert.That(saved.GetProperty("tipoviBrojila").EnumerateArray().Select(x => x.GetString()), Does.Contain(item.Type));
        }
    }

    [Test]
    public async Task GetAll_SadrziKreiranoBrojilo()
    {
        var serial = await CreateMeterAsync();

        var response = await Api.GetAsync("/api/brojila");

        Assert.That(response.Status, Is.EqualTo(200));
        Assert.That((await response.JsonAsync())!.Value.EnumerateArray().Any(x => x.GetProperty("serijskiBroj").GetString() == serial), Is.True);
    }

    [Test]
    public async Task Crud_NepostojeciSerijskiBroj_Vraca404()
    {
        var serial = Uri.EscapeDataString(Unique("EPS-MISSING"));
        var get = await Api.GetAsync($"/api/brojila/{serial}");
        var put = await PutAsync($"/api/brojila/{serial}", ValidMeter());
        var delete = await Api.DeleteAsync($"/api/brojila/{serial}");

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
        var invalidPost = await PostAsync("/api/brojila", InvalidMeter(field));
        var serial = await CreateMeterAsync();
        var invalid = InvalidMeter(field);
        invalid.SerijskiBroj = serial;
        var putPathSerial = field == "serial" ? " " : serial;
        var invalidPut = await PutAsync($"/api/brojila/{Uri.EscapeDataString(putPathSerial)}", invalid);

        Assert.That(invalidPost.Status, Is.EqualTo(400), $"POST field={field}: {await invalidPost.TextAsync()}");
        Assert.That(invalidPut.Status, Is.EqualTo(400), $"PUT field={field}: {await invalidPut.TextAsync()}");
    }

    [Test]
    public async Task Post_DuplikatSerijskogBroja_Vraca409()
    {
        var meter = ValidMeter();
        await CreateMeterAsync(meter);

        var response = await PostAsync("/api/brojila", meter);

        Assert.That(response.Status, Is.EqualTo(409));
    }

    [Test]
    public async Task SubresourceRute_VracajuMerenjaIKvaroveBrojila()
    {
        var scenario = await CreateMeasurementScenarioAsync();
        var faultId = await CreateFaultAsync(scenario.ConsumerId, scenario.Serial);

        var measurements = await Api.GetAsync($"/api/brojila/{Uri.EscapeDataString(scenario.Serial)}/merenja");
        var faults = await Api.GetAsync($"/api/brojila/{Uri.EscapeDataString(scenario.Serial)}/kvarovi");

        Assert.That((await measurements.JsonAsync())!.Value.EnumerateArray().Any(x => x.GetProperty("id").GetInt64() == scenario.MeasurementId), Is.True);
        Assert.That((await faults.JsonAsync())!.Value.EnumerateArray().Any(x => x.GetProperty("id").GetInt64() == faultId), Is.True);
    }

    [Test]
    public async Task SubresourceRute_NepostojeceBrojilo_Vracaju404()
    {
        var serial = Uri.EscapeDataString(Unique("EPS-MISSING"));

        Assert.That((await Api.GetAsync($"/api/brojila/{serial}/merenja")).Status, Is.EqualTo(404));
        Assert.That((await Api.GetAsync($"/api/brojila/{serial}/kvarovi")).Status, Is.EqualTo(404));
    }

    private static readonly string[] InvalidFields = ["serial", "date", "status", "noTypes", "unknownType", "subtype", "invalidEnum", "mutuallyExclusiveTypes"];

    private static BrojiloSaveDto InvalidMeter(string field)
    {
        var dto = ValidMeter();
        switch (field)
        {
            case "serial": dto.SerijskiBroj = " "; break;
            case "date": dto.DatumInstalacije = default; break;
            case "status": dto.Status = " "; break;
            case "noTypes": dto.TipoviBrojila = []; break;
            case "unknownType": dto.TipoviBrojila = ["NEPOSTOJI"]; break;
            case "subtype": dto.TipoviBrojila = ["PAMETNO"]; break;
            case "invalidEnum": dto.TipoviBrojila = ["PAMETNO"]; dto.Pametno = new PametnoBrojiloDto { IsDaljinskoIskljucenje = "X" }; break;
            case "mutuallyExclusiveTypes": dto.TipoviBrojila = ["PAMETNO", "MEHANICKO"]; dto.Pametno = new PametnoBrojiloDto { IsDaljinskoIskljucenje = "D" }; dto.Mehanicko = new MehanickoBrojiloDto(); break;
        }
        return dto;
    }
}
