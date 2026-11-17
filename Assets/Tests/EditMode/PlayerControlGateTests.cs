using NUnit.Framework;

public class PlayerControlGateTests
{
    [SetUp]
    public void SetUp()
    {
        PlayerControlGate.Reset();
    }

    [TearDown]
    public void TearDown()
    {
        PlayerControlGate.Reset();
    }

    [Test]
    public void NoBlockers_AllChannelsUsable()
    {
        Assert.That(PlayerControlGate.IsBlocked(PlayerControlChannel.Move), Is.False);
        Assert.That(PlayerControlGate.IsBlocked(PlayerControlChannel.Look), Is.False);
        Assert.That(PlayerControlGate.IsBlocked(PlayerControlChannel.Interact), Is.False);
    }

    [Test]
    public void Acquire_BlocksOnlyRequestedChannels()
    {
        PlayerControlGate.Acquire(PlayerControlSource.Dialogue, PlayerControlChannel.Move);

        Assert.That(PlayerControlGate.IsBlocked(PlayerControlChannel.Move), Is.True);
        Assert.That(PlayerControlGate.IsBlocked(PlayerControlChannel.Look), Is.False);
        Assert.That(PlayerControlGate.IsBlocked(PlayerControlChannel.Interact), Is.False);
    }

    [Test]
    public void NestedAcquire_RequiresMatchingReleases()
    {
        PlayerControlGate.Acquire(PlayerControlSource.Brush, PlayerControlChannel.Move);
        PlayerControlGate.Acquire(PlayerControlSource.Brush, PlayerControlChannel.Move);

        PlayerControlGate.Release(PlayerControlSource.Brush);
        Assert.That(PlayerControlGate.IsBlocked(PlayerControlChannel.Move), Is.True);

        PlayerControlGate.Release(PlayerControlSource.Brush);
        Assert.That(PlayerControlGate.IsBlocked(PlayerControlChannel.Move), Is.False);
    }

    [Test]
    public void MultipleSources_KeepTheirOwnChannels()
    {
        PlayerControlGate.Acquire(PlayerControlSource.Dialogue, PlayerControlChannel.Move);
        PlayerControlGate.Acquire(PlayerControlSource.Exhibit, PlayerControlChannel.UI);

        Assert.That(PlayerControlGate.IsBlocked(PlayerControlChannel.Move), Is.True);
        Assert.That(PlayerControlGate.IsBlocked(PlayerControlChannel.UI), Is.True);
        Assert.That(PlayerControlGate.IsBlocked(PlayerControlChannel.Look), Is.False);

        PlayerControlGate.Release(PlayerControlSource.Dialogue);
        Assert.That(PlayerControlGate.IsBlocked(PlayerControlChannel.Move), Is.False);
        Assert.That(PlayerControlGate.IsBlocked(PlayerControlChannel.UI), Is.True);
    }

    [Test]
    public void Release_WithoutAcquire_IsIgnored()
    {
        Assert.DoesNotThrow(() => PlayerControlGate.Release(PlayerControlSource.SceneLoading));
        Assert.That(PlayerControlGate.IsBlocked(PlayerControlChannel.Move), Is.False);
    }

    [Test]
    public void ExcludingOwner_StillHonorsOtherDrawBlockers()
    {
        PlayerControlGate.Acquire(PlayerControlSource.Brush, PlayerControlChannel.Draw);
        Assert.That(PlayerControlGate.IsBlocked(PlayerControlChannel.Draw), Is.True);
        Assert.That(PlayerControlGate.IsBlocked(PlayerControlChannel.Draw, PlayerControlSource.Brush), Is.False);
        PlayerControlGate.Acquire(PlayerControlSource.Dialogue, PlayerControlChannel.Draw);
        Assert.That(PlayerControlGate.IsBlocked(PlayerControlChannel.Draw, PlayerControlSource.Brush), Is.True);
    }

    [Test]
    public void Reset_ClearsAllBlockers()
    {
        PlayerControlGate.Acquire(PlayerControlSource.GameFlow, PlayerControlChannel.All);
        Assert.That(PlayerControlGate.IsBlocked(PlayerControlChannel.Teleport), Is.True);

        PlayerControlGate.Reset();
        Assert.That(PlayerControlGate.IsBlocked(PlayerControlChannel.Move), Is.False);
        Assert.That(PlayerControlGate.IsBlocked(PlayerControlChannel.Teleport), Is.False);
    }
}
