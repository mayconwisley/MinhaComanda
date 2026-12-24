using MinhaComanda.Modules.Tab.Application;
using MinhaComanda.Modules.Tab.Domain;
using Xunit;

namespace MinhaComanda.Tests;

public sealed class TabCalculationsTests
{
    [Fact]
    public void CalculateParticipantTotals_DistributesTabRemainderOnce()
    {
        var participants = CreateParticipants(4);
        var tab = CreateTab(participants,
            CreateItem(100m, participants.Select(person => person.Id).ToArray()),
            CreateItem(65.73m, participants.Select(person => person.Id).ToArray()));

        var totals = TabCalculations.CalculateParticipantTotals(tab);

        Assert.Equal(165.73m, totals.Values.Sum());
        Assert.Equal(41.44m, totals[participants[0].Id]);
        Assert.All(participants.Skip(1), person => Assert.Equal(41.43m, totals[person.Id]));
    }

    [Fact]
    public void CalculateParticipantTotals_RespectsParticipantsSelectedForEachItem()
    {
        var participants = CreateParticipants(3);
        var tab = CreateTab(participants,
            CreateItem(0.10m, participants[0].Id, participants[1].Id),
            CreateItem(0.05m, participants[1].Id, participants[2].Id));

        var totals = TabCalculations.CalculateParticipantTotals(tab);

        Assert.Equal(0.15m, totals.Values.Sum());
        Assert.Equal(0.05m, totals[participants[0].Id]);
        Assert.Equal(0.08m, totals[participants[1].Id]);
        Assert.Equal(0.02m, totals[participants[2].Id]);
    }

    [Fact]
    public void CalculateParticipantTotals_DoesNotChargeLaterParticipantForEarlierItems()
    {
        var participants = CreateParticipants(3);
        var tab = CreateTab(participants,
            CreateItem(10.01m, participants[0].Id, participants[1].Id),
            CreateItem(6m, participants[1].Id, participants[2].Id));

        var totals = TabCalculations.CalculateParticipantTotals(tab);

        Assert.Equal(16.01m, totals.Values.Sum());
        Assert.Equal(5.01m, totals[participants[0].Id]);
        Assert.Equal(8m, totals[participants[1].Id]);
        Assert.Equal(3m, totals[participants[2].Id]);
    }

    [Fact]
    public void CalculateParticipantTotals_KeepsSettledAmountAfterMoreItemsAreAdded()
    {
        var participants = CreateParticipants(3);
        var initialTab = CreateTab(participants,
            CreateItem(1m, participants.Select(person => person.Id).ToArray()));
        var initialTotals = TabCalculations.CalculateParticipantTotals(initialTab);
        var settledParticipant = participants[0] with
        {
            SettledAmount = initialTotals[participants[0].Id],
            IsActive = false
        };
        var updatedParticipants = new[] { settledParticipant, participants[1], participants[2] };
        var updatedTab = CreateTab(updatedParticipants,
            initialTab.Items.Single(),
            CreateItem(0.01m, participants[1].Id, participants[2].Id));

        var totals = TabCalculations.CalculateParticipantTotals(updatedTab);

        Assert.Equal(1.01m, totals.Values.Sum());
        Assert.Equal(initialTotals[participants[0].Id], totals[participants[0].Id]);
        Assert.Equal(0.34m, totals[participants[1].Id]);
        Assert.Equal(0.33m, totals[participants[2].Id]);
    }

    private static ParticipantSnapshot[] CreateParticipants(int count) =>
        Enumerable.Range(0, count)
            .Select(index => new ParticipantSnapshot(Guid.Parse($"00000000-0000-0000-0000-{index + 1:D12}"), $"Pessoa {index + 1}"))
            .ToArray();

    private static TabSnapshot CreateTab(IReadOnlyCollection<ParticipantSnapshot> participants, params OrderItemSnapshot[] items) =>
        new(Guid.CreateVersion7(), "Restaurante", DateTimeOffset.UnixEpoch, null, participants, items);

    private static OrderItemSnapshot CreateItem(decimal unitPrice, params Guid[] participantIds) =>
        new(Guid.CreateVersion7(), "Item", unitPrice, 1, participantIds);
}

