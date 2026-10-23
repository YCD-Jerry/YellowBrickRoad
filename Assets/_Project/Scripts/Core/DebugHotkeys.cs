using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization.Settings;
using UnityEngine.SceneManagement;

namespace YBR.Core
{
    /// <summary>Development shortcuts: L switches language, F5 restarts the scene.</summary>
    public class DebugHotkeys : MonoBehaviour
    {
        void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null)
                return;

            if (keyboard.lKey.wasPressedThisFrame)
                ToggleLanguage();

            if (keyboard.f5Key.wasPressedThisFrame)
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        static void ToggleLanguage()
        {
            if (!LocalizationSettings.InitializationOperation.IsDone)
                return;

            var locales = LocalizationSettings.AvailableLocales.Locales;
            if (locales.Count < 2)
                return;

            int index = locales.IndexOf(LocalizationSettings.SelectedLocale);
            LocalizationSettings.SelectedLocale = locales[(index + 1) % locales.Count];
        }
    }
}
