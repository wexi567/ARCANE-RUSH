using UnityEngine;

namespace ArcaneRush
{
    public static class GameSettings
    {
        public static float MasterVolume => PlayerPrefs.GetFloat("MasterVolume", 0.8f);
        public static float MouseSensitivity => PlayerPrefs.GetFloat("MouseSensitivity", 3f);
        public static bool Fullscreen => PlayerPrefs.GetInt("Fullscreen", 1) == 1;

        public static void Apply()
        {
            AudioListener.volume = MasterVolume;
            Screen.fullScreen = Fullscreen;
            int width = PlayerPrefs.GetInt("ResolutionWidth", Screen.currentResolution.width);
            int height = PlayerPrefs.GetInt("ResolutionHeight", Screen.currentResolution.height);
            if (width > 0 && height > 0 && (Screen.width != width || Screen.height != height))
                Screen.SetResolution(width, height, Fullscreen);
        }

        public static void SetMasterVolume(float value)
        {
            value = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat("MasterVolume", value);
            AudioListener.volume = value;
        }

        public static void SetMouseSensitivity(float value)
        {
            PlayerPrefs.SetFloat("MouseSensitivity", Mathf.Clamp(value, 0.5f, 8f));
        }

        public static bool ToggleFullscreen()
        {
            bool value = !Fullscreen;
            PlayerPrefs.SetInt("Fullscreen", value ? 1 : 0);
            Screen.fullScreen = value;
            PlayerPrefs.Save();
            return value;
        }

        public static string CycleResolution()
        {
            Resolution[] available = Screen.resolutions;
            if (available == null || available.Length == 0) return Screen.width + " x " + Screen.height;

            int current = 0;
            for (int i = 0; i < available.Length; i++)
                if (available[i].width == Screen.width && available[i].height == Screen.height) current = i;

            for (int step = 1; step <= available.Length; step++)
            {
                Resolution next = available[(current + step) % available.Length];
                if (next.width < 1280 || next.height < 720) continue;
                PlayerPrefs.SetInt("ResolutionWidth", next.width);
                PlayerPrefs.SetInt("ResolutionHeight", next.height);
                Screen.SetResolution(next.width, next.height, Fullscreen);
                PlayerPrefs.Save();
                return next.width + " x " + next.height;
            }
            return Screen.width + " x " + Screen.height;
        }

        public static string ResolutionLabel => Screen.width + " x " + Screen.height;
        public static void Save() => PlayerPrefs.Save();
    }
}
