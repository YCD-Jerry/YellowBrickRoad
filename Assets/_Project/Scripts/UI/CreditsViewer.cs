using TMPro;
using UnityEngine;
using YBR.Core;
using YBR.Narrative;

namespace YBR.UI
{
    /// <summary>
    /// The credits, opened from Settings (N-270): the ending's own screen, the tall picture climbed from the silver shoe into the stars with every line of
    /// EndingCredits.json (Ch8Ending builds and poses it, so there is one of it, not two), plus the lines the file marks only "credits": where the sounds
    /// and the music come from. Any key, a click, or Esc ends it at once and goes back to Settings; <see cref="Active"/> keeps the menus from also
    /// answering that key. Runs on unscaled time (the game is frozen under the pause menu).
    /// </summary>
    public class CreditsViewer : MonoBehaviour
    {
        public const int k_Order = 500;       // over the pause menu (50), the map and Hud
        const float k_IgnoreFor = 0.4f, k_FadeOut = 0.35f, k_HintAt = 2f;

        static CreditsViewer s_Open;

        /// <summary>The credits are up (or going): Esc and the other keys are theirs.</summary>
        public static bool Active => s_Open != null;

        public static void CloseNow()
        {
            if (s_Open != null)
            {
                var viewer = s_Open;
                s_Open = null;
                Destroy(viewer.gameObject);
            }
        }

        Ch8Ending.Ending m_Ending;
        float m_T, m_Out = -1f;

        public static void Open(TMP_FontAsset font)
        {
            if (Active)
                return;
            // The screen is built from the ending's words at once, and from the menu on a fresh page nobody has read that table yet.
            Loc.WhenLoaded(() => Show(font), Loc.UI, "Ch8");
        }

        static void Show(TMP_FontAsset font)
        {
            if (Active)
                return;
            var assets = Resources.Load<CreditsAssets>("CreditsAssets");
            if (assets == null || assets.picture == null)
            {
                Debug.LogWarning("[YBR] Credits: Resources/CreditsAssets is missing (YBR/Setup/Credits Assets).");
                return;
            }
            var viewer = new GameObject("CreditsViewer").AddComponent<CreditsViewer>();
            viewer.m_Ending = Ch8Ending.Build(font, assets.picture, assets.endZh, assets.endEn, (float)Screen.width / Screen.height, null, "credits");
            viewer.m_Ending.SkyCanvas.GetComponent<Canvas>().sortingOrder = k_Order;
            viewer.m_Ending.Press.text = Loc.TextNow(Loc.Get(Loc.UI, "credits_back")) ?? string.Empty;
            viewer.m_Ending.PressAt = k_HintAt;
            viewer.m_Ending.Group.alpha = 1f;
            viewer.m_Ending.At(0f);
            s_Open = viewer;
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (m_Out >= 0f)
            {
                m_Out += dt;
                m_Ending.Group.alpha = 1f - Mathf.SmoothStep(0f, 1f, m_Out / k_FadeOut);
                if (m_Out >= k_FadeOut)
                    Destroy(gameObject);
                return;
            }
            m_T += dt;
            m_Ending.At(m_T);
            // Not the press that opened it.
            if (m_T > k_IgnoreFor && AnyPress())
                m_Out = 0f;
        }

        void OnDestroy()
        {
            if (m_Ending != null)
                m_Ending.Destroy();
            if (s_Open == this)
                s_Open = null;
        }

        static bool AnyPress()
        {
            var keys = UnityEngine.InputSystem.Keyboard.current;
            var mouse = UnityEngine.InputSystem.Mouse.current;
            var pad = UnityEngine.InputSystem.Gamepad.current;
            var touch = UnityEngine.InputSystem.Touchscreen.current;
            return (keys != null && keys.anyKey.wasPressedThisFrame) || (mouse != null && mouse.leftButton.wasPressedThisFrame)
                || (pad != null && (pad.buttonSouth.wasPressedThisFrame || pad.startButton.wasPressedThisFrame || pad.buttonEast.wasPressedThisFrame))
                || (touch != null && touch.primaryTouch.press.wasPressedThisFrame);
        }
    }
}
