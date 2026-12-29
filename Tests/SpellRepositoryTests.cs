using ApplicationCore.Dtos;
using ApplicationCore.Entities;
using Infrastructure.Data;
using Infrastructure.Repositories;

namespace Tests;

public sealed class SpellRepositoryTests : IDisposable
{
    private readonly TestDatabase _database = new();

    public SpellRepositoryTests()
    {
        using ApplicationDbContext context = _database.CreateContext();
        Class cleric = new() { Id = "cleric", Name = "Cleric" };
        Class wizard = new() { Id = "wizard", Name = "Wizard" };
        School evocation = new() { Id = "evocation", Name = "Evocation" };

        context.Spells.AddRange(
            new Spell { Id = "light", Name = "Light", Level = 0, School = evocation, Classes = [cleric, wizard] },
            new Spell { Id = "fireball", Name = "Fireball", Level = 3, School = evocation, Classes = [wizard] },
            new Spell { Id = "fire-bolt", Name = "Fire Bolt", Level = 0, School = evocation, Classes = [wizard] });
        _ = context.SaveChanges();
    }

    public void Dispose()
    {
        _database.Dispose();
    }

    [Theory]
    [InlineData("name", "asc", "fire-bolt,fireball,light")]
    [InlineData("name", "desc", "light,fireball,fire-bolt")]
    [InlineData("level", "desc", "fireball")]
    [InlineData("class", "asc", "light")]
    [InlineData("unknown", null, "fire-bolt,fireball,light")]
    public async Task GetAllSpellsAsync_SortsByColumn(string sortBy, string? direction, string expectedFirstIds)
    {
        string[] expected = expectedFirstIds.Split(',');

        IEnumerable<Spell> spells = (await GetSpellsAsync(sortBy: sortBy, sortDirection: direction)).Spells;

        Assert.Equal(expected, spells.Take(expected.Length).Select(spell => spell.Id));
    }

    [Fact]
    public async Task GetAllSpellsAsync_FiltersBeforePaging()
    {
        (IEnumerable<Spell> spells, int totalItems, int currentPage) =
            await GetSpellsAsync(page: 2, pageSize: 1, filter: "Fire");

        Assert.Equal("fireball", Assert.Single(spells).Id);
        Assert.Equal(2, totalItems);
        Assert.Equal(2, currentPage);
    }

    [Fact]
    public async Task GetSpellByIdAsync_LoadsRelations_OrReturnsNull()
    {
        await using ApplicationDbContext context = _database.CreateContext();
        SpellRepository repository = new(context);

        Spell? spell = await repository.GetSpellByIdAsync("light", TestContext.Current.CancellationToken);

        Assert.Equal("Evocation", spell!.School!.Name);
        Assert.Equal(["cleric", "wizard"], spell.Classes.Select(c => c.Id).Order());
        Assert.Null(await repository.GetSpellByIdAsync("missing", TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task AddOrUpdateSpellAsync_CreatesSpellWithExistingRelations()
    {
        await UpsertAsync(new SpellRequest
        {
            Id = "shield",
            Name = "Shield",
            Level = 1,
            SchoolId = "evocation",
            ClassIds = ["wizard", "missing-class"]
        });

        Spell created = await GetSpellAsync("shield");
        Assert.Equal(1, created.Level);
        Assert.Equal("evocation", created.School!.Id);
        Assert.Equal("wizard", Assert.Single(created.Classes).Id);
    }

    [Fact]
    public async Task AddOrUpdateSpellAsync_ReplacesFieldsAndClasses()
    {
        await UpsertAsync(new SpellRequest
        {
            Id = "fireball",
            Name = "Greater Fireball",
            Level = 4,
            SchoolId = "evocation",
            ClassIds = ["cleric"]
        });

        Spell updated = await GetSpellAsync("fireball");
        Assert.Equal("Greater Fireball", updated.Name);
        Assert.Equal(4, updated.Level);
        Assert.Equal("cleric", Assert.Single(updated.Classes).Id);
        Assert.Equal(3, (await GetSpellsAsync()).TotalItems);
    }

    private async Task<(IEnumerable<Spell> Spells, int TotalItems, int CurrentPage)> GetSpellsAsync(
        int page = 1, int pageSize = 10, string? filter = null, string? sortBy = null, string? sortDirection = null)
    {
        await using ApplicationDbContext context = _database.CreateContext();
        return await new SpellRepository(context).GetAllSpellsAsync(
            page, pageSize, filter, sortBy, sortDirection, TestContext.Current.CancellationToken);
    }

    private async Task<Spell> GetSpellAsync(string id)
    {
        await using ApplicationDbContext context = _database.CreateContext();
        Spell? spell = await new SpellRepository(context).GetSpellByIdAsync(id, TestContext.Current.CancellationToken);
        return Assert.IsType<Spell>(spell);
    }

    private async Task UpsertAsync(SpellRequest request)
    {
        await using ApplicationDbContext context = _database.CreateContext();
        await new SpellRepository(context).AddOrUpdateSpellAsync(request, TestContext.Current.CancellationToken);
    }
}
