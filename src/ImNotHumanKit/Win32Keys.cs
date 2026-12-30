using System;
using System.Runtime.InteropServices;

namespace ImNotHumanKit
{
    /// <summary>
    /// Edge-detecting F5/F8 polling through Win32 GetAsyncKeyState.
    ///
    /// This is the primary menu-toggle input: it works regardless of whether
    /// the game uses Unity's legacy Input module, the new Input System, or
    /// captures keyboard focus in its own menus. The Unity Input check in
    /// AchievementKit remains as a backup. The game only ships for Windows,
    /// so user32.dll is always available in-process; if the call ever fails
    /// the caller disables this source permanently.
    /// </summary>
    internal static class Win32Keys
    {
        private const int VkF5 = 0x74;
        private const int VkF8 = 0x77;

        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int vKey);

        private static bool previousF5;
        private static bool previousF8;

        /// <summary>Returns true exactly once per fresh F5 or F8 press.</summary>
        public static bool PollTogglePressed()
        {
            bool f5 = IsDown(VkF5);
            bool f8 = IsDown(VkF8);
            bool pressed = (f5 && !previousF5) || (f8 && !previousF8);
            previousF5 = f5;
            previousF8 = f8;
            return pressed;
        }

        private static bool IsDown(int virtualKey)
        {
            return (GetAsyncKeyState(virtualKey) & 0x8000) != 0;
        }
    }
}
