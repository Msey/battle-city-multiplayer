using System;
using System.Globalization;
using UnityEngine;

public static partial class PixelLocalization
{
    public const int LanguagesPerPage = 7;
    public const string DefaultLanguage = "en";

    const string LanguagePreferenceKey = "gui.lang";
    const string LanguageLabelPrefix = "lang.";

    static string currentLanguage;

    /// <summary>Language selected in the menu, or the detected system language on first launch.</summary>
    public static string CurrentLanguage
    {
        get
        {
            if (currentLanguage == null) currentLanguage = LoadLanguage();
            return currentLanguage;
        }
    }

    public static int CurrentIndex => Mathf.Max(0, IndexOf(CurrentLanguage));

    public static int CurrentPage => CurrentIndex / LanguagesPerPage;

    public static int PageCount => (Languages.Length + LanguagesPerPage - 1) / LanguagesPerPage;

    public static int IndexOf(string code)
    {
        return string.IsNullOrEmpty(code) ? -1 : Array.IndexOf(Languages, code);
    }

    public static bool IsSupported(string code)
    {
        return IndexOf(code) >= 0;
    }

    public static string Resolve(string code)
    {
        return IsSupported(code) ? code : DefaultLanguage;
    }

    public static int CountOnPage(int page)
    {
        int first = Mathf.Clamp(page, 0, PageCount - 1) * LanguagesPerPage;
        return Mathf.Min(LanguagesPerPage, Languages.Length - first);
    }

    /// <summary>Key of the language's native name in the common atlas.</summary>
    public static string LabelKey(string code)
    {
        return LanguageLabelPrefix + code;
    }

    public static bool SetLanguage(string code)
    {
        if (!IsSupported(code)) return false;
        currentLanguage = code;
        PlayerPrefs.SetString(LanguagePreferenceKey, code);
        PlayerPrefs.Save();
        return true;
    }

    static string LoadLanguage()
    {
        string saved = PlayerPrefs.GetString(LanguagePreferenceKey, string.Empty);
        return IsSupported(saved) ? saved : DetectSystemLanguage();
    }

    static string DetectSystemLanguage()
    {
        string code = Application.systemLanguage switch
        {
            SystemLanguage.Russian => "ru",
            SystemLanguage.Chinese or SystemLanguage.ChineseSimplified or SystemLanguage.ChineseTraditional => "zh",
            SystemLanguage.Hindi => "hi",
            SystemLanguage.Spanish => "es",
            SystemLanguage.Arabic => "ar",
            SystemLanguage.Portuguese => "pt",
            SystemLanguage.Indonesian => "id",
            SystemLanguage.Dutch => "nl",
            SystemLanguage.Turkish => "tr",
            SystemLanguage.Polish => "pl",
            SystemLanguage.Korean => "ko",
            SystemLanguage.Japanese => "ja",
            _ => null
        };
        if (IsSupported(code)) return code;

        // SystemLanguage has no entry for some supported languages (for example Bengali).
        string culture = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
        return IsSupported(culture) ? culture : DefaultLanguage;
    }
}
