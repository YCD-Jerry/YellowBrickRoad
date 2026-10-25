using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization.Settings;
using UnityEngine.SceneManagement;

namespace YBR.Core
{
    /// <summary>Development shortcuts (editor and development builds only): L switches language, F5 restarts the scene.</summary>
    public class DebugHotkeys : MonoBehaviour
    {
        void Awake()
        {
            if (!Application.isEditor && !Debug.isDebugBuild)
                enabled = false;
        }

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

            // Through the settings, so it is saved and every screen hears about it.
            int index = locales.IndexOf(LocalizationSettings.SelectedLocale);
            GameSettings.Language = locales[(index + 1) % locales.Count].Identifier.Code;
            GameSettings.Apply();
            GameSettings.Save();
        }
    }
}
