using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

namespace YBR.UI
{
    /// <summary>
    /// GPT's painted lettering on a surface in the world (the Witch's slate, a signpost): one picture per
    /// language, swapped on the renderer when the player changes language. The UI counterpart is
    /// <see cref="LetteringLabel"/>.
    /// </summary>
    [RequireComponent(typeof(Renderer))]
    public class WorldLettering : MonoBehaviour
    {
        [SerializeField] Texture2D m_Chinese;
        [SerializeField] Texture2D m_English;

        static readonly int k_BaseMap = Shader.PropertyToID("_BaseMap");
        Renderer m_Renderer;
        MaterialPropertyBlock m_Block;

        public void Configure(Texture2D chinese, Texture2D english)
        {
            m_Chinese = chinese;
            m_English = english;
        }

        void OnEnable()
        {
            m_Renderer = GetComponent<Renderer>();
            m_Block ??= new MaterialPropertyBlock();
            LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;
            Refresh();
        }

        void OnDisable() => LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;

        void OnLocaleChanged(Locale _) => Refresh();

        void Refresh()
        {
            var locale = LocalizationSettings.HasSettings ? LocalizationSettings.SelectedLocale : null;
            bool english = locale != null && locale.Identifier.Code.StartsWith("en");
            var picture = (english ? m_English : m_Chinese) ?? m_Chinese ?? m_English;
            m_Renderer.enabled = picture != null;
            if (picture == null)
                return;
            m_Renderer.GetPropertyBlock(m_Block);
            m_Block.SetTexture(k_BaseMap, picture);
            m_Renderer.SetPropertyBlock(m_Block);
        }
    }
}
