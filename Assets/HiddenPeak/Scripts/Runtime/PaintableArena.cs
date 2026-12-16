using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace HiddenPeak
{
    /// <summary>
    /// Dairesel zemini boyar. Her atışta Blender'daki PaintSplat modelinin açılmış ('Spread') şekli,
    /// topun düştüğü yere aynen basılır (kollar ve etrafa saçılan damlalar dahil). Boya düştüğü
    /// noktadan dışa doğru akarak yayılır. Yüzde, gerçekten boyanmış piksel oranıdır.
    /// </summary>
    [RequireComponent(typeof(Renderer))]
    public class PaintableArena : MonoBehaviour
    {
        [Tooltip("Boyanabilir diskin yarıçapı (dünya biriminde, metre).")]
        public float radius = 5f;
        [Tooltip("Boya dokusunun çözünürlüğü. Büyük = keskin leke kenarı ama mobilde yavaş.")]
        public int textureSize = 384;
        [Tooltip("Yayılan boyanın ön kenar yumuşaklığı (m). Büyük = daha akışkan görünüm.")]
        public float spreadSoftness = 0.4f;

        Texture2D tex;
        Color32[] pixels;
        Vector2[] pxPos;
        bool[] valid;       // boyanabilir piksel (kenarda biraz taşma payıyla)
        bool[] inArena;     // yüzdeye sayılan piksel
        bool[] painted;
        int[] stampMark;
        int stampId;
        int arenaPixelCount, paintedCount;
        Renderer rend;
        MaterialPropertyBlock mpb;
        Vector2[] stampTris; // sıçrama şeklinin üçgenleri (yerel x,z; 1 birim ölçekte)
        Vector3[] blockers;  // sütunlar (x, z, yarıçap)

        public float Percent => arenaPixelCount > 0 ? paintedCount * 100f / arenaPixelCount : 0f;
        public bool IsComplete => paintedCount >= arenaPixelCount;
        public Vector3 Center => transform.position;
        public float FloorY => transform.position.y;

        void Awake() => Init();

        /// <summary>Zemine basılacak lekenin şekli (PaintSplash, Blender modelinden verir).</summary>
        public void SetStampShape(Vector2[] triangles) => stampTris = triangles;

        void Init()
        {
            if (tex != null) return;
            rend = GetComponent<Renderer>();
            mpb = new MaterialPropertyBlock();
            int n = textureSize;
            tex = new Texture2D(n, n, TextureFormat.RGBA32, false, false)
            {
                name = "ArenaPaint",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            pixels = new Color32[n * n];
            pxPos = new Vector2[n * n];
            valid = new bool[n * n];
            inArena = new bool[n * n];
            painted = new bool[n * n];
            stampMark = new int[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                    pxPos[y * n + x] = new Vector2((x + 0.5f) / n - 0.5f, (y + 0.5f) / n - 0.5f) * (2f * radius);
            ComputeMask();
            ResetPaint();
        }

        /// <summary>Boyanabilir alanı hesaplar: disk, eksi sütunların altı.</summary>
        void ComputeMask()
        {
            float px = 2f * radius / textureSize;
            arenaPixelCount = 0;
            for (int i = 0; i < pxPos.Length; i++)
            {
                var p = pxPos[i];
                float r = p.magnitude;
                bool blocked = false;
                if (blockers != null)
                    foreach (var b in blockers)
                        if ((p - new Vector2(b.x, b.y)).sqrMagnitude <= b.z * b.z) { blocked = true; break; }
                valid[i] = !blocked && r <= radius + 2f * px;
                inArena[i] = !blocked && r <= radius;
                if (inArena[i]) arenaPixelCount++;
            }
        }

        /// <summary>
        /// Level engelleri: (x, z, yarıçap) merkeze göre. Altları boyanmaz, yüzdeye sayılmaz.
        /// Boyayı da sıfırlar.
        /// </summary>
        public void SetBlockers(Vector3[] pillars)
        {
            blockers = pillars;
            Init();
            ComputeMask();
            ResetPaint();
        }

        public void ResetPaint()
        {
            Init();
            for (int i = 0; i < pixels.Length; i++) { pixels[i] = new Color32(0, 0, 0, 0); painted[i] = false; }
            paintedCount = 0;
            tex.SetPixels32(pixels);
            tex.Apply(false);
            rend.GetPropertyBlock(mpb);
            mpb.SetTexture("_PaintTex", tex);
            mpb.SetVector("_ArenaCenter", Center);
            mpb.SetFloat("_ArenaRadius", radius);
            rend.SetPropertyBlock(mpb);
        }

        int PixelIndex(Vector2 rel, out int x, out int y)
        {
            int n = textureSize;
            x = Mathf.FloorToInt((rel.x / (2f * radius) + 0.5f) * n);
            y = Mathf.FloorToInt((rel.y / (2f * radius) + 0.5f) * n);
            return y * n + x;
        }

        /// <summary>Leke şeklinin kapladığı pikselleri bulur (üçgenleri doku ızgarasına tarar).</summary>
        List<int> RasterizeStamp(Vector2 land, float scale, float rotationDeg, bool mirror)
        {
            var result = new List<int>(8192);
            int n = textureSize;
            if (stampTris == null || stampTris.Length < 3)
            {
                // Yedek: şekil yoksa yuvarlak leke (yarıçap ≈ lekenin ortalama boyu).
                float rr = 1.6f * scale;
                for (int i = 0; i < pxPos.Length; i++)
                    if (valid[i] && (pxPos[i] - land).sqrMagnitude <= rr * rr) result.Add(i);
                return result;
            }
            stampId++;
            float cs = Mathf.Cos(-rotationDeg * Mathf.Deg2Rad), sn = Mathf.Sin(-rotationDeg * Mathf.Deg2Rad);
            float cell = 2f * radius / n;
            var tri = new Vector2[3];
            for (int t = 0; t + 2 < stampTris.Length; t += 3)
            {
                for (int k = 0; k < 3; k++)
                {
                    var v = stampTris[t + k];
                    if (mirror) v.x = -v.x;
                    v *= scale;
                    // Unity'de Y ekseni etrafında dönüş: (x,z) düzleminde -açı
                    tri[k] = land + new Vector2(v.x * cs - v.y * sn, v.x * sn + v.y * cs);
                }
                float minX = Mathf.Min(tri[0].x, Mathf.Min(tri[1].x, tri[2].x));
                float maxX = Mathf.Max(tri[0].x, Mathf.Max(tri[1].x, tri[2].x));
                float minY = Mathf.Min(tri[0].y, Mathf.Min(tri[1].y, tri[2].y));
                float maxY = Mathf.Max(tri[0].y, Mathf.Max(tri[1].y, tri[2].y));
                PixelIndex(new Vector2(minX - cell, minY - cell), out int x0, out int y0);
                PixelIndex(new Vector2(maxX + cell, maxY + cell), out int x1, out int y1);
                x0 = Mathf.Max(0, x0); y0 = Mathf.Max(0, y0);
                x1 = Mathf.Min(n - 1, x1); y1 = Mathf.Min(n - 1, y1);
                if (x0 > x1 || y0 > y1) continue;
                float area = Edge(tri[0], tri[1], tri[2]);
                if (Mathf.Abs(area) < 1e-6f) continue;
                // Kenarlara yarım piksel pay: ince kollar ve küçük damlalar kopmasın.
                // Edge() değeri = kenar uzunluğu × noktanın kenara uzaklığı.
                float pad0 = cell * 0.5f * (tri[2] - tri[1]).magnitude;
                float pad1 = cell * 0.5f * (tri[0] - tri[2]).magnitude;
                float pad2 = cell * 0.5f * (tri[1] - tri[0]).magnitude;
                float sign = area < 0f ? -1f : 1f;
                for (int y = y0; y <= y1; y++)
                    for (int x = x0; x <= x1; x++)
                    {
                        int i = y * n + x;
                        if (!valid[i] || stampMark[i] == stampId) continue;
                        var p = pxPos[i];
                        float w0 = sign * Edge(tri[1], tri[2], p), w1 = sign * Edge(tri[2], tri[0], p), w2 = sign * Edge(tri[0], tri[1], p);
                        if (w0 >= -pad0 && w1 >= -pad1 && w2 >= -pad2)
                        {
                            stampMark[i] = stampId;
                            result.Add(i);
                        }
                    }
            }
            return result;
        }

        /// <summary>Bu dünya noktası boyalı mı (ya da boyanamaz mı)?</summary>
        public bool IsPainted(Vector3 world)
        {
            Init();
            var rel = new Vector2(world.x - Center.x, world.z - Center.z);
            int i = PixelIndex(rel, out int x, out int y);
            if (x < 0 || y < 0 || x >= textureSize || y >= textureSize) return true;
            return painted[i] || !inArena[i];
        }

        static float Edge(Vector2 a, Vector2 b, Vector2 p) => (b.x - a.x) * (p.y - a.y) - (b.y - a.y) * (p.x - a.x);

        /// <summary>Lekeyi topun düştüğü noktadan dışa doğru akıtarak boyar.</summary>
        public IEnumerator Paint(Vector3 landingWorld, float scale, float rotationDeg, bool mirror, Color color, float duration)
        {
            Init();
            var c = Center;
            var land = new Vector2(landingWorld.x - c.x, landingWorld.z - c.z);
            var idx = RasterizeStamp(land, scale, rotationDeg, mirror);
            yield return Spread(idx, land, color, duration);
        }

        /// <summary>Kalan boşlukları merkezden dışa doğru tek seferde doldurur (otomatik tamamlama).</summary>
        public IEnumerator FillRemaining(Color color, float duration)
        {
            var idx = new List<int>();
            for (int i = 0; i < pixels.Length; i++)
                if (valid[i] && !painted[i]) idx.Add(i);
            yield return Spread(idx, Vector2.zero, color, duration);
        }

        IEnumerator Spread(List<int> idx, Vector2 origin, Color color, float duration)
        {
            var dist = new float[idx.Count];
            var orig = new Color32[idx.Count];
            float maxD = 0f;
            for (int j = 0; j < idx.Count; j++)
            {
                dist[j] = (pxPos[idx[j]] - origin).magnitude;
                if (dist[j] > maxD) maxD = dist[j];
                orig[j] = pixels[idx[j]];
            }
            Color32 nc = color; nc.a = 255;
            float soft = Mathf.Max(0.05f, spreadSoftness);
            maxD += soft;

            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                float k = 1f - Mathf.Pow(1f - Mathf.Clamp01(t / duration), 3f);
                float front = maxD * k;
                for (int j = 0; j < idx.Count; j++)
                {
                    float cov = (front - dist[j]) / soft;
                    if (cov <= 0f) continue;
                    if (cov > 1f) cov = 1f;
                    var o = orig[j];
                    byte a = (byte)Mathf.Max(o.a, cov * 255f);
                    pixels[idx[j]] = new Color32(
                        (byte)(o.r + (nc.r - o.r) * cov),
                        (byte)(o.g + (nc.g - o.g) * cov),
                        (byte)(o.b + (nc.b - o.b) * cov), a);
                }
                tex.SetPixels32(pixels);
                tex.Apply(false);
                yield return null;
            }

            for (int j = 0; j < idx.Count; j++)
            {
                int i = idx[j];
                pixels[i] = nc;
                if (!painted[i]) { painted[i] = true; if (inArena[i]) paintedCount++; }
            }
            tex.SetPixels32(pixels);
            tex.Apply(false);
        }
    }
}
