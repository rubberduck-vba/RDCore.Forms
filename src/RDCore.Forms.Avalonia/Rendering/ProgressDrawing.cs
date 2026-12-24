using Avalonia.Rendering.Composition;
using Avalonia.Threading;
using RDCore.Forms.Avalonia.Controls;

namespace RDCore.Forms.Avalonia.Rendering;

// The draws of a window while the program runs, which the Value of a ProgressBar on it asks for. A program that computes handles no input and
// its windows draw nothing, until DoEvents or its end. Setting a bar's Value draws what waits to be drawn on the bar's window, all of it, and
// handles no key, no click and no Timer: the dispatcher runs its jobs of the render priority and above, which are the layout and the drawing,
// and the calls a host sends at once. Input, posts and Timers wait at lower priorities.
//
// A window draws at most once each Interval, so a loop costs its draws and not its Values. A Value set sooner is owed: DrawDue draws it.
internal sealed class ProgressDrawing(RDFormsFormWindow window)
{
    // Some 30 draws a second.
    public static readonly TimeSpan Interval = TimeSpan.FromMilliseconds(33);

    // The windows with a draw to come. Only the UI thread uses it.
    private static readonly List<ProgressDrawing> waiting = [];

    private long? drawnAt;
    private bool owed;

    // Complete once the drawing thread took the last draw. It takes one at a time: a draw asked for while it is busy is not sent.
    private Task sent = Task.CompletedTask;

    private bool IsWaiting => owed || !sent.IsCompleted;

    private TimeSpan Remaining => drawnAt is { } at ? Interval - RDFormsControl.GetTimeProvider(window).GetElapsedTime(at) : TimeSpan.Zero;

    // A bar's Value changed.
    public void Changed()
    {
        if (!window.IsVisible)
            return;
        owed = true;
        if (Remaining <= TimeSpan.Zero)
            Draw();
        if (IsWaiting && !waiting.Contains(this))
            waiting.Add(this);
    }

    // The window closed.
    public void Stop() => waiting.Remove(this);

    // Draws each window whose draw is due, and answers how long until the next one is, or null where no window waits.
    public static TimeSpan? DrawDue()
    {
        TimeSpan? next = null;
        foreach (var drawing in waiting.ToArray())
        {
            if (drawing.window.IsVisible && drawing.IsWaiting && drawing.Remaining <= TimeSpan.Zero)
                drawing.Draw();
            if (!drawing.window.IsVisible || !drawing.IsWaiting)
            {
                waiting.Remove(drawing);
                continue;
            }
            var remaining = drawing.Remaining > TimeSpan.Zero ? drawing.Remaining : TimeSpan.Zero;
            if (next is null || remaining < next)
                next = remaining;
        }
        return next;
    }

    private void Draw()
    {
        // First, so that a Value set by a handler the draw runs, such as a PictureBox's Paint, is owed and does not draw inside it.
        drawnAt = RDFormsControl.GetTimeProvider(window).GetTimestamp();
        if (owed)
        {
            owed = false;
            sent = ElementComposition.GetElementVisual(window.View)?.Compositor.RequestCommitAsync() ?? Task.CompletedTask;
        }
        // Avalonia draws after the input where no input was handled for a second, which would be never here. A layout is not put off.
        window.View.InvalidateArrange();
        Dispatcher.UIThread.RunJobs(DispatcherPriority.Render);
    }
}
