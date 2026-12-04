using app.DTO;
using EPS.Playwright.Tests.Infrastructure;

namespace EPS.Playwright.Tests.Api;

[TestFixture]
[Category("API")]
[Category("Potrosaci")]
public sealed class PotrosaciApiTests : ApiTestBase
{
    [Test]
    public async Task PostAndGet_Domacinstvo_IspravanOdgovorIPodaci()
    {
        var dto = ValidHousehold();
        var id = await CreateConsumerAsync(dto);

        var get = await Api.GetAsync($"/api/potrosaci/{id}");
        Assert.That(get.Status, Is.EqualTo(200));
        var consumer = (await get.JsonAsync())!.Value;

        using (Assert.EnterMultipleScope())
        {
            Assert.That(consumer.GetProperty("id").GetInt64(), Is.EqualTo(id));
            Assert.That(consumer.GetProperty("tip").GetString(), Is.EqualTo("DOMACINSTVO"));
            Assert.That(consumer.GetProperty("domacinstvo").GetProperty("jmbg").GetString(), Is.EqualTo(dto.Domacinstvo!.Jmbg));
        }
    }

    [Test]
    public async Task Post_Firma_CuvaPodatkeFirme()
    {
        var dto = ValidCompany();
        var id = await CreateConsumerAsync(dto);

        var get = await Api.GetAsync($"/api/potrosaci/{id}");
        var company = (await get.JsonAsync())!.Value.GetProperty("firma");

        Assert.That(company.GetProperty("pib").GetString(), Is.EqualTo(dto.Firma!.Pib));
        Assert.That(company.GetProperty("naziv").GetString(), Is.EqualTo(dto.Firma.Naziv));
    }

    [Test]
    public async Task GetAll_PostojiPotrosac_SadrziKreiraniZapis()
    {
        var id = await CreateConsumerAsync();

        var response = await Api.GetAsync("/api/potrosaci");

        Assert.That(response.Status, Is.EqualTo(200));
        var list = (await response.JsonAsync())!.Value;
        Assert.That(list.EnumerateArray().Any(item => item.GetProperty("id").GetInt64() == id), Is.True);
    }

    [Test]
    public async Task Put_PostojeciPotrosac_MenjaPodatke()
    {
        var id = await CreateConsumerAsync();
        var dto = ValidHousehold();
        dto.Grad = "Novi Sad";
        dto.Domacinstvo!.Ime = "Izmenjeno";

        var put = await PutAsync($"/api/potrosaci/{id}", dto);
        var get = await Api.GetAsync($"/api/potrosaci/{id}");
        var saved = (await get.JsonAsync())!.Value;

        Assert.That(put.Status, Is.EqualTo(204));
        Assert.That(saved.GetProperty("grad").GetString(), Is.EqualTo("Novi Sad"));
        Assert.That(saved.GetProperty("domacinstvo").GetProperty("ime").GetString(), Is.EqualTo("Izmenjeno"));
    }

    [Test]
    public async Task Delete_PostojeciPotrosac_BriseZapis()
    {
        var id = await CreateConsumerAsync();

        var delete = await Api.DeleteAsync($"/api/potrosaci/{id}");
        var get = await Api.GetAsync($"/api/potrosaci/{id}");

        Assert.That(delete.Status, Is.EqualTo(204));
        Assert.That(get.Status, Is.EqualTo(404));
    }

    [Test]
    public async Task Crud_NepostojeciPotrosac_Vraca404()
    {
        var id = long.MaxValue;
        var get = await Api.GetAsync($"/api/potrosaci/{id}");
        var put = await PutAsync($"/api/potrosaci/{id}", ValidHousehold());
        var delete = await Api.DeleteAsync($"/api/potrosaci/{id}");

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
        var invalidPost = await PostAsync("/api/potrosaci", InvalidConsumer(field));
        var valid = await CreateConsumerAsync();
        var invalidPut = await PutAsync($"/api/potrosaci/{valid}", InvalidConsumer(field));

        Assert.That(invalidPost.Status, Is.EqualTo(400), $"POST field={field}: {await invalidPost.TextAsync()}");
        Assert.That(invalidPut.Status, Is.EqualTo(400), $"PUT field={field}: {await invalidPut.TextAsync()}");
    }

    [Test]
    public async Task Delete_PotrosacSaRacunom_Vraca409()
    {
        var scenario = await CreateMeasurementScenarioAsync();

        var delete = await Api.DeleteAsync($"/api/potrosaci/{scenario.ConsumerId}");

        Assert.That(delete.Status, Is.EqualTo(409));
        Assert.That((await Api.GetAsync($"/api/potrosaci/{scenario.ConsumerId}")).Status, Is.EqualTo(200));
    }

    [Test]
    public async Task LinkAndUnlink_IspravnoBrojiloMenjaListuVeza()
    {
        var consumerId = await CreateConsumerAsync();
        var serial = await CreateMeterAsync();

        var link = await PostAsync($"/api/potrosaci/{consumerId}/brojila", new { serijskiBroj = serial });
        var linkedMeters = await Api.GetAsync($"/api/potrosaci/{consumerId}/brojila");
        var unlink = await Api.DeleteAsync($"/api/potrosaci/{consumerId}/brojila/{Uri.EscapeDataString(serial)}");
        var unlinkedMeters = await Api.GetAsync($"/api/potrosaci/{consumerId}/brojila");

        Assert.That(link.Status, Is.EqualTo(204));
        Assert.That((await linkedMeters.JsonAsync())!.Value.EnumerateArray().Any(x => x.GetProperty("serijskiBroj").GetString() == serial), Is.True);
        Assert.That(unlink.Status, Is.EqualTo(204));
        Assert.That((await unlinkedMeters.JsonAsync())!.Value.EnumerateArray().Any(x => x.GetProperty("serijskiBroj").GetString() == serial), Is.False);
    }

    [Test]
    public async Task Link_NeispravanDatum_Vraca400()
    {
        var (consumerId, serial) = await CreateLinkedMeterAsync();
        var today = DateTime.UtcNow.Date;

        var response = await PostAsync($"/api/potrosaci/{consumerId}/brojila", new
        {
            serijskiBroj = serial,
            datumOd = today,
            datumDo = today.AddDays(-1)
        });

        Assert.That(response.Status, Is.EqualTo(400));
    }

    [Test]
    public async Task Link_DuplikatAktivneVeze_Vraca409()
    {
        var (consumerId, serial) = await CreateLinkedMeterAsync();

        var response = await PostAsync($"/api/potrosaci/{consumerId}/brojila", new { serijskiBroj = serial });

        Assert.That(response.Status, Is.EqualTo(409));
    }

    [Test]
    public async Task Link_NepostojeciPotrosacIliBrojilo_Vraca404()
    {
        var serial = await CreateMeterAsync();
        var missingConsumer = await PostAsync($"/api/potrosaci/{long.MaxValue}/brojila", new { serijskiBroj = serial });
        var consumerId = await CreateConsumerAsync();
        var missingMeter = await PostAsync($"/api/potrosaci/{consumerId}/brojila", new { serijskiBroj = Unique("EPS-MISSING") });

        Assert.That(missingConsumer.Status, Is.EqualTo(404));
        Assert.That(missingMeter.Status, Is.EqualTo(404));
    }

    [Test]
    public async Task Unlink_NepostojecaVeza_Vraca409()
    {
        var consumerId = await CreateConsumerAsync();
        var serial = await CreateMeterAsync();

        var response = await Api.DeleteAsync($"/api/potrosaci/{consumerId}/brojila/{Uri.EscapeDataString(serial)}");

        Assert.That(response.Status, Is.EqualTo(409));
    }

    private static readonly string[] InvalidFields = ["tip", "adresa", "grad", "status", "tarifa", "domacinstvo", "ime", "prezime", "jmbg", "telefon", "email"];

    private static PotrosacSaveDto InvalidConsumer(string field)
    {
        var dto = ValidHousehold();
        switch (field)
        {
            case "tip": dto.Tip = "NEPOSTOJECI"; break;
            case "adresa": dto.Adresa = " "; break;
            case "grad": dto.Grad = " "; break;
            case "status": dto.Status = " "; break;
            case "tarifa": dto.KategorijaTarife = " "; break;
            case "domacinstvo": dto.Domacinstvo = null; break;
            case "ime": dto.Domacinstvo!.Ime = " "; break;
            case "prezime": dto.Domacinstvo!.Prezime = " "; break;
            case "jmbg": dto.Domacinstvo!.Jmbg = "12A"; break;
            case "telefon": dto.Telefon = "12-AB"; break;
            case "email": dto.Email = "nije-email"; break;
        }
        return dto;
    }
}
