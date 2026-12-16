using UnityEngine;

namespace HiddenPeak
{
    /// <summary>Cihazda saklanan ayarlar ve kişisel rekor (PlayerPrefs).</summary>
    public static class GameSettings
    {
        const string KeySound = "HP_Sound";
        const string KeyVibration = "HP_Vibration";
        const string KeyShake = "HP_ScreenShake";
        const string KeyBest = "HP_BestTime";
        const string KeyTutorial = "HP_TutorialSeen";

        public static bool Sound
        {
            get => PlayerPrefs.GetInt(KeySound, 1) == 1;
            set { PlayerPrefs.SetInt(KeySound, value ? 1 : 0); PlayerPrefs.Save(); ApplySound(); }
        }

        public static bool Vibration
        {
            get => PlayerPrefs.GetInt(KeyVibration, 1) == 1;
            set { PlayerPrefs.SetInt(KeyVibration, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        public static bool ScreenShake
        {
            get => PlayerPrefs.GetInt(KeyShake, 1) == 1;
            set { PlayerPrefs.SetInt(KeyShake, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        public static bool TutorialSeen
        {
            get => PlayerPrefs.GetInt(KeyTutorial, 0) == 1;
            set { PlayerPrefs.SetInt(KeyTutorial, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        /// <summary>Level sistemi öncesinin tek rekoru (artık kullanılmıyor, eski kayıt silinmesin diye duruyor).</summary>
        public static float LegacyBestTime => PlayerPrefs.GetFloat(KeyBest, 0f);

        // --- Level ilerlemesi (level numarası 0'dan başlar) ---
        /// <summary>Levelde kazanılan en çok yıldız (0 = hiç bitirilmedi).</summary>
        public static int GetStars(int level) => PlayerPrefs.GetInt("HP_L" + level + "_Stars", 0);
        /// <summary>Leveldeki en iyi süre (0 = rekor yok).</summary>
        public static float GetBest(int level) => PlayerPrefs.GetFloat("HP_L" + level + "_Best", 0f);

        /// <summary>Sonucu kaydeder. Döner: yeni rekor mu?</summary>
        public static bool SaveResult(int level, float time, int stars)
        {
            float best = GetBest(level);
            bool record = best <= 0f || time < best;
            if (record) PlayerPrefs.SetFloat("HP_L" + level + "_Best", time);
            if (stars > GetStars(level)) PlayerPrefs.SetInt("HP_L" + level + "_Stars", stars);
            PlayerPrefs.Save();
            return record;
        }

        /// <summary>İlk level hep açık; sonrakiler bir önceki bitirilince açılır.</summary>
        public static bool IsUnlocked(int level) => level <= 0 || GetStars(level - 1) > 0;

        public static int TotalStars(int levelCount)
        {
            int s = 0;
            for (int i = 0; i < levelCount; i++) s += GetStars(i);
            return s;
        }

        public static void ApplySound() => AudioListener.volume = Sound ? 1f : 0f;

        /// <summary>Kısa, hafif titreşim. Cihaz desteklemiyorsa sessizce geçer.</summary>
        public static void Haptic(long milliseconds = 35)
        {
            if (!Vibration) return;
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator"))
                {
                    if (vibrator != null) vibrator.Call("vibrate", milliseconds);
                }
            }
            catch { Handheld.Vibrate(); }
#elif UNITY_IOS && !UNITY_EDITOR
            Handheld.Vibrate();
#endif
        }
    }
}
