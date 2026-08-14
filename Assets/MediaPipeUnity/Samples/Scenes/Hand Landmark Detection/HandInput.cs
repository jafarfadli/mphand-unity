using System;
using UnityEngine;
using Mediapipe.Tasks.Components.Containers;
using Mediapipe.Tasks.Vision.HandLandmarker; 

public class HandInput : MonoBehaviour
{
    public static HandInput Instance { get; private set; }

    // index: 0=jempol 1=telunjuk 2=tengah 3=manis 4=kelingking
    readonly bool[] _left  = new bool[5];
    readonly bool[] _right = new bool[5];
    bool _leftPresent, _rightPresent;
    readonly object _lock = new object();

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    // dipanggil runner tiap ada hasil deteksi baru
    public void Feed(HandLandmarkerResult result)
    {
        bool lPresent = false, rPresent = false;
        bool[] l = null, r = null;

        if (result.handLandmarks != null)
        {
            for (int h = 0; h < result.handLandmarks.Count; h++)
            {
                var lm = result.handLandmarks[h].landmarks;
                var up = HandClassifier.FingersUp(lm);

                bool isRight =
                    result.handedness != null &&
                    result.handedness.Count > h &&
                    result.handedness[h].categories.Count > 0 &&
                    result.handedness[h].categories[0].categoryName == "Right";

                if (isRight) { r = up; rPresent = true; }
                else         { l = up; lPresent = true; }
            }
        }

        lock (_lock)
        {
            _rightPresent = rPresent;
            _leftPresent  = lPresent;
            if (r != null) Array.Copy(r, _right, 5); else Array.Clear(_right, 0, 5);
            if (l != null) Array.Copy(l, _left,  5); else Array.Clear(_left,  0, 5);
        }
    }

    // ---- API publik untuk script lain ----

    public bool[] GetRightHand() { lock (_lock) return (bool[])_right.Clone(); }
    public bool[] GetLeftHand()  { lock (_lock) return (bool[])_left.Clone();  }

    public bool IsRightPresent { get { lock (_lock) return _rightPresent; } }
    public bool IsLeftPresent  { get { lock (_lock) return _leftPresent;  } }

    public int CountRight() => Count(GetRightHand());
    public int CountLeft()  => Count(GetLeftHand());

    static int Count(bool[] up)
    {
        int n = 0;
        foreach (var b in up) if (b) n++;
        return n;
    }
}