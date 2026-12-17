using UnityEngine;

public static class DisplayMode
{
    const string WindowWidth = "Display.WindowWidth";
    const string WindowHeight = "Display.WindowHeight";

    public static void Toggle()
    {
        var desktop = Screen.mainWindowDisplayInfo;
        if (!Screen.fullScreen)
        {
            PlayerPrefs.SetInt(WindowWidth, Screen.width);
            PlayerPrefs.SetInt(WindowHeight, Screen.height);
            Screen.SetResolution(desktop.width, desktop.height, FullScreenMode.FullScreenWindow);
            return;
        }

        // The stored window may have come from a larger monitor. Leave room
        // for its border and title bar when restoring it on the current display.
        int maxWidth = Mathf.Max(1, desktop.workArea.width - 32);
        int maxHeight = Mathf.Max(1, desktop.workArea.height - 64);
        int width = Mathf.Min(maxWidth, PlayerPrefs.GetInt(WindowWidth, Mathf.Min(1280, desktop.width * 4 / 5)));
        int height = Mathf.Min(maxHeight, PlayerPrefs.GetInt(WindowHeight, Mathf.Min(720, desktop.height * 4 / 5)));
        Screen.SetResolution(width, height, FullScreenMode.Windowed);
    }

    public static void DrawButton(Rect bounds)
    {
        string label = Screen.fullScreen
            ? UITheme.Tr("В ОКНО [F11]", "SWITCH TO WINDOW [F11]")
            : UITheme.Tr("НА ВЕСЬ ЭКРАН [F11]", "FULLSCREEN [F11]");
        if (UITheme.SecondaryButton(bounds, label)) Toggle();
    }
}
