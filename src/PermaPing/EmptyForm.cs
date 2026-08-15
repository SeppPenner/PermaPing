// --------------------------------------------------------------------------------------------------------------------
// <copyright file="EmptyForm.cs" company="Hämmer Electronics">
//   Copyright (c) All rights reserved.
// </copyright>
// <summary>
//   The main form.
// </summary>
// --------------------------------------------------------------------------------------------------------------------

namespace PermaPing;

/// <summary>
/// The main form.
/// </summary>
public partial class EmptyForm : Form
{
    /// <summary>
    /// The address that is pinged to check the internet connection.
    /// </summary>
    private const string PingTarget = "8.8.8.8";

    /// <summary>
    /// The timeout of a single ping in milliseconds.
    /// </summary>
    private const int PingTimeoutInMilliseconds = 3000;

    /// <summary>
    /// The delay between the end of one ping and the start of the next one in milliseconds.
    /// </summary>
    private const int PingIntervalInMilliseconds = 5000;

    /// <summary>
    /// The tray icon.
    /// </summary>
    private readonly NotifyIcon trayIcon = new();

    /// <summary>
    /// The timer that starts the next ping. It is a Windows Forms timer on purpose, because its
    /// tick runs on the user interface thread, so the tray icon is only ever touched from there.
    /// </summary>
    private readonly System.Windows.Forms.Timer pingTimer = new();

    /// <summary>
    /// The tracker that decides whether a ping result is a change the user has to be told about.
    /// </summary>
    private readonly PingStateTracker stateTracker = new();

    /// <summary>
    /// A value indicating whether the form was closed. A ping that is still running at that moment
    /// must not restart the timer or touch the tray icon afterwards.
    /// </summary>
    private bool closed;

    /// <summary>
    /// Initializes a new instance of the <see cref="EmptyForm"/> class.
    /// </summary>
    public EmptyForm()
    {
        this.InitializeComponent();
        this.Initialize();
    }

    /// <summary>
    /// Sets the visible core.
    /// </summary>
    /// <param name="value">A value indicating whether the application is shown or not.</param>
    protected override void SetVisibleCore(bool value)
    {
        base.SetVisibleCore(false);
    }

    /// <summary>
    /// Stops the pings and releases the tray icon when the form is closed.
    /// </summary>
    /// <param name="e">The event args.</param>
    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        this.closed = true;
        this.pingTimer.Stop();
        this.pingTimer.Dispose();
        this.trayIcon.Visible = false;
        this.trayIcon.Dispose();
        base.OnFormClosed(e);
    }

    /// <summary>
    /// Initializes the data.
    /// </summary>
    private void Initialize()
    {
        this.WindowState = FormWindowState.Minimized;
        this.LoadTitle();
        this.InitializeTrayIcon();
        this.InitializePingTimer();
    }

    /// <summary>
    /// Initializes the tray icon.
    /// </summary>
    private void InitializeTrayIcon()
    {
        this.trayIcon.Text = Resources.MainName + Environment.NewLine + Resources.Connected;
        this.trayIcon.Visible = true;
        this.trayIcon.Icon = Resources.ConnectedIcon;
    }

    /// <summary>
    /// Initializes the ping timer.
    /// </summary>
    private void InitializePingTimer()
    {
        this.pingTimer.Interval = PingIntervalInMilliseconds;
        this.pingTimer.Tick += this.OnPingTimerTick;
        this.pingTimer.Start();
    }

    /// <summary>
    /// Runs one ping and analyzes its result. The timer is stopped while the ping is running and
    /// started again afterwards, so that a slow ping cannot pile up ticks.
    /// </summary>
    /// <param name="sender">The sender.</param>
    /// <param name="eventArgs">The event args.</param>
    private async void OnPingTimerTick(object? sender, EventArgs eventArgs)
    {
        this.pingTimer.Stop();
        var state = await PingOnceAsync();

        if (this.closed)
        {
            return;
        }

        this.AnalyzeState(state);
        this.pingTimer.Start();
    }

    /// <summary>
    /// Runs one ping.
    /// </summary>
    /// <returns>The <see cref="PingState"/> the ping result stands for.</returns>
    private static async Task<PingState> PingOnceAsync()
    {
        try
        {
            using var pingSender = new Ping();
            var reply = await pingSender.SendPingAsync(PingTarget, PingTimeoutInMilliseconds);
            return PingStateTracker.GetState(reply?.Status);
        }
        catch (PingException)
        {
            // A missing or broken network lets the ping throw instead of returning a failed reply.
            // That is exactly the case this application exists to report, so the loop has to
            // survive it instead of ending here.
            return PingState.Fail;
        }
        catch (SocketException)
        {
            // The same, the ping can surface the underlying socket error without wrapping it.
            return PingState.Fail;
        }
    }

    /// <summary>
    /// Loads the title.
    /// </summary>
    private void LoadTitle()
    {
        this.Text = Application.ProductName + @" " + Application.ProductVersion;
    }

    /// <summary>
    /// Sets the success icon.
    /// </summary>
    private void SetIconSuccess()
    {
        this.trayIcon.Icon = Resources.ConnectedIcon;
        this.trayIcon.BalloonTipTitle = Resources.InternetConnectionReestablished;
        this.trayIcon.BalloonTipText = Resources.InternetConnectionReestablished;
        this.trayIcon.Text = Resources.MainName + Environment.NewLine + Resources.Connected;
        this.trayIcon.ShowBalloonTip(1000);
    }

    /// <summary>
    /// Sets the fail icon.
    /// </summary>
    private void SetIconFail()
    {
        this.trayIcon.Icon = Resources.NotConnectedIcon;
        this.trayIcon.BalloonTipTitle = Resources.InternetConnectionLost;
        this.trayIcon.BalloonTipText = Resources.InternetConnectionLost;
        this.trayIcon.Text = Resources.MainName + Environment.NewLine + Resources.NotConnected;
        this.trayIcon.ShowBalloonTip(1000);
    }

    /// <summary>
    /// Analyzes the state.
    /// </summary>
    /// <param name="state">The state.</param>
    private void AnalyzeState(PingState state)
    {
        if (!this.stateTracker.Update(state))
        {
            return;
        }

        switch (state)
        {
            case PingState.Success:
                this.SetIconSuccess();
                break;
            case PingState.Fail:
                this.SetIconFail();
                break;
        }
    }
}
