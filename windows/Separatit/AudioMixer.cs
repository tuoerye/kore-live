using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO;
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;
using NAudio.CoreAudioApi;

using NAudio.Midi;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace Separatit;

internal record Route(uint Process, string? IsolationEndpoint, string? Output, bool Separate,
    bool Jam, string? Input, int InputChannel, int MidiDevice, bool ComputerKeys, VstInstrument? Instrument, bool SendToCable,
    bool SynthDrums = false, EngineMode Engine = EngineMode.Automatic, bool RedirectPlayer = false,
    SeparationTier Tier = SeparationTier.Automatic, bool RecordInputOnly = false, bool ExclusiveAudio = false)
{
    internal bool HardwareMonitoredInput => RecordInputOnly && Jam && Input is not null && !SendToCable;
    internal bool PlaysInstrument => Jam && (ComputerKeys || MidiDevice >= 0);
    internal bool ExclusiveInput => ExclusiveAudio && Jam && Input is not null && !SendToCable;
    // No other app can play on a device that is open in exclusive mode. Take the output
    // only while their sound already reaches it through this mixer.
    internal bool ExclusiveOutput => ExclusiveAudio && IsolationEndpoint is not null && !SendToCable &&
        (PlaysInstrument || (Jam && Input is not null && !RecordInputOnly));
    internal bool HasMonitor => IsolationEndpoint is not null || SendToCable;
    internal bool RendersAudio => Separate || HasMonitor ||
        (Jam && (Input is not null || ComputerKeys || MidiDevice >= 0));
    internal bool CaptureEndpoint(bool processLoopback) =>
        IsolationEndpoint is not null && (Process == 0 || !processLoopback);
}

internal sealed class SeparationOverload(string device, double missingMs, double p95, double budget) : IOException
{
    internal double BudgetMs { get; } = budget;
    internal string Describe(Labels labels) => labels.Get("separationOverload", device, missingMs, p95, BudgetMs);
}

internal sealed class SeparationHealth
{
    internal long NextCheck { get; private set; } = AudioMixer.Rate * 3;
    internal long MissingFrames { get; private set; }
    private long? previousTotal;
    private long previousGap;

    // Establish a baseline after startup. A single stall gets a full interval to recover.
    internal bool Overloaded(long total)
    {
        long gap = previousTotal.HasValue ? total - previousTotal.Value : 0;
        bool sustained = gap > AudioMixer.Rate / 2 && previousGap > AudioMixer.Rate / 2;
        MissingFrames = previousGap + gap;
        previousGap = gap;
        previousTotal = total;
        NextCheck += AudioMixer.Rate;
        return sustained;
    }
}

internal sealed class AudioMixer(PlayerRouting playerRouting) : IDisposable
{
    internal const int Rate = 48000;
    internal static readonly WaveFormat MixFormat = WaveFormat.CreateIeeeFloatWaveFormat(Rate, 2);
    internal const int FramesPerBlock = 256;
    internal const int StemSlots = 8;        // finest model: up to 8 stems; the engine writes 16 planes
    internal const int TrackSlots = StemSlots + 1;   // stems plus the Sing/Jam row
    internal const int PracticeIndex = StemSlots;
    private const int OutputChannels = StemSlots * 2;
    private const int Block = FramesPerBlock;
    private readonly int[] volumes = Enumerable.Repeat(100, TrackSlots).ToArray();
    private readonly int[] muted = new int[TrackSlots];
    private readonly int[] soloed = new int[TrackSlots];
    private int masterVolume = 100;
    private readonly float[] peaks = new float[TrackSlots];
    private float inputPeak;
    private long missedFrames;
    private double stepP95, stepBudget;
    internal DiagnosticLog Diagnostics { get; } = new();
    internal string DiagnosticPlayback => !SeparationRunning ? "Separation: off" :
        FormattableString.Invariant($"Playback: separating, missed_frames={Volatile.Read(ref missedFrames)}, p95_ms={Volatile.Read(ref stepP95):F1}, budget_ms={Volatile.Read(ref stepBudget):F1}");
    private int inputDelayFrames = -1;
    internal int InputDelayFrames => Volatile.Read(ref inputDelayFrames);
    private readonly ConcurrentQueue<uint> midi = new();
    private readonly SemaphoreSlim changes = new(1);
    private CancellationTokenSource? cancellation;
    private Task? worker;
    private Route? applied;
    // 正在跑的路由用的是哪个模型文件；换模型必须重启路由，不能只换界面。
    private volatile string? appliedModel;
    private OutputRecording? recording;
    private TaskCompletionSource? monitorFadeOut;

    private readonly PreparedSeparator models = new();
    internal void InvalidateSeparator() => models.Invalidate();
    private SpatialSnapshot? spatial;
    internal volatile bool SeparationRunning;
    private long lastInputTick = long.MinValue;
    internal bool ReceivingSound => Volatile.Read(ref lastInputTick) >= Environment.TickCount64 - 1400;
    internal Task Preload(EngineMode mode, SeparationTier tier) => models.Preload(mode, tier);

    internal event Action<Route, Exception>? Failed;
    internal event Action<OutputRecording>? RecordingInterrupted;
    internal string? ActiveDevice { get; private set; }
    internal int LatencyMilliseconds { get; private set; }
    // Whether the running route got the exclusive streams it asked for.
    internal volatile bool ExclusiveUnavailable;

    internal void SetTrack(int index, int volume, bool mute, bool solo = false)
    {
        Volatile.Write(ref volumes[index], Math.Clamp(volume, 0, 150));
        Volatile.Write(ref muted[index], mute ? 1 : 0);
        Volatile.Write(ref soloed[index], solo ? 1 : 0);
    }

    internal void SetSpatial(SpatialSnapshot? snapshot) => Volatile.Write(ref spatial, snapshot);

    internal float Peak(int index) => Volatile.Read(ref peaks[index]);
    internal float TakeInputPeak() => Interlocked.Exchange(ref inputPeak, 0);
    internal void SetMaster(int volume, bool muted) => Volatile.Write(ref masterVolume, muted ? 0 : Math.Clamp(volume, 0, 100));
    internal void Note(int note, int velocity) =>
        midi.Enqueue(((uint)(velocity == 0 ? 0x80 : 0x90) << 16) | ((uint)note << 8) | (uint)velocity);
    internal void Midi(uint message) => midi.Enqueue(message);

    // Keep the highest block peak until the light samples it, including short transients between UI ticks.
    private void RecordInputPeak(float peak)
    {
        if (!float.IsFinite(peak)) return;
        float previous = Volatile.Read(ref inputPeak);
        while (peak > previous)
        {
            float observed = Interlocked.CompareExchange(ref inputPeak, peak, previous);
            if (observed == previous) return;
            previous = observed;
        }
    }

    internal async Task<OutputRecording> StartRecording(Route route)
    {
        if (Volatile.Read(ref recording) is not null)
            throw new InvalidOperationException("A practice recording is already active.");
        var take = new OutputRecording();
        Volatile.Write(ref recording, take);
        try
        {
            await Configure(route);
            return take;
        }
        catch
        {
            try
            {
                if (await FinishRecording(take) is { } failed) RecordingTake.TryDelete(failed.Path);
            }
            catch (Exception error) { Debug.WriteLine(error); }
            throw;
        }
    }

    internal Task<RecordingTake?> FinishRecording(OutputRecording take)
    {
        Interlocked.CompareExchange(ref recording, null, take);
        return take.Finish();
    }

    private void InterruptRecording(OutputRecording? take)
    {
        if (take?.Stop() == true) RecordingInterrupted?.Invoke(take);
    }

    private void RecordSamples(ReadOnlySpan<float> samples, bool splitVirtualTracks)
    {
        if (Volatile.Read(ref recording) is { } take && !take.Append(samples, splitVirtualTracks))
            InterruptRecording(take);
    }

    internal async Task Configure(Route route)
    {
        await changes.WaitAsync();
        try
        {
            bool modelChanged = route.Separate && ModelCatalog.Current.File != appliedModel;
            if (route.RendersAudio && worker is { IsCompleted: false } && SeparationRunning && applied is not null && !modelChanged &&
                route == (applied with { Engine = route.Engine, Tier = route.Tier }) &&
                (!route.Separate ||
                 await Task.Run(() => SameSeparator(route, applied))))
            {
                applied = route;
                return;
            }
            bool reconnecting = route.Separate && SeparationRunning;
            bool changingModel = reconnecting && (route.Engine != applied?.Engine || route.Tier != applied?.Tier || modelChanged);
            if (changingModel && applied?.SendToCable == false)
            {
                var fade = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                Volatile.Write(ref monitorFadeOut, fade);
                await Task.WhenAny(fade.Task, Task.Delay(65));
            }
            await StopRoute();
            Volatile.Write(ref monitorFadeOut, null);
            applied = route;
            var idleTake = route.RendersAudio ? null : Volatile.Read(ref recording);
            if (!route.RendersAudio && idleTake is null) return;
            cancellation = new CancellationTokenSource();
            var ready = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var token = cancellation.Token;
            worker = Task.Factory.StartNew(() =>
            {
                if (idleTake is null) Run(route, !reconnecting || changingModel, token, ready);
                else RunSilentRecording(idleTake, token, ready);
            }, token, TaskCreationOptions.LongRunning, TaskScheduler.Default);
            await ready.Task;
        }
        finally { changes.Release(); }
    }

    private static bool SameSeparator(Route next, Route current)
    {
        if (next.Engine == current.Engine && next.Tier == current.Tier) return true;
        var mode = NativeAudio.RoutingMode(next.Engine);
        return mode == NativeAudio.RoutingMode(current.Engine) &&
            (mode == EngineMode.Cpu || next.Tier == current.Tier);
    }

    private void RunSilentRecording(OutputRecording take, CancellationToken token, TaskCompletionSource ready)
    {
        var silence = new float[Block * 2];
        var clock = Stopwatch.StartNew();
        long elapsedFrames = 0;
        while (!token.IsCancellationRequested && ReferenceEquals(Volatile.Read(ref recording), take))
        {
            if (elapsedFrames > clock.Elapsed.TotalSeconds * Rate)
            {
                token.WaitHandle.WaitOne(3);
                continue;
            }
            if (!take.Append(silence, splitVirtualTracks: false)) { InterruptRecording(take); break; }
            elapsedFrames += Block;
            ready.TrySetResult();
        }
        ready.TrySetResult();
    }

    private async Task StopRoute()
    {
        cancellation?.Cancel();
        if (worker is not null)
        {
            try { await worker; } catch (OperationCanceledException) { }
        }
        cancellation?.Dispose();
        cancellation = null;
        worker = null;
        appliedModel = null;
        midi.Clear();
        Volatile.Write(ref lastInputTick, long.MinValue);
        Volatile.Write(ref inputDelayFrames, -1);
        Array.Clear(peaks);
    }

    private void Run(Route route, bool playConnectionCue, CancellationToken cancellationToken, TaskCompletionSource ready)
    {
        IntPtr split = IntPtr.Zero;
        IntPtr cue = IntPtr.Zero;
        IntPtr drums = IntPtr.Zero;
        var initialized = CoInitializeEx(IntPtr.Zero, 0) >= 0;
        try
        {
            using var devices = new MMDeviceEnumerator();
            if (route.SendToCable && route.Output is { } cable && VBCable.SendConflicts(devices, cable, route.IsolationEndpoint))
                throw new InvalidOperationException("Use speakers as the Windows default and free VB-CABLE from Audio routing before sending the mix to it.");
            bool processLoopback = ProcessAudio.IsSupported;
            if (route.Separate)
            {
                string capture = route.CaptureEndpoint(processLoopback) ? "virtual_audio" : "process_loopback";
                string destination = route.SendToCable ? "virtual_audio" : route.Output is null ? "default" : "selected";
                Diagnostics.Record($"route requested, engine={route.Engine}, tier={route.Tier}, capture={capture}, output={destination}");
                Volatile.Write(ref missedFrames, 0);
                Volatile.Write(ref stepP95, 0);
                Volatile.Write(ref stepBudget, 0);
            }
            if (!processLoopback && route.Separate && route.IsolationEndpoint is null)
                throw new PlayerRoutingException("olderWindowsCapture");
            using var virtualSource = route.CaptureEndpoint(processLoopback)
                ? new CaptureStream(devices.GetDevice(route.IsolationEndpoint!), true, -1) : null;
            using var input = route.Jam && route.Input is not null
                ? new CaptureStream(devices.GetDevice(route.Input), false, route.InputChannel, route.ExclusiveInput) : null;
            using var keyboard = route.Jam && route.MidiDevice >= 0 ? new MidiIn(route.MidiDevice) : null;
            if (route.Jam && (route.ComputerKeys || keyboard is not null) && route.SynthDrums)
            {
                drums = NativeAudio.sep_drums_open(Rate);
                if (drums == IntPtr.Zero) throw new InvalidOperationException("Could not open the synth drum kit.");
            }
            if (keyboard is not null)
            {
                keyboard.MessageReceived += (_, e) =>
                {
                    uint message = (uint)e.RawMessage;
                    uint status = message & 0xFF;
                    if (status >= 0x80 && status < 0xF0)
                        midi.Enqueue(status << 16 | (message & 0xFF00) | ((message >> 16) & 0xFF));
                };
                keyboard.Start();
            }
            if (route.Separate)
            {
                split = models.Acquire(route.Engine, route.Tier);
                appliedModel = ModelCatalog.Current.File;
                bool cpuRoute = NativeAudio.RoutingMode(route.Engine) == EngineMode.Cpu;
                ActiveDevice = NativeAudio.DeviceLabel(split, cpuRoute);
                LatencyMilliseconds = (int)Math.Round(NativeAudio.sep_split_delay(split) * 1000d / Rate);
            }
            if (cancellationToken.IsCancellationRequested) { ready.TrySetCanceled(cancellationToken); return; }
            using var device = route.Jam || route.HasMonitor
                ? route.Output is null ? devices.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia) : devices.GetDevice(route.Output)
                : null;
            if (device is not null && (device.ID == route.IsolationEndpoint || VBCable.IsSameCable(devices, device, route.IsolationEndpoint)))
                throw new InvalidOperationException("Choose a different monitor output to prevent an audio loop.");
            using var output = device is null ? null : new RenderStream(device,
                preferLowLatency: (input is not null || route.PlaysInstrument) && !route.SendToCable, exclusive: route.ExclusiveOutput);
            ExclusiveUnavailable = (route.ExclusiveInput && input is { Exclusive: false }) ||
                (route.ExclusiveOutput && output is { Exclusive: false });
            if (output is not null && (input is not null || route.PlaysInstrument))
            {
                var capture = input is null ? "none" : input.Exclusive ? "exclusive" : "shared";
                Diagnostics.Record($"monitor, output={(output.Exclusive ? "exclusive" : "shared")}, period_frames={output.PeriodFrames}, input={capture}");
            }
            if (playConnectionCue && split != IntPtr.Zero && device is not null && !route.SendToCable && !VBCable.IsBasicAdapter(device))
                cue = NativeAudio.sep_connection_cue_open(NativeAudio.sep_split_delay(split));
            bool twoTrack = route.SendToCable && output is { Channels: 2 };
            using var player = route.Process != 0 && route.IsolationEndpoint is { } isolated && !route.SendToCable
                ? new PlayerRouting.MonitorRoute(playerRouting, route.Process, isolated, route.RedirectPlayer) : null;
            player?.WaitUntilReady(cancellationToken);
            using var process = processLoopback && route.HasMonitor && virtualSource is null
                ? new ProcessAudio(route.Process) : null;
            ISampleProvider? backing = process is null ? virtualSource?.Source : AtMixRate(process);
            if (split != IntPtr.Zero)
            {
                Diagnostics.Record($"route started, model={ModelCatalog.Current.File}, device={ActiveDevice}, latency_ms={LatencyMilliseconds}");
            }
            SeparationRunning = split != IntPtr.Zero;
            Mix(route, split, cue, drums, backing, virtualSource, input, output, twoTrack, player, ready, cancellationToken);
        }
        catch (Exception error)
        {
            SeparationRunning = false;
            if (!cancellationToken.IsCancellationRequested)
                Diagnostics.Record($"route failed, reason={error.GetType().Name}, code=0x{error.HResult:X8}");
            if (!ready.TrySetException(error) && !cancellationToken.IsCancellationRequested)
                Failed?.Invoke(route, error);
        }
        finally
        {
            Volatile.Write(ref inputPeak, 0);
            Volatile.Write(ref inputDelayFrames, -1);
            SeparationRunning = false;
            ExclusiveUnavailable = false;
            if (!cancellationToken.IsCancellationRequested) InterruptRecording(Volatile.Read(ref recording));
            ActiveDevice = null;
            if (cue != IntPtr.Zero) NativeAudio.sep_connection_cue_close(cue);
            if (drums != IntPtr.Zero) NativeAudio.sep_drums_close(drums);
            if (split != IntPtr.Zero)
            {
                Diagnostics.Record(FormattableString.Invariant(
                    $"route stopped, missed_frames={Volatile.Read(ref missedFrames)}, p95_ms={Volatile.Read(ref stepP95):F1}, budget_ms={Volatile.Read(ref stepBudget):F1}"));
                models.Release();
            }
            if (initialized) CoUninitialize();
        }
    }

    private void Mix(Route route, IntPtr split, IntPtr cue, IntPtr drums, ISampleProvider? backing,
        CaptureStream? loopback, CaptureStream? input, RenderStream? output, bool twoTrack, PlayerRouting.MonitorRoute? player,
        TaskCompletionSource ready, CancellationToken token)
    {
        // An exclusive device takes one whole buffer each period, so the mixer renders exactly that.
        int blockFrames = output is { Exclusive: true } ? output.PeriodFrames
            : input is not null ? MonitoringBuffer.MixerFrames
            : route.PlaysInstrument && !route.SendToCable ? MonitoringBuffer.InstrumentFrames : Block;
        float meterDecay = MathF.Pow(.90f, blockFrames / (float)Block);
        var dry = new float[blockFrames * 2];
        var left = new float[blockFrames];
        var right = new float[blockFrames];
        var stems = new float[blockFrames * OutputChannels];
        // The running route keeps the model it opened: switching models restarts the route, so a
        // snapshot here stays true for the whole mixer thread.
        var model = ModelCatalog.Current;
        // A single-instrument model leaves stems 1-3 empty, so the backing is the residual: dry minus
        // stem 0. The engine delays the whole stream by sep_split_delay samples, so the dry signal has
        // to be delayed by exactly that much before the subtraction; otherwise the two land at
        // different instants and the residual turns into a comb-filtered echo.
        bool residualBacking = split != IntPtr.Zero && model.Residual;
        // Non-residual models get a loudness matcher instead of a fixed trim: the sum of the
        // separated stems is compared with the (delay-aligned) untouched input and lifted or
        // eased so separation does not change how loud the song plays.
        bool levelMatch = split != IntPtr.Zero && !model.Residual;
        var dryDelay = split != IntPtr.Zero ? new DelayRing(NativeAudio.sep_split_delay(split), blockFrames) : null;
        var delayedDry = split != IntPtr.Zero ? new float[blockFrames * 2] : null;
        var cueOutput = cue == IntPtr.Zero ? [] : new float[blockFrames * 2];
        bool cueRunning = cue != IntPtr.Zero;
        const int fadeLength = Rate * 12 / 1000;
        int fadeRemaining = fadeLength;
        var jam = new float[blockFrames * 2];
        var gain = new float[TrackSlots];
        float master = Volatile.Read(ref masterVolume) / 100f;
        var target = new float[TrackSlots];
        var peak = new float[TrackSlots];
        var voice = new Piano();
        var messages = new uint[256];
        var instrumentLeft = new float[blockFrames];
        var instrumentRight = new float[blockFrames];
        var instrument = route.Jam && (route.ComputerKeys || route.MidiDevice >= 0) ? route.Instrument : null;
        bool bufferedInstrument = instrument is not null || drums != IntPtr.Zero;
        long elapsedFrames = 0;
        var health = new SeparationHealth();
        // An audio input reaches the mixer a round trip after the backing it was played
        // against. The take pairs it with that backing; the monitor keeps the live mix.
        var aligner = input is not null && output is not null && !twoTrack ? new RecordAligner() : null;
        var bed = aligner is null ? null : new float[blockFrames * 2];
        var live = aligner is null ? null : new float[blockFrames * 2];
        const float spatialSwitchFade = 0.14f;
        var spatialSwitchFrames = Rate * spatialSwitchFade;
        SpatialRenderer? spatialRenderer = null;
        SpatialSnapshot? spatialApplied = null;
        SpatialRenderer? spatialRetiring = null;
        SpatialSnapshot? spatialRetiringSnap = null;
        float[]? spatialRetiringOutput = null, spatialRetiringBlend = null;
        float spatialFadeRemaining = 0f;
        float[]? spatialInput = null, spatialOutput = null, spatialBlend = null;
        float matchGain = 1f, matchDryPower = 0f, matchSumPower = 0f;
        bool matchPrimed = false;
        // The engine needs its own delay line plus a short half second after a cold start
        // before its stems carry the full input level; never measure before that.
        long matchWarm = split != IntPtr.Zero ? NativeAudio.sep_split_delay(split) + Rate / 2 : 0;
        long matchSamples = 0;

        void Render(float[] mix, float[] take, long streamFrame)
        {
            player?.Check();
            if ((loopback?.Error ?? input?.Error) is { } captureError) ExceptionDispatchInfo.Throw(captureError);
            elapsedFrames += blockFrames;
            Array.Clear(mix);
            Array.Clear(jam);
            bool anySolo = false;
            for (var i = 0; i < Math.Min(StemSlots, model.Tracks.Length); i++)
                if (Volatile.Read(ref soloed[i]) == 1) { anySolo = true; break; }
            for (var i = 0; i < target.Length; i++)
                target[i] = Volatile.Read(ref muted[i]) == 1 ||
                    (anySolo && i < StemSlots && Volatile.Read(ref soloed[i]) == 0)
                    ? 0 : Volatile.Read(ref volumes[i]) / 100f;
            if (backing is not null) backing.Read(dry, 0, dry.Length);
            if (player is { CanPlay: false }) Array.Clear(dry);
            dryDelay?.Read(delayedDry!, dry);
            float masterTarget = Volatile.Read(ref masterVolume) / 100f;
            bool useCue = false;
            if (split != IntPtr.Zero)
            {
                float signal = 0;
                for (var frame = 0; frame < blockFrames; frame++)
                {
                    left[frame] = dry[frame * 2];
                    right[frame] = dry[frame * 2 + 1];
                    signal = Math.Max(signal, Math.Max(Math.Abs(left[frame]), Math.Abs(right[frame])));
                }
                if (signal > .0001f) Volatile.Write(ref lastInputTick, Environment.TickCount64);
                RecordInputPeak(signal);
                if (NativeAudio.sep_split_process(split, left, right, blockFrames, stems) < 0)
                    throw new IOException($"{ActiveDevice} — {NativeAudio.StreamError(split)}");
                if (cueRunning)
                {
                    int result = NativeAudio.sep_connection_cue_render(cue, blockFrames, 1, cueOutput);
                    useCue = result > 0;
                    cueRunning = result >= 0;
                }
                if (elapsedFrames >= health.NextCheck)
                {
                    long missed = NativeAudio.sep_split_starved(split);
                    double p95 = NativeAudio.sep_split_p95_ms(split);
                    double budget = NativeAudio.sep_split_step_audio_ms(split);
                    Volatile.Write(ref missedFrames, missed);
                    Volatile.Write(ref stepP95, p95);
                    Volatile.Write(ref stepBudget, budget);
                    if (health.Overloaded(missed))
                        throw new SeparationOverload(ActiveDevice!, health.MissingFrames * 1000d / Rate, p95, budget);
                }
            }
            if (split == IntPtr.Zero && route.HasMonitor) Array.Copy(dry, mix, dry.Length);
            float matchFrom = matchGain;
            if (levelMatch && delayedDry is not null && elapsedFrames > matchWarm)
            {
                int matched = Math.Min(StemSlots, model.Tracks.Length);
                double dryEnergy = 0, sumEnergy = 0;
                for (int frame = 0; frame < blockFrames; frame++)
                {
                    int index = frame * 2;
                    float dl = delayedDry[index], dr = delayedDry[index + 1];
                    dryEnergy += dl * dl + dr * dr;
                    float sl = 0f, sr = 0f;
                    for (int track = 0; track < matched; track++)
                    {
                        int channel = track * 2 * blockFrames;
                        sl += stems[channel + frame];
                        sr += stems[channel + blockFrames + frame];
                    }
                    sumEnergy += sl * sl + sr * sr;
                }
                float dryMean = (float)(dryEnergy / (2.0 * blockFrames));
                float sumMean = (float)(sumEnergy / (2.0 * blockFrames));
                // Silence is skipped so the gain is held rather than pumped up between tracks.
                if (dryMean > 1e-5f && sumMean > 1e-9f)
                {
                    float seconds = blockFrames / (float)Rate;
                    matchSamples += blockFrames;
                    matchDryPower += (dryMean - matchDryPower) * (1f - MathF.Exp(-seconds / 0.45f));
                    matchSumPower += (sumMean - matchSumPower) * (1f - MathF.Exp(-seconds / 0.45f));
                    // Wait a quarter second of real signal before the first reading is trusted.
                    if (matchSumPower > 1e-9f && matchSamples >= Rate / 4)
                    {
                        // RMS of the sum of all stems against the untouched input. Peaks above
                        // the ceiling are rounded by SoftLimit at the output, not capped here,
                        // so a loud mastered song still gets its full loudness back.
                        float want = MathF.Sqrt(matchDryPower / matchSumPower);
                        want = Math.Clamp(want, 0.40f, 2.5f);
                        if (!matchPrimed) { matchGain = want; matchPrimed = true; }
                        else
                        {
                            float tau = want > matchGain ? 0.20f : 0.45f;
                            matchGain += (want - matchGain) * (1f - MathF.Exp(-seconds / tau));
                        }
                    }
                }
            }
            Array.Clear(peak);
            var spatialSnap = Volatile.Read(ref spatial);
            bool spatialBlock = false;
            if (split != IntPtr.Zero && spatialSnap is not null && (spatialSnap.On || (spatialRenderer?.Active ?? false)))
            {
                spatialRenderer ??= new SpatialRenderer();
                spatialInput ??= new float[StemSlots * 2 * blockFrames];
                spatialOutput ??= new float[blockFrames * 2];
                spatialBlend ??= new float[blockFrames];
                if (residualBacking && delayedDry is not null)
                {
                    for (var track = 0; track < 2; track++)
                    {
                        var channel = track * 2 * blockFrames;
                        for (var frame = 0; frame < blockFrames; frame++)
                        {
                            var index = frame * 2;
                            var l = track == 0 ? stems[frame] : delayedDry[index] - stems[frame];
                            var r = track == 0 ? stems[frame + blockFrames] : delayedDry[index + 1] - stems[frame + blockFrames];
                            var trackLevel = Ramp(ref gain[track], target[track]);
                            spatialInput[channel + frame] = l * trackLevel;
                            spatialInput[channel + blockFrames + frame] = r * trackLevel;
                            peak[track] = Math.Max(peak[track], Math.Max(Math.Abs(l), Math.Abs(r)) * trackLevel);
                        }
                    }
                }
                else
                {
                    var count = Math.Min(StemSlots, model.Tracks.Length);
                    for (var track = 0; track < count; track++)
                    {
                        var channel = track * 2 * blockFrames;
                        for (var frame = 0; frame < blockFrames; frame++)
                        {
                            var l = stems[channel + frame];
                            var r = stems[channel + blockFrames + frame];
                            var match = matchFrom + (matchGain - matchFrom) * ((frame + 1f) / blockFrames);
                            var trackLevel = Ramp(ref gain[track], target[track]) * match;
                            spatialInput[channel + frame] = l * trackLevel;
                            spatialInput[channel + blockFrames + frame] = r * trackLevel;
                            peak[track] = Math.Max(peak[track], Math.Max(Math.Abs(l), Math.Abs(r)) * trackLevel);
                        }
                    }
                }
                if (spatialApplied is null) spatialApplied = spatialSnap;
                else if (spatialApplied.Revision != spatialSnap.Revision)
                {
                    // A new preset layout was drawn: do not sweep every delay tap across the
                    // jump (that chirps), render the old layout alongside the new one and
                    // crossfade their finished outputs instead.
                    if (spatialRenderer.Active && spatialRenderer is not null)
                    {
                        spatialRetiring = spatialRenderer;
                        spatialRetiringSnap = spatialApplied;
                        spatialRetiringOutput ??= new float[blockFrames * 2];
                        spatialRetiringBlend ??= new float[blockFrames];
                        spatialFadeRemaining = spatialSwitchFrames;
                        spatialRenderer = new SpatialRenderer();
                        spatialRenderer.StartActive();
                    }
                    else spatialRenderer = new SpatialRenderer();
                    spatialApplied = spatialSnap;
                }
                spatialRenderer.Render(spatialSnap, model.Tracks, spatialInput, blockFrames, spatialOutput, spatialBlend);
                if (spatialRetiring is not null && spatialRetiringSnap is not null)
                {
                    spatialRetiring.Render(spatialRetiringSnap, model.Tracks, spatialInput, blockFrames,
                        spatialRetiringOutput!, spatialRetiringBlend!);
                    float k0 = 1f - Math.Clamp(spatialFadeRemaining / spatialSwitchFrames, 0f, 1f);
                    spatialFadeRemaining -= blockFrames;
                    float k1 = 1f - Math.Clamp(spatialFadeRemaining / spatialSwitchFrames, 0f, 1f);
                    for (int frame = 0; frame < blockFrames; frame++)
                    {
                        float k = k0 + (k1 - k0) * ((frame + 1f) / blockFrames);
                        float o = 1f - k;
                        int at = frame * 2;
                        spatialOutput[at] = spatialRetiringOutput![at] * o + spatialOutput[at] * k;
                        spatialOutput[at + 1] = spatialRetiringOutput[at + 1] * o + spatialOutput[at + 1] * k;
                        spatialBlend[frame] = spatialRetiringBlend![frame] * o + spatialBlend[frame] * k;
                    }
                    if (spatialFadeRemaining <= 0f)
                    {
                        spatialRetiring = null;
                        spatialRetiringSnap = null;
                    }
                }
                spatialBlock = true;
            }
            input?.Source.Read(jam, 0, jam.Length);
            if (aligner is not null)
            {
                int delay = aligner.MeasureDelay(input!.Queue.LastFrameTime, output!.HearTime(streamFrame), blockFrames);
                if (delay >= 0) Volatile.Write(ref inputDelayFrames, delay);
            }
            int eventCount = 0;
            while (eventCount < messages.Length && midi.TryDequeue(out var message)) messages[eventCount++] = message;
            if (instrument is not null) instrument.Process(messages, eventCount, instrumentLeft, instrumentRight, blockFrames);
            else if (drums != IntPtr.Zero) NativeAudio.sep_drums_render(drums, messages, eventCount, instrumentLeft, instrumentRight, blockFrames);
            else if (route.Jam && (route.ComputerKeys || route.MidiDevice >= 0))
                for (var i = 0; i < eventCount; i++)
                {
                    var command = (messages[i] >> 16) & 0xF0;
                    voice.Midi(command, (int)((messages[i] >> 8) & 127), (int)(messages[i] & 127));
                }
            for (var frame = 0; frame < blockFrames; frame++)
            {
                var index = frame * 2;
                float level = Ramp(ref master, masterTarget);
                if (split != IntPtr.Zero)
                {
                    if (spatialBlock)
                    {
                        float spatialDryL = 0, spatialDryR = 0;
                        var count = Math.Min(StemSlots, model.Tracks.Length);
                        for (var track = 0; track < count; track++)
                        {
                            var channel = track * 2 * blockFrames;
                            spatialDryL += spatialInput![channel + frame];
                            spatialDryR += spatialInput![channel + blockFrames + frame];
                        }
                        var blend = spatialBlend![frame];
                        mix[index] += spatialDryL * (1f - blend) + spatialOutput![index] * blend;
                        mix[index + 1] += spatialDryR * (1f - blend) + spatialOutput![index + 1] * blend;
                    }
                    else if (residualBacking && delayedDry is not null)
                    {
                        // Fader 1 is the instrument (stem 0), fader 2 the residual backing. Both run
                        // without any level matching, so at 100/100 the sum is the untouched dry signal.
                        for (var track = 0; track < 2; track++)
                        {
                            var l = track == 0 ? stems[frame] : delayedDry[index] - stems[frame];
                            var r = track == 0 ? stems[frame + blockFrames] : delayedDry[index + 1] - stems[frame + blockFrames];
                            var trackLevel = Ramp(ref gain[track], target[track]);
                            mix[index] += l * trackLevel;
                            mix[index + 1] += r * trackLevel;
                            peak[track] = Math.Max(peak[track], Math.Max(Math.Abs(l), Math.Abs(r)) * trackLevel);
                        }
                    }
                    else
                        for (var track = 0; track < Math.Min(StemSlots, model.Tracks.Length); track++)
                        {
                            var channel = track * 2 * blockFrames + frame;
                            var l = stems[channel];
                            var r = stems[channel + blockFrames];
                            var match = matchFrom + (matchGain - matchFrom) * ((frame + 1f) / blockFrames);
                            var trackLevel = Ramp(ref gain[track], target[track]) * match;
                            mix[index] += l * trackLevel;
                            mix[index + 1] += r * trackLevel;
                            peak[track] = Math.Max(peak[track], Math.Max(Math.Abs(l), Math.Abs(r)) * trackLevel);
                        }
                }
                if (useCue)
                {
                    // The cue still provides its 12 ms fade-in, but plays no tone: starting
                    // separation should be silent.
                    mix[index] *= cueOutput[frame];
                    mix[index + 1] *= cueOutput[frame];
                }

                float synthLeft = 0, synthRight = 0, liveLeft = 0, liveRight = 0;
                if (route.Jam)
                {
                    var note = bufferedInstrument ? 0 : voice.Sample();
                    var jamLevel = Ramp(ref gain[PracticeIndex], target[PracticeIndex]);
                    synthLeft = (bufferedInstrument ? instrumentLeft[frame] : note) * jamLevel;
                    synthRight = (bufferedInstrument ? instrumentRight[frame] : note) * jamLevel;
                    liveLeft = jam[index] * jamLevel;
                    liveRight = jam[index + 1] * jamLevel;
                    peak[PracticeIndex] = Math.Max(peak[PracticeIndex], Math.Max(Math.Abs(synthLeft + liveLeft), Math.Abs(synthRight + liveRight)));
                }
                if (bed is not null)
                {
                    bed[index] = (mix[index] + synthLeft) * level;
                    bed[index + 1] = (mix[index + 1] + synthRight) * level;
                    live![index] = liveLeft * level;
                    live[index + 1] = liveRight * level;
                    // With direct monitoring the interface plays the input; only the take needs it.
                    if (route.HardwareMonitoredInput) liveLeft = liveRight = 0;
                }
                MixOutputFrame(ref mix[index], ref mix[index + 1], synthLeft + liveLeft, synthRight + liveRight,
                    twoTrack, input is not null, level, levelMatch);
            }
            for (var i = 0; i < peak.Length; i++)
                Volatile.Write(ref peaks[i], Math.Max(peak[i], Volatile.Read(ref peaks[i]) * meterDecay));

            var fade = output is null ? null : Volatile.Read(ref monitorFadeOut);
            if (fade is not null)
            {
                for (int frame = 0; frame < blockFrames; frame++)
                {
                    fadeRemaining = Math.Max(0, fadeRemaining - 1);
                    float scale = (float)fadeRemaining / fadeLength;
                    for (int channel = frame * 2; channel < frame * 2 + 2; channel++)
                    {
                        mix[channel] *= scale;
                        if (bed is not null) { bed[channel] *= scale; live![channel] *= scale; }
                    }
                }
            }
            if (aligner is not null)
                aligner.Mix(bed, live, take);
            else Array.Copy(mix, take, mix.Length);
            if (fadeRemaining == 0) fade?.TrySetResult();
        }

        if (output is null)
        {
            // Without an output device, a clock paces the mix for meters and the take.
            ready.TrySetResult();
            var unheard = new float[blockFrames * 2];
            var take = new float[blockFrames * 2];
            var clock = Stopwatch.StartNew();
            while (!token.IsCancellationRequested)
            {
                if (elapsedFrames >= clock.Elapsed.TotalSeconds * Rate) { token.WaitHandle.WaitOne(2); continue; }
                Render(unheard, take, elapsedFrames);
                RecordSamples(take, twoTrack);
            }
            return;
        }
        output.Start(new BlockPump(output.Channels, Render, blockFrames),
            (samples, count) => RecordSamples(samples.AsSpan(0, count), twoTrack));
        ready.TrySetResult();
        while (!token.IsCancellationRequested)
        {
            if (output.Error is { } failure) ExceptionDispatchInfo.Throw(failure);
            output.FollowEndpointVolume();
            token.WaitHandle.WaitOne(20);
        }
    }

    internal static void MixOutputFrame(ref float left, ref float right, float jamLeft, float jamRight, bool twoTrack, bool microphone, float master = 1, bool softLimit = false)
    {
        if (twoTrack)
        {
            float backing = (left + right) * .5f;
            float live = (jamLeft + jamRight) * .5f;
            left = Math.Clamp((microphone ? backing : backing + live) * master, -1, 1);
            right = microphone ? Math.Clamp(live * master, -1, 1) : 0;
            return;
        }
        if (softLimit)
        {
            left = SoftLimit((left + jamLeft) * master);
            right = SoftLimit((right + jamRight) * master);
            return;
        }
        left = Math.Clamp((left + jamLeft) * master, -1, 1);
        right = Math.Clamp((right + jamRight) * master, -1, 1);
    }

    // Below the knee the signal is untouched; the last 1.1 dB before full scale rolls into a
    // smooth ceiling instead of a hard clip, so a level-matched separated mix never crackles
    // on peaks while its body keeps the full loudness.
    private const float SoftKnee = 0.88f;
    private const float SoftCeiling = 0.995f;

    internal static float SoftLimit(float sample)
    {
        float magnitude = MathF.Abs(sample);
        if (magnitude <= SoftKnee) return sample;
        float span = SoftCeiling - SoftKnee;
        float shaped = SoftKnee + span * MathF.Tanh((magnitude - SoftKnee) / span);
        return sample < 0f ? -shaped : shaped;
    }

    private static float Ramp(ref float current, float target) =>
        current += Math.Clamp(target - current, -1f / (Rate * .004f), 1f / (Rate * .004f));

    internal static ISampleProvider AtMixRate(ISampleProvider source) =>
        source.WaveFormat.SampleRate == Rate ? source : new WdlResamplingSampleProvider(source, Rate);

    public void Dispose()
    {
        var abandoned = Interlocked.Exchange(ref recording, null);
        cancellation?.Cancel();
        try { worker?.GetAwaiter().GetResult(); } catch (OperationCanceledException) { }
        cancellation?.Dispose();
        if (abandoned is not null)
        {
            try
            {
                if (abandoned.Finish().GetAwaiter().GetResult() is { } take) RecordingTake.TryDelete(take.Path);
            }
            catch (Exception error) { Debug.WriteLine(error); }
        }
        changes.Dispose();
        models.Dispose();
    }

    [DllImport("ole32.dll")] private static extern int CoInitializeEx(IntPtr reserved, int mode);
    [DllImport("ole32.dll")] private static extern void CoUninitialize();
}

// Matches the engine's own delay line: the samples read out of a block are the ones fed in
// `delay` frames earlier. Reading happens before storing, so a block shorter than the delay is safe.
internal sealed class DelayRing
{
    private readonly float[] buffer;
    private readonly int delaySamples;
    private readonly int length;
    private int write;

    internal DelayRing(int delayFrames, int blockFrames)
    {
        delaySamples = Math.Max(0, delayFrames) * 2;
        length = delaySamples + blockFrames * 2;
        buffer = new float[length];
    }

    internal void Read(float[] destination, float[] source)
    {
        int count = Math.Min(source.Length, length);
        int read = write - delaySamples;
        if (read < 0) read += length;
        int first = Math.Min(count, length - read);
        Array.Copy(buffer, read, destination, 0, first);
        if (first < count) Array.Copy(buffer, 0, destination, first, count - first);
        int stored = Math.Min(count, length - write);
        Array.Copy(source, 0, buffer, write, stored);
        if (stored < count) Array.Copy(source, stored, buffer, 0, count - stored);
        write += count;
        if (write >= length) write -= length;
    }
}

internal sealed class Piano
{    private readonly float[] amplitude = new float[128];
    private readonly float[] release = Enumerable.Repeat(1f, 128).ToArray();
    private readonly double[] phase = new double[128];
    private readonly double[] step = Enumerable.Range(0, 128)
        .Select(note => 2 * Math.PI * 440 * Math.Pow(2, (note - 69) / 12d) / AudioMixer.Rate).ToArray();
    private double bend = 1, modulationPhase;
    private int modulation;

    internal void Midi(uint command, int first, int second)
    {
        if (command is 0x80 or 0x90) Note(first, command == 0x90 ? second : 0);
        else if (command == 0xE0) bend = Math.Pow(2, ((second * 128 + first) / 8192d - 1) / 6);
        else if (command == 0xB0 && first == 1) modulation = second;
    }

    internal void Note(int note, int velocity)
    {
        if (note is < 0 or >= 128) return;
        if (velocity == 0) { release[note] = .9977f; return; }
        release[note] = .99995f;
        amplitude[note] = .14f * velocity / 127f;
        phase[note] = 0;
    }

    internal float Sample()
    {
        float sample = 0;
        var shift = bend;
        if (modulation > 0)
        {
            shift *= 1 + Math.Sin(modulationPhase) * (.025 * modulation / 127);
            modulationPhase = (modulationPhase + 2 * Math.PI * 5 / AudioMixer.Rate) % (2 * Math.PI);
        }
        for (int note = 0; note < amplitude.Length; note++)
        {
            if (amplitude[note] < .00015f) continue;
            var tone = phase[note];
            sample += amplitude[note] * (float)(Math.Sin(tone) + .22 * Math.Sin(tone * 2) + .09 * Math.Sin(tone * 3));
            phase[note] = (tone + step[note] * shift) % (2 * Math.PI);
            amplitude[note] *= release[note];
        }
        return sample;
    }
}
