namespace EPS.Playwright.Tests.Pages;

public sealed class EpsResourcePage(IPage page, string key, string apiPath)
{
    public ILocator Field(string label, bool exact = false) =>
        page.Locator("form.entity-form").GetByLabel(label, new() { Exact = exact });

    public ILocator Row(string text) => page.GetByRole(AriaRole.Row).Filter(new LocatorFilterOptions { HasText = text });

    public async Task OpenAsync()
    {
        await page.GotoAsync($"/#/{key}");
        await page.GetByRole(AriaRole.Heading, new PageGetByRoleOptions { Name = PageTitle(key), Level = 1 }).WaitForAsync();
    }

    public Task FillAsync(string label, string value, bool exact = false) => Field(label, exact).FillAsync(value);

    public Task SelectAsync(string label, string value) => Field(label).SelectOptionAsync(value);

    public Task SelectManyAsync(string label, params string[] values) => Field(label).SelectOptionAsync(values);

    public Task WaitUntilReadyAsync() => page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "Kreiraj zapis" }).WaitForAsync();

    public async Task<IResponse> CreateAsync()
    {
        var response = page.WaitForResponseAsync(response => IsApiResponse(response, "POST", apiPath));
        await page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "Kreiraj zapis" }).ClickAsync();
        return await response;
    }

    public async Task<IResponse> SaveEditAsync(string id)
    {
        var response = page.WaitForResponseAsync(response => IsApiResponse(response, "PUT", $"{apiPath}/{Uri.EscapeDataString(id)}"));
        await page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "Sačuvaj izmene" }).ClickAsync();
        return await response;
    }

    public async Task EditRowAsync(string text)
    {
        await Row(text).GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Izmeni" }).ClickAsync();
        await page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "Sačuvaj izmene" }).WaitForAsync();
    }

    public async Task<IResponse> DeleteRowAsync(string id, string rowText)
    {
        EventHandler<IDialog> accept = (_, dialog) => _ = dialog.AcceptAsync();
        page.Dialog += accept;
        try
        {
            var response = page.WaitForResponseAsync(item => IsApiResponse(item, "DELETE", $"{apiPath}/{Uri.EscapeDataString(id)}"));
            await Row(rowText).GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Obriši" }).ClickAsync();
            return await response;
        }
        finally
        {
            page.Dialog -= accept;
        }
    }

    public async Task<IResponse> ResolveFaultAsync(long id, DateTime resolvedAt)
    {
        var card = page.Locator("form.related-card").Filter(new LocatorFilterOptions { HasText = "Otkloni kvar" });
        await card.GetByLabel("ID zapisa").FillAsync(id.ToString());
        await card.GetByLabel("Datum otklanjanja").FillAsync(resolvedAt.ToString("yyyy-MM-ddTHH:mm"));
        var response = page.WaitForResponseAsync(item => IsApiResponse(item, "POST", $"/api/kvarovi/{id}/otkloni"));
        await card.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Izvrši operaciju" }).ClickAsync();
        return await response;
    }

    private static bool IsApiResponse(IResponse response, string method, string path) =>
        response.Request.Method.Equals(method, StringComparison.OrdinalIgnoreCase) &&
        new Uri(response.Url).AbsolutePath.Equals(path, StringComparison.OrdinalIgnoreCase);

    private static string PageTitle(string key) => key switch
    {
        "potrosaci" => "Potrošači",
        "brojila" => "Brojila",
        "merenja" => "Merenja",
        "racuni" => "Računi",
        "kvarovi" => "Kvarovi",
        "stanja" => "Stanja mreže",
        _ => key
    };
}
