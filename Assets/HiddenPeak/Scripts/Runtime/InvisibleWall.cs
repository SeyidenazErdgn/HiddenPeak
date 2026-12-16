using UnityEngine;

namespace HiddenPeak
{
    /// <summary>
    /// Görünmeyen taş duvar (topun üstünde yatay duran tavan). Normalde görünmez;
    /// top yaklaştıkça belirir, çarpma ve PERFECT anında kısa süre parlar.
    /// </summary>
    public class InvisibleWall : MonoBehaviour
    {
        public Renderer[] renderers;

        [Tooltip("Top duvara bu mesafeden (m) yakınsa duvar belirmeye başlar.")]
        public float revealDistance = 2.2f;
        [Tooltip("Yaklaşma sırasında en fazla görünürlük (0-1).")]
        [Range(0, 1)] public float maxRevealAlpha = 0.75f;
        [Tooltip("Çarpma/PERFECT parlamasının sönme süresi (sn).")]
        public float flashFadeTime = 1.1f;
        [ColorUsage(false, true)] public Color glowColor = new Color(0.6f, 0.8f, 1.6f);

        float height, reveal, revealTarget, flash, hint;
        MaterialPropertyBlock mpb;
        static readonly int AlphaId = Shader.PropertyToID("_Alpha");
        static readonly int RimId = Shader.PropertyToID("_RimColor");

        /// <summary>Duvarın alt yüzünün zeminden yüksekliği (m).</summary>
        public float Height => height;

        void Awake()
        {
            mpb = new MaterialPropertyBlock();
            if (renderers == null || renderers.Length == 0) renderers = GetComponentsInChildren<Renderer>();
            Push(0f, 0f);
        }

        public void SetHeight(float floorY, float h)
        {
            height = h;
            var p = transform.position;
            transform.position = new Vector3(p.x, floorY + h, p.z);
        }

        /// <summary>Topun üst noktası ile duvar arasındaki boşluğu verir; görünürlük buna göre ayarlanır.</summary>
        public void SetClearance(float clearance)
        {
            revealTarget = Mathf.Clamp01(1f - clearance / Mathf.Max(0.01f, revealDistance)) * maxRevealAlpha;
        }

        public void Hide() { revealTarget = 0f; reveal = 0f; flash = 0f; hint = 0f; Push(0f, 0f); }

        /// <summary>Duvar ipucu: duvar bu soluklukta sürekli görünür (0 = kapalı). Hide() kapatır.</summary>
        public void SetHint(float alpha) => hint = Mathf.Clamp01(alpha);
        public void Flash() => flash = 1f;

        /// <summary>Atıştan sonra duvarın gerçek yerini bir an gösterir (oyuncu ne kadar yaklaştığını görsün).</summary>
        public void Peek(float strength = 0.6f) => flash = Mathf.Max(flash, strength);

        void Update()
        {
            reveal = Mathf.MoveTowards(reveal, revealTarget, Time.deltaTime * 4f);
            flash = Mathf.Max(0f, flash - Time.deltaTime / Mathf.Max(0.05f, flashFadeTime));
            float a = Mathf.Max(hint, Mathf.Max(reveal, Mathf.SmoothStep(0f, 1f, flash)));
            Push(a, Mathf.Max(flash, reveal * 0.6f));
        }

        void Push(float alpha, float glow)
        {
            if (mpb == null) return;
            foreach (var r in renderers)
            {
                if (!r) continue;
                r.enabled = alpha > 0.005f;
                r.GetPropertyBlock(mpb);
                mpb.SetFloat(AlphaId, alpha);
                mpb.SetColor(RimId, glowColor * glow);
                r.SetPropertyBlock(mpb);
            }
        }
    }
}
