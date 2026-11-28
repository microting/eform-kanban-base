#nullable enable
using System;
using Microsoft.EntityFrameworkCore;
using Microting.KanbanBase.Infrastructure.Data;
using Microting.KanbanBase.Infrastructure.Data.Entities;
using NUnit.Framework;

namespace Microting.KanbanBase.Tests;

/// <summary>
/// The CardResolution migration: a card's solution text (the CRM's "Løsning"), nullable and without a length cap,
/// like the card's description. Kanban only stores it; the CRM decides when one is required.
/// </summary>
[TestFixture]
public class CardResolutionSchemaTests
{
    // A model-only context: an explicit server version, so nothing connects to a database.
    private static KanbanPnDbContext Context() => new(new DbContextOptionsBuilder<KanbanPnDbContext>()
        .UseMySql("Server=localhost;Database=kanban-model-only;user=root;password=unused",
            new MariaDbServerVersion(new Version(10, 8)))
        .Options);

    [Test]
    public void Card_Resolution_DefaultsToNull_AndRoundTrips()
    {
        var card = new Card();
        Assert.That(card.Resolution, Is.Null);
        card.Resolution = "Genstartet tjenesten.";
        Assert.That(card.Resolution, Is.EqualTo("Genstartet tjenesten."));
    }

    [Test]
    public void CardVersion_HasResolution()
    {
        // KanbanPnBase.MapVersion copies by name and only logs a miss: the version twin must have it.
        Assert.That(typeof(CardVersion).GetProperty(nameof(Card.Resolution))?.PropertyType, Is.EqualTo(typeof(string)));
    }

    [Test]
    public void Model_Resolution_IsNullableLongText()
    {
        using var ctx = Context();
        var property = ctx.Model.FindEntityType(typeof(Card))!.FindProperty(nameof(Card.Resolution))!;
        Assert.Multiple(() =>
        {
            Assert.That(property.IsNullable, Is.True);
            Assert.That(property.GetMaxLength(), Is.Null);
            Assert.That(property.GetColumnType(), Is.EqualTo("longtext"));
        });
    }

    [Test]
    public void Migrations_IncludeCardResolution_AndMatchTheModel()
    {
        using var ctx = Context();
        Assert.That(ctx.Database.GetMigrations(), Has.Some.EndsWith("_CardResolution"));
        Assert.That(ctx.Database.HasPendingModelChanges(), Is.False);
    }
}
