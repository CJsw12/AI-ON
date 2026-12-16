using System;
using System.Collections.Generic;
using System.Globalization;

/// <summary>
/// Webcam pointer from head direction plus a small eye correction. Head yaw/pitch from the face mesh is steady
/// but coarse; the eye blendshapes are fine but noisy. Each axis is fitted head first (target = a + b·head angle,
/// plus c·head position when the calibration moved the body), then the eyes explain only what the head left over,
/// and their share is capped at EyeRange of the screen.
/// Inputs per sample: yaw, pitch (radians), lookX, lookY (blendshape look), and optionally headX, headY (metres,
/// the head's position in front of the camera); targets are 0..1 screen positions.
/// </summary>
public sealed class HeadEyePointer
{
    public const double EyeRange = .15;          // eyes may move the point at most 15% of the screen per axis
    public const double MinHeadSpread = .015;    // radians (~0.9°): less head movement than this cannot be fitted
    public const double MinEyeSpread = .02;      // blendshape look units: below this the eyes add no information
    public const double MinPositionSpread = .01; // metres: a calibration without body movement fits no position term
    public const int MinSamples = 5;
    const double Ridge = 1e-3;                   // per sample

    double xBase, xHead, xPos, xPosMid, xEye, xEyeMid, yBase, yHead, yPos, yPosMid, yEye, yEyeMid;
    bool usePosition;

    /// <summary>samples[i] = { yaw, pitch, lookX, lookY } or { yaw, pitch, lookX, lookY, headX, headY },
    /// targets[i] = { x, y }. False (and not Ready) when the head barely moved between targets or a value is not finite.
    /// The head position is used only when every sample has it and the body moved during calibration.</summary>
    public bool Fit(IList<double[]> samples, IList<double[]> targets)
    {
        ready = false;
        if (samples == null || targets == null || samples.Count != targets.Count || samples.Count < MinSamples) return false;
        bool position = true;
        foreach (double[] s in samples)
        {
            if (s == null || s.Length < 4 || !Finite(s[0]) || !Finite(s[1]) || !Finite(s[2]) || !Finite(s[3])) return false;
            if (s.Length < 6 || !Finite(s[4]) || !Finite(s[5])) position = false;
        }
        foreach (double[] t in targets) if (t == null || t.Length < 2 || !Finite(t[0]) || !Finite(t[1])) return false;

        AxisFit x, y;   // C# 5 syntax: Tests compile this file with Windows PowerShell's Add-Type
        if (!FitAxis(samples, targets, 0, 4, 2, 0, position, out x)) return false;
        if (!FitAxis(samples, targets, 1, 5, 3, 1, position, out y)) return false;
        xBase = x.Base; xHead = x.Head; xPos = x.Pos; xPosMid = x.PosMid; xEye = x.Eye; xEyeMid = x.EyeMid;
        yBase = y.Base; yHead = y.Head; yPos = y.Pos; yPosMid = y.PosMid; yEye = y.Eye; yEyeMid = y.EyeMid;
        usePosition = x.Pos != 0 || y.Pos != 0;
        ready = true;
        return true;
    }

    public void Reset() { ready = false; }
    public bool Ready { get { return ready; } }
    public bool UsesPosition { get { return ready && usePosition; } }
    bool ready;

    /// <summary>The fitted coefficients, for logs (Gaze Lab metadata, console).</summary>
    public string Describe()
    {
        if (!ready) return "head-eye: not fitted";
        CultureInfo inv = CultureInfo.InvariantCulture;
        return string.Format(inv,
            "head-eye x={0:F4}+{1:F4}*yaw+{2:F4}*(headX-{3:F4})+{4:F4}*(lookX-{5:F4}) y={6:F4}+{7:F4}*pitch+{8:F4}*(headY-{9:F4})+{10:F4}*(lookY-{11:F4}) eyeRange={12}",
            xBase, xHead, xPos, xPosMid, xEye, xEyeMid, yBase, yHead, yPos, yPosMid, yEye, yEyeMid, EyeRange);
    }

    const string SaveVersion = "v1";

    /// <summary>Serializes the fitted head-eye coefficients and check error for PlayerPrefs persistence.</summary>
    public string Save(float checkError = -1f)
    {
        if (!ready) return "";
        double err = Finite(checkError) ? checkError : -1.0;
        return string.Format(CultureInfo.InvariantCulture,
            "{0}|{1}|{2:R}|{3:R}|{4:R}|{5:R}|{6:R}|{7:R}|{8:R}|{9:R}|{10:R}|{11:R}|{12:R}|{13:R}|{14:R}",
            SaveVersion, usePosition ? 1 : 0, err,
            xBase, xHead, xPos, xPosMid, xEye, xEyeMid,
            yBase, yHead, yPos, yPosMid, yEye, yEyeMid);
    }

    /// <summary>Restores fitted coefficients saved by Save().</summary>
    public bool Load(string data)
    {
        float ignored;
        return Load(data, out ignored);
    }

    /// <summary>Restores fitted coefficients and the recorded check error without overwriting state on invalid input.</summary>
    public bool Load(string data, out float checkError)
    {
        checkError = -1f;
        if (string.IsNullOrEmpty(data)) return false;
        string[] parts = data.Split('|');
        if (parts.Length != 15 || parts[0] != SaveVersion) return false;
        if (parts[1] != "0" && parts[1] != "1") return false;
        double[] vals = new double[13];
        for (int i = 0; i < 13; i++)
        {
            double v;
            if (!double.TryParse(parts[i + 2], NumberStyles.Float, CultureInfo.InvariantCulture, out v) || !Finite(v))
                return false;
            vals[i] = v;
        }
        xBase = vals[1]; xHead = vals[2]; xPos = vals[3]; xPosMid = vals[4]; xEye = vals[5]; xEyeMid = vals[6];
        yBase = vals[7]; yHead = vals[8]; yPos = vals[9]; yPosMid = vals[10]; yEye = vals[11]; yEyeMid = vals[12];
        usePosition = parts[1] == "1";
        ready = true;
        checkError = (float)vals[0];
        return true;
    }

    /// <summary>Screen position 0..1 (slightly beyond, -0.05..1.05, so edges stay reachable). Centre before fitting.</summary>
    public void Predict(double yaw, double pitch, double lookX, double lookY, out double x, out double y)
    {
        Predict(yaw, pitch, lookX, lookY, double.NaN, double.NaN, out x, out y);
    }

    /// <summary>As above with the head position; a missing (NaN) position counts as the calibration's average.</summary>
    public void Predict(double yaw, double pitch, double lookX, double lookY, double headX, double headY, out double x, out double y)
    {
        if (!Ready || !Finite(yaw) || !Finite(pitch)) { x = y = .5; return; }
        if (!Finite(lookX)) lookX = 0;
        if (!Finite(lookY)) lookY = 0;
        double px = Finite(headX) ? headX - xPosMid : 0, py = Finite(headY) ? headY - yPosMid : 0;
        x = Clamp(xBase + xHead * yaw + xPos * px + Clamp(xEye * (lookX - xEyeMid), -EyeRange, EyeRange), -.05, 1.05);
        y = Clamp(yBase + yHead * pitch + yPos * py + Clamp(yEye * (lookY - yEyeMid), -EyeRange, EyeRange), -.05, 1.05);
    }

    struct AxisFit { public double Base, Head, Pos, PosMid, Eye, EyeMid; }

    static bool FitAxis(IList<double[]> samples, IList<double[]> targets, int head, int pos, int eye, int axis, bool position,
        out AxisFit fit)
    {
        fit = new AxisFit();
        int n = samples.Count;
        double mh = 0, mp = 0, mt = 0;
        for (int i = 0; i < n; i++) { mh += samples[i][head]; mt += targets[i][axis]; if (position) mp += samples[i][pos]; }
        mh /= n; mt /= n; mp /= n;
        double shh = 0, sht = 0, spp = 0, shp = 0, spt = 0;
        for (int i = 0; i < n; i++)
        {
            double dh = samples[i][head] - mh, dt = targets[i][axis] - mt;
            shh += dh * dh; sht += dh * dt;
            if (!position) continue;
            double dp = samples[i][pos] - mp;
            spp += dp * dp; shp += dh * dp; spt += dp * dt;
        }
        if (Math.Sqrt(shh / n) < MinHeadSpread) return false;
        double b1, b2 = 0;
        if (position && Math.Sqrt(spp / n) >= MinPositionSpread)
        {
            // Two predictors (angle, position): ridge-regularised normal equations.
            double a = shh + Ridge * n, d = spp + Ridge * n * 1e-2, det = a * d - shp * shp;
            if (Math.Abs(det) < 1e-12) return false;
            b1 = (sht * d - spt * shp) / det;
            b2 = (spt * a - sht * shp) / det;
        }
        else b1 = sht / (shh + Ridge);
        double b0 = mt - b1 * mh;   // with the position term centred on mp

        // Eyes fit the remaining error only (centred), so they refine rather than replace the head.
        double me = 0, mr = 0;
        var residual = new double[n];
        for (int i = 0; i < n; i++)
        {
            double p = b2 != 0 ? samples[i][pos] - mp : 0;
            residual[i] = targets[i][axis] - (b0 + b1 * samples[i][head] + b2 * p);
            me += samples[i][eye]; mr += residual[i];
        }
        me /= n; mr /= n;
        double see = 0, ser = 0;
        for (int i = 0; i < n; i++)
        {
            double de = samples[i][eye] - me;
            see += de * de; ser += de * (residual[i] - mr);
        }
        // Eyes that barely moved during calibration give a huge, noise-driven gain: leave the eyes out then.
        double k = Math.Sqrt(see / n) >= MinEyeSpread ? ser / (see + Ridge * n) : 0;
        fit.Base = b0 + mr; fit.Head = b1; fit.Pos = b2; fit.PosMid = mp; fit.Eye = k; fit.EyeMid = me;
        return Finite(fit.Base) && Finite(b1) && Finite(b2) && Finite(mp) && Finite(k) && Finite(me);
    }

    static bool Finite(double v) { return !double.IsNaN(v) && !double.IsInfinity(v); }
    static double Clamp(double v, double lo, double hi) { return v < lo ? lo : v > hi ? hi : v; }
}
