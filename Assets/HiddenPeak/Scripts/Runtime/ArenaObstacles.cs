using System.Collections.Generic;
using UnityEngine;

namespace HiddenPeak
{
    /// <summary>
    /// Levelin taş sütunlarını arenaya dizer (Blender: Pillar.fbx) ve topu sütunların içinden dışarı iter.
    /// </summary>
    public class ArenaObstacles : MonoBehaviour
    {
        [Tooltip("Taş sütun prefab'ı (taban yarıçapı 1 m; istenen yarıçapla ölçeklenir).")]
        public GameObject pillarPrefab;
        [Tooltip("Sütunlar levele girerken yerden bu sürede yükselir (sn).")]
        public float riseTime = 0.45f;

        readonly List<Transform> spawned = new List<Transform>();
        Vector3[] current = new Vector3[0];
        Vector3 center;
        float floorY, riseT;

        public Vector3[] Pillars => current;

        public void Build(Vector3[] pillars, Vector3 arenaCenter, float arenaFloorY)
        {
            foreach (var t in spawned) if (t) Destroy(t.gameObject);
            spawned.Clear();
            current = pillars ?? new Vector3[0];
            center = arenaCenter;
            floorY = arenaFloorY;
            if (!pillarPrefab) return;
            foreach (var p in current)
            {
                var go = Instantiate(pillarPrefab, transform);
                go.name = "Sutun";
                // Her sütun biraz farklı dursun.
                go.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
                spawned.Add(go.transform);
            }
            riseT = 0f;
            Place(0f);
        }

        void Update()
        {
            if (riseT >= 1f || spawned.Count == 0) return;
            riseT = Mathf.Min(1f, riseT + Time.deltaTime / Mathf.Max(0.01f, riseTime));
            Place(riseT);
        }

        void Place(float k)
        {
            // hafif taşmalı yükselme (easeOutBack)
            float c = 1.7f, x = k - 1f;
            float e = 1f + (c + 1f) * x * x * x + c * x * x;
            for (int i = 0; i < spawned.Count; i++)
            {
                var p = current[i];
                float r = Mathf.Max(0.1f, p.z);
                spawned[i].position = new Vector3(center.x + p.x, floorY - 0.02f - (1f - e) * 1.8f * r, center.z + p.y);
                spawned[i].localScale = (pillarPrefab ? pillarPrefab.transform.localScale : Vector3.one) * r;
            }
        }

        /// <summary>Verilen noktayı (top merkezi, xz) sütunların dışına iter.</summary>
        public Vector3 PushOut(Vector3 pos, float ballRadius)
        {
            for (int pass = 0; pass < 3; pass++)
            {
                foreach (var p in current)
                {
                    var c = new Vector3(center.x + p.x, pos.y, center.z + p.y);
                    var d = pos - c;
                    float min = p.z + ballRadius + 0.05f;
                    if (d.sqrMagnitude >= min * min) continue;
                    if (d.sqrMagnitude < 0.0001f) d = (c - new Vector3(center.x, pos.y, center.z)).sqrMagnitude > 0.0001f ? c - new Vector3(center.x, pos.y, center.z) : Vector3.back;
                    pos = c + d.normalized * min;
                }
            }
            return pos;
        }
    }
}
