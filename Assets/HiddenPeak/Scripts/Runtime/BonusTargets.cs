using UnityEngine;

namespace HiddenPeak
{
    public enum BonusType { None, MegaRing, TimeCrystal }

    /// <summary>
    /// Bonus hedefler: arenanın boş bir yerinin üstünde havada asılı durur.
    /// Topu altına koyup içinden geçirirsen toplanır.
    ///  - Altın Halka: duvarın olabileceği yükseklikte → o atışta MEGA LEKE (risk: duvar halkadan alçaksa çarparsın).
    ///  - Zaman Kristali: alçakta → süreden saniye düşer.
    /// Birkaç atış içinde alınmazsa kaybolur.
    /// </summary>
    public class BonusTargets : MonoBehaviour
    {
        [Header("Prefab'lar (Blender)")]
        public GameObject ringPrefab;
        public GameObject crystalPrefab;
        [Tooltip("Yerde bonusun altını gösteren halka.")]
        public LineRenderer floorMarker;
        [Tooltip("Yerden bonusa uzanan ışık huzmesi.")]
        public LineRenderer beam;

        [Header("Belirme (playtest ile ayarlanacak)")]
        [Tooltip("Altın Halka çıkma olasılığı (bonus çıkacaksa). Gerisi Zaman Kristali.")]
        [Range(0f, 1f)] public float ringShare = 0.5f;
        [Tooltip("Bonus bu kadar atış içinde alınmazsa kaybolur.")]
        public int lifeShots = 3;
        [Tooltip("Top merkezi bonusun altındaki noktaya bu kadar yakınsa (m) içinden geçer.")]
        public float collectRadius = 0.7f;
        [Tooltip("Zaman Kristali'nin yüksekliği (m), en az / en çok.")]
        public Vector2 crystalHeight = new Vector2(2f, 4f);
        [Tooltip("Altın Halka yüksekliği levelin duvar aralığından seçilir; bu kadar (m) payla sınırlanır ki ulaşılabilir olsun.")]
        public float ringTopMargin = 1.5f;

        [Header("Ödüller")]
        [Tooltip("Zaman Kristali süreden kaç saniye düşer.")]
        public float timeBonusSeconds = 3f;
        [Tooltip("MEGA LEKE: boyanan alan kaç katına çıkar.")]
        public float megaAreaMultiplier = 2.5f;

        [Header("Görünüm")]
        public float spinSpeed = 70f;
        public float bobAmount = 0.15f;
        public Color ringColor = new Color(1f, 0.8f, 0.25f, 0.9f);
        public Color crystalColor = new Color(0.45f, 1f, 0.75f, 0.9f);

        public BonusType Type { get; private set; }
        public bool Active => Type != BonusType.None;
        public Vector3 Spot { get; private set; }   // yerdeki nokta (xz), y = zemin
        public float Height { get; private set; }   // zeminden yükseklik (top merkezi bu yüksekliği geçince alınır)

        GameObject item;
        int shotsLeft;
        float appearT, collectT = -1f;
        Vector3 collectPos;

        void Awake() { ShowGuides(false); }

        public void Clear()
        {
            if (item) Destroy(item);
            item = null;
            Type = BonusType.None;
            collectT = -1f;
            ShowGuides(false);
        }

        /// <summary>Her atış bitince çağrılır: süreyi azaltır, gerekirse yenisini çıkarır.</summary>
        public void AfterShot(float chance, LevelData level, PaintableArena arena, ArenaObstacles obstacles, float minR, float maxR, float ballRadius)
        {
            if (Active && --shotsLeft <= 0) Clear();
            if (Active || Random.value >= chance) return;
            Spawn(Random.value < ringShare ? BonusType.MegaRing : BonusType.TimeCrystal, level, arena, obstacles, minR, maxR, ballRadius);
        }

        public void Spawn(BonusType type, LevelData level, PaintableArena arena, ArenaObstacles obstacles, float minR, float maxR, float ballRadius)
        {
            Clear();
            // Boş (boyanmamış) bir yer ara; bulamazsa son adayı kullan.
            Vector3 best = arena.Center;
            for (int i = 0; i < 16; i++)
            {
                float a = Random.Range(0f, Mathf.PI * 2f);
                float r = Mathf.Sqrt(Random.Range(minR * minR, maxR * maxR));
                var p = arena.Center + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
                if (obstacles) p = obstacles.PushOut(p, ballRadius + 0.2f);
                best = p;
                if (!arena.IsPainted(p)) break;
            }
            Spot = new Vector3(best.x, arena.FloorY, best.z);
            if (type == BonusType.MegaRing)
            {
                float lo = level.minWallHeight, hi = Mathf.Max(lo, level.maxWallHeight - ringTopMargin);
                Height = Random.Range(lo, hi);
            }
            else Height = Random.Range(crystalHeight.x, crystalHeight.y);

            var prefab = type == BonusType.MegaRing ? ringPrefab : crystalPrefab;
            if (prefab) item = Instantiate(prefab, transform);
            Type = type;
            shotsLeft = Mathf.Max(1, lifeShots);
            appearT = 0f;
            ShowGuides(true);
            var col = type == BonusType.MegaRing ? ringColor : crystalColor;
            if (floorMarker) floorMarker.startColor = floorMarker.endColor = col;
            if (beam)
            {
                beam.startColor = new Color(col.r, col.g, col.b, 0.35f);
                beam.endColor = new Color(col.r, col.g, col.b, 0f);
            }
        }

        /// <summary>Top merkezi bu karede prevH'den curH'ye çıktı (zeminden). Bonusu geçtiyse toplar.</summary>
        public BonusType TryCollect(Vector3 ballXZ, float prevH, float curH)
        {
            if (!Active || collectT >= 0f) return BonusType.None;
            var d = new Vector2(ballXZ.x - Spot.x, ballXZ.z - Spot.z);
            if (d.sqrMagnitude > collectRadius * collectRadius) return BonusType.None;
            if (!(prevH < Height && curH >= Height)) return BonusType.None;
            var t = Type;
            collectT = 0f;
            collectPos = item ? item.transform.position : Spot + Vector3.up * Height;
            ShowGuides(false);
            return t;
        }

        /// <summary>Top bonusun altında mı (yerleştirirken ipucu için)?</summary>
        public bool IsUnder(Vector3 ballXZ)
        {
            if (!Active) return false;
            var d = new Vector2(ballXZ.x - Spot.x, ballXZ.z - Spot.z);
            return d.sqrMagnitude <= collectRadius * collectRadius;
        }

        void Update()
        {
            if (!Active) return;
            float dt = Time.deltaTime;
            if (collectT >= 0f)
            {
                // Toplanınca büyüyüp kaybolur
                collectT += dt;
                float k = collectT / 0.35f;
                if (item)
                {
                    item.transform.position = collectPos + Vector3.up * k * 0.6f;
                    item.transform.localScale = BaseScale() * (1f + k * 1.2f);
                    item.transform.Rotate(0f, spinSpeed * 6f * dt, 0f, Space.World);
                }
                if (k >= 1f) Clear();
                return;
            }
            appearT = Mathf.Min(1f, appearT + dt / 0.35f);
            float pop = appearT < 1f ? 1f + Mathf.Sin(appearT * Mathf.PI) * 0.35f : 1f;
            // Son atışta yanıp söner
            bool lastShot = shotsLeft <= 1;
            float blink = lastShot ? (Mathf.Repeat(Time.time * 3f, 1f) < 0.5f ? 1f : 0.55f) : 1f;
            if (item)
            {
                float bob = Mathf.Sin(Time.time * 2.2f) * bobAmount;
                item.transform.position = Spot + Vector3.up * (Height + bob);
                item.transform.localScale = BaseScale() * appearT * pop * (lastShot ? Mathf.Lerp(0.85f, 1f, blink) : 1f);
                // Halka hafif eğik dursun ki hem üstten hem yandan görünsün
                float tilt = Type == BonusType.MegaRing ? 22f : 0f;
                item.transform.rotation = Quaternion.Euler(0f, Time.time * spinSpeed, 0f) * Quaternion.Euler(tilt, 0f, 0f);
            }
            if (floorMarker && floorMarker.enabled)
            {
                int n = floorMarker.positionCount;
                float r = collectRadius * (0.92f + 0.08f * Mathf.Sin(Time.time * 4f));
                for (int i = 0; i < n; i++)
                {
                    float a = i * Mathf.PI * 2f / n;
                    floorMarker.SetPosition(i, Spot + new Vector3(Mathf.Cos(a) * r, 0.045f, Mathf.Sin(a) * r));
                }
                var c = floorMarker.startColor; c.a = 0.9f * blink; floorMarker.startColor = floorMarker.endColor = c;
            }
            if (beam && beam.enabled)
            {
                beam.SetPosition(0, Spot + Vector3.up * 0.05f);
                beam.SetPosition(1, Spot + Vector3.up * Height);
            }
        }

        Vector3 BaseScale()
        {
            var prefab = Type == BonusType.MegaRing ? ringPrefab : crystalPrefab;
            return prefab ? prefab.transform.localScale : Vector3.one;
        }

        void ShowGuides(bool show)
        {
            if (floorMarker) floorMarker.enabled = show;
            if (beam) beam.enabled = show;
        }
    }
}
