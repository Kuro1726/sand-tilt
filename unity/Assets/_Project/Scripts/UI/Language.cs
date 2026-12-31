using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

namespace SandTilt
{
    /// <summary>The words of the game in the chosen language. They come from Languages/words.csv through Unity Localization.</summary>
    public static class Language
    {
        public const string Table = "Words";
        static Locale Now => LocalizationSettings.SelectedLocale != null ? LocalizationSettings.SelectedLocale : LocalizationSettings.AvailableLocales.Locales[0];
        public static string Code => Now.Identifier.Code;
        public static bool Ready => LocalizationSettings.InitializationOperation.IsDone;

        public static string Say(string key, params object[] with) => LocalizationSettings.StringDatabase.GetLocalizedString(Table, key, Now, FallbackBehavior.UseProjectSettings, with);
        public static void Use(string code) => LocalizationSettings.SelectedLocale = LocalizationSettings.AvailableLocales.GetLocale(code);
        /// <summary>Goes to the next language and remembers it for the next start.</summary>
        public static void Next() { var all = LocalizationSettings.AvailableLocales.Locales; LocalizationSettings.SelectedLocale = all[(all.IndexOf(Now) + 1) % all.Count]; PlayerPrefs.SetString("language", Code); PlayerPrefs.Save(); }
    }
}
