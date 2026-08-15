// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PingStateTrackerTests.cs" company="Hämmer Electronics">
//   Copyright (c) All rights reserved.
// </copyright>
// <summary>
//   A class to test the <see cref="PingStateTracker" /> class.
// </summary>
// --------------------------------------------------------------------------------------------------------------------

namespace PermaPing.Tests;

/// <summary>
/// A class to test the <see cref="PingStateTracker"/> class.
/// </summary>
[TestClass]
public class PingStateTrackerTests
{
    /// <summary>
    /// Checks whether the tracker starts in the state that matches the connected icon the tray icon
    /// is initialized with. If it started as <see cref="PingState.Fail"/>, the first successful ping
    /// would show a balloon tip although nothing changed.
    /// </summary>
    [TestMethod]
    public void CurrentStateStartsAsSuccess()
    {
        var tracker = new PingStateTracker();

        Assert.AreEqual(PingState.Success, tracker.CurrentState);
    }

    /// <summary>
    /// Checks whether a ping result that repeats the current state is reported as no change, which
    /// is what keeps the application from showing a balloon tip on every single ping.
    /// </summary>
    [TestMethod]
    public void UpdateWithTheSameStateReportsNoChange()
    {
        var tracker = new PingStateTracker();

        Assert.IsFalse(tracker.Update(PingState.Success));
        Assert.AreEqual(PingState.Success, tracker.CurrentState);
    }

    /// <summary>
    /// Checks whether a ping result that differs from the current state is reported as a change and
    /// becomes the new current state.
    /// </summary>
    [TestMethod]
    public void UpdateWithADifferentStateReportsAChange()
    {
        var tracker = new PingStateTracker();

        Assert.IsTrue(tracker.Update(PingState.Fail));
        Assert.AreEqual(PingState.Fail, tracker.CurrentState);
    }

    /// <summary>
    /// Checks whether a state that stays is only reported once, no matter how many pings confirm it.
    /// </summary>
    [TestMethod]
    public void UpdateReportsALastingStateOnlyOnce()
    {
        var tracker = new PingStateTracker();

        Assert.IsTrue(tracker.Update(PingState.Fail));
        Assert.IsFalse(tracker.Update(PingState.Fail));
        Assert.IsFalse(tracker.Update(PingState.Fail));
        Assert.AreEqual(PingState.Fail, tracker.CurrentState);
    }

    /// <summary>
    /// Checks whether every flip is reported, so that both the lost and the reestablished message
    /// reach the user when the connection drops and comes back.
    /// </summary>
    [TestMethod]
    public void UpdateReportsEveryFlip()
    {
        var tracker = new PingStateTracker();

        Assert.IsTrue(tracker.Update(PingState.Fail));
        Assert.IsTrue(tracker.Update(PingState.Success));
        Assert.IsTrue(tracker.Update(PingState.Fail));
        Assert.AreEqual(PingState.Fail, tracker.CurrentState);
    }

    /// <summary>
    /// Checks whether a successful reply is mapped to <see cref="PingState.Success"/>.
    /// </summary>
    [TestMethod]
    public void GetStateMapsSuccessToSuccess()
    {
        Assert.AreEqual(PingState.Success, PingStateTracker.GetState(IPStatus.Success));
    }

    /// <summary>
    /// Checks whether every reply status other than <see cref="IPStatus.Success"/> is mapped to
    /// <see cref="PingState.Fail"/>.
    /// </summary>
    /// <param name="status">The reply status to map.</param>
    [TestMethod]
    [DataRow(IPStatus.TimedOut)]
    [DataRow(IPStatus.DestinationHostUnreachable)]
    [DataRow(IPStatus.DestinationNetworkUnreachable)]
    [DataRow(IPStatus.TtlExpired)]
    [DataRow(IPStatus.BadDestination)]
    [DataRow(IPStatus.Unknown)]
    public void GetStateMapsEveryOtherStatusToFail(IPStatus status)
    {
        Assert.AreEqual(PingState.Fail, PingStateTracker.GetState(status));
    }

    /// <summary>
    /// Checks whether a missing reply is mapped to <see cref="PingState.Fail"/>. The ping returns no
    /// reply when it was cancelled or when the send failed outright.
    /// </summary>
    [TestMethod]
    public void GetStateMapsAMissingReplyToFail()
    {
        Assert.AreEqual(PingState.Fail, PingStateTracker.GetState(null));
    }
}
