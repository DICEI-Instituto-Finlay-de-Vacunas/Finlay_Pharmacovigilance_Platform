using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace Finlay.PharmaVigilance.Tests;

public class PracticeFixture : ApiFixture
{
    protected override IDictionary<string, string> Settings => new Dictionary<string, string> { ["Demo:PracticePairs"] = "2" };
}

/// <summary>The invented cases of the workshop: what the guide of the facilitator says has to be on the screen.</summary>
public class PracticeTests(PracticeFixture api) : IClassFixture<PracticeFixture>
{
    private static List<string?> Names(JsonElement page) =>
        page.GetProperty("items").EnumerateArray().Select(i => i.GetProperty("patientName").GetString()).ToList();

    private async Task<JsonElement> Get(string user, string path) => await (await api.As(user)).GetFromJsonAsync<JsonElement>(path);

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public async Task Each_pair_finds_the_same_cases_and_only_its_own(int pair)
    {
        var mine = await Get($"medico{pair}", "/api/Report/reviewer?pageNumber=1&pageSize=20");
        Assert.Equal(["Mateo Ejemplo", "Lucía Ejemplo"], Names(mine)); // the urgent one first
        Assert.All(mine.GetProperty("items").EnumerateArray(), i => Assert.False(i.GetProperty("isLate").GetBoolean()));

        var late = await Get($"jefe{pair}", "/api/Report/municipal?state=late&pageNumber=1&pageSize=20");
        Assert.Equal(["Andrés Ejemplo"], Names(late));
        Assert.Equal($"colega{pair}", late.GetProperty("items")[0].GetProperty("reviewerName").GetString());

        Assert.Equal(["Daniela Ejemplo"], Names(await Get($"jefe{pair}", "/api/Report/municipal?state=unassigned&pageNumber=1&pageSize=20")));
        Assert.Equal(1, (await Get($"jefe{pair}", "/api/ReportDuplicate/pending?pageNumber=1&pageSize=20")).GetProperty("totalCount").GetInt32());
    }

    [Fact]
    public async Task What_nobody_told_is_left_as_not_reported()
    {
        var list = await Get("medico1", "/api/Report/reviewer?search=Lucía&pageNumber=1&pageSize=5");
        var report = await Get("medico1", $"/api/Report/reviewer/{list.GetProperty("items")[0].GetProperty("id").GetString()}");
        var vaccination = report.GetProperty("vaccinations")[0];
        Assert.Equal("No sabe cuál", vaccination.GetProperty("reportedVaccine").GetString());
        Assert.Equal(JsonValueKind.Null, vaccination.GetProperty("administrationDate").ValueKind);
        Assert.Equal(JsonValueKind.Null, vaccination.GetProperty("lot").ValueKind);
    }

    [Fact]
    public async Task Starting_again_does_not_create_them_twice()
    {
        var before = await api.Db(db => db.AefiReport.CountAsync());
        await using var again = api.CreateApp(new Dictionary<string, string> { ["Demo:PracticePairs"] = "2" });
        _ = again.Services;
        Assert.Equal(before, await api.Db(db => db.AefiReport.CountAsync()));
        Assert.Equal(10, before);
    }
}

[Collection("api")]
public class NoPracticeTests(ApiFixture api)
{
    [Fact]
    public async Task Without_asking_for_them_there_are_no_practice_accounts() =>
        Assert.False(await api.Db(db => db.Users.AnyAsync(u => u.UserName == "medico1" || u.UserName == "jefe1")));
}
