using MiniFootball;

static class FrameChecks
{
    public static void Run()
    {
        var history = new FrameHistory(4);
        history.Sample(0);
        history.Sample(.01);
        history.Sample(.03);
        history.Suspend();
        history.Sample(100);
        history.Sample(100.03);
        history.Sample(100.07);
        history.Sample(100.12);
        var samples = history.Snapshot();
        var report = new FrameHistory.Report(samples);
        static bool Near(double a, double b) => Math.Abs(a - b) < .00001;
        if (samples.Length != 4 || !Near(samples[0], 20) || !Near(samples[3], 50) ||
            !Near(report.P95Ms, 50) || !Near(report.WorstMs, 50) || !Near(report.MedianMs, 35) ||
            !Near(report.Seconds, .14) || !Near(report.MeanFps, 4 / .14))
            throw new InvalidOperationException("Frame history lost chronological order or counted the suspended interval.");
        history.Reset();
        history.Sample(150);
        if (history.Count != 0 || new FrameHistory.Report(history.Snapshot()).MeanFps != 0)
            throw new InvalidOperationException("New session counted frames from the previous capture.");
        Console.WriteLine("Frame timing checks passed for pause, wraparound, statistics and reset.");
    }
}
