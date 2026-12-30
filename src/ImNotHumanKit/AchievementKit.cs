using System;
using System.Collections.Generic;
using System.Diagnostics;
using MelonLoader;
using UnityEngine;

[assembly: MelonInfo(typeof(ImNotHumanKit.AchievementKit), "Im Not Human Achievement Kit", "0.1.0", "NaxloAi", "https://github.com/NaxloAi/laughing-telegram")]

namespace ImNotHumanKit
{
    /// <summary>
    /// Achievement menu for "No, I'm not a Human" (Steam App 3180070).
    ///
    /// Press F5 (or F8) anywhere to open/close the menu. The window lists
    /// every Steam achievement for the game, shows locked/unlocked state,
    /// and can unlock a single achievement or all locked achievements at
    /// once. Unlock-all asks for a second confirming click within ten
    /// seconds because changes are written to the Steam profile.
    ///
    /// Input is polled two independent ways so F5 keeps working even if the
    /// game does not use Unity's legacy Input module: Win32
    /// GetAsyncKeyState (see Win32Keys) plus UnityEngine.Input as backup.
    /// The UI is plain IMGUI, so it needs no Canvas, TextMeshPro or
    /// game-specific UI types.
    /// </summary>
    public sealed class AchievementKit : MelonMod
    {
        private readonly SteamAchievements steam = new SteamAchievements();
        private readonly Stopwatch clock = Stopwatch.StartNew();

        private bool open;
        private bool cursorWasVisible;
        private CursorLockMode previousLockState;
        private Rect windowRect;
        private Vector2 scrollPosition;
        private string searchText = "";
        private bool lockedOnly;

        private List<AchievementInfo> achievements = new List<AchievementInfo>();
        private bool steamReady;
        private string steamError = "";
        private float nextRefreshAt;
        private bool hasRefreshed;

        private bool confirmUnlockAll;
        private float confirmUnlockAllUntil;

        private HashSet<string> pendingIds;
        private float pendingDeadline;
        private float nextVerifyAt;
        private int pendingCount;

        private string message = "";
        private bool messageIsError;

        private bool win32Unavailable;
        private bool inputUnavailable;
        private bool guiErrorLogged;
        private bool cursorErrorLogged;

        // IMGUI styles, built lazily on the first OnGUI call.
        private bool stylesReady;
        private GUIStyle windowStyle;
        private GUIStyle titleStyle;
        private GUIStyle subtitleStyle;
        private GUIStyle labelStyle;
        private GUIStyle mutedStyle;
        private GUIStyle errorStyle;
        private GUIStyle successStyle;
        private GUIStyle buttonStyle;
        private GUIStyle primaryButtonStyle;
        private GUIStyle searchStyle;
        private GUIStyle rowNameStyle;
        private GUIStyle rowDescriptionStyle;
        private GUIStyle rowIdStyle;
        private GUIStyle statusUnlockedStyle;
        private GUIStyle statusLockedStyle;
        private GUIStyle smallButtonStyle;
        private GUIStyle toggleStyle;
        private GUIStyle dividerStyle;

        private static readonly Color Accent = new Color(0.85f, 0.30f, 0.28f, 1f);
        private static readonly Color Ink = new Color(0.075f, 0.075f, 0.11f, 0.99f);
        private static readonly Color ButtonFill = new Color(0.17f, 0.17f, 0.24f, 1f);
        private static readonly Color ButtonHover = new Color(0.23f, 0.23f, 0.32f, 1f);
        private static readonly Color TextMain = new Color(0.95f, 0.94f, 0.97f, 1f);
        private static readonly Color TextMuted = new Color(0.72f, 0.70f, 0.79f, 1f);
        private static readonly Color TextGood = new Color(0.52f, 0.94f, 0.66f, 1f);
        private static readonly Color TextError = new Color(1f, 0.62f, 0.60f, 1f);

        private float Now()
        {
            return (float)clock.Elapsed.TotalSeconds;
        }

        public override void OnInitializeMelon()
        {
            try
            {
                LoggerInstance.Msg("[ImNotHumanKit] v0.1.0 loaded. Press F5 to open the achievement menu.");
                LoggerInstance.Msg("[ImNotHumanKit] Tip: launch the game from Steam so achievements can be read and unlocked.");
            }
            catch (Exception)
            {
                // Logging must never break loading.
            }
        }

        public override void OnUpdate()
        {
            try
            {
                if (PollToggleKey())
                    ToggleMenu();
            }
            catch (Exception exception)
            {
                LogOnce("toggle check failed", exception);
            }

            if (!open)
                return;

            try
            {
                if (!Cursor.visible)
                    Cursor.visible = true;
                if (Cursor.lockState != CursorLockMode.None)
                    Cursor.lockState = CursorLockMode.None;
            }
            catch (Exception exception)
            {
                LogOnce("cursor handling failed", exception);
            }

            float now = Now();

            if (confirmUnlockAll && now > confirmUnlockAllUntil)
                confirmUnlockAll = false;

            if (now >= nextRefreshAt)
            {
                nextRefreshAt = now + 2f;
                RefreshAchievements();
            }

            VerifyPendingUnlock(now);
        }

        public override void OnGUI()
        {
            if (!open)
                return;

            try
            {
                EnsureStyles();
                windowRect = GUI.Window(9391, windowRect, DrawWindow, "", windowStyle);
            }
            catch (Exception exception)
            {
                if (!guiErrorLogged)
                {
                    guiErrorLogged = true;
                    try
                    {
                        LoggerInstance.Error("[ImNotHumanKit] Menu draw error: " + exception);
                    }
                    catch (Exception)
                    {
                        // Ignore logging failures.
                    }
                }
            }
        }

        public override void OnSceneWasUnloaded(int buildIndex, string sceneName)
        {
            if (open)
                ToggleMenu();
            confirmUnlockAll = false;
        }

        public override void OnApplicationQuit()
        {
            if (open)
                ToggleMenu();
        }

        private bool PollToggleKey()
        {
            bool pressed = false;

            if (!win32Unavailable)
            {
                try
                {
                    if (Win32Keys.PollTogglePressed())
                        pressed = true;
                }
                catch (Exception)
                {
                    win32Unavailable = true;
                }
            }

            if (!inputUnavailable)
            {
                try
                {
                    if (Input.GetKeyDown(KeyCode.F5) || Input.GetKeyDown(KeyCode.F8))
                        pressed = true;
                }
                catch (Exception)
                {
                    inputUnavailable = true;
                }
            }

            return pressed;
        }

        private void ToggleMenu()
        {
            open = !open;
            confirmUnlockAll = false;

            if (open)
            {
                try
                {
                    previousLockState = Cursor.lockState;
                    cursorWasVisible = Cursor.visible;
                    Cursor.visible = true;
                    Cursor.lockState = CursorLockMode.None;
                }
                catch (Exception exception)
                {
                    LogOnce("cursor save failed", exception);
                }

                if (windowRect.width <= 0f)
                    windowRect = DefaultWindowRect();

                RefreshAchievements();
                try
                {
                    LoggerInstance.Msg("[ImNotHumanKit] Menu opened with F5.");
                }
                catch (Exception)
                {
                    // Ignore logging failures.
                }
            }
            else
            {
                try
                {
                    Cursor.lockState = previousLockState;
                    Cursor.visible = cursorWasVisible;
                }
                catch (Exception exception)
                {
                    LogOnce("cursor restore failed", exception);
                }
            }
        }

        private Rect DefaultWindowRect()
        {
            int width = 640;
            int height = 560;
            int screenWidth = 0;
            int screenHeight = 0;
            try
            {
                screenWidth = Screen.width;
                screenHeight = Screen.height;
            }
            catch (Exception)
            {
                // Fall back to the fixed size below.
            }

            if (screenWidth > 0 && width > screenWidth - 16)
                width = screenWidth - 16;
            if (screenHeight > 0 && height > screenHeight - 16)
                height = screenHeight - 16;
            if (width < 320)
                width = 320;
            if (height < 320)
                height = 320;

            float x = screenWidth > 0 ? (screenWidth - width) / 2f : 40f;
            float y = screenHeight > 0 ? (screenHeight - height) / 2f : 40f;
            if (x < 8f) x = 8f;
            if (y < 8f) y = 8f;
            return new Rect(x, y, width, height);
        }

        private void RefreshAchievements()
        {
            List<AchievementInfo> fresh;
            string error;
            if (steam.TryRead(out fresh, out error))
            {
                achievements = fresh;
                steamReady = true;
                steamError = "";
                if (!hasRefreshed)
                {
                    hasRefreshed = true;
                    try
                    {
                        LoggerInstance.Msg("[ImNotHumanKit] Loaded " + fresh.Count + " Steam achievements.");
                    }
                    catch (Exception)
                    {
                        // Ignore logging failures.
                    }
                }
                return;
            }

            steamReady = false;
            steamError = error ?? "Steam achievements are unavailable.";
            // Keep the last successfully loaded list visible; the status
            // line explains why it may be stale.
        }

        private void VerifyPendingUnlock(float now)
        {
            if (pendingIds == null)
                return;
            if (now < nextVerifyAt)
                return;
            nextVerifyAt = now + 1f;

            List<AchievementInfo> fresh;
            string error;
            if (steam.TryRead(out fresh, out error))
            {
                achievements = fresh;
                steamReady = true;
                steamError = "";

                bool allDone = true;
                foreach (AchievementInfo entry in fresh)
                {
                    if (pendingIds.Contains(entry.Id) && !entry.Unlocked)
                    {
                        allDone = false;
                        break;
                    }
                }

                if (allDone)
                {
                    int count = pendingCount;
                    pendingIds = null;
                    SetMessage("Unlocked " + count + " achievement(s). Check your Steam profile!", false);
                    try
                    {
                        LoggerInstance.Msg("[ImNotHumanKit] Confirmed " + count + " unlock(s) in Steam.");
                    }
                    catch (Exception)
                    {
                        // Ignore logging failures.
                    }
                    return;
                }
            }

            if (now >= pendingDeadline)
            {
                int count = pendingCount;
                pendingIds = null;
                SetMessage("Steam has not confirmed " + count + " unlock(s) yet. Wait a moment or check your Steam profile, then press Refresh.", true);
            }
        }

        private void OnUnlockAllClicked()
        {
            if (pendingIds != null)
            {
                SetMessage("Waiting for Steam to confirm the previous unlock...", true);
                return;
            }

            RefreshAchievements();
            if (!steamReady)
            {
                SetMessage(steamError, true);
                return;
            }

            List<string> locked = LockedIds();
            if (locked.Count == 0)
            {
                SetMessage("All achievements are already unlocked.", false);
                return;
            }

            float now = Now();
            if (!confirmUnlockAll || now > confirmUnlockAllUntil)
            {
                confirmUnlockAll = true;
                confirmUnlockAllUntil = now + 10f;
                SetMessage("This writes " + locked.Count + " achievement unlock(s) to your Steam profile. Click \"Unlock All\" again within 10 seconds to confirm.", true);
                return;
            }

            confirmUnlockAll = false;
            DoUnlock(locked);
        }

        private void OnUnlockEntry(AchievementInfo entry)
        {
            if (entry == null)
                return;
            if (pendingIds != null)
            {
                SetMessage("Waiting for Steam to confirm the previous unlock...", true);
                return;
            }
            if (entry.Unlocked)
            {
                SetMessage("\"" + entry.Name + "\" is already unlocked.", false);
                return;
            }

            confirmUnlockAll = false;
            DoUnlock(new List<string> { entry.Id });
        }

        private void DoUnlock(List<string> ids)
        {
            int accepted;
            int refused;
            string error;
            if (!steam.TryUnlock(ids, out accepted, out refused, out error))
            {
                SetMessage(error ?? "Steam refused the unlock.", true);
                try
                {
                    LoggerInstance.Warning("[ImNotHumanKit] Unlock failed: " + (error ?? ""));
                }
                catch (Exception)
                {
                    // Ignore logging failures.
                }
                RefreshAchievements();
                return;
            }

            pendingIds = new HashSet<string>(ids);
            pendingCount = ids.Count;
            float now = Now();
            pendingDeadline = now + 15f;
            nextVerifyAt = now + 1.5f;

            string skipped = refused > 0 ? " (" + refused + " refused by Steam)" : "";
            SetMessage("Submitted " + accepted + " unlock(s) to Steam" + skipped + ". Verifying...", false);
            try
            {
                LoggerInstance.Msg("[ImNotHumanKit] Submitted " + accepted + " unlock(s) to Steam" + skipped + ".");
            }
            catch (Exception)
            {
                // Ignore logging failures.
            }

            RefreshAchievements();
        }

        private List<string> LockedIds()
        {
            List<string> result = new List<string>();
            foreach (AchievementInfo entry in achievements)
            {
                if (!entry.Unlocked)
                    result.Add(entry.Id);
            }
            return result;
        }

        private List<AchievementInfo> FilteredAchievements()
        {
            string query = (searchText ?? "").Trim();
            List<AchievementInfo> result = new List<AchievementInfo>();
            foreach (AchievementInfo entry in achievements)
            {
                if (lockedOnly && entry.Unlocked)
                    continue;
                if (query.Length > 0 &&
                    !Contains(entry.Name, query) &&
                    !Contains(entry.Description, query) &&
                    !Contains(entry.Id, query))
                {
                    continue;
                }
                result.Add(entry);
            }
            return result;
        }

        private static bool Contains(string text, string query)
        {
            return text != null && text.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private void SetMessage(string text, bool isError)
        {
            message = text ?? "";
            messageIsError = isError;
        }

        private void LogOnce(string what, Exception exception)
        {
            if (cursorErrorLogged)
                return;
            cursorErrorLogged = true;
            try
            {
                LoggerInstance.Warning("[ImNotHumanKit] " + what + ": " + exception.Message);
            }
            catch (Exception)
            {
                // Ignore logging failures.
            }
        }

        private void DrawWindow(int id)
        {
            // Whole title strip drags the window.
            GUI.DragWindow(new Rect(0f, 0f, 10000f, 26f));

            GUILayout.BeginVertical(windowStylePaddingHelper);

            GUILayout.Label("NO, I'M NOT A HUMAN", titleStyle);
            GUILayout.Label("Achievement Kit  -  Steam App 3180070", subtitleStyle);
            GUILayout.Space(6f);

            int total = achievements.Count;
            int unlocked = 0;
            foreach (AchievementInfo entry in achievements)
            {
                if (entry.Unlocked)
                    unlocked++;
            }
            int locked = total - unlocked;

            if (steamReady || total > 0)
            {
                GUILayout.Label(unlocked + " / " + total + " unlocked" +
                                (steamReady ? "" : "  (stale - Steam not ready)"), labelStyle);
            }
            else
            {
                GUILayout.Label("Steam achievements unavailable.", labelStyle);
            }
            if (!string.IsNullOrEmpty(steamError))
                GUILayout.Label(steamError, errorStyle);

            GUILayout.Space(6f);

            string unlockAllText = confirmUnlockAll
                ? "Click again to confirm unlock all (" + locked + " locked)"
                : "Unlock All Achievements (" + locked + " locked)";
            GUI.backgroundColor = Accent;
            bool unlockAll = GUILayout.Button(unlockAllText, primaryButtonStyle, GUILayout.Height(36f));
            GUI.backgroundColor = Color.white;
            if (unlockAll)
                OnUnlockAllClicked();

            GUILayout.Space(8f);

            GUILayout.BeginHorizontal();
            GUILayout.Label("Search", labelStyle, GUILayout.Width(56f));
            searchText = GUILayout.TextField(searchText ?? "", searchStyle, GUILayout.MinWidth(160f));
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            lockedOnly = GUILayout.Toggle(lockedOnly, "Locked only", toggleStyle);
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Refresh", buttonStyle, GUILayout.Width(110f)))
            {
                RefreshAchievements();
                if (steamReady)
                    SetMessage("Achievements refreshed (" + achievements.Count + " total).", false);
                else
                    SetMessage(steamError, true);
            }
            if (GUILayout.Button("Close (F5)", buttonStyle, GUILayout.Width(110f)))
                ToggleMenu();
            GUILayout.EndHorizontal();

            GUILayout.Space(4f);
            GUILayout.Box("", dividerStyle, GUILayout.Height(2f));
            GUILayout.Space(4f);

            List<AchievementInfo> filtered = FilteredAchievements();
            scrollPosition = GUILayout.BeginScrollView(scrollPosition, GUILayout.Height(190f));
            if (filtered.Count == 0)
            {
                GUILayout.Label(steamReady || total > 0
                    ? "No achievements match the current search/filter."
                    : "No achievement data yet. Launch the game from Steam, then press Refresh.", mutedStyle);
            }
            else
            {
                foreach (AchievementInfo entry in filtered)
                {
                    GUILayout.BeginHorizontal();
                    GUILayout.BeginVertical(GUILayout.ExpandWidth(true), GUILayout.MinWidth(300f));
                    GUILayout.Label(entry.Name, rowNameStyle);
                    if (!string.IsNullOrEmpty(entry.Description))
                        GUILayout.Label(entry.Description, rowDescriptionStyle);
                    GUILayout.Label("ID: " + entry.Id, rowIdStyle);
                    GUILayout.EndVertical();

                    if (entry.Unlocked)
                    {
                        GUILayout.Label("Unlocked", statusUnlockedStyle, GUILayout.Width(92f));
                    }
                    else
                    {
                        GUILayout.Label("Locked", statusLockedStyle, GUILayout.Width(64f));
                        if (GUILayout.Button("Unlock", smallButtonStyle, GUILayout.Width(84f), GUILayout.Height(28f)))
                            OnUnlockEntry(entry);
                    }
                    GUILayout.EndHorizontal();
                    GUILayout.Space(5f);
                }
            }
            GUILayout.EndScrollView();

            GUILayout.Space(6f);
            if (!string.IsNullOrEmpty(message))
                GUILayout.Label(message, messageIsError ? errorStyle : successStyle);

            GUILayout.Label("F5 opens/closes this menu. Unlocking writes to your Steam profile - launch the game from Steam first. Drag the title bar to move this window.", mutedStyle);

            GUILayout.EndVertical();
        }

        // Padding is applied through windowStyle itself; this field only
        // exists so the vertical group always has a stable style argument.
        private GUIStyle windowStylePaddingHelper;

        private void EnsureStyles()
        {
            if (stylesReady)
                return;
            stylesReady = true;

            windowStyle = CloneSkinStyle("window", new GUIStyle());
            titleStyle = CloneSkinStyle("label", new GUIStyle());
            subtitleStyle = CloneSkinStyle("label", new GUIStyle());
            labelStyle = CloneSkinStyle("label", new GUIStyle());
            mutedStyle = CloneSkinStyle("label", new GUIStyle());
            errorStyle = CloneSkinStyle("label", new GUIStyle());
            successStyle = CloneSkinStyle("label", new GUIStyle());
            buttonStyle = CloneSkinStyle("button", new GUIStyle());
            primaryButtonStyle = CloneSkinStyle("button", new GUIStyle());
            searchStyle = CloneSkinStyle("textField", new GUIStyle());
            rowNameStyle = CloneSkinStyle("label", new GUIStyle());
            rowDescriptionStyle = CloneSkinStyle("label", new GUIStyle());
            rowIdStyle = CloneSkinStyle("label", new GUIStyle());
            statusUnlockedStyle = CloneSkinStyle("label", new GUIStyle());
            statusLockedStyle = CloneSkinStyle("label", new GUIStyle());
            smallButtonStyle = CloneSkinStyle("button", new GUIStyle());
            toggleStyle = CloneSkinStyle("toggle", new GUIStyle());
            dividerStyle = CloneSkinStyle("box", new GUIStyle());
            windowStylePaddingHelper = new GUIStyle();

            try
            {
                Texture2D inkBackground = MakeTexture(Ink);
                Texture2D buttonBackground = MakeTexture(ButtonFill);
                Texture2D buttonHoverBackground = MakeTexture(ButtonHover);
                Texture2D accentBackground = MakeTexture(Accent);
                Texture2D dividerBackground = MakeTexture(new Color(0.35f, 0.35f, 0.45f, 1f));

                ApplyStyle(windowStyle, TextMain, inkBackground, inkBackground, 14, FontStyle.Normal,
                    new RectOffset(14, 14, 12, 12));
                ApplyStyle(titleStyle, TextMain, null, null, 22, FontStyle.Bold, null);
                ApplyStyle(subtitleStyle, TextMuted, null, null, 12, FontStyle.Normal, null);
                ApplyStyle(labelStyle, TextMain, null, null, 13, FontStyle.Normal, null);
                ApplyStyle(mutedStyle, TextMuted, null, null, 12, FontStyle.Normal, null);
                ApplyStyle(errorStyle, TextError, null, null, 12, FontStyle.Normal, null);
                ApplyStyle(successStyle, TextGood, null, null, 12, FontStyle.Normal, null);
                ApplyStyle(buttonStyle, TextMain, buttonBackground, buttonHoverBackground, 13, FontStyle.Normal,
                    new RectOffset(10, 10, 6, 6));
                ApplyStyle(primaryButtonStyle, Color.white, accentBackground, accentBackground, 15, FontStyle.Bold,
                    new RectOffset(10, 10, 7, 7));
                ApplyStyle(searchStyle, TextMain, buttonBackground, buttonBackground, 13, FontStyle.Normal,
                    new RectOffset(8, 8, 5, 5));
                ApplyStyle(rowNameStyle, TextMain, null, null, 14, FontStyle.Bold, null);
                ApplyStyle(rowDescriptionStyle, TextMuted, null, null, 12, FontStyle.Normal, null);
                ApplyStyle(rowIdStyle, TextMuted, null, null, 10, FontStyle.Normal, null);
                ApplyStyle(statusUnlockedStyle, TextGood, null, null, 12, FontStyle.Bold, null);
                ApplyStyle(statusLockedStyle, TextMuted, null, null, 12, FontStyle.Normal, null);
                ApplyStyle(smallButtonStyle, TextMain, buttonBackground, buttonHoverBackground, 12, FontStyle.Normal, null);
                ApplyStyle(toggleStyle, TextMain, null, null, 13, FontStyle.Normal, null);
                ApplyStyle(dividerStyle, TextMuted, dividerBackground, dividerBackground, 10, FontStyle.Normal, null);

                titleStyle.wordWrap = false;
                subtitleStyle.wordWrap = false;
            }
            catch (Exception)
            {
                // Text colors above are best-effort; default skin styles
                // still render a usable menu if texture creation fails.
            }
        }

        private static GUIStyle CloneSkinStyle(string skinMember, GUIStyle fallback)
        {
            try
            {
                GUISkin skin = GUI.skin;
                if (skin == null)
                    return fallback;

                GUIStyle source = null;
                if (skinMember == "window") source = skin.window;
                else if (skinMember == "button") source = skin.button;
                else if (skinMember == "textField") source = skin.textField;
                else if (skinMember == "toggle") source = skin.toggle;
                else if (skinMember == "box") source = skin.box;
                else source = skin.label;

                return source != null ? new GUIStyle(source) : fallback;
            }
            catch (Exception)
            {
                return fallback;
            }
        }

        private static void ApplyStyle(GUIStyle style, Color textColor, Texture2D background,
            Texture2D hoverBackground, int fontSize, FontStyle fontStyle, RectOffset padding)
        {
            if (style == null)
                return;
            try
            {
                style.fontSize = fontSize;
                style.fontStyle = fontStyle;
                style.wordWrap = true;
                style.richText = false;
                if (padding != null)
                    style.padding = padding;

                style.normal = State(textColor, background);
                style.hover = State(textColor, hoverBackground ?? background);
                style.active = State(textColor, background);
                style.focused = State(textColor, background);
                style.onNormal = State(textColor, background);
                style.onHover = State(textColor, hoverBackground ?? background);
                style.onActive = State(textColor, background);
                style.onFocused = State(textColor, background);
            }
            catch (Exception)
            {
                // Keep the cloned skin style as-is.
            }
        }

        private static GUIStyleState State(Color textColor, Texture2D background)
        {
            GUIStyleState state = new GUIStyleState();
            state.textColor = textColor;
            state.background = background;
            return state;
        }

        private static Texture2D MakeTexture(Color color)
        {
            Texture2D texture = new Texture2D(4, 4);
            for (int x = 0; x < 4; x++)
            {
                for (int y = 0; y < 4; y++)
                    texture.SetPixel(x, y, color);
            }
            texture.Apply();
            return texture;
        }
    }
}
