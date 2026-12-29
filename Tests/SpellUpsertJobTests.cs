using System.Net;
using ApplicationCore.Entities;
using HangfireJobs.Services;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace Tests;

public sealed class SpellUpsertJobTests : IDisposable
{
    private const string Index = """
        { "count": 2, "results": [
            { "index": "fireball", "name": "Fireball", "url": "/api/spells/fireball" },
            { "index": "light", "name": "Light", "url": "/api/spells/light" } ] }
        """;

    private const string Fireball = """
        { "index": "fireball", "name": "Fireball", "level": 3, "desc": ["A bright streak."],
          "school": { "index": "evocation", "name": "Evocation", "url": "/api/magic-schools/evocation" },
          "classes": [ { "index": "wizard", "name": "Wizard", "url": "/api/classes/wizard" } ],
          "damage": { "damage_type": { "index": "fire", "name": "Fire", "url": "/api/damage-types/fire" },
                      "damage_at_slot_level": { "3": "8d6" } } }
        """;

    private const string Light = """
        { "index": "light", "name": "Light", "level": 0, "desc": ["You touch one object."],
          "school": { "index": "evocation", "name": "Evocation", "url": "/api/magic-schools/evocation" },
          "classes": [ { "index": "wizard", "name": "Wizard", "url": "/api/classes/wizard" } ] }
        """;

    private readonly TestDatabase _database = new();

    public SpellUpsertJobTests()
    {
        using ApplicationDbContext context = _database.CreateContext();
        _ = context.Spells.Add(new Spell { Id = "old", Name = "Old spell" });
        _ = context.SaveChanges();
    }

    public void Dispose()
    {
        _database.Dispose();
    }

    [Fact]
    public async Task ExecuteAsync_ReplacesStoredSpells()
    {
        await RunJobAsync(new()
        {
            ["/api/spells"] = Index,
            ["/api/spells/fireball"] = Fireball,
            ["/api/spells/light"] = Light
        });

        await using ApplicationDbContext context = _database.CreateContext();
        List<Spell> spells = await context.Spells
            .Include(s => s.School)
            .Include(s => s.Classes)
            .Include(s => s.Damage).ThenInclude(d => d.DamageAtSlotLevel)
            .OrderBy(s => s.Id)
            .ToListAsync(TestContext.Current.CancellationToken);

        Assert.Equal(["fireball", "light"], spells.Select(s => s.Id));
        Assert.All(spells, s => Assert.Equal("evocation", s.School!.Id));
        Assert.All(spells, s => Assert.Equal("wizard", Assert.Single(s.Classes).Id));
        Assert.Equal("8d6", Assert.Single(spells[0].Damage).DamageAtSlotLevel!._3);
    }

    [Fact]
    public async Task ExecuteAsync_KeepsStoredSpells_WhenOneDownloadFails()
    {
        await RunJobAsync(new()
        {
            ["/api/spells"] = Index,
            ["/api/spells/fireball"] = Fireball
        });

        await using ApplicationDbContext context = _database.CreateContext();
        Spell spell = Assert.Single(await context.Spells.ToListAsync(TestContext.Current.CancellationToken));
        Assert.Equal("old", spell.Id);
    }

    private async Task RunJobAsync(Dictionary<string, string> responses)
    {
        using HttpClient httpClient = new(new StubHandler(responses)) { BaseAddress = new Uri("http://localhost") };
        await using ApplicationDbContext context = _database.CreateContext();
        SpellUpsertJob job = new(httpClient, context, NullLogger<SpellUpsertJob>.Instance);
        await job.ExecuteAsync(TestContext.Current.CancellationToken);
    }

    private sealed class StubHandler(Dictionary<string, string> responses) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            return Task.FromResult(responses.TryGetValue(request.RequestUri!.AbsolutePath, out string? body)
                ? new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(body) }
                : new HttpResponseMessage(HttpStatusCode.NotFound));
        }
    }
}
