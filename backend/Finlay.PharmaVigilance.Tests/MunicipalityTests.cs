using System.Runtime.CompilerServices;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace Finlay.PharmaVigilance.Tests;

[Collection("api")]
public class MunicipalityTests(ApiFixture api)
{
    [Fact]
    public async Task The_web_form_and_the_database_agree_on_the_168_municipalities()
    {
        var file = Path.Combine(Path.GetDirectoryName(ThisFile())!, "../../frontend/src/app/data/municipalities.json");
        var form = JsonDocument.Parse(await File.ReadAllTextAsync(file)).RootElement.EnumerateArray()
            .SelectMany(p => p.GetProperty("municipalities").EnumerateArray()
                .Select(m => (Id: m[0].GetInt32(), Name: m[1].GetString()!, Province: p.GetProperty("id").GetInt32())))
            .OrderBy(m => m.Id).ToList();

        Assert.Equal(168, form.Count);
        var stored = await api.Db(db => db.Municipalities.ToDictionaryAsync(m => m.Id));
        Assert.All(form, m => Assert.Equal((m.Name, m.Province), (stored[m.Id].Name, stored[m.Id].ProvinceId)));
    }

    private static string ThisFile([CallerFilePath] string path = "") => path;
}
