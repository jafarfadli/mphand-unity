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

    // Ambang "jempol menjauh dari telapak". Ini yang membedakan jempol terbuka dari
    // jempol yang dilipat menyilang waktu mengepal. Naikkan kalau mengepal masih
    // kebaca 1, turunkan kalau jempol terbuka kebaca 0.
    const float THUMB_EXTEND_RATIO = 1.0f;

    // Ambang kelurusan jempol: bentang lurus pangkal->ujung dibagi total panjang ruas.
    // Sengaja longgar — tugas nolak kepalan sudah dipegang THUMB_EXTEND_RATIO, jadi
    // ambang ini cukup buat nyaring jempol yang benar-benar menggulung.
    const float THUMB_STRAIGHTNESS = 0.75f;

    // Hasil urutannya: [jempol, telunjuk, tengah, manis, kelingking]
    public static bool[] FingersUp(IReadOnlyList<NormalizedLandmark> lm)
    {
        var up = new bool[5];

        up[0] = ThumbExtended(lm) && ThumbStraightness(lm) > THUMB_STRAIGHTNESS;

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

    // Jempol yang dilipat menyilang telapak waktu mengepal itu tetap LURUS, jadi
    // kelurusan doang nggak bisa bedain. Yang beda arah ujungnya:
    //   - terbuka  : ujung (4) menjauh dari pangkal kelingking (17)
    //   - mengepal : ujung menyilang telapak sampai lebih dekat ke 17 daripada sendi IP (3)
    // Dibandingkan sebagai rasio, jadi tahan ukuran tangan dan jarak ke kamera.
    static bool ThumbExtended(IReadOnlyList<NormalizedLandmark> lm)
    {
        float ipToPinky = Dist(lm[3], lm[17]);
        if (ipToPinky < 1e-6f) return false;
        return Dist(lm[4], lm[17]) / ipToPinky > THUMB_EXTEND_RATIO;
    }

    // Kelurusan jempol: jarak lurus pangkal (1) ke ujung (4) dibagi total panjang
    // ruas 1->2->3->4. Hasilnya 1.0 kalau lurus sempurna, makin kecil kalau menekuk.
    //
    // Ini menggantikan pengecekan sudut per sendi. Sudut itu nggak bertanda: nilainya
    // sama-sama turun dari 180 baik waktu jempol menekuk ke depan MAUPUN melengkung ke
    // belakang (hyperextension). Jadi jempol yang direntangkan maksimal — yang memang
    // agak bengkok ke belakang — ikut jatuh di bawah ambang dan kebaca nutup.
    // Rasio ini jauh lebih toleran ke lengkungan ringan (kira-kira sampai 38 derajat per
    // sendi, dibanding 30 derajat pakai sudut) tapi tetap menolak jempol yang benar-benar
    // menekuk, karena lengkungannya terakumulasi di sepanjang rantai ruas.
    static float ThumbStraightness(IReadOnlyList<NormalizedLandmark> lm)
    {
        float chain = Dist(lm[1], lm[2]) + Dist(lm[2], lm[3]) + Dist(lm[3], lm[4]);
        if (chain < 1e-6f) return 0f;
        return Dist(lm[1], lm[4]) / chain;
    }

    static float Dist(NormalizedLandmark a, NormalizedLandmark b)
    {
        float dx = a.x - b.x, dy = a.y - b.y, dz = a.z - b.z;
        return Mathf.Sqrt(dx * dx + dy * dy + dz * dz);
    }
}