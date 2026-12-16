using UnityEngine;

namespace HiddenPeak
{
    /// <summary>
    /// İki kamera açısı: üstten (yerleştirme, boyayı görme) ve yandan (atış).
    /// Aynı sahnede yumuşak geçiş, PERFECT yakınlaşması ve hafif ekran sarsıntısı.
    /// </summary>
    public class CameraRig : MonoBehaviour
    {
        public Camera cam;
        [Tooltip("Arenanın merkezi (ArenaTop objesi).")]
        public Transform arenaCenter;

        [Header("Üstten Kamera")]
        [Tooltip("Aşağı bakış açısı. 90 = tam tepeden.")]
        [Range(45, 90)] public float topPitch = 72f;
        [Range(20, 70)] public float topFov = 42f;
        [Tooltip("Ekrana sığdırılacak yarıçap (arena + taş kenar).")]
        public float topFitRadius = 6.3f;

        [Header("Yan Kamera")]
        [Range(25, 80)] public float sideFov = 50f;
        [Tooltip("Yan görünümde ekrana sığan dikey yükseklik (m). En yüksek duvardan biraz fazla olmalı.")]
        public float sideViewHeight = 18f;
        [Tooltip("Zemin ekranın altından ne kadar yukarıda dursun (0-0.5). Altta kalan boşluk güç halkasına ayrılır.")]
        [Range(0f, 0.5f)] public float sideFloorScreenY = 0.22f;

        [Header("Geçiş")]
        [Tooltip("Kamera geçiş süresi (sn). GDD: 0.4–0.7.")]
        [Range(0.2f, 1.5f)] public float transitionTime = 0.55f;

        [Header("PERFECT ve Sarsıntı")]
        [Tooltip("PERFECT anında FOV ne kadar daralsın (derece).")]
        public float perfectZoomFov = 14f;
        public float perfectZoomTime = 0.7f;
        [Tooltip("Sarsıntı şiddeti (m). Mobilde düşük tut. Ayarlardan tamamen kapatılabilir.")]
        public float shakeAmount = 0.18f;

        struct Pose { public Vector3 pos; public Quaternion rot; public float fov; }

        Pose from, to, current;
        float t = 1f, duration = 0.5f;
        float zoomT; Vector3 zoomTarget;
        float shakeT, shakeDur, shakeStrength;

        public bool IsMoving => t < 1f;

        void Awake()
        {
            if (!cam) cam = GetComponent<Camera>();
            SnapTop();
        }

        Vector3 Center => arenaCenter ? arenaCenter.position : Vector3.zero;

        Pose TopPose()
        {
            float halfV = topFov * 0.5f * Mathf.Deg2Rad;
            float halfH = Mathf.Atan(Mathf.Tan(halfV) * cam.aspect);
            float dist = topFitRadius / Mathf.Sin(Mathf.Min(halfV, halfH));
            var rot = Quaternion.Euler(topPitch, 0f, 0f);
            return new Pose { pos = Center - rot * Vector3.forward * dist, rot = rot, fov = topFov };
        }

        Pose SidePose(Vector3 ball)
        {
            Vector3 dir = ball - Center; dir.y = 0f;
            if (dir.sqrMagnitude < 0.01f) dir = Vector3.back;
            dir.Normalize();
            float halfV = sideFov * 0.5f * Mathf.Deg2Rad;
            float dist = (sideViewHeight * 0.5f) / Mathf.Tan(halfV);
            float floorY = Center.y;
            Vector3 look = new Vector3(ball.x, floorY + sideViewHeight * (0.5f - sideFloorScreenY), ball.z);
            return new Pose { pos = look + dir * dist, rot = Quaternion.LookRotation(-dir), fov = sideFov };
        }

        bool atTop = true;
        float lastAspect;

        public void SnapTop() { atTop = true; lastAspect = cam.aspect; current = to = TopPose(); t = 1f; Apply(current); }
        public void GoTop() { atTop = true; lastAspect = cam.aspect; Go(TopPose()); }
        public void GoSide(Vector3 ball) { atTop = false; Go(SidePose(ball)); }

        void Go(Pose target)
        {
            from = current; to = target; t = 0f; duration = transitionTime;
        }

        public void PerfectZoom(Vector3 target) { zoomTarget = target; zoomT = perfectZoomTime; }

        public void Shake(float strength = 1f, float time = 0.25f)
        {
            if (!GameSettings.ScreenShake) return;
            shakeStrength = shakeAmount * strength; shakeT = shakeDur = time;
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            // Ekran en-boy oranı değişirse (döndürme, farklı telefon) üstten görünümü yeniden sığdır.
            if (atTop && !Mathf.Approximately(cam.aspect, lastAspect))
            {
                lastAspect = cam.aspect;
                to = TopPose();
            }
            if (t < 1f)
            {
                t = Mathf.Min(1f, t + dt / Mathf.Max(0.01f, duration));
                float s = t * t * (3f - 2f * t);
                current.pos = Vector3.Lerp(from.pos, to.pos, s);
                current.rot = Quaternion.Slerp(from.rot, to.rot, s);
                current.fov = Mathf.Lerp(from.fov, to.fov, s);
            }
            else current = to;

            Pose p = current;
            if (zoomT > 0f)
            {
                zoomT -= dt;
                float k = Mathf.Sin(Mathf.Clamp01(1f - zoomT / perfectZoomTime) * Mathf.PI); // 0 → 1 → 0
                p.fov -= perfectZoomFov * k;
                p.rot = Quaternion.Slerp(p.rot, Quaternion.LookRotation(zoomTarget - p.pos), 0.6f * k);
            }
            if (shakeT > 0f)
            {
                shakeT -= dt;
                p.pos += Random.insideUnitSphere * shakeStrength * (shakeT / shakeDur);
            }
            Apply(p);
        }

        void Apply(Pose p)
        {
            transform.SetPositionAndRotation(p.pos, p.rot);
            cam.fieldOfView = p.fov;
        }
    }
}
