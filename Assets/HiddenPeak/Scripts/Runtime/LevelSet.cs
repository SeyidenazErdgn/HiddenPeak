using System;
using System.Collections.Generic;
using UnityEngine;

namespace HiddenPeak
{
    /// <summary>Tek bir levelin ayarları. Tüm değerler playtest ile ayarlanacak.</summary>
    [Serializable]
    public class LevelData
    {
        [InspectorName("Ad")] [Tooltip("Level seçim ekranında ve oyunda görünen ad.")]
        public string name = "Yeni Level";

        [Header("Duvar")]
        [InspectorName("En Alçak Duvar (m)")] [Tooltip("Görünmeyen duvarın alt yüzünün zeminden en düşük yüksekliği.")]
        public float minWallHeight = 4f;
        [InspectorName("En Yüksek Duvar (m)")] [Tooltip("Görünmeyen duvarın alt yüzünün zeminden en yüksek yüksekliği.")]
        public float maxWallHeight = 12f;
        [InspectorName("PERFECT Eşiği (m)")] [Tooltip("Top ile duvar arasındaki boşluk bundan küçükse PERFECT.")]
        public float perfectDistance = 1.2f;
        [InspectorName("Duvar İpucu")] [Tooltip("Açıksa nişan alırken duvar soluk şekilde görünür (ilk levellerde öğretmek için).")]
        public bool showWallHint;

        [Header("Güç")]
        [InspectorName("Güç Dolma Süresi (sn)")] [Tooltip("Gücün %0'dan %100'e dolma süresi. Kısa = daha zor.")]
        public float chargeTime = 1.3f;

        [Header("Engeller")]
        [InspectorName("Taş Sütunlar (x, z, yarıçap)")]
        [Tooltip("Arenadaki taş sütunlar. x,z: merkeze göre konum (m, arena yarıçapı 5). Üçüncü değer: sütun yarıçapı (m). Sütunun altı boyanmaz ve yüzdeye sayılmaz; top sütunun içine konamaz.")]
        public Vector3[] pillars = new Vector3[0];

        [Header("Bonus")]
        [InspectorName("Bonus Olasılığı")] [Tooltip("Her atıştan sonra (arenada bonus yoksa) yeni bonus çıkma olasılığı. 0 = bu levelde bonus yok.")]
        [Range(0f, 1f)] public float bonusChance = 0.35f;

        [Header("Görünüm")]
        [InspectorName("Gökyüzü / Sis Rengi")]
        public Color skyColor = new Color(0.13f, 0.08f, 0.26f);

        [Header("Yıldızlar")]
        [InspectorName("3 Yıldız Süresi (sn)")] [Tooltip("Bu sürede veya daha kısa sürede bitirirsen 3 yıldız.")]
        public float threeStarTime = 80f;
        [InspectorName("2 Yıldız Süresi (sn)")] [Tooltip("Bu sürede veya daha kısa sürede bitirirsen 2 yıldız. Bitirmek her zaman en az 1 yıldız.")]
        public float twoStarTime = 130f;

        public int StarsFor(float time) => time <= threeStarTime ? 3 : time <= twoStarTime ? 2 : 1;
    }

    /// <summary>
    /// Levellerin listesi. Asset: Assets/HiddenPeak/Data/Levels.asset (Inspector'dan düzenlenir).
    /// Level eklemek için listeye eleman ekle; sıra = oynanış sırası.
    /// </summary>
    [CreateAssetMenu(menuName = "Hidden Peak/Level Listesi", fileName = "Levels")]
    public class LevelSet : ScriptableObject
    {
        public List<LevelData> levels = new List<LevelData>();

        public int Count => levels.Count;
        public LevelData this[int i] => levels[Mathf.Clamp(i, 0, levels.Count - 1)];

        static readonly Color Purple = new Color(0.13f, 0.08f, 0.26f);
        static readonly Color Navy = new Color(0.06f, 0.08f, 0.24f);
        static readonly Color Teal = new Color(0.04f, 0.15f, 0.20f);
        static readonly Color Plum = new Color(0.22f, 0.06f, 0.20f);
        static readonly Color Dusk = new Color(0.24f, 0.10f, 0.12f);
        static readonly Color Night = new Color(0.05f, 0.04f, 0.10f);

        static Vector3[] Ring(int count, float r, float pillarRadius, float startDeg, bool center = false, float centerRadius = 0.7f)
        {
            var list = new List<Vector3>();
            if (center) list.Add(new Vector3(0f, 0f, centerRadius));
            for (int i = 0; i < count; i++)
            {
                float a = (startDeg + 360f * i / count) * Mathf.Deg2Rad;
                list.Add(new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, pillarRadius));
            }
            return list.ToArray();
        }

        /// <summary>Varsayılan 10 level (tahmini değerler, playtest ile ayarlanacak).</summary>
        public void FillDefaults()
        {
            levels = new List<LevelData>
            {
                new LevelData { name = "İlk Adım",     bonusChance = 0.3f, minWallHeight = 7f, maxWallHeight = 12f, perfectDistance = 1.5f, showWallHint = true,  chargeTime = 1.4f, skyColor = Purple, threeStarTime = 75f,  twoStarTime = 120f },
                new LevelData { name = "Isınma",       minWallHeight = 5f, maxWallHeight = 12f, perfectDistance = 1.3f, showWallHint = true,  chargeTime = 1.3f, skyColor = Navy,   threeStarTime = 80f,  twoStarTime = 130f },
                new LevelData { name = "Gizli Duvar",  minWallHeight = 4f, maxWallHeight = 12f, perfectDistance = 1.2f, chargeTime = 1.3f, skyColor = Purple, threeStarTime = 90f,  twoStarTime = 140f },
                new LevelData { name = "Taş Bahçe",    minWallHeight = 4f, maxWallHeight = 12f, perfectDistance = 1.2f, chargeTime = 1.3f, skyColor = Teal,
                                pillars = new[] { new Vector3(2.2f, 1.3f, 0.6f), new Vector3(-2.1f, -1.5f, 0.6f) }, threeStarTime = 85f, twoStarTime = 135f },
                new LevelData { name = "Alçak Tavan",  minWallHeight = 3f, maxWallHeight = 9f,  perfectDistance = 1.0f, chargeTime = 1.3f, skyColor = Plum,   threeStarTime = 110f, twoStarTime = 170f },
                new LevelData { name = "Hızlı El",     minWallHeight = 4f, maxWallHeight = 12f, perfectDistance = 1.2f, chargeTime = 0.95f, skyColor = Navy,
                                pillars = Ring(3, 2.6f, 0.55f, 90f), threeStarTime = 95f, twoStarTime = 150f },
                new LevelData { name = "Sütunlar",     minWallHeight = 4f, maxWallHeight = 12f, perfectDistance = 1.1f, chargeTime = 1.2f, skyColor = Teal,
                                pillars = Ring(5, 2.9f, 0.5f, 18f), threeStarTime = 95f, twoStarTime = 150f },
                new LevelData { name = "İnce Ayar",    minWallHeight = 3f, maxWallHeight = 13f, perfectDistance = 0.8f, chargeTime = 1.2f, skyColor = Dusk,   threeStarTime = 110f, twoStarTime = 170f },
                new LevelData { name = "Fırtına",      minWallHeight = 3f, maxWallHeight = 11f, perfectDistance = 1.0f, chargeTime = 0.85f, skyColor = Plum,
                                pillars = Ring(3, 3.3f, 0.5f, 30f, true, 0.8f), threeStarTime = 115f, twoStarTime = 175f },
                new LevelData { name = "Zirve",        minWallHeight = 3f, maxWallHeight = 12f, perfectDistance = 0.8f, chargeTime = 0.8f, skyColor = Night,
                                pillars = Ring(5, 3.0f, 0.5f, 36f, true, 0.7f), threeStarTime = 125f, twoStarTime = 190f },
            };
        }

        public static LevelSet CreateDefault()
        {
            var s = CreateInstance<LevelSet>();
            s.FillDefaults();
            return s;
        }
    }
}
