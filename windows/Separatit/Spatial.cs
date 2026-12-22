namespace Separatit;

// One track's position in the sound field. All values are user-facing units:
// Az -90..90 degrees (negative left), Depth 0..100 (near..far), Height 0..100 (elevation),
// Width 0..200 percent of the source's stereo width, Space 0..100 (room and air amount).
internal sealed record SpatialTrack(float Az, float Depth, float Height, float Width, float Space);

// Immutable snapshot handed from the UI thread to the mixer thread. Tracks are in the canonical
// seven-stem order of SpatialPresets.Keys; a model with fewer stems looks up only its own keys.
internal sealed class SpatialSnapshot
{
    internal bool On { get; }
    internal Dictionary<string, SpatialTrack> Tracks { get; }
    internal float Room { get; }
    internal float Damp { get; }
    internal float WetCut { get; }
    // Bumped whenever a fresh layout is drawn (a preset click). The mixer crossfades between
    // renderers on a revision change instead of gliding every parameter across the jump.
    internal int Revision { get; }

    internal SpatialSnapshot(bool on, Dictionary<string, SpatialTrack> tracks, float room, float damp, float wetCut, int revision = 0)
    {
        On = on; Tracks = tracks; Room = room; Damp = damp; WetCut = wetCut; Revision = revision;
    }
}

internal sealed class SpatialPreset
{
    internal string Id { get; }
    internal string NameKey => "spatial.preset." + Id;
    internal string HintKey => "spatial.hint." + Id;
    // Reverb character shared by the preset's tracks.
    internal float Room { get; }
    internal float Damp { get; }
    internal float WetCut { get; }
    internal Dictionary<string, SpatialTrack> Tracks { get; }

    internal SpatialPreset(string id, float room, float damp, float wetCut, params (string Key, float Az, float Depth, float Height, float Width, float Space)[] tracks)
    {
        Id = id; Room = room; Damp = damp; WetCut = wetCut;
        Tracks = new Dictionary<string, SpatialTrack>();
        foreach (var t in tracks) Tracks[t.Key] = new SpatialTrack(t.Az, t.Depth, t.Height, t.Width, t.Space);
    }

    internal SpatialTrack Track(string key) => Tracks.TryGetValue(key, out var t) ? t : SpatialPresets.Fallback(key);
}

internal static class SpatialPresets
{
    internal static readonly string[] Keys =
        ["vocals", "bass", "drums", "other", "electric_guitar", "acoustic_guitar", "piano"];

    // Single-instrument models do not use the seven-stem seating plan: the instrument sits at
    // centre front and the backing spreads behind it.
    internal static readonly SpatialTrack Instrument = new(0, 5, 8, 105, 18);
    internal static readonly SpatialTrack Backing = new(0, 50, 30, 180, 52);

    // Natural Wide: gently opened stereo image, almost no colouring, for everyday listening.
    internal static readonly SpatialPreset Wide = new("wide", 0.45f, 0.50f, 210f,
        ("vocals", 0, 10, 10, 115, 22),
        ("bass", -26, 44, 0, 45, 4),
        ("drums", 28, 48, 10, 140, 26),
        ("other", 66, 80, 30, 170, 42),
        ("electric_guitar", -58, 34, 8, 125, 24),
        ("acoustic_guitar", 58, 34, 8, 125, 24),
        ("piano", -46, 78, 10, 130, 30));

    // Studio: close, dry and sharply placed.
    internal static readonly SpatialPreset Studio = new("studio", 0.18f, 0.62f, 260f,
        ("vocals", 0, 8, 0, 95, 4),
        ("bass", -26, 42, 0, 35, 0),
        ("drums", 26, 46, 4, 100, 6),
        ("other", 62, 78, 0, 75, 6),
        ("electric_guitar", -52, 32, 0, 80, 5),
        ("acoustic_guitar", 50, 32, 0, 80, 5),
        ("piano", -48, 76, 0, 90, 6));

    // Live Stage: vocals centred up front, guitars left and right, drums spread behind.
    internal static readonly SpatialPreset Stage = new("stage", 0.68f, 0.42f, 180f,
        ("vocals", 0, 10, 14, 100, 34),
        ("bass", -26, 44, 0, 55, 10),
        ("drums", 26, 50, 18, 150, 42),
        ("other", 68, 80, 32, 175, 52),
        ("electric_guitar", -60, 30, 16, 110, 30),
        ("acoustic_guitar", 58, 30, 16, 110, 30),
        ("piano", -46, 78, 22, 120, 36));

    // Concert Hall: the widest, deepest and tallest ambience.
    internal static readonly SpatialPreset Hall = new("hall", 0.88f, 0.28f, 140f,
        ("vocals", 0, 12, 40, 105, 60),
        ("bass", -26, 44, 0, 50, 14),
        ("drums", 26, 52, 38, 150, 62),
        ("other", 68, 82, 72, 190, 80),
        ("electric_guitar", -60, 32, 48, 145, 62),
        ("acoustic_guitar", 58, 32, 48, 145, 62),
        ("piano", -46, 78, 58, 155, 68));

    // Cabin: tuned for a car interior, moderate envelopment and a tight low end.
    internal static readonly SpatialPreset Cabin = new("cabin", 0.32f, 0.60f, 330f,
        ("vocals", 0, 10, 12, 85, 22),
        ("bass", -24, 42, 0, 35, 4),
        ("drums", 24, 46, 16, 110, 18),
        ("other", 62, 78, 22, 150, 32),
        ("electric_guitar", -54, 32, 12, 100, 18),
        ("acoustic_guitar", 52, 32, 12, 100, 18),
        ("piano", -46, 80, 16, 110, 22));

    internal static readonly SpatialPreset[] All = [Wide, Studio, Stage, Hall, Cabin];

    internal static SpatialPreset Find(string? id) =>
        All.FirstOrDefault(p => p.Id == id) ?? Wide;

    internal static SpatialTrack Fallback(string key)
    {
        if (key == "instrument") return Instrument;
        if (key == "backing") return Backing;
        return Wide.Track(key);
    }

    internal static Dictionary<string, SpatialTrack> Clone(SpatialPreset preset)
    {
        var copy = new Dictionary<string, SpatialTrack>();
        foreach (var key in Keys) copy[key] = preset.Track(key);
        return copy;
    }

    // Each click on a preset yields a fresh variation inside the same seating plan: the whole
    // stage may flip left to right, every track moves a little, and height / width / space
    // shift too. Layouts that would make the drawn labels collide are rejected.
    internal static Dictionary<string, SpatialTrack> Randomize(string? presetId,
        IReadOnlyList<(string Key, double NodeWidth)> visible, double fieldWidth, double fieldHeight, Random? rng = null)
    {
        rng ??= Random.Shared;
        var preset = Find(presetId);
        bool mirror = rng.NextSingle() < preset.Id switch { "studio" => 0.25f, "cabin" => 0.35f, _ => 0.5f };
        float scale = preset.Id switch { "studio" => 0.5f, "cabin" => 0.65f, "wide" => 0.85f, "hall" => 1.1f, _ => 1.0f };

        var keys = new List<string>(Keys);
        foreach (var (key, _) in visible)
            if (!keys.Contains(key)) keys.Add(key);

        // First try inside the preset's normal movement range; longer label languages (or an
        // unlucky draw) get progressively wider freedom inside the same seating roles.
        foreach (float phaseScale in new[] { scale, MathF.Max(scale * 1.7f, 1.15f), 1.9f, 2.6f })
        {
            for (int attempt = 0; attempt < 120; attempt++)
            {
                var layout = new Dictionary<string, SpatialTrack>();
                foreach (var key in keys)
                {
                    var baseTrack = preset.Tracks.TryGetValue(key, out var t) ? t : Fallback(key);
                    layout[key] = Jitter(key, baseTrack, phaseScale, mirror, rng);
                }
                if (NoOverlap(layout, visible, fieldWidth, fieldHeight)) return layout;
            }
        }
        // Fall back to the hand-checked factory plan (mirrored when asked) without jitter.
        var safe = Clone(preset);
        foreach (var key in keys)
            if (!safe.ContainsKey(key)) safe[key] = Fallback(key);
        if (mirror)
            foreach (var key in keys) safe[key] = safe[key] with { Az = -safe[key].Az };
        return safe;
    }

    private static SpatialTrack Jitter(string key, SpatialTrack b, float scale, bool mirror, Random rng)
    {
        float J(float span) => (rng.NextSingle() * 2f - 1f) * span * scale;
        float az = mirror ? -b.Az : b.Az;

        // Azimuth envelope keeps each stem in its seating role: centre, side or wide.
        float absLo = 0f, absHi = 8f, azSpan = 5f;
        switch (key)
        {
            case "bass": absLo = 14f; absHi = 42f; break;
            case "drums": absLo = 14f; absHi = 42f; break;
            case "other": absLo = 54f; absHi = 82f; break;
            case "electric_guitar": absLo = 42f; absHi = 74f; break;
            case "acoustic_guitar": absLo = 42f; absHi = 74f; break;
            case "piano": absLo = 34f; absHi = 62f; break;
            case "instrument": absHi = 6f; azSpan = 4f; break;
            case "backing": absHi = 12f; azSpan = 8f; break;
        }
        if (absLo == 0f)
        {
            az = Math.Clamp(az + J(azSpan), -absHi, absHi);
        }
        else
        {
            float sign = az < -0.01f ? -1f : az > 0.01f ? 1f : (rng.Next(2) == 0 ? -1f : 1f);
            az = sign * Math.Clamp(MathF.Abs(az) + J(13f), absLo, absHi);
        }

        float dLo = 4f, dHi = 20f, dSpan = 10f;
        switch (key)
        {
            case "bass": dLo = 30f; dHi = 58f; break;
            case "drums": dLo = 34f; dHi = 62f; break;
            case "other": dLo = 66f; dHi = 86f; break;
            case "electric_guitar": dLo = 20f; dHi = 44f; break;
            case "acoustic_guitar": dLo = 20f; dHi = 44f; break;
            case "piano": dLo = 66f; dHi = 86f; break;
            case "instrument": dLo = 2f; dHi = 12f; dSpan = 4f; break;
            case "backing": dLo = 40f; dHi = 58f; dSpan = 7f; break;
        }
        float depth = Math.Clamp(b.Depth + J(dSpan), dLo, dHi);
        float height = Math.Clamp(b.Height + J(9f), 0f, 90f);
        float width = Math.Clamp(b.Width + J(13f), 20f, 200f);
        float space = Math.Clamp(b.Space + J(8f), 0f, 96f);
        return new SpatialTrack(
            MathF.Round(az), MathF.Round(depth), MathF.Round(height), MathF.Round(width), MathF.Round(space));
    }

    private static bool NoOverlap(Dictionary<string, SpatialTrack> layout,
        IReadOnlyList<(string Key, double NodeWidth)> visible, double fieldWidth, double fieldHeight)
    {
        var items = new List<(double X, double Y, double NodeW)>();
        foreach (var (key, nodeWidth) in visible)
        {
            if (!layout.TryGetValue(key, out var p)) continue;
            var (x, y) = SpatialField.Point(p, fieldWidth, fieldHeight);
            double half = Math.Max(26, nodeWidth) / 2;
            // Labels sit under the discs: keep them off the field edges and away from the listener.
            if (x - half < 8 || x + half > fieldWidth - 8 || y + 27 > fieldHeight - 46 || y - 27 < 6) return false;
            items.Add((x, y, Math.Max(26, nodeWidth)));
        }
        for (int i = 0; i < items.Count; i++)
            for (int j = i + 1; j < items.Count; j++)
                if (NodesClash(items[i], items[j])) return false;
        return true;
    }

    private static bool NodesClash((double X, double Y, double NodeW) a, (double X, double Y, double NodeW) b)
    {
        const double gap = 3;
        // Disc-and-label bounding boxes.
        if (a.X + a.NodeW / 2 + gap > b.X - b.NodeW / 2 && b.X + b.NodeW / 2 + gap > a.X - a.NodeW / 2
            && a.Y + 26 + gap > b.Y - 12 && b.Y + 26 + gap > a.Y - 12) return true;
        // One disc against the other track's label text.
        double aLabelL = a.X - (a.NodeW - 8) / 2, aLabelR = a.X + (a.NodeW - 8) / 2;
        double bLabelL = b.X - (b.NodeW - 8) / 2, bLabelR = b.X + (b.NodeW - 8) / 2;
        if (a.X + 12 + gap > bLabelL && bLabelR + gap > a.X - 12 && a.Y + 12 + gap > b.Y + 11 && b.Y + 26 + gap > a.Y - 12) return true;
        if (b.X + 12 + gap > aLabelL && aLabelR + gap > b.X - 12 && b.Y + 12 + gap > a.Y + 11 && a.Y + 26 + gap > b.Y - 12) return true;
        return false;
    }
}

// Geometry shared by the generator and the sound-field view: the stage sits across the top,
// the listener at the bottom centre, and every track maps its azimuth to X and its depth to Y.
internal static class SpatialField
{
    internal const double Width = 488, Height = 238, FarY = 58, NearGap = 78, SidePad = 46, ListenerRise = 40;

    internal static (double X, double Y) Point(SpatialTrack p, double width, double height)
    {
        double innerW = Math.Max(1, width - 2 * SidePad);
        double x = width / 2 + Math.Clamp(p.Az, -90f, 90f) / 90.0 * (innerW / 2);
        double nearY = height - NearGap;
        double y = FarY + (1 - Math.Clamp(p.Depth, 0f, 100f) / 100.0) * Math.Max(1, nearY - FarY);
        return (x, y);
    }
}


// Runs on the mixer thread. When spatial audio is off and the 150 ms fade-out has finished the
// caller bypasses it completely, so the untouched dry mix stays sample-for-sample identical.
//
// The renderer works on the stereo stem bus with four audible cues:
//   azimuth  - equal-power panning, a head-shadow low-pass on the far ear and an inter-aural
//              delay of up to 0.62 ms, so a phone hears direction without relying on level alone;
//   depth    - air absorption (low-pass), distance loss and a growing wet share;
//   height   - a spectral lift on the direct sound plus an airy high-band ambience layer;
//   width    - mid/side scaling, and space - early reflections plus a room reverb.
internal sealed class SpatialRenderer
{
    private const int MaxTracks = 8;
    private const int ValuesPerTrack = 5; // Az, Depth, Height, Width, Space
    private const int ErSize = 4096;
    private const int ErMask = ErSize - 1;
    private const int ItdSize = 256;
    private const int ItdMask = ItdSize - 1;

    // Every derived coefficient is computed twice per block: once for the smoothed track state
    // at the start of the block and once for the state at its end. The render loop interpolates
    // between the two per sample. Without that ramp, a slider move shifts the delay taps, filter
    // coefficients and gains in whole-block steps, which is heard as crackle while dragging.
    private sealed class Derived
    {
        internal readonly float[] Width = new float[MaxTracks];
        internal readonly float[] PanL = new float[MaxTracks];
        internal readonly float[] PanR = new float[MaxTracks];
        internal readonly float[] Lp = new float[MaxTracks];
        internal readonly float[] Gain = new float[MaxTracks];
        internal readonly float[] TiltLo = new float[MaxTracks];
        internal readonly float[] TiltHi = new float[MaxTracks];
        internal readonly float[] ShadowAmtL = new float[MaxTracks];
        internal readonly float[] ShadowAmtR = new float[MaxTracks];
        internal readonly float[] ShadowCoef = new float[MaxTracks];
        internal readonly float[] ItdL = new float[MaxTracks];
        internal readonly float[] ItdR = new float[MaxTracks];
        internal readonly float[] ErL = new float[MaxTracks];
        internal readonly float[] ErR = new float[MaxTracks];
        internal readonly float[] ErGain = new float[MaxTracks];
        internal readonly float[] RevSend = new float[MaxTracks];
        internal readonly float[] HeightSend = new float[MaxTracks];
        internal float RoomFb, Damp1, Damp2, AirFb, CutCoef, AirCutCoef, MasterGain;
    }

    private readonly float[] current = new float[MaxTracks * ValuesPerTrack];
    private readonly float[] target = new float[MaxTracks * ValuesPerTrack];
    private readonly Derived from = new();
    private readonly Derived to = new();

    // Delay lines and filter state per track.
    private readonly float[][] itdL = new float[MaxTracks][];
    private readonly float[][] itdR = new float[MaxTracks][];
    private readonly int[] itdPos = new int[MaxTracks];
    private readonly float[][] erRing = new float[MaxTracks][];
    private readonly int[] erPos = new int[MaxTracks];
    private readonly float[] toneL = new float[MaxTracks];
    private readonly float[] toneR = new float[MaxTracks];
    private readonly float[] lowL = new float[MaxTracks];
    private readonly float[] lowR = new float[MaxTracks];
    private readonly float[] shadowL = new float[MaxTracks];
    private readonly float[] shadowR = new float[MaxTracks];

    private readonly FreeverbBank reverb = new(1.0f);
    private readonly FreeverbBank air = new(1.33f);

    private readonly float toneCoef;
    private float currentRoom = 0.5f, currentDamp = 0.45f, currentCut = 190f;
    private float wetHpLp, wetHpLpR, airHpLp, airHpLpR;
    private float wetMix;
    private bool initialized;
    private int tracks;

    internal bool Active { get; private set; }

    // Used when a second renderer takes over during a crossfade: it starts fully wet on its
    // very first block instead of fading in from dry behind the outgoing renderer.
    internal void StartActive() => wetMix = 1f;

    internal SpatialRenderer()
    {
        for (int i = 0; i < MaxTracks; i++)
        {
            itdL[i] = new float[ItdSize];
            itdR[i] = new float[ItdSize];
            erRing[i] = new float[ErSize];
        }
        toneCoef = 1f - MathF.Exp(-2f * MathF.PI * 280f / AudioMixer.Rate);
    }

    internal void Render(SpatialSnapshot snap, string[] keys, float[] input, int frames, float[] output, float[] blend)
    {
        tracks = Math.Min(MaxTracks, keys.Length);
        FillTargets(snap, keys);
        if (!initialized)
        {
            Array.Copy(target, current, current.Length);
            currentRoom = snap.Room; currentDamp = snap.Damp; currentCut = snap.WetCut;
            ClampState();
            Derive(current, currentRoom, currentDamp, currentCut, from);
            Derive(current, currentRoom, currentDamp, currentCut, to);
            initialized = true;
        }
        else
        {
            Derive(current, currentRoom, currentDamp, currentCut, from);
            float alpha = 1f - MathF.Exp(-frames / (AudioMixer.Rate * 0.05f));
            for (int i = 0; i < tracks * ValuesPerTrack; i++) current[i] += (target[i] - current[i]) * alpha;
            currentRoom += (snap.Room - currentRoom) * alpha;
            currentDamp += (snap.Damp - currentDamp) * alpha;
            currentCut += (snap.WetCut - currentCut) * alpha;
            ClampState();
            Derive(current, currentRoom, currentDamp, currentCut, to);
        }

        // Fade the whole spatial path in or out over 150 ms.
        float startMix = wetMix;
        float delta = frames / (0.15f * AudioMixer.Rate);
        float endMix = snap.On ? Math.Min(1f, startMix + delta) : Math.Max(0f, startMix - delta);
        wetMix = endMix;
        Active = snap.On || endMix > 0f;

        Derived a = from, b = to;
        float invFrames = 1f / frames;
        float tone = toneCoef;

        for (int frame = 0; frame < frames; frame++)
        {
            float k = (frame + 1) * invFrames;
            float accL = 0f, accR = 0f;
            float revInL = 0f, revInR = 0f;
            float heightInL = 0f, heightInR = 0f;

            for (int t = 0; t < tracks; t++)
            {
                int baseIndex = t * 2 * frames;
                float l = input[baseIndex + frame];
                float r = input[baseIndex + frames + frame];

                // Width: scale the side signal around the mid.
                float wv = a.Width[t] + (b.Width[t] - a.Width[t]) * k;
                float mid = (l + r) * 0.5f;
                float side = (l - r) * 0.5f * wv;
                float wl = mid + side;
                float wr = mid - side;

                // Height: lift the highs and ease the lows of the direct sound.
                float tl = toneL[t] + tone * (wl - toneL[t]);
                toneL[t] = tl;
                float tr = toneR[t] + tone * (wr - toneR[t]);
                toneR[t] = tr;
                float tlo = a.TiltLo[t] + (b.TiltLo[t] - a.TiltLo[t]) * k;
                float thi = a.TiltHi[t] + (b.TiltHi[t] - a.TiltHi[t]) * k;
                wl = tl * tlo + (wl - tl) * thi;
                wr = tr * tlo + (wr - tr) * thi;

                // Inter-aural delay: the ear on the far side hears the source a little later.
                int ip = itdPos[t];
                float[] dlyL = itdL[t];
                float[] dlyR = itdR[t];
                dlyL[ip] = wl;
                dlyR[ip] = wr;
                float itdLt = a.ItdL[t] + (b.ItdL[t] - a.ItdL[t]) * k;
                float itdRt = a.ItdR[t] + (b.ItdR[t] - a.ItdR[t]) * k;
                wl = ReadItd(dlyL, ip, itdLt);
                wr = ReadItd(dlyR, ip, itdRt);
                itdPos[t] = (ip + 1) & ItdMask;

                // Depth: air absorption.
                float c = a.Lp[t] + (b.Lp[t] - a.Lp[t]) * k;
                lowL[t] += c * (wl - lowL[t]);
                lowR[t] += c * (wr - lowR[t]);
                float xl = lowL[t];
                float xr = lowR[t];

                // Head shadow: the ear facing away from an off-centre source loses its highs.
                float al = a.ShadowAmtL[t] + (b.ShadowAmtL[t] - a.ShadowAmtL[t]) * k;
                if (al > 0f)
                {
                    float sc = a.ShadowCoef[t] + (b.ShadowCoef[t] - a.ShadowCoef[t]) * k;
                    shadowL[t] += sc * (xl - shadowL[t]);
                    xl += al * (shadowL[t] - xl);
                    float ar = a.ShadowAmtR[t] + (b.ShadowAmtR[t] - a.ShadowAmtR[t]) * k;
                    if (ar > 0f)
                    {
                        shadowR[t] += sc * (xr - shadowR[t]);
                        xr += ar * (shadowR[t] - xr);
                    }
                }
                else
                {
                    float ar = a.ShadowAmtR[t] + (b.ShadowAmtR[t] - a.ShadowAmtR[t]) * k;
                    if (ar > 0f)
                    {
                        float sc = a.ShadowCoef[t] + (b.ShadowCoef[t] - a.ShadowCoef[t]) * k;
                        shadowR[t] += sc * (xr - shadowR[t]);
                        xr += ar * (shadowR[t] - xr);
                    }
                }

                float gain = a.Gain[t] + (b.Gain[t] - a.Gain[t]) * k;
                float pl = a.PanL[t] + (b.PanL[t] - a.PanL[t]) * k;
                float pr = a.PanR[t] + (b.PanR[t] - a.PanR[t]) * k;
                float ol = xl * gain * pl;
                float or = xr * gain * pr;
                accL += ol;
                accR += or;

                // Early reflections: a short stereo pair read from a tracked delay line, whose
                // delay follows depth and whose left/right asymmetry follows the azimuth.
                float[] ring = erRing[t];
                int pos = erPos[t];
                ring[pos] = (wl + wr) * 0.5f;
                float eg = a.ErGain[t] + (b.ErGain[t] - a.ErGain[t]) * k;
                if (eg > 0f)
                {
                    double erL = a.ErL[t] + (b.ErL[t] - a.ErL[t]) * (double)k;
                    double erR = a.ErR[t] + (b.ErR[t] - a.ErR[t]) * (double)k;
                    accL += ReadEr(ring, pos - erL) * eg;
                    accR += ReadEr(ring, pos - erR) * eg;
                }
                erPos[t] = (pos + 1) & ErMask;

                float send = a.RevSend[t] + (b.RevSend[t] - a.RevSend[t]) * k;
                if (send > 0f) { revInL += ol * send; revInR += or * send; }
                float hs = a.HeightSend[t] + (b.HeightSend[t] - a.HeightSend[t]) * k;
                if (hs > 0f) { heightInL += ol * hs; heightInR += or * hs; }
            }

            // Keep only the upper band for the height layer, so it reads as air rather than mud.
            float airCut = a.AirCutCoef + (b.AirCutCoef - a.AirCutCoef) * k;
            float hpL = heightInL - airHpLp;
            airHpLp += airCut * (heightInL - airHpLp);
            float hpR = heightInR - airHpLpR;
            airHpLpR += airCut * (heightInR - airHpLpR);

            float roomFb = a.RoomFb + (b.RoomFb - a.RoomFb) * k;
            float damp1 = a.Damp1 + (b.Damp1 - a.Damp1) * k;
            float damp2 = a.Damp2 + (b.Damp2 - a.Damp2) * k;
            float airFb = a.AirFb + (b.AirFb - a.AirFb) * k;
            reverb.Process(revInL * 0.018f, revInR * 0.018f, roomFb, damp1, damp2, out float wetL, out float wetR);
            air.Process(hpL * 0.030f, hpR * 0.030f, airFb, damp1 * 0.6f + 0.15f, damp2, out float airL, out float airR);

            // High-pass the reverb return: keeps the low end tight, especially in the cabin preset.
            float cutCoef = a.CutCoef + (b.CutCoef - a.CutCoef) * k;
            wetHpLp += cutCoef * (wetL - wetHpLp);
            float retL = wetL - wetHpLp;
            wetHpLpR += cutCoef * (wetR - wetHpLpR);
            float retR = wetR - wetHpLpR;

            // Make up the level lost to pan balance and distance so switching spatial audio on
            // stays close to the dry loudness instead of dropping a few decibels.
            float masterGain = a.MasterGain + (b.MasterGain - a.MasterGain) * k;
            output[frame * 2] = (accL + retL * 0.60f + airL * 0.52f) * masterGain;
            output[frame * 2 + 1] = (accR + retR * 0.60f + airR * 0.52f) * masterGain;
            blend[frame] = startMix + (endMix - startMix) * k;
        }

        if (!Active) ClearTails();
    }

    private void ClampState()
    {
        currentRoom = Math.Clamp(currentRoom, 0.12f, 0.96f);
        currentDamp = Math.Clamp(currentDamp, 0.05f, 0.9f);
        currentCut = Math.Clamp(currentCut, 60f, 2000f);
    }

    private static float ReadItd(float[] buf, int pos, float delay)
    {
        double read = pos - delay;
        if (read < 0) read += ItdSize;
        int i0 = (int)read;
        if (i0 >= ItdSize) i0 = 0;
        int i1 = (i0 + 1) & ItdMask;
        float frac = (float)(read - i0);
        return buf[i0] + (buf[i1] - buf[i0]) * frac;
    }

    private static float ReadEr(float[] buf, double read)
    {
        read %= ErSize;
        if (read < 0) read += ErSize;
        int i0 = (int)read;
        if (i0 >= ErSize) i0 = 0;
        int i1 = (i0 + 1) & ErMask;
        float frac = (float)(read - i0);
        return buf[i0] + (buf[i1] - buf[i0]) * frac;
    }

    private void FillTargets(SpatialSnapshot snap, string[] keys)
    {
        for (int t = 0; t < tracks; t++)
        {
            SpatialTrack p = snap.Tracks.TryGetValue(keys[t], out var overridden) ? overridden : SpatialPresets.Fallback(keys[t]);
            int at = t * ValuesPerTrack;
            target[at] = p.Az;
            target[at + 1] = p.Depth;
            target[at + 2] = p.Height;
            target[at + 3] = p.Width;
            target[at + 4] = p.Space;
        }
    }

    private void Derive(float[] values, float room, float damp, float cut, Derived d)
    {
        float rate = AudioMixer.Rate;
        float nyquistSafe = rate * 0.45f;
        for (int t = 0; t < tracks; t++)
        {
            int at = t * ValuesPerTrack;
            float az = Math.Clamp(values[at], -90f, 90f);
            float depth = Math.Clamp(values[at + 1], 0f, 100f) / 100f;
            float height = Math.Clamp(values[at + 2], 0f, 100f) / 100f;
            float width = Math.Clamp(values[at + 3], 0f, 200f) / 100f;
            float space = Math.Clamp(values[at + 4], 0f, 100f) / 100f;

            d.Width[t] = width;

            // Equal-power pan law, normalised so a centred source is unity on both sides.
            double theta = (az + 90f) / 180.0 * (Math.PI / 2.0);
            d.PanL[t] = (float)(Math.Cos(theta) * 1.41421356);
            d.PanR[t] = (float)(Math.Sin(theta) * 1.41421356);

            // Depth: air absorption and distance loss.
            float cutoff = Math.Clamp(19000f * MathF.Pow(0.40f, depth), 2200f, nyquistSafe);
            d.Lp[t] = 1f - MathF.Exp(-2f * MathF.PI * cutoff / rate);
            d.Gain[t] = MathF.Pow(10f, -6.0f * depth / 20f);

            // Height: spectral lift, highs up and lows eased.
            d.TiltLo[t] = 1f - 0.30f * height;
            d.TiltHi[t] = 1f + 0.45f * height;

            // Azimuth cues: head shadow on the far ear and the inter-aural delay.
            float off = Math.Clamp(MathF.Abs(az) / 90f, 0f, 1f);
            float shadowCut = Math.Clamp(18000f * MathF.Pow(0.12f, off), 1500f, nyquistSafe);
            d.ShadowCoef[t] = 1f - MathF.Exp(-2f * MathF.PI * shadowCut / rate);
            float amt = off > 0.02f ? MathF.Pow(off, 0.8f) * 0.92f : 0f;
            d.ShadowAmtL[t] = az > 0f ? amt : 0f;
            d.ShadowAmtR[t] = az < 0f ? amt : 0f;
            float itd = off * 0.62f * rate / 1000f;
            d.ItdL[t] = az > 0f ? itd : 0f;
            d.ItdR[t] = az < 0f ? itd : 0f;

            // Early reflections grow with space and depth; the far side hears them later.
            float baseMs = 7f + 23f * depth + t * 0.41f;
            float baseSamples = Math.Clamp(baseMs * rate / 1000f, 32f, ErSize - 400f);
            float spread = 0.18f * az / 90f;
            d.ErL[t] = baseSamples * (1f + spread);
            d.ErR[t] = baseSamples * (1f - spread);
            d.ErGain[t] = space * (0.34f + 0.34f * depth) * 0.62f;
            d.RevSend[t] = space * (0.28f + 0.62f * depth);
            d.HeightSend[t] = height * (0.28f + 0.42f * space + 0.18f * depth);
        }

        float roomFb = 0.66f + 0.26f * room;
        d.RoomFb = roomFb;
        d.Damp1 = damp;
        d.Damp2 = 1f - damp;
        d.AirFb = Math.Min(0.95f, roomFb + 0.02f);
        d.CutCoef = 1f - MathF.Exp(-2f * MathF.PI * cut / rate);
        d.AirCutCoef = 1f - MathF.Exp(-2f * MathF.PI * 360f / rate);
        // A roomier preset carries more wet energy; trim the make-up gain slightly with it so
        // every preset stays close to the untouched dry mix. Tuned on real seven-stem material
        // so that with spatial audio on the output still sits at the dry loudness.
        d.MasterGain = 1.20f * (1f - 0.12f * room);
    }

    private void ClearTails()
    {
        reverb.Clear();
        air.Clear();
        for (int i = 0; i < MaxTracks; i++)
        {
            Array.Clear(itdL[i]);
            Array.Clear(itdR[i]);
            Array.Clear(erRing[i]);
            itdPos[i] = erPos[i] = 0;
            toneL[i] = toneR[i] = lowL[i] = lowR[i] = shadowL[i] = shadowR[i] = 0f;
        }
        wetHpLp = wetHpLpR = airHpLp = airHpLpR = 0f;
        wetMix = 0f;
    }
}

// A compact stereo Freeverb-style network (eight parallel damped combs into four all-passes per
// channel). Small delay buffers, no allocation while running.
internal sealed class FreeverbBank
{
    private const int CombCount = 8;
    private const int AllpassCount = 4;
    private static readonly int[] CombLengths = [1215, 1294, 1391, 1477, 1549, 1624, 1696, 1761];
    private static readonly int[] AllpassLengths = [605, 480, 371, 245];
    private const int StereoSpread = 25;

    private readonly float[][] combL = new float[CombCount][];
    private readonly float[][] combR = new float[CombCount][];
    private readonly int[] combIndexL = new int[CombCount];
    private readonly int[] combIndexR = new int[CombCount];
    private readonly float[] combStoreL = new float[CombCount];
    private readonly float[] combStoreR = new float[CombCount];
    private readonly float[][] apL = new float[AllpassCount][];
    private readonly float[][] apR = new float[AllpassCount][];
    private readonly int[] apIndexL = new int[AllpassCount];
    private readonly int[] apIndexR = new int[AllpassCount];

    internal FreeverbBank(float scale)
    {
        for (int i = 0; i < CombCount; i++)
        {
            int left = Math.Max(8, (int)MathF.Round(CombLengths[i] * scale));
            int right = Math.Max(8, (int)MathF.Round((CombLengths[i] + StereoSpread) * scale));
            combL[i] = new float[left];
            combR[i] = new float[right];
        }
        for (int i = 0; i < AllpassCount; i++)
        {
            int left = Math.Max(8, (int)MathF.Round(AllpassLengths[i] * scale));
            int right = Math.Max(8, (int)MathF.Round((AllpassLengths[i] + StereoSpread) * scale));
            apL[i] = new float[left];
            apR[i] = new float[right];
        }
    }

    internal void Process(float inL, float inR, float feedback, float damp1, float damp2, out float outL, out float outR)
    {
        float accL = 0f, accR = 0f;
        for (int i = 0; i < CombCount; i++)
        {
            float[] bl = combL[i];
            int il = combIndexL[i];
            float ol = bl[il];
            combStoreL[i] = ol * damp2 + combStoreL[i] * damp1;
            bl[il] = inL + combStoreL[i] * feedback;
            combIndexL[i] = il + 1 == bl.Length ? 0 : il + 1;
            accL += ol;

            float[] br = combR[i];
            int ir = combIndexR[i];
            float or = br[ir];
            combStoreR[i] = or * damp2 + combStoreR[i] * damp1;
            br[ir] = inR + combStoreR[i] * feedback;
            combIndexR[i] = ir + 1 == br.Length ? 0 : ir + 1;
            accR += or;
        }
        for (int i = 0; i < AllpassCount; i++)
        {
            float[] bl = apL[i];
            int il = apIndexL[i];
            float blv = bl[il];
            float outLv = -accL + blv;
            bl[il] = accL + blv * 0.5f;
            apIndexL[i] = il + 1 == bl.Length ? 0 : il + 1;
            accL = outLv;

            float[] br = apR[i];
            int ir = apIndexR[i];
            float brv = br[ir];
            float outRv = -accR + brv;
            br[ir] = accR + brv * 0.5f;
            apIndexR[i] = ir + 1 == br.Length ? 0 : ir + 1;
            accR = outRv;
        }
        outL = accL;
        outR = accR;
    }

    internal void Clear()
    {
        for (int i = 0; i < CombCount; i++)
        {
            Array.Clear(combL[i]);
            Array.Clear(combR[i]);
            combIndexL[i] = combIndexR[i] = 0;
            combStoreL[i] = combStoreR[i] = 0f;
        }
        for (int i = 0; i < AllpassCount; i++)
        {
            Array.Clear(apL[i]);
            Array.Clear(apR[i]);
            apIndexL[i] = apIndexR[i] = 0;
        }
    }
}
