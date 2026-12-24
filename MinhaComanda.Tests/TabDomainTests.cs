using MinhaComanda.Modules.Tab.Domain;
using Xunit;

namespace MinhaComanda.Tests;

public sealed class TabDomainTests
{
    private static readonly Guid Ana = Guid.Parse("00000000-0000-0000-0000-000000000001");
    private static readonly Guid Bia = Guid.Parse("00000000-0000-0000-0000-000000000002");
    private static readonly DateTimeOffset Arrival = DateTimeOffset.UnixEpoch;

    [Fact]
    public void Create_NormalizesParticipantsAndEstablishment()
    {
        var tab = Tab.Create("  Café  ", Arrival, [Ana, Guid.Empty, Ana, Bia]);

        Assert.Equal("Café", tab.EstablishmentName);
        Assert.Equal(2, tab.ParticipantIds.Count);
        Assert.False(tab.IsClosed);
        Assert.Equal(0m, tab.Total);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(" ")]
    public void Create_RejectsMissingEstablishment(string? name) =>
        Assert.Throws<ArgumentException>(() => Tab.Create(name, Arrival, [Ana]));

    [Fact]
    public void Create_RejectsEmptyParticipants() =>
        Assert.Throws<ArgumentException>(() => Tab.Create("Café", Arrival, [Guid.Empty]));

    [Fact]
    public void AddItem_RejectsExternalParticipantWithoutChangingTab()
    {
        var tab = Tab.Create("Café", Arrival, [Ana]);
        var item = OrderItem.Create("Suco", 4m, 2, [Bia]).Value!;

        Assert.Throws<InvalidOperationException>(() => tab.AddItem(item));
        Assert.Empty(tab.Items);
    }

    [Fact]
    public void Close_ValidatesTimeAndPreventsFurtherChanges()
    {
        var tab = Tab.Create("Café", Arrival, [Ana]);
        var item = OrderItem.Create("Suco", 4m, 2, [Ana]).Value!;
        tab.AddItem(item);
        Assert.Throws<ArgumentOutOfRangeException>(() => tab.Close(Arrival.AddTicks(-1)));
        Assert.False(tab.IsClosed);

        tab.Close(Arrival);
        Assert.True(tab.IsClosed);
        Assert.Equal(8m, tab.Total);
        Assert.Throws<InvalidOperationException>(() => tab.AddItem(item));
        Assert.Throws<InvalidOperationException>(() => tab.Close(Arrival));
    }

    [Fact]
    public void OrderItem_ReturnsAllValidationErrors()
    {
        var result = OrderItem.Create(" ", -1m, 0, [Guid.Empty]);

        Assert.False(result.IsSuccess);
        Assert.Null(result.Value);
        Assert.Equal(4, result.Errors.Count);
        Assert.Contains(result.Errors, error => error.Code == "description");
        Assert.Contains(result.Errors, error => error.Code == "unitPrice");
        Assert.Contains(result.Errors, error => error.Code == "quantity");
        Assert.Contains(result.Errors, error => error.Code == "participants");
    }

    [Fact]
    public void Split_UsesStableIdOrderAndRoundsHalfCentAwayFromZero()
    {
        var item = OrderItem.Create("Água", 0.005m, 1, [Bia, Ana, Ana]).Value!;

        var shares = ParticipantShare.Split(item);

        Assert.Equal(2, shares.Count);
        Assert.Equal(0.01m, shares[Ana]);
        Assert.Equal(0m, shares[Bia]);
        Assert.Equal(0.01m, shares.Values.Sum());
    }

    [Fact]
    public void Split_HandlesZeroPrice()
    {
        var item = OrderItem.Create("Cortesia", 0m, 3, [Ana, Bia]).Value!;
        Assert.All(ParticipantShare.Split(item).Values, value => Assert.Equal(0m, value));
    }
}
