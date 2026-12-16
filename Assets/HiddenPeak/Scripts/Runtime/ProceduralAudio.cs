using UnityEngine;

namespace HiddenPeak
{
    /// <summary>
    /// Ses efektleri kodla üretilir (dosya gerekmez): whoosh, splash, taş çarpması, ding,
    /// güç toplama tonu, tık ve bitiş melodisi. Gerçek ses dosyaları gelince clip alanlarına sürüklenebilir.
    /// </summary>
    public class ProceduralAudio : MonoBehaviour
    {
        [Range(0, 1)] public float volume = 0.8f;
        [Tooltip("Boşsa kodla üretilir.")] public AudioClip whoosh, splash, thud, ding, charge, click, win;

        AudioSource one, loop;
        const int SR = 44100;
        System.Random rng = new System.Random(5);

        void Awake()
        {
            one = gameObject.AddComponent<AudioSource>();
            one.playOnAwake = false;
            loop = gameObject.AddComponent<AudioSource>();
            loop.playOnAwake = false;
            loop.loop = true;
            if (!whoosh) whoosh = MakeWhoosh();
            if (!splash) splash = MakeSplash();
            if (!thud) thud = MakeThud();
            if (!ding) ding = MakeDing();
            if (!charge) charge = MakeCharge();
            if (!click) click = MakeClick();
            if (!win) win = MakeWin();
            loop.clip = charge;
            GameSettings.ApplySound();
        }

        public void Whoosh() => Play(whoosh, 0.7f);
        public void Splash() => Play(splash, 1f, Random.Range(0.92f, 1.08f));
        public void Thud() => Play(thud, 1f);
        public void Ding() => Play(ding, 0.8f);
        public void Click() => Play(click, 0.5f);
        public void Win() => Play(win, 0.8f);

        public void StartCharge() { loop.volume = volume * 0.35f; loop.pitch = 1f; if (!loop.isPlaying) loop.Play(); }
        public void SetCharge(float p) => loop.pitch = 1f + p * 1.3f;
        public void StopCharge() => loop.Stop();

        void Play(AudioClip c, float vol, float pitch = 1f)
        {
            if (!c) return;
            one.pitch = pitch;
            one.PlayOneShot(c, vol * volume);
        }

        float Noise() => (float)(rng.NextDouble() * 2.0 - 1.0);

        static AudioClip Clip(string name, float[] data)
        {
            var c = AudioClip.Create(name, data.Length, 1, SR, false);
            c.SetData(data, 0);
            return c;
        }

        AudioClip MakeWhoosh()
        {
            int n = (int)(SR * 0.42f); var d = new float[n]; float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                float cut = 0.02f + 0.25f * Mathf.Sin(t * Mathf.PI);
                lp += (Noise() - lp) * cut;
                float env = Mathf.Pow(Mathf.Sin(t * Mathf.PI), 2f);
                d[i] = lp * env * 1.6f;
            }
            return Clip("whoosh", d);
        }

        AudioClip MakeSplash()
        {
            int n = (int)(SR * 0.55f); var d = new float[n]; float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SR;
                lp += (Noise() - lp) * 0.35f;
                float v = lp * Mathf.Exp(-t * 9f) * 0.9f;
                v += Mathf.Sin(2 * Mathf.PI * (90f - 40f * t) * t) * Mathf.Exp(-t * 22f) * 0.6f;
                d[i] = v;
            }
            // küçük "blup" kabarcıkları
            for (int b = 0; b < 6; b++)
            {
                int start = (int)(SR * (0.02f + 0.06f * b + (float)rng.NextDouble() * 0.04f));
                float f0 = 700f + (float)rng.NextDouble() * 600f;
                int len = (int)(SR * 0.05f);
                for (int i = 0; i < len && start + i < n; i++)
                {
                    float t = (float)i / SR;
                    float f = f0 * (1f + 6f * t);
                    d[start + i] += Mathf.Sin(2 * Mathf.PI * f * t) * Mathf.Exp(-t * 70f) * 0.25f;
                }
            }
            return Clip("splash", d);
        }

        AudioClip MakeThud()
        {
            int n = (int)(SR * 0.4f); var d = new float[n]; float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SR;
                lp += (Noise() - lp) * 0.15f;
                float f = 70f * (1f + 1.5f * Mathf.Exp(-t * 30f));
                d[i] = Mathf.Sin(2 * Mathf.PI * f * t) * Mathf.Exp(-t * 11f) * 0.9f + lp * Mathf.Exp(-t * 35f) * 1.2f;
            }
            return Clip("thud", d);
        }

        AudioClip MakeDing()
        {
            int n = (int)(SR * 0.8f); var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SR;
                float env = Mathf.Min(1f, t / 0.005f) * Mathf.Exp(-t * 4.5f);
                d[i] = (Mathf.Sin(2 * Mathf.PI * 1568f * t) + 0.5f * Mathf.Sin(2 * Mathf.PI * 2349f * t) + 0.25f * Mathf.Sin(2 * Mathf.PI * 3136f * t)) * env * 0.4f;
            }
            return Clip("ding", d);
        }

        AudioClip MakeCharge()
        {
            int n = SR / 2; var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SR;
                d[i] = (Mathf.Sin(2 * Mathf.PI * 220f * t) * 0.6f + Mathf.Sin(2 * Mathf.PI * 440f * t) * 0.25f + Mathf.Sin(2 * Mathf.PI * 660f * t) * 0.1f) * 0.5f;
            }
            return Clip("charge", d);
        }

        AudioClip MakeClick()
        {
            int n = (int)(SR * 0.05f); var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SR;
                d[i] = Mathf.Sin(2 * Mathf.PI * 1200f * t) * Mathf.Exp(-t * 90f) * 0.5f;
            }
            return Clip("click", d);
        }

        AudioClip MakeWin()
        {
            float[] notes = { 523.25f, 659.25f, 783.99f, 1046.5f };
            int step = (int)(SR * 0.12f);
            int n = step * 3 + (int)(SR * 0.7f); var d = new float[n];
            for (int k = 0; k < notes.Length; k++)
                for (int i = 0; i + k * step < n; i++)
                {
                    float t = (float)i / SR;
                    float env = Mathf.Min(1f, t / 0.01f) * Mathf.Exp(-t * (k == 3 ? 3f : 8f));
                    d[i + k * step] += (Mathf.Sin(2 * Mathf.PI * notes[k] * t) + 0.3f * Mathf.Sin(4 * Mathf.PI * notes[k] * t)) * env * 0.3f;
                }
            return Clip("win", d);
        }
    }
}
