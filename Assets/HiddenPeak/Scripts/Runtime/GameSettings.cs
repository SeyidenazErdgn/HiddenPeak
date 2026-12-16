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

        /// <summary>0 = henüz rekor yok.</summary>
        public static float BestTime
        {
            get => PlayerPrefs.GetFloat(KeyBest, 0f);
            set { PlayerPrefs.SetFloat(KeyBest, value); PlayerPrefs.Save(); }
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
