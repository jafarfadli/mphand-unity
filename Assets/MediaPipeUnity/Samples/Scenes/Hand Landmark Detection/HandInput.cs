using System;
using UnityEngine;
using Mediapipe.Tasks.Components.Containers;
using Mediapipe.Tasks.Vision.HandLandmarker;
using Mediapipe.Unity.CoordinateSystem;

public class HandInput : MonoBehaviour
{
    public static HandInput Instance { get; private set; }

    // index: 0=jempol 1=telunjuk 2=tengah 3=manis 4=kelingking
    readonly bool[] _left  = new bool[5];
    readonly bool[] _right = new bool[5];
    bool _leftPresent, _rightPresent;
    readonly object _lock = new object();

    // Landmark ujung tiap jari, urutannya sama dengan array bool di atas.
    static readonly int[] TIPS = { 4, 8, 12, 16, 20 };

    // Posisi ujung jari, masih dalam koordinat ternormalisasi MediaPipe (x,y,z di [0,1]).
    // Disimpan mentah karena Feed() dipanggil dari thread MediaPipe, sedangkan konversi
    // ke koordinat layar butuh main thread (baca RectTransform).
    readonly Vector3[] _leftTips  = new Vector3[5];
    readonly Vector3[] _rightTips = new Vector3[5];

    [Tooltip("RectTransform layar webcam (GameObject 'Annotatable Screen'). Dicari otomatis kalau dikosongkan.")]
    [SerializeField] RectTransform _screenRect;

    [Tooltip("Kamera yang me-render canvas. Dicari otomatis kalau dikosongkan.")]
    [SerializeField] Camera _canvasCamera;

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
        Vector3[] lTips = null, rTips = null;

        if (result.handLandmarks != null)
        {
            for (int h = 0; h < result.handLandmarks.Count; h++)
            {
                var lm = result.handLandmarks[h].landmarks;
                var up = HandClassifier.FingersUp(lm);
                var tips = ExtractTips(lm);

                bool isRight =
                    result.handedness != null &&
                    result.handedness.Count > h &&
                    result.handedness[h].categories.Count > 0 &&
                    result.handedness[h].categories[0].categoryName == "Right";

                if (isRight) { r = up; rTips = tips; rPresent = true; }
                else         { l = up; lTips = tips; lPresent = true; }
            }
        }

        lock (_lock)
        {
            _rightPresent = rPresent;
            _leftPresent  = lPresent;
            if (r != null) Array.Copy(r, _right, 5); else Array.Clear(_right, 0, 5);
            if (l != null) Array.Copy(l, _left,  5); else Array.Clear(_left,  0, 5);
            if (rTips != null) Array.Copy(rTips, _rightTips, 5); else Array.Clear(_rightTips, 0, 5);
            if (lTips != null) Array.Copy(lTips, _leftTips,  5); else Array.Clear(_leftTips,  0, 5);
        }
    }

    static Vector3[] ExtractTips(System.Collections.Generic.IReadOnlyList<NormalizedLandmark> lm)
    {
        var tips = new Vector3[5];
        for (int i = 0; i < 5; i++)
        {
            var p = lm[TIPS[i]];
            tips[i] = new Vector3(p.x, p.y, p.z);
        }
        return tips;
    }

    // ---- API publik untuk script lain ----

    public bool[] GetRightHand() { lock (_lock) return (bool[])_right.Clone(); }
    public bool[] GetLeftHand()  { lock (_lock) return (bool[])_left.Clone();  }

    public bool IsRightPresent { get { lock (_lock) return _rightPresent; } }
    public bool IsLeftPresent  { get { lock (_lock) return _leftPresent;  } }

    public int CountRight() => Count(GetRightHand());
    public int CountLeft()  => Count(GetLeftHand());

    /// <summary>
    /// Posisi ujung 5 jari tangan kanan dalam koordinat layar kamera (pixel, origin kiri-bawah).
    /// Urutan: [jempol, telunjuk, tengah, manis, kelingking].
    /// Harus dipanggil dari main thread (mis. Update).
    /// </summary>
    public Vector2[] GetRightFingertips() { lock (_lock) return ToScreen(_rightTips); }

    /// <summary>
    /// Posisi ujung 5 jari tangan kiri dalam koordinat layar kamera (pixel, origin kiri-bawah).
    /// Urutan: [jempol, telunjuk, tengah, manis, kelingking].
    /// Harus dipanggil dari main thread (mis. Update).
    /// </summary>
    public Vector2[] GetLeftFingertips() { lock (_lock) return ToScreen(_leftTips); }

    /// <summary>
    /// Posisi satu ujung jari saja. finger: 0=jempol 1=telunjuk 2=tengah 3=manis 4=kelingking.
    /// </summary>
    public Vector2 GetFingertip(bool rightHand, int finger)
    {
        if (finger < 0 || finger > 4) return Vector2.zero;
        lock (_lock)
        {
            var src = rightHand ? _rightTips : _leftTips;
            return ToScreenPoint(src[finger]);
        }
    }

    Vector2[] ToScreen(Vector3[] normalized)
    {
        var screenPos = new Vector2[5];
        for (int i = 0; i < 5; i++) screenPos[i] = ToScreenPoint(normalized[i]);
        return screenPos;
    }

    // normalized (koordinat gambar MediaPipe) -> local rect layar -> world -> screen.
    // Pakai helper plugin dengan default Rotation0 + isMirrored=false, sama seperti yang
    // dipakai VisionTaskApiRunner.SetupAnnotationController, supaya titik ini selalu
    // sejajar dengan anotasi landmark yang digambar plugin.
    //
    // z sengaja dinolkan: canvas-nya ScreenSpaceCamera dengan kamera perspektif, jadi z
    // yang bukan nol bakal bikin titiknya bergeser (paralaks) dari posisi jari yang
    // kelihatan di gambar webcam. Gambar webcam itu flat di z=0, jadi posisi 2D-nya
    // murni ditentukan x dan y.
    Vector2 ToScreenPoint(Vector3 normalized)
    {
        if (!EnsureRefs()) return Vector2.zero;

        var flat = new Vector3(normalized.x, normalized.y, 0f);
        var local = ImageCoordinate.ImageNormalizedToPoint(_screenRect.rect, flat);
        var world = _screenRect.TransformPoint(local);
        return RectTransformUtility.WorldToScreenPoint(_canvasCamera, world);
    }

    bool EnsureRefs()
    {
        if (_screenRect == null)
        {
            var screen = FindAnyObjectByType<Mediapipe.Unity.Screen>();
            if (screen != null) _screenRect = screen.GetComponent<RectTransform>();
        }
        if (_screenRect == null) return false;

        if (_canvasCamera == null)
        {
            var canvas = _screenRect.GetComponentInParent<Canvas>();
            if (canvas != null) _canvasCamera = canvas.rootCanvas.worldCamera;
            if (_canvasCamera == null) _canvasCamera = Camera.main;
        }
        return true;
    }

    static int Count(bool[] up)
    {
        int n = 0;
        foreach (var b in up) if (b) n++;
        return n;
    }
}
