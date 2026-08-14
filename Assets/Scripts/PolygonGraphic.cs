using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Menggambar poligon isi dari daftar titik (koordinat lokal canvas).
/// Warnanya diambil dari Graphic.color, termasuk alpha-nya, jadi transparansi
/// tinggal diatur lewat alpha warna itu.
/// </summary>
public class PolygonGraphic : MaskableGraphic
{
    Vector2[] _points;

    public void SetPoints(Vector2[] points)
    {
        _points = points;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        if (_points == null || _points.Length < 3) return;

        var c = color;
        for (int i = 0; i < _points.Length; i++)
        {
            vh.AddVert(new Vector3(_points[i].x, _points[i].y, 0f), c, Vector2.zero);
        }

        // Triangle fan dari titik pertama. Valid selama titiknya sudah diurutkan
        // mengelilingi titik tengah (lihat FingertipQuad), jadi poligonnya nggak
        // menyilang sendiri.
        for (int i = 1; i < _points.Length - 1; i++)
        {
            vh.AddTriangle(0, i, i + 1);
        }
    }
}
