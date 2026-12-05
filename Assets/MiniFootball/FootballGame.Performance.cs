using System;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace MiniFootball
{
    public sealed partial class FootballGame
    {
        // Covers nine minutes at 60 FPS. Longer sessions retain the most recent intervals.
        readonly FrameHistory frameHistory = new FrameHistory(32768);
        ScreenPage reportReturn;
        double[] reportSamples;
        FrameHistory.Report report;
        int captureWidth, captureHeight, capturePreset, captureCap, captureResolution;
        string exportNotice;

        void CaptureFrame()
        {
            if (page != ScreenPage.Match || !Application.isFocused || (match.IsPractice && match.PracticeComplete))
            {
                frameHistory.Suspend();
                return;
            }
            if (Screen.width != captureWidth || Screen.height != captureHeight ||
                MatchPresentation.Preset != capturePreset || MatchPresentation.FrameRate != captureCap ||
                MatchPresentation.ResolutionIndex != captureResolution)
            {
                frameHistory.Reset();
                captureWidth = Screen.width;
                captureHeight = Screen.height;
                capturePreset = MatchPresentation.Preset;
                captureCap = MatchPresentation.FrameRate;
                captureResolution = MatchPresentation.ResolutionIndex;
            }
            frameHistory.Sample(Time.realtimeSinceStartupAsDouble);
        }

        void OnApplicationFocus(bool focused)
        {
            if (focused) return;
            ignoreFocusReturnInput = true;
            frameHistory.Suspend();
            match?.ClearInput();
        }

        void OpenFrameReport()
        {
            reportReturn = page;
            reportSamples = frameHistory.Snapshot();
            report = new FrameHistory.Report(reportSamples);
            exportNotice = "";
            page = ScreenPage.FrameReport;
        }

        void FrameReportPanel()
        {
            Label(R(115, 42, 1040, 70), "Frame timing", title);
            Fill(R(115, 135, 1050, 408), PanelColor);
            Label(R(145, 152, 990, 42), SystemInfo.graphicsDeviceName, heading);
            if (reportSamples.Length == 0)
            {
                Label(R(145, 226, 985, 60), "Play for a few seconds to capture frame timings.", normal, Muted);
            }
            else
            {
                Label(R(145, 208, 990, 38),
                    $"{captureWidth} × {captureHeight}    /    {GraphicsPresets[capturePreset]}    /    {captureCap} FPS cap");
                Label(R(145, 258, 990, 38),
                    $"{reportSamples.Length:N0} frames    /    {report.Seconds:F1} seconds    /    {report.MeanFps:F1} FPS average");
                Label(R(145, 324, 990, 42), $"Median   {report.MedianMs:F2} ms", heading, Accent);
                Label(R(145, 380, 990, 42), $"95th percentile   {report.P95Ms:F2} ms", heading);
                Label(R(145, 438, 990, 42), $"Slowest frame   {report.WorstMs:F2} ms", heading);
            }
            Label(R(115, 548, 1050, 58), exportNotice.Length == 0 ?
                "Measures time between active game frames, including intros and replays. Pauses and lost focus are excluded." : exportNotice, small, Muted);
            if (Button(R(115, 625, 414, 49), "Export frame times as CSV", false, reportSamples.Length > 0))
                ExportFrameReport();
            if (Button(R(903, 625, 262, 49), "Back", true)) page = reportReturn;
        }

        void ExportFrameReport()
        {
            try
            {
                string folder = Path.Combine(Application.persistentDataPath, "Performance");
                Directory.CreateDirectory(folder);
                string file = "match-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fffffff", CultureInfo.InvariantCulture) + ".csv";
                using (var writer = new StreamWriter(Path.Combine(folder, file)))
                {
                    writer.WriteLine("frame,frame_ms,width,height,preset,fps_cap");
                    for (int i = 0; i < reportSamples.Length; i++)
                        writer.WriteLine(FormattableString.Invariant(
                            $"{i + 1},{reportSamples[i]:F5},{captureWidth},{captureHeight},{GraphicsPresets[capturePreset]},{captureCap}"));
                }
                exportNotice = "Saved beside your season in Performance/" + file;
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
            {
                exportNotice = "Could not write the CSV. Check storage permissions and free space.";
                Debug.LogWarning(error.Message);
            }
        }
    }
}
