using EPS.Playwright.Tests.Infrastructure;

namespace EPS.Playwright.Tests.Api;

[TestFixture]
[Category("API")]
[Category("Racuni")]
public sealed class RacuniApiTests : ApiTestBase
{
    [Test]
    public async Task Crud_IspravniPodaci_KreiraVracaMenjaIBriseRacun()
    {
        var scenario = await CreateMeasurementWithoutBillAsync();
        var dto = ValidBill(scenario.ConsumerId, scenario.MeasurementId);
        var number = await CreateBillAsync(scenario.ConsumerId, scenario.MeasurementId);

        var get = await Api.GetAsync($"/api/racuni/{Uri.EscapeDataString(number)}");
        var saved = (await get.JsonAsync())!.Value;
        Assert.That(get.Status, Is.EqualTo(200));
        Assert.That(saved.GetProperty("brojRacuna").GetString(), Is.EqualTo(number));
        Assert.That(saved.GetProperty("potrosacId").GetInt64(), Is.EqualTo(scenario.ConsumerId));

        dto.Status = "IZMENJEN";
        dto.IznosBezPdv = 250m;
        var put = await PutAsync($"/api/racuni/{Uri.EscapeDataString(number)}", dto);
        var updated = (await (await Api.GetAsync($"/api/racuni/{Uri.EscapeDataString(number)}")).JsonAsync())!.Value;
        Assert.That(put.Status, Is.EqualTo(204));
        Assert.That(updated.GetProperty("status").GetString(), Is.EqualTo("IZMENJEN"));
        Assert.That(updated.GetProperty("iznosBezPdv").GetDecimal(), Is.EqualTo(250m));

        var delete = await Api.DeleteAsync($"/api/racuni/{Uri.EscapeDataString(number)}");
        Assert.That(delete.Status, Is.EqualTo(204));
        Assert.That((await Api.GetAsync($"/api/racuni/{Uri.EscapeDataString(number)}")).Status, Is.EqualTo(404));
    }

    [Test]
    public async Task GetAll_SadrziKreiraniRacun()
    {
        var scenario = await CreateMeasurementWithoutBillAsync();
        var number = await CreateBillAsync(scenario.ConsumerId, scenario.MeasurementId);

        var response = await Api.GetAsync("/api/racuni");

        Assert.That(response.Status, Is.EqualTo(200));
        Assert.That((await response.JsonAsync())!.Value.EnumerateArray().Any(x => x.GetProperty("brojRacuna").GetString() == number), Is.True);
    }

    [Test]
    public async Task Crud_NepostojeciBrojRacuna_Vraca404()
    {
        var number = Uri.EscapeDataString(Unique("EPS-MISSING"));
        var get = await Api.GetAsync($"/api/racuni/{number}");
        var put = await PutAsync($"/api/racuni/{number}", ValidBill(1, 1));
        var delete = await Api.DeleteAsync($"/api/racuni/{number}");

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
        var invalidPost = await PostAsync("/api/racuni", InvalidBill(field));
        var scenario = await CreateMeasurementWithoutBillAsync();
        var number = await CreateBillAsync(scenario.ConsumerId, scenario.MeasurementId);
        var invalid = field == "number"
            ? ValidBill(scenario.ConsumerId, scenario.MeasurementId)
            : InvalidBill(field);
        var putPathNumber = field == "number" ? " " : number;
        var invalidPut = await PutAsync($"/api/racuni/{Uri.EscapeDataString(putPathNumber)}", invalid);

        Assert.That(invalidPost.Status, Is.EqualTo(400), $"POST field={field}: {await invalidPost.TextAsync()}");
        Assert.That(invalidPut.Status, Is.EqualTo(400), $"PUT field={field}: {await invalidPut.TextAsync()}");
    }

    [Test]
    public async Task Post_DuplikatBrojaRacuna_Vraca409()
    {
        var first = await CreateMeasurementWithoutBillAsync();
        var number = await CreateBillAsync(first.ConsumerId, first.MeasurementId);
        var second = await CreateMeasurementWithoutBillAsync();
        var dto = ValidBill(second.ConsumerId, second.MeasurementId);
        dto.BrojRacuna = number;

        var response = await PostAsync("/api/racuni", dto);

        Assert.That(response.Status, Is.EqualTo(409));
    }

    [Test]
    public async Task Post_MerenjeVecImaRacun_Vraca409()
    {
        var scenario = await CreateMeasurementScenarioAsync();
        var response = await PostAsync("/api/racuni", ValidBill(scenario.ConsumerId, scenario.MeasurementId));

        Assert.That(response.Status, Is.EqualTo(409));
    }

    [Test]
    public async Task Post_PotrosacNijePovezanSaMerenjem_Vraca409()
    {
        var scenario = await CreateMeasurementWithoutBillAsync();
        var otherConsumer = await CreateConsumerAsync();

        var response = await PostAsync("/api/racuni", ValidBill(otherConsumer, scenario.MeasurementId));

        Assert.That(response.Status, Is.EqualTo(409));
    }

    [Test]
    public async Task Post_NepostojeciPotrosacIliMerenje_Vraca404()
    {
        var scenario = await CreateMeasurementWithoutBillAsync();
        var missingConsumer = await PostAsync("/api/racuni", ValidBill(long.MaxValue, scenario.MeasurementId));
        var missingMeasurement = await PostAsync("/api/racuni", ValidBill(scenario.ConsumerId, long.MaxValue));

        Assert.That(missingConsumer.Status, Is.EqualTo(404));
        Assert.That(missingMeasurement.Status, Is.EqualTo(404));
    }

    private static readonly string[] InvalidFields = ["number", "consumer", "measurement", "issueDate", "dueDate", "period", "periodOrder", "dueOrder", "amount", "status", "paymentMethod"];

    private static app.DTO.RacunSaveDto InvalidBill(string field)
    {
        var today = DateTime.SpecifyKind(DateTime.UtcNow.Date, DateTimeKind.Unspecified);
        var dto = new app.DTO.RacunSaveDto
        {
            BrojRacuna = Unique("EPS-API-BILL"),
            PotrosacId = 1,
            MerenjeId = 1,
            DatumIzdavanja = today,
            RokPlacanja = today.AddDays(20),
            PeriodPotrosnjeOd = new DateTime(today.Year, today.Month, 1),
            PeriodPotrosnjeDo = today,
            IznosBezPdv = 100m,
            Pdv = 20m,
            Status = "POSLAT",
            NacinPlacanja = "UPLATNICA"
        };
        switch (field)
        {
            case "number": dto.BrojRacuna = " "; break;
            case "consumer": dto.PotrosacId = 0; break;
            case "measurement": dto.MerenjeId = 0; break;
            case "issueDate": dto.DatumIzdavanja = default; break;
            case "dueDate": dto.RokPlacanja = default; break;
            case "period": dto.PeriodPotrosnjeOd = default; break;
            case "periodOrder": dto.PeriodPotrosnjeOd = dto.PeriodPotrosnjeDo.AddDays(1); break;
            case "dueOrder": dto.RokPlacanja = dto.DatumIzdavanja.AddDays(-1); break;
            case "amount": dto.Pdv = -1m; break;
            case "status": dto.Status = " "; break;
            case "paymentMethod": dto.NacinPlacanja = " "; break;
        }
        return dto;
    }
}
