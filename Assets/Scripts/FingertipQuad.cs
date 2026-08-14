using System;
using UnityEngine;

/// <summary>
/// Kalau jempol DAN telunjuk di kedua tangan sama-sama terbuka (bernilai 1),
/// bikin poligon segi empat dengan keempat ujung jari itu sebagai titik sudutnya.
/// Kalau syaratnya nggak terpenuhi, poligonnya dihapus.
/// </summary>
public class FingertipQuad : MonoBehaviour
{
    [Tooltip("Canvas tempat poligon digambar. Dicari otomatis kalau dikosongkan.")]
    [SerializeField] Canvas _canvas;

    [Tooltip("Warna isi poligon. Alpha-nya yang bikin transparan.")]
    [SerializeField] Color _fillColor = new Color(0.25f, 0.85f, 1f, 0.5f);

    RectTransform _canvasRect;
    Camera _canvasCamera;

    GameObject _quadGo;
    PolygonGraphic _graphic;
    readonly Vector2[] _corners = new Vector2[4];

    void Start()
    {
        if (_canvas == null) _canvas = FindAnyObjectByType<Canvas>();
        if (_canvas == null)
        {
            Debug.LogError("[FingertipQuad] Canvas nggak ketemu, poligon dimatikan.");
            enabled = false;
            return;
        }

        _canvas = _canvas.rootCanvas;
        _canvasRect = _canvas.GetComponent<RectTransform>();
        _canvasCamera = _canvas.worldCamera;
    }

    void Update()
    {
        var hi = HandInput.Instance;
        if (hi == null || _canvasRect == null) { DestroyQuad(); return; }

        if (!hi.IsRightPresent || !hi.IsLeftPresent) { DestroyQuad(); return; }

        // index 0 = jempol, 1 = telunjuk
        var right = hi.GetRightHand();
        var left = hi.GetLeftHand();
        if (!right[0] || !right[1] || !left[0] || !left[1]) { DestroyQuad(); return; }

        var rTips = hi.GetRightFingertips();
        var lTips = hi.GetLeftFingertips();

        if (!ToCanvas(rTips[0], out _corners[0]) ||
            !ToCanvas(rTips[1], out _corners[1]) ||
            !ToCanvas(lTips[0], out _corners[2]) ||
            !ToCanvas(lTips[1], out _corners[3]))
        {
            DestroyQuad();
            return;
        }

        // Wajib: tanpa diurutkan, keempat titik bisa kebentuk jadi poligon yang
        // menyilang sendiri (bentuk pita) alih-alih segi empat.
        SortAroundCentroid(_corners);

        EnsureQuad().SetPoints(_corners);
    }

    void OnDisable() => DestroyQuad();

    bool ToCanvas(Vector2 screenPos, out Vector2 localPos)
    {
        return RectTransformUtility.ScreenPointToLocalPointInRectangle(
            _canvasRect, screenPos, _canvasCamera, out localPos);
    }

    // Urutkan titik searah/berlawanan jarum jam mengelilingi titik tengahnya,
    // supaya sisi-sisinya nyambung berurutan dan poligonnya nggak menyilang.
    static void SortAroundCentroid(Vector2[] pts)
    {
        Vector2 center = Vector2.zero;
        for (int i = 0; i < pts.Length; i++) center += pts[i];
        center /= pts.Length;

        Array.Sort(pts, (a, b) =>
            Mathf.Atan2(a.y - center.y, a.x - center.x)
                .CompareTo(Mathf.Atan2(b.y - center.y, b.x - center.x)));
    }

    PolygonGraphic EnsureQuad()
    {
        if (_graphic != null) return _graphic;

        _quadGo = new GameObject("Fingertip Quad", typeof(RectTransform), typeof(CanvasRenderer));
        var rt = (RectTransform)_quadGo.transform;
        rt.SetParent(_canvasRect, false);

        // Samakan ruang lokalnya dengan canvas, biar titik hasil
        // ScreenPointToLocalPointInRectangle bisa dipakai apa adanya.
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = Vector2.zero;

        _graphic = _quadGo.AddComponent<PolygonGraphic>();
        _graphic.color = _fillColor;
        _graphic.raycastTarget = false;
        return _graphic;
    }

    void DestroyQuad()
    {
        if (_quadGo == null) return;
        Destroy(_quadGo);
        _quadGo = null;
        _graphic = null;
    }
}
