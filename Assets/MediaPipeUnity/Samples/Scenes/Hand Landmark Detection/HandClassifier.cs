using System.Collections.Generic;
using UnityEngine;
using Mediapipe.Tasks.Components.Containers;

public static class HandClassifier
{
    // Triplet sendi (MCP, PIP, TIP) untuk 4 jari — sudut diukur di PIP
    static readonly int[][] FOUR = {
        new[] { 5, 6, 8 },    // telunjuk
        new[] { 9, 10, 12 },  // tengah
        new[] { 13, 14, 16 }, // manis
        new[] { 17, 18, 20 }, // kelingking
    };

    // Ambang sudut (derajat). Jari dianggap berdiri kalau sudut > ini.
    const float FINGER_STRAIGHT = 155f;
    const float THUMB_STRAIGHT  = 150f;

    // Hasil urutannya: [jempol, telunjuk, tengah, manis, kelingking]
    public static bool[] FingersUp(IReadOnlyList<NormalizedLandmark> lm)
    {
        var up = new bool[5];

        // Jempol: harus lurus DAN menjauh dari telapak (biar fist/tuck kebaca turun)
        up[0] = Angle(lm[1], lm[2], lm[3]) > THUMB_STRAIGHT
                && Angle(lm[2], lm[3], lm[4]) > THUMB_STRAIGHT;

        for (int f = 0; f < 4; f++)
        {
            var t = FOUR[f];
            up[f + 1] = Angle(lm[t[0]], lm[t[1]], lm[t[2]]) > FINGER_STRAIGHT;
        }
        return up;
    }

    public static int CountFingers(IReadOnlyList<NormalizedLandmark> lm)
    {
        var up = FingersUp(lm);
        int n = 0;
        foreach (var b in up) if (b) n++;
        return n;
    }

    public static string ClassifyGesture(IReadOnlyList<NormalizedLandmark> lm)
    {
        var u = FingersUp(lm);
        bool T = u[0], I = u[1], M = u[2], R = u[3], P = u[4];

        if (!T && !I && !M && !R && !P) return "Fist";
        if ( T &&  I &&  M &&  R &&  P) return "OpenPalm";
        if (!T &&  I && !M && !R && !P) return "Point";
        if (!T &&  I &&  M && !R && !P) return "Victory";
        if ( T && !I && !M && !R && !P) return "ThumbsUp";
        return "Unknown";
    }

    // Sudut di titik b (derajat). Pakai 3D biar tahan kemiringan tangan.
    static float Angle(NormalizedLandmark a, NormalizedLandmark b, NormalizedLandmark c)
    {
        Vector3 ba = new Vector3(a.x - b.x, a.y - b.y, a.z - b.z);
        Vector3 bc = new Vector3(c.x - b.x, c.y - b.y, c.z - b.z);
        float denom = ba.magnitude * bc.magnitude + 1e-6f;
        float cos = Mathf.Clamp(Vector3.Dot(ba, bc) / denom, -1f, 1f);
        return Mathf.Acos(cos) * Mathf.Rad2Deg;
    }

    // Jempol "keluar" kalau ujung (4) lebih jauh dari pangkal telunjuk (5)
    // dibanding sendi MCP jempol (2). Rasio, jadi tahan ukuran/jarak tangan.
    static bool ThumbSplayed(IReadOnlyList<NormalizedLandmark> lm)
    {
        return Dist(lm[4], lm[5]) > Dist(lm[2], lm[5]) * 1.1f;
    }

    static float Dist(NormalizedLandmark a, NormalizedLandmark b)
    {
        float dx = a.x - b.x, dy = a.y - b.y, dz = a.z - b.z;
        return Mathf.Sqrt(dx * dx + dy * dy + dz * dz);
    }
}