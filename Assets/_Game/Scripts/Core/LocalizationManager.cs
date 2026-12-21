using System;
using System.Collections.Generic;
using UnityEngine;

namespace Faultline.Core
{
    public enum GameLanguage : byte
    {
        EN = 0,
        RU = 1
    }

    public static class LocalizationManager
    {
        private const string LangPrefKey = "Faultline_Language";
        private static GameLanguage currentLanguage;
        private static bool initialized;

        public static GameLanguage CurrentLanguage
        {
            get
            {
                if (!initialized) Initialize();
                return currentLanguage;
            }
        }

        public static event Action OnLanguageChanged;

        private static readonly Dictionary<string, (string en, string ru)> Table = new()
        {
            { "UI_TITLE", ("faultline", "faultline") },
            { "UI_PLAY_SP", ("Singleplayer", "Одиночная игра") },
            { "UI_PLAY_MP", ("Multiplayer", "Мультиплеер") },
            { "UI_SETTINGS", ("Settings", "Настройки") },
            { "UI_QUIT", ("Quit", "Выход") },
            { "UI_BACK", ("Back", "Назад") },
            { "UI_MOUSE_SENS", ("Mouse Sensitivity", "Чувствительность мыши") },
            { "UI_TOUCH_SENS", ("Touch Sensitivity", "Чувствительность сенсора") },
            { "UI_TARGET_FPS", ("FPS Limit", "Лимит кадров (FPS)") },
            { "UI_LANGUAGE", ("Language", "Язык") }
        };

        private static void Initialize()
        {
            initialized = true;
            int saved = PlayerPrefs.GetInt(LangPrefKey, -1);
            if (saved >= 0)
            {
                currentLanguage = (GameLanguage)saved;
            }
            else
            {
                currentLanguage = Application.systemLanguage == SystemLanguage.Russian
                    ? GameLanguage.RU
                    : GameLanguage.EN;
            }
        }

        public static void SetLanguage(GameLanguage lang)
        {
            if (!initialized) Initialize();
            if (currentLanguage == lang) return;

            currentLanguage = lang;
            PlayerPrefs.SetInt(LangPrefKey, (int)lang);
            PlayerPrefs.Save();
            OnLanguageChanged?.Invoke();
        }

        public static string Get(string key)
        {
            if (!initialized) Initialize();
            if (Table.TryGetValue(key, out var pair))
            {
                return currentLanguage == GameLanguage.RU ? pair.ru : pair.en;
            }
            return key;
        }
    }
}
