using System.Collections;
using UnityEngine;

namespace HiddenPeak
{
    /// <summary>
    /// Top yere düşünce "boya sıçradı" efekti: Blender'da yapılan PaintSplat modelinin
    /// 'Spread' shape key'i 0→100 oynatılır (leke açılır), etrafa damlacıklar saçılır.
    /// Duvara çarpınca toz/taş kırıntısı çıkarır.
    /// </summary>
    public class PaintSplash : MonoBehaviour
    {
        [Tooltip("Blender'dan gelen PaintSplat prefab'ı (SkinnedMeshRenderer + 'Spread' blendshape).")]
        public GameObject splatPrefab;
        [Tooltip("Damlacık ve toz için malzeme (HiddenPeak/SoftParticle).")]
        public Material particleMaterial;

        [Header("Leke")]
        [Tooltip("Lekenin açılma süresi (sn).")]
        public float splatGrowTime = 0.28f;
        [Tooltip("Leke açıldıktan sonra bekleme (sn). Bu sırada zemin boyası altında yayılır.")]
        public float splatHoldTime = 0.6f;
        public float splatFadeTime = 0.5f;
        public float splatScale = 1f;
        [Tooltip("PERFECT'te leke bu kadar büyür.")]
        public float perfectScale = 1.45f;

        [Header("Damlacıklar")]
        public int dropletCount = 26;
        public Vector2 dropletSpeed = new Vector2(3f, 7.5f);
        public Vector2 dropletSize = new Vector2(0.07f, 0.2f);

        ParticleSystem droplets, dust;
        static readonly int ColorId = Shader.PropertyToID("_BaseColor");
        static readonly int AlphaId = Shader.PropertyToID("_Alpha");

        void Awake()
        {
            droplets = CreateSystem("Damlaciklar", true);
            dust = CreateSystem("Toz", false);
        }

        /// <summary>
        /// Blender modelinin açılmış ('Spread') halinin üçgenleri, yerel (x,z) düzleminde.
        /// Zemine basılan boya şekli bununla birebir aynı olur.
        /// </summary>
        public Vector2[] GetStampTriangles()
        {
            if (!splatPrefab) return null;
            var smr = splatPrefab.GetComponentInChildren<SkinnedMeshRenderer>();
            if (!smr || !smr.sharedMesh) return null;
            var mesh = smr.sharedMesh;
            if (!mesh.isReadable)
            {
                Debug.LogWarning("[HiddenPeak] PaintSplat modelinde Read/Write kapalı; yuvarlak leke kullanılacak. 'Hidden Peak/Sahneyi Kur' çalıştırın.");
                return null;
            }
            var verts = mesh.vertices;
            if (mesh.blendShapeCount > 0)
            {
                int frame = mesh.GetBlendShapeFrameCount(0) - 1;
                var delta = new Vector3[verts.Length];
                mesh.GetBlendShapeFrameVertices(0, frame, delta, null, null);
                float w = 100f / Mathf.Max(0.0001f, mesh.GetBlendShapeFrameWeight(0, frame));
                for (int i = 0; i < verts.Length; i++) verts[i] += delta[i] * w;
            }
            float s = Mathf.Abs(smr.transform.lossyScale.x);
            var tris = mesh.triangles;
            var result = new Vector2[tris.Length];
            for (int i = 0; i < tris.Length; i++)
            {
                var v = verts[tris[i]] * s;
                result[i] = new Vector2(v.x, v.z);
            }
            return result;
        }

        ParticleSystem CreateSystem(string n, bool liquid)
        {
            var go = new GameObject(n);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 300;
            main.startLifetime = liquid ? new ParticleSystem.MinMaxCurve(0.5f, 0.9f) : new ParticleSystem.MinMaxCurve(0.5f, 1.0f);
            main.startSpeed = liquid ? new ParticleSystem.MinMaxCurve(dropletSpeed.x, dropletSpeed.y) : new ParticleSystem.MinMaxCurve(0.6f, 2.2f);
            main.startSize = liquid ? new ParticleSystem.MinMaxCurve(dropletSize.x, dropletSize.y) : new ParticleSystem.MinMaxCurve(0.2f, 0.5f);
            main.gravityModifier = liquid ? 1.8f : 0.4f;
            var emission = ps.emission; emission.enabled = false;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Hemisphere;
            shape.radius = 0.2f;
            shape.rotation = new Vector3(-90f, 0f, 0f);
            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, liquid ? 0.5f : 0f));
            if (!liquid)
            {
                var col = ps.colorOverLifetime;
                col.enabled = true;
                var g = new Gradient();
                g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                          new[] { new GradientAlphaKey(0.8f, 0f), new GradientAlphaKey(0f, 1f) });
                col.color = g;
            }
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = particleMaterial;
            if (liquid)
            {
                r.renderMode = ParticleSystemRenderMode.Stretch;
                r.velocityScale = 0.06f;
                r.lengthScale = 1.2f;
            }
            return ps;
        }

        /// <summary>Sıçrama: leke modeli verilen ölçek/yön/aynalamayla açılır (zemine basılan şekille aynı).</summary>
        public void Splash(Vector3 floorPos, Color color, float scale, float rotationDeg, bool mirror, bool perfect)
        {
            if (splatPrefab) StartCoroutine(SplatRoutine(floorPos, color, scale, rotationDeg, mirror));
            int count = Mathf.RoundToInt(dropletCount * Mathf.Clamp(scale, 0.6f, 2.5f) * (perfect ? 1.5f : 1f));
            Emit(droplets, floorPos + Vector3.up * 0.1f, color, count);
        }

        /// <summary>Rastgele yön ve boyutta sıçrama (kutlama vb. için, zemine boya basmaz).</summary>
        public void Splash(Vector3 floorPos, Color color, bool perfect) =>
            Splash(floorPos, color, splatScale * (perfect ? perfectScale : 1f) * Random.Range(0.9f, 1.1f), Random.Range(0f, 360f), Random.value < 0.5f, perfect);

        public void Puff(Vector3 pos, Color color, int count = 14) => Emit(dust, pos, color, count);

        static void Emit(ParticleSystem ps, Vector3 pos, Color color, int count)
        {
            if (!ps) return;
            ps.transform.position = pos;
            var ep = new ParticleSystem.EmitParams { startColor = color, applyShapeToPosition = true };
            ps.Emit(ep, count);
        }

        IEnumerator SplatRoutine(Vector3 pos, Color color, float scale, float rotationDeg, bool mirror)
        {
            var go = Instantiate(splatPrefab, pos + Vector3.up * 0.02f, Quaternion.Euler(0f, rotationDeg, 0f));
            var ls = go.transform.localScale * scale;
            if (mirror) ls.x = -ls.x;
            go.transform.localScale = ls;
            var smr = go.GetComponentInChildren<SkinnedMeshRenderer>();
            var rends = go.GetComponentsInChildren<Renderer>();
            var mpb = new MaterialPropertyBlock();
            void Set(float alpha)
            {
                foreach (var r in rends)
                {
                    r.GetPropertyBlock(mpb);
                    mpb.SetColor(ColorId, color);
                    mpb.SetFloat(AlphaId, alpha);
                    r.SetPropertyBlock(mpb);
                }
            }
            Set(1f);
            float t = 0f;
            while (t < splatGrowTime)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / splatGrowTime);
                // easeOutBack: hafif taşma, sıvı gibi "şlap" hissi
                const float c1 = 1.70158f, c3 = c1 + 1f;
                float e = 1f + c3 * Mathf.Pow(k - 1f, 3f) + c1 * Mathf.Pow(k - 1f, 2f);
                if (smr) smr.SetBlendShapeWeight(0, e * 100f);
                yield return null;
            }
            if (smr) smr.SetBlendShapeWeight(0, 100f);
            yield return new WaitForSeconds(splatHoldTime);
            t = 0f;
            while (t < splatFadeTime)
            {
                t += Time.deltaTime;
                Set(1f - Mathf.Clamp01(t / splatFadeTime));
                yield return null;
            }
            Destroy(go);
        }
    }
}
