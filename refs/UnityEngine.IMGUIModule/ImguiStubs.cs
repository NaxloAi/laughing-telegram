// Reference-only stubs for the small UnityEngine.IMGUIModule (IMGUI) surface
// used by ImNotHumanKit. At runtime MelonLoader supplies the game's real
// UnityEngine.IMGUIModule assembly (same simple name), so these stubs are
// never shipped. Signatures mirror the real Unity API.
namespace UnityEngine
{
    public class RectOffset
    {
        public RectOffset()
        {
        }

        public RectOffset(int left, int right, int top, int bottom)
        {
            this.left = left;
            this.right = right;
            this.top = top;
            this.bottom = bottom;
        }

        public int left { get; set; }
        public int right { get; set; }
        public int top { get; set; }
        public int bottom { get; set; }
    }

    public class GUIStyleState
    {
        public Color textColor { get; set; }
        public Texture2D background { get; set; }
    }

    public struct GUIContent
    {
        public string text { get; set; }

        public GUIContent(string text)
        {
            this.text = text;
        }

        public static implicit operator GUIContent(string text) => new GUIContent(text);
    }

    public class GUIStyle
    {
        public GUIStyle()
        {
        }

        public GUIStyle(GUIStyle other)
        {
        }

        public int fontSize { get; set; }
        public FontStyle fontStyle { get; set; }
        public TextAnchor alignment { get; set; }
        public bool wordWrap { get; set; }
        public bool richText { get; set; }
        public TextClipping clipping { get; set; }
        public float fixedWidth { get; set; }
        public float fixedHeight { get; set; }
        public RectOffset padding { get; set; }
        public RectOffset margin { get; set; }
        public GUIStyleState normal { get; set; }
        public GUIStyleState hover { get; set; }
        public GUIStyleState active { get; set; }
        public GUIStyleState focused { get; set; }
        public GUIStyleState onNormal { get; set; }
        public GUIStyleState onHover { get; set; }
        public GUIStyleState onActive { get; set; }
        public GUIStyleState onFocused { get; set; }

        public float CalcHeight(GUIContent content, float width) => 0f;
        public Vector2 CalcSize(GUIContent content) => Vector2.zero;
    }

    public class GUISkin
    {
        public GUIStyle label { get; set; }
        public GUIStyle button { get; set; }
        public GUIStyle textField { get; set; }
        public GUIStyle textArea { get; set; }
        public GUIStyle window { get; set; }
        public GUIStyle box { get; set; }
        public GUIStyle toggle { get; set; }
    }

    public delegate void WindowFunction(int id);

    public static class GUI
    {
        public static Color color { get; set; }
        public static Color backgroundColor { get; set; }
        public static Color contentColor { get; set; }
        public static GUISkin skin { get; set; }

        public static Rect Window(int id, Rect clientRect, WindowFunction func, string text, GUIStyle style) => clientRect;

        public static void Label(Rect position, string text, GUIStyle style)
        {
        }

        public static bool Button(Rect position, string text, GUIStyle style) => false;

        public static void Box(Rect position, string text, GUIStyle style)
        {
        }

        public static void DragWindow(Rect dragRect)
        {
        }

        public static void BringWindowToFront(int windowID)
        {
        }
    }

    public class GUILayoutOption
    {
    }

    public static class GUILayout
    {
        public static void BeginHorizontal()
        {
        }

        public static void BeginHorizontal(GUIStyle style)
        {
        }

        public static void BeginHorizontal(GUIStyle style, params GUILayoutOption[] options)
        {
        }

        public static void BeginHorizontal(params GUILayoutOption[] options)
        {
        }

        public static void EndHorizontal()
        {
        }

        public static void BeginVertical()
        {
        }

        public static void BeginVertical(GUIStyle style)
        {
        }

        public static void BeginVertical(GUIStyle style, params GUILayoutOption[] options)
        {
        }

        public static void BeginVertical(params GUILayoutOption[] options)
        {
        }

        public static void EndVertical()
        {
        }

        public static void Label(string text)
        {
        }

        public static void Label(string text, GUIStyle style)
        {
        }

        public static void Label(string text, params GUILayoutOption[] options)
        {
        }

        public static void Label(string text, GUIStyle style, params GUILayoutOption[] options)
        {
        }

        public static void Box(string text, GUIStyle style, params GUILayoutOption[] options)
        {
        }

        public static bool Button(string text, params GUILayoutOption[] options) => false;

        public static bool Button(string text, GUIStyle style, params GUILayoutOption[] options) => false;

        public static string TextField(string text, params GUILayoutOption[] options) => text;

        public static string TextField(string text, GUIStyle style, params GUILayoutOption[] options) => text;

        public static bool Toggle(bool value, string text, params GUILayoutOption[] options) => value;

        public static bool Toggle(bool value, string text, GUIStyle style, params GUILayoutOption[] options) => value;

        public static void Space(float pixels)
        {
        }

        public static void FlexibleSpace()
        {
        }

        public static Vector2 BeginScrollView(Vector2 scrollPosition, params GUILayoutOption[] options) => scrollPosition;

        public static Vector2 BeginScrollView(Vector2 scrollPosition, GUIStyle verticalScrollbar, params GUILayoutOption[] options) => scrollPosition;

        public static Vector2 BeginScrollView(Vector2 scrollPosition, GUIStyle alwaysShowHorizontal, GUIStyle verticalScrollbar, params GUILayoutOption[] options) => scrollPosition;

        public static void EndScrollView()
        {
        }

        public static void EndScrollView(bool showHorizontalScrollbar)
        {
        }

        public static GUILayoutOption Width(float width) => new GUILayoutOption();
        public static GUILayoutOption MinWidth(float minWidth) => new GUILayoutOption();
        public static GUILayoutOption MaxWidth(float maxWidth) => new GUILayoutOption();
        public static GUILayoutOption Height(float height) => new GUILayoutOption();
        public static GUILayoutOption MinHeight(float minHeight) => new GUILayoutOption();
        public static GUILayoutOption MaxHeight(float maxHeight) => new GUILayoutOption();
        public static GUILayoutOption ExpandWidth(bool expand) => new GUILayoutOption();
        public static GUILayoutOption ExpandHeight(bool expand) => new GUILayoutOption();
    }
}
