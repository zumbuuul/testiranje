using app.DTO;
using EPS.Playwright.Tests.Infrastructure;

namespace EPS.Playwright.Tests.Api;

[TestFixture]
[Category("API")]
[Category("Kvarovi")]
public sealed class KvaroviApiTests : ApiTestBase
{
    [Test]
    public async Task Crud_IspravniPodaci_KreiraVracaMenjaIBriseKvar()
    {
        var (consumerId, serial) = await CreateLinkedMeterAsync();
        var dto = ValidFault(consumerId, serial);
        var id = await CreateFaultAsync(consumerId, serial);

        var get = await Api.GetAsync($"/api/kvarovi/{id}");
        var saved = (await get.JsonAsync())!.Value;
        Assert.That(get.Status, Is.EqualTo(200));
        Assert.That(saved.GetProperty("serijskiBroj").GetString(), Is.EqualTo(serial));
        Assert.That(saved.GetProperty("potrosacId").GetInt64(), Is.EqualTo(consumerId));

        dto.Status = "U_OBRADI";
        dto.Prioritet = "VISOK";
        dto.Komentar = "izmenjen API test";
        var put = await PutAsync($"/api/kvarovi/{id}", dto);
        var updated = (await (await Api.GetAsync($"/api/kvarovi/{id}")).JsonAsync())!.Value;
        Assert.That(put.Status, Is.EqualTo(204));
        Assert.That(updated.GetProperty("status").GetString(), Is.EqualTo("U_OBRADI"));
        Assert.That(updated.GetProperty("prioritet").GetString(), Is.EqualTo("VISOK"));

        var delete = await Api.DeleteAsync($"/api/kvarovi/{id}");
        Assert.That(delete.Status, Is.EqualTo(204));
        Assert.That((await Api.GetAsync($"/api/kvarovi/{id}")).Status, Is.EqualTo(404));
    }

    [Test]
    public async Task GetAll_SadrziKreiraniKvar()
    {
        var (consumerId, serial) = await CreateLinkedMeterAsync();
        var id = await CreateFaultAsync(consumerId, serial);

        var response = await Api.GetAsync("/api/kvarovi");

        Assert.That(response.Status, Is.EqualTo(200));
        Assert.That((await response.JsonAsync())!.Value.EnumerateArray().Any(x => x.GetProperty("id").GetInt64() == id), Is.True);
    }

    [Test]
    public async Task Crud_NepostojeciId_Vraca404()
    {
        var id = long.MaxValue;
        var get = await Api.GetAsync($"/api/kvarovi/{id}");
        var put = await PutAsync($"/api/kvarovi/{id}", ValidFaultForMissing());
        var delete = await Api.DeleteAsync($"/api/kvarovi/{id}");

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
        var (consumerId, serial) = await CreateLinkedMeterAsync();
        var invalidPost = await PostAsync("/api/kvarovi", InvalidFault(field, consumerId, serial));
        var id = await CreateFaultAsync(consumerId, serial);
        var dto = InvalidFault(field, consumerId, serial);
        dto.Id = id;
        var invalidPut = await PutAsync($"/api/kvarovi/{id}", dto);

        Assert.That(invalidPost.Status, Is.EqualTo(400), $"POST field={field}: {await invalidPost.TextAsync()}");
        Assert.That(invalidPut.Status, Is.EqualTo(400), $"PUT field={field}: {await invalidPut.TextAsync()}");
    }

    [Test]
    public async Task Post_NepostojeciBrojiloIliPotrosac_Vraca404()
    {
        var (consumerId, serial) = await CreateLinkedMeterAsync();
        var missingMeter = await PostAsync("/api/kvarovi", ValidFault(consumerId, Unique("EPS-MISSING")));
        var missingConsumer = await PostAsync("/api/kvarovi", ValidFault(long.MaxValue, serial));

        Assert.That(missingMeter.Status, Is.EqualTo(404));
        Assert.That(missingConsumer.Status, Is.EqualTo(404));
    }

    [Test]
    public async Task Post_PotrosacNijePovezanSaBrojilom_Vraca409()
    {
        var consumerId = await CreateConsumerAsync();
        var serial = await CreateMeterAsync();

        var response = await PostAsync("/api/kvarovi", ValidFault(consumerId, serial));

        Assert.That(response.Status, Is.EqualTo(409));
    }

    [Test]
    public async Task Otkloni_IspravniPodaci_MenjaStatusKvara()
    {
        var (consumerId, serial) = await CreateLinkedMeterAsync();
        var id = await CreateFaultAsync(consumerId, serial);
        var resolvedAt = DateTime.SpecifyKind(DateTime.UtcNow.AddMinutes(-1), DateTimeKind.Unspecified);

        var response = await PostAsync($"/api/kvarovi/{id}/otkloni", new OtkloniKvarDto
        {
            DatumOtklanjanja = resolvedAt,
            TrajanjeUSatima = 2.5m,
            Komentar = "otklonjeno kroz API test"
        });
        var get = await Api.GetAsync($"/api/kvarovi/{id}");
        var saved = (await get.JsonAsync())!.Value;

        Assert.That(response.Status, Is.EqualTo(204));
        Assert.That(saved.GetProperty("status").GetString(), Is.EqualTo("OTKLONJEN"));
        Assert.That(saved.GetProperty("trajanjeUSatima").GetDecimal(), Is.EqualTo(2.5m));
        Assert.That(saved.GetProperty("komentar").GetString(), Is.EqualTo("otklonjeno kroz API test"));
    }

    [Test]
    public async Task Otkloni_NeuspesniPodaci_Vraca400()
    {
        var (consumerId, serial) = await CreateLinkedMeterAsync();
        var id = await CreateFaultAsync(consumerId, serial);
        var beforeReport = DateTime.SpecifyKind(DateTime.UtcNow.AddDays(-1), DateTimeKind.Unspecified);
        var badDate = await PostAsync($"/api/kvarovi/{id}/otkloni", new OtkloniKvarDto { DatumOtklanjanja = beforeReport });
        var badDuration = await PostAsync($"/api/kvarovi/{id}/otkloni", new OtkloniKvarDto
        {
            DatumOtklanjanja = DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Unspecified),
            TrajanjeUSatima = -1m
        });

        Assert.That(badDate.Status, Is.EqualTo(400));
        Assert.That(badDuration.Status, Is.EqualTo(400));
        Assert.That((await Api.GetAsync($"/api/kvarovi/{id}")).Status, Is.EqualTo(200));
    }

    [Test]
    public async Task Otkloni_NepostojeciKvar_Vraca404()
    {
        var response = await PostAsync($"/api/kvarovi/{long.MaxValue}/otkloni", new OtkloniKvarDto
        {
            DatumOtklanjanja = DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Unspecified)
        });

        Assert.That(response.Status, Is.EqualTo(404));
    }

    private static readonly string[] InvalidFields = ["meter", "consumer", "date", "type", "status", "resolvedBeforeReported", "duration", "priority"];

    private static KvarSaveDto ValidFaultForMissing() => new()
    {
        SerijskiBroj = Unique("EPS-MISSING"),
        PotrosacId = 1,
        DatumPrijave = DateTime.SpecifyKind(DateTime.UtcNow.AddHours(-3), DateTimeKind.Unspecified),
        TipKvara = "API_TEST",
        OpisProblema = "opis",
        Status = "PRIJAVLJEN",
        Prioritet = "SREDNJI"
    };

    private static KvarSaveDto InvalidFault(string field, long consumerId = 1, string? serial = null)
    {
        var dto = new KvarSaveDto
        {
            SerijskiBroj = serial ?? Unique("EPS-MISSING"),
            PotrosacId = consumerId,
            DatumPrijave = DateTime.SpecifyKind(DateTime.UtcNow.AddHours(-3), DateTimeKind.Unspecified),
            TipKvara = "API_TEST",
            OpisProblema = "opis",
            Status = "PRIJAVLJEN",
            Prioritet = "SREDNJI"
        };
        switch (field)
        {
            case "meter": dto.SerijskiBroj = " "; break;
            case "consumer": dto.PotrosacId = 0; break;
            case "date": dto.DatumPrijave = default; break;
            case "type": dto.TipKvara = " "; break;
            case "status": dto.Status = "NEPOSTOJI"; break;
            case "resolvedBeforeReported": dto.DatumOtklanjanja = dto.DatumPrijave.AddDays(-1); break;
            case "duration": dto.TrajanjeUSatima = -1m; break;
            case "priority": dto.Prioritet = "NEPOSTOJI"; break;
        }
        return dto;
    }
}
