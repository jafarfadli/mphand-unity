using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Indikator debug: nandain posisi ujung jempol & telunjuk kedua tangan (4 titik)
/// pakai HandInput.GetRightFingertips()/GetLeftFingertips().
/// Marker-nya dibikin otomatis saat runtime, jadi nggak perlu prefab.
/// </summary>
public class FingertipIndicators : MonoBehaviour
{
    [Tooltip("Canvas tempat marker digambar. Dicari otomatis kalau dikosongkan.")]
    [SerializeField] Canvas _canvas;

    [Tooltip("Diameter marker dalam pixel canvas.")]
    [SerializeField] float _dotSize = 36f;

    [Tooltip("Kalau true, marker cuma muncul saat jari terdeteksi terbuka. Kalau false, muncul selama tangan kedeteksi.")]
    [SerializeField] bool _onlyWhenFingerUp = true;

    [Tooltip("Tampilkan label nama titik + koordinat layarnya.")]
    [SerializeField] bool _showLabels = true;

    // 4 titik yang ditandai: jempol & telunjuk, kanan & kiri.
    // finger index: 0=jempol 1=telunjuk 2=tengah 3=manis 4=kelingking
    struct Target
    {
        public bool rightHand;
        public int finger;
        public string label;
        public Color color;
    }

    static readonly Target[] TARGETS =
    {
        new Target { rightHand = true,  finger = 0, label = "R-Jempol",   color = new Color(1f, 0.27f, 0.27f) },
        new Target { rightHand = true,  finger = 1, label = "R-Telunjuk", color = new Color(1f, 0.72f, 0.20f) },
        new Target { rightHand = false, finger = 0, label = "L-Jempol",   color = new Color(0.30f, 0.78f, 1f) },
        new Target { rightHand = false, finger = 1, label = "L-Telunjuk", color = new Color(0.45f, 1f, 0.55f) },
    };

    RectTransform _canvasRect;
    Camera _canvasCamera;
    RectTransform[] _markers;
    TextMeshProUGUI[] _labels;
    Sprite _ringSprite;

    void Start()
    {
        if (_canvas == null) _canvas = FindAnyObjectByType<Canvas>();
        if (_canvas == null)
        {
            Debug.LogError("[FingertipIndicators] Canvas nggak ketemu, indikator dimatikan.");
            enabled = false;
            return;
        }

        _canvas = _canvas.rootCanvas;
        _canvasRect = _canvas.GetComponent<RectTransform>();
        _canvasCamera = _canvas.worldCamera;

        _ringSprite = CreateRingSprite();
        BuildMarkers();
    }

    void BuildMarkers()
    {
        _markers = new RectTransform[TARGETS.Length];
        _labels = new TextMeshProUGUI[TARGETS.Length];

        for (int i = 0; i < TARGETS.Length; i++)
        {
            var go = new GameObject($"Fingertip Marker - {TARGETS[i].label}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var rt = (RectTransform)go.transform;
            rt.SetParent(_canvasRect, false);
            rt.sizeDelta = new Vector2(_dotSize, _dotSize);

            var img = go.GetComponent<Image>();
            img.sprite = _ringSprite;
            img.color = TARGETS[i].color;
            img.raycastTarget = false;

            if (_showLabels)
            {
                var labelGo = new GameObject("Label", typeof(RectTransform));
                var labelRt = (RectTransform)labelGo.transform;
                labelRt.SetParent(rt, false);
                labelRt.anchoredPosition = new Vector2(0f, _dotSize * 0.85f);
                labelRt.sizeDelta = new Vector2(260f, 30f);

                var text = labelGo.AddComponent<TextMeshProUGUI>();
                text.text = TARGETS[i].label;
                text.fontSize = 20f;
                text.color = TARGETS[i].color;
                text.alignment = TextAlignmentOptions.Center;
                text.raycastTarget = false;
                _labels[i] = text;
            }

            go.SetActive(false);
            _markers[i] = rt;
        }
    }

    void Update()
    {
        var hi = HandInput.Instance;
        if (hi == null || _markers == null) return;

        bool rightPresent = hi.IsRightPresent;
        bool leftPresent = hi.IsLeftPresent;

        Vector2[] rightTips = rightPresent ? hi.GetRightFingertips() : null;
        Vector2[] leftTips = leftPresent ? hi.GetLeftFingertips() : null;
        bool[] rightUp = rightPresent ? hi.GetRightHand() : null;
        bool[] leftUp = leftPresent ? hi.GetLeftHand() : null;

        for (int i = 0; i < TARGETS.Length; i++)
        {
            var t = TARGETS[i];
            bool present = t.rightHand ? rightPresent : leftPresent;
            var tips = t.rightHand ? rightTips : leftTips;
            var up = t.rightHand ? rightUp : leftUp;

            bool visible = present && tips != null && (!_onlyWhenFingerUp || (up != null && up[t.finger]));
            if (!visible)
            {
                if (_markers[i].gameObject.activeSelf) _markers[i].gameObject.SetActive(false);
                continue;
            }

            var screenPos = tips[t.finger];
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRect, screenPos, _canvasCamera, out var localPos))
            {
                if (_markers[i].gameObject.activeSelf) _markers[i].gameObject.SetActive(false);
                continue;
            }

            if (!_markers[i].gameObject.activeSelf) _markers[i].gameObject.SetActive(true);
            _markers[i].anchoredPosition = localPos;

            if (_labels[i] != null)
            {
                _labels[i].text = $"{t.label}\n({screenPos.x:F0}, {screenPos.y:F0})";
            }
        }
    }

    // Marker berbentuk cincin + titik kecil di tengah, biar ujung jarinya nggak ketutupan.
    static Sprite CreateRingSprite(int size = 64)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;

        float r = size * 0.5f;
        float ringOuter = r - 1f;
        float ringInner = r * 0.62f;
        float coreRadius = r * 0.16f;

        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = x + 0.5f - r;
                float dy = y + 0.5f - r;
                float d = Mathf.Sqrt(dx * dx + dy * dy);

                // cincin luar, tepinya dilembutkan 1px biar nggak jaggy
                float ring = Mathf.Clamp01(ringOuter - d) * Mathf.Clamp01(d - ringInner);
                float core = Mathf.Clamp01(coreRadius - d);
                float alpha = Mathf.Clamp01(Mathf.Max(ring, core));

                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
            }
        }

        tex.SetPixels32(pixels);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f));
    }
}
