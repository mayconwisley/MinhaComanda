using Xunit;

namespace MinhaComanda.Tests;

public sealed class MessageCompletionTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Close_ResolvesWithTheChosenAction(bool confirmed)
    {
        var completion = new MessageCompletion();
        Assert.True(completion.TryBeginClose());
        Assert.False(completion.TryBeginClose());
        completion.Complete(confirmed);
        completion.Complete(!confirmed);
        Assert.Equal(confirmed, await completion.Result);
    }

    [Fact]
    public void FailedNavigation_AllowsAnotherCloseAttempt()
    {
        var completion = new MessageCompletion();
        Assert.True(completion.TryBeginClose());
        completion.ResetClose();
        Assert.True(completion.TryBeginClose());
        Assert.False(completion.Result.IsCompleted);
    }
}
