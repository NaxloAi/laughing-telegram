// Reference-only stubs for the tiny UnityEngine.InputLegacyModule surface
// used by ImNotHumanKit (F5/F8 toggle). At runtime MelonLoader supplies the
// game's real UnityEngine.InputLegacyModule assembly (same simple name), so
// these stubs are never shipped. KeyCode values for the function keys match
// the real Unity enum (F1 = 282, F2 = 283, ... F12 = 293).
namespace UnityEngine
{
    public enum KeyCode
    {
        Backspace = 8,
        Tab = 9,
        Return = 13,
        Escape = 27,
        Space = 32,
        Delete = 127,
        Insert = 277,
        Home = 278,
        End = 279,
        PageUp = 280,
        PageDown = 281,
        F1 = 282,
        F2 = 283,
        F3 = 284,
        F4 = 285,
        F5 = 286,
        F6 = 287,
        F7 = 288,
        F8 = 289,
        F9 = 290,
        F10 = 291,
        F11 = 292,
        F12 = 293
    }

    public static class Input
    {
        public static bool GetKeyDown(KeyCode key) => false;
        public static bool GetKey(KeyCode key) => false;
    }
}
