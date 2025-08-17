using AdLocations.Api.Models;
using AdLocations.Api.Services;
using FluentAssertions;
using Xunit;

public class StoreTests
{
    [Fact]
    public void Hierarchical_Search_Works_With_Prefixes()
    {
        var store = new AdSiteStore();

        store.ReplaceAll(new[]
        {
            new AdSite { Id = "Яндекс.Директ", Name = "Яндекс.Директ", Location = "/ru" },
            new AdSite { Id = "Ревдинский рабочий", Name = "Ревдинский рабочий", Location = "/ru/svrd/revda" },
            new AdSite { Id = "Ревдинский рабочий", Name = "Ревдинский рабочий", Location = "/ru/svrd/pervik" },
            new AdSite { Id = "Газета уральских москвичей", Name = "Газета уральских москвичей", Location = "/ru/msk" },
            new AdSite { Id = "Газета уральских москвичей", Name = "Газета уральских москвичей", Location = "/ru/permobl" },
            new AdSite { Id = "Газета уральских москвичей", Name = "Газета уральских москвичей", Location = "/ru/chelobl" },
            new AdSite { Id = "Крутая реклама", Name = "Крутая реклама", Location = "/ru/svrd" },
        });

        var msk = store.GetByLocationHierarchical("/ru/msk").Select(x => x.Name).OrderBy(x => x);
        var svrd = store.GetByLocationHierarchical("/ru/svrd").Select(x => x.Name).OrderBy(x => x);
        var revda = store.GetByLocationHierarchical("/ru/svrd/revda").Select(x => x.Name).OrderBy(x => x);
        var ru = store.GetByLocationHierarchical("/ru").Select(x => x.Name).OrderBy(x => x);

        msk.Should().BeEquivalentTo(new[] { "Газета уральских москвичей", "Яндекс.Директ" });
        svrd.Should().BeEquivalentTo(new[] { "Крутая реклама", "Яндекс.Директ" });
        revda.Should().BeEquivalentTo(new[] { "Крутая реклама", "Ревдинский рабочий", "Яндекс.Директ" });
        ru.Should().BeEquivalentTo(new[] { "Яндекс.Директ" });
    }

    [Fact]
    public async Task Parser_Handles_Basic_Text_Format()
    {
        var text = """
    Яндекс.Директ:/ru
    ОшибкаБезДвоеточия
    Крутая реклама:/ru/svrd, /ru/svrd/
    """;

        using var ms = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(text));
        var (valid, errors, total) = await UploadParsers.FromPlainTextAsync(ms);

        total.Should().Be(3);       // 3 строки в файле
        valid.Should().HaveCount(2); // дубликат /ru/svrd/ схлопнулся в /ru/svrd
        errors.Should().HaveCount(1);

        // Дополнительно проверим содержимое
        valid.Select(v => (v.Name, v.Location)).Should().BeEquivalentTo(new[]
        {
        ("Яндекс.Директ", "/ru"),
        ("Крутая реклама", "/ru/svrd"),
    });
    }
}

