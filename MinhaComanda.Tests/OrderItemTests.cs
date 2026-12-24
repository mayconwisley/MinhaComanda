using MinhaComanda.Modules.Tab.Domain;
using Xunit;

namespace MinhaComanda.Tests;

public sealed class OrderItemTests
{
    [Fact]
    public void Create_WithValidValues_ComputesItemTotal()
    {
        var item = OrderItem.Create("Cerveja", 5m, 20, [Guid.CreateVersion7(), Guid.CreateVersion7()]);

        Assert.True(item.IsSuccess);
        Assert.Equal(100m, item.Value!.Total);
    }

    [Fact]
    public void Split_DistributesRemainderWithoutLosingCents()
    {
        var ids = new[] { Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7() };
        var item = OrderItem.Create("Petisco", 10m, 1, ids).Value!;

        var shares = ParticipantShare.Split(item);

        Assert.Equal(10m, shares.Values.Sum());
        Assert.Equal(3.34m, shares.Values.Max());
        Assert.Equal(3.33m, shares.Values.Min());
    }

    [Fact]
    public void Create_WithoutParticipants_ReturnsValidationError()
    {
        var result = OrderItem.Create("Cerveja", 5m, 1, []);

        Assert.False(result.IsSuccess);
        Assert.Contains(result.Errors, error => error.Code == "participants");
    }
}

