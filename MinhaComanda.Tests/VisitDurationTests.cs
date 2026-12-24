using MinhaComanda.Modules.Tab.Application;
using MinhaComanda.Modules.Tab.Domain;
using Xunit;

namespace MinhaComanda.Tests;

public sealed partial class TabServiceTests
{
    [Fact]
    public async Task Lifecycle_RecordsIndividualArrivalAndDeparture()
    {
        var repository = new InMemoryTabRepository();
        var service = new TabService(repository);
        var tab = await service.CreateAsync("Bar", ["Ana"], Arrival);
        var ana = tab.Participants.Single();
        await service.AddParticipantAsync(tab.Id, "Bia", Arrival.AddMinutes(30));
        await service.SettleAndRemoveParticipantAsync(tab.Id, ana.Id, Arrival.AddHours(1));
        await service.CloseAsync(tab.Id, Arrival.AddHours(2));

        var closed = (await service.GetByIdAsync(tab.Id))!;
        var people = closed.Participants.ToDictionary(person => person.Name);
        Assert.Equal(TimeSpan.FromHours(2), VisitDurations.ForTab(closed, Arrival));
        Assert.Equal(TimeSpan.FromHours(1), VisitDurations.ForParticipant(people["Ana"], Arrival));
        Assert.Equal(TimeSpan.FromMinutes(90), VisitDurations.ForParticipant(people["Bia"], Arrival));
        Assert.Equal(Arrival.AddHours(1), people["Ana"].DepartedAt);
        Assert.Equal(Arrival.AddHours(2), people["Bia"].DepartedAt);
    }

    [Fact]
    public async Task Lifecycle_RejectsInconsistentTimesWithoutSaving()
    {
        var service = new TabService(new InMemoryTabRepository());
        var tab = await service.CreateAsync("Bar", ["Ana"], Arrival);
        var person = tab.Participants.Single();
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => service.AddParticipantAsync(tab.Id, "Bia", Arrival.AddTicks(-1)));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => service.SettleAndRemoveParticipantAsync(tab.Id, person.Id, Arrival.AddTicks(-1)));
        await service.AddParticipantAsync(tab.Id, "Bia", Arrival.AddHours(1));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => service.CloseAsync(tab.Id, Arrival.AddMinutes(30)));
        Assert.False((await service.GetByIdAsync(tab.Id))!.IsClosed);
    }

    [Fact]
    public void Duration_UsesInstantsAndDoesNotInventLegacyTimes()
    {
        var person = new ParticipantSnapshot(Guid.NewGuid(), "Ana", ArrivedAt: Arrival.ToOffset(TimeSpan.FromHours(-3)),
            DepartedAt: Arrival.AddMinutes(45).ToOffset(TimeSpan.FromHours(-2)));
        Assert.Equal(TimeSpan.FromMinutes(45), VisitDurations.ForParticipant(person, Arrival));
        Assert.Null(VisitDurations.ForParticipant(person with { ArrivedAt = null }, Arrival));
        Assert.Null(VisitDurations.ForParticipant(person with { DepartedAt = null, IsActive = false }, Arrival));
        Assert.Null(VisitDurations.ForParticipant(person with { DepartedAt = Arrival.AddTicks(-1) }, Arrival));
        Assert.Equal(TimeSpan.FromMinutes(45), VisitDurations.Average([null, TimeSpan.FromMinutes(30), TimeSpan.FromHours(1)]));
    }

    [Fact]
    public async Task Dashboard_AveragesKnownClosedVisitsOnly()
    {
        var repository = new InMemoryTabRepository();
        var service = new TabService(repository);
        var tab = await service.CreateAsync("Bar", ["Ana"], Arrival);
        await service.AddParticipantAsync(tab.Id, "Bia", Arrival.AddMinutes(30));
        await service.CloseAsync(tab.Id, Arrival.AddHours(2));
        await repository.SaveAsync(new TabSnapshot(Guid.NewGuid(), "Bar", Arrival, Arrival.AddHours(1),
            [new ParticipantSnapshot(Guid.NewGuid(), "Ana")], []));
        await service.CreateAsync("Bar", ["Ana"], Arrival);

        var report = await new GetDashboardReport(repository).ExecuteAsync(new(null, null), TimeZoneInfo.Utc);
        var bar = Assert.Single(report.Establishments);
        Assert.Equal(TimeSpan.FromMinutes(90), bar.AverageStay);
        Assert.Equal(2, bar.TimedVisits);
        var ana = report.People.Single(person => person.Name == "Ana");
        Assert.Equal(TimeSpan.FromHours(2), ana.AverageStay);
        Assert.Equal(1, ana.TimedVisits);
        Assert.Equal(TimeSpan.FromMinutes(90), report.People.Single(person => person.Name == "Bia").AverageStay);
    }
}
