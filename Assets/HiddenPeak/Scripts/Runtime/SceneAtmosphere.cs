using UnityEngine;

namespace HiddenPeak
{
    /// <summary>Stylized shader'ların ortam ışığı rengini ayarlar (edit modunda da çalışır).</summary>
    [ExecuteAlways]
    public class SceneAtmosphere : MonoBehaviour
    {
        [Tooltip("Gölgede kalan yüzlerin rengi. Mor/lacivert, mistik hava için.")]
        public Color ambient = new Color(0.36f, 0.30f, 0.55f);

        void OnEnable() => Apply();
        void OnValidate() => Apply();

        void Apply() => Shader.SetGlobalColor("_HP_Ambient", new Color(ambient.r, ambient.g, ambient.b, 1f));
    }
}
