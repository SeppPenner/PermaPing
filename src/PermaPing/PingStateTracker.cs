// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PingStateTracker.cs" company="Hämmer Electronics">
//   Copyright (c) All rights reserved.
// </copyright>
// <summary>
//   The tracker for the last known ping state.
// </summary>
// --------------------------------------------------------------------------------------------------------------------

namespace PermaPing;

/// <summary>
/// The tracker for the last known ping state. It decides whether a new ping result is a change
/// that has to be shown to the user, so that a balloon tip only appears at the flip.
/// </summary>
public sealed class PingStateTracker
{
    /// <summary>
    /// Gets the last known ping state. It starts as <see cref="PingState.Success"/> because the
    /// tray icon starts as the connected icon.
    /// </summary>
    public PingState CurrentState { get; private set; } = PingState.Success;

    /// <summary>
    /// Maps the status of a ping reply to a <see cref="PingState"/>. A missing reply counts as a
    /// failure, and so does every status other than <see cref="IPStatus.Success"/>.
    /// </summary>
    /// <param name="status">The status of the ping reply, or <c>null</c> if there is no reply.</param>
    /// <returns>The <see cref="PingState"/> the status stands for.</returns>
    public static PingState GetState(IPStatus? status)
    {
        return status == IPStatus.Success ? PingState.Success : PingState.Fail;
    }

    /// <summary>
    /// Takes a new ping state and reports whether it differs from the last known one.
    /// </summary>
    /// <param name="state">The new ping state.</param>
    /// <returns><c>true</c> if the state changed and the user has to be told, <c>false</c> otherwise.</returns>
    public bool Update(PingState state)
    {
        if (this.CurrentState == state)
        {
            return false;
        }

        this.CurrentState = state;
        return true;
    }
}
