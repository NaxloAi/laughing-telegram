// Reference-only stubs for the small UnityEngine.CoreModule surface used by
// ImNotHumanKit. These types let the mod build in CI without a local game
// installation. At runtime MelonLoader supplies the game's real
// UnityEngine.CoreModule assembly (same simple name), so these stubs are
// never shipped. Signatures mirror the real Unity API.
namespace UnityEngine
{
    public class Object
    {
        public string name { get; set; }

        public static void Destroy(Object obj)
        {
        }
    }

    public struct Color
    {
        public float r;
        public float g;
        public float b;
        public float a;

        public Color(float r, float g, float b, float a)
        {
            this.r = r;
            this.g = g;
            this.b = b;
            this.a = a;
        }

        public Color(float r, float g, float b) : this(r, g, b, 1f)
        {
        }

        public static Color white => new Color(1f, 1f, 1f, 1f);
        public static Color black => new Color(0f, 0f, 0f, 1f);
        public static Color clear => new Color(0f, 0f, 0f, 0f);
        public static Color red => new Color(1f, 0f, 0f, 1f);
        public static Color green => new Color(0f, 1f, 0f, 1f);
        public static Color blue => new Color(0f, 0f, 1f, 1f);

        public static Color Lerp(Color a, Color b, float t)
        {
            return new Color(a.r + (b.r - a.r) * t, a.g + (b.g - a.g) * t,
                a.b + (b.b - a.b) * t, a.a + (b.a - a.a) * t);
        }
    }

    public struct Vector2
    {
        public float x;
        public float y;

        public Vector2(float x, float y)
        {
            this.x = x;
            this.y = y;
        }

        public static Vector2 zero => new Vector2(0f, 0f);
        public static Vector2 one => new Vector2(1f, 1f);

        public static Vector2 operator +(Vector2 a, Vector2 b) => new Vector2(a.x + b.x, a.y + b.y);
        public static Vector2 operator -(Vector2 a, Vector2 b) => new Vector2(a.x - b.x, a.y - b.y);
    }

    public struct Rect
    {
        public float x { get; set; }
        public float y { get; set; }
        public float width { get; set; }
        public float height { get; set; }

        public Rect(float x, float y, float width, float height)
        {
            this.x = x;
            this.y = y;
            this.width = width;
            this.height = height;
        }
    }

    public static class Screen
    {
        public static int width => 0;
        public static int height => 0;
    }

    public static class Time
    {
        public static float time => 0f;
        public static float unscaledTime => 0f;
        public static float deltaTime => 0f;
        public static float unscaledDeltaTime => 0f;
    }

    public enum CursorLockMode
    {
        None = 0,
        Locked = 1,
        Confined = 2
    }

    public static class Cursor
    {
        public static bool visible { get; set; }
        public static CursorLockMode lockState { get; set; }
    }

    public enum FontStyle
    {
        Normal = 0,
        Bold = 1,
        Italic = 2,
        BoldAndItalic = 3
    }

    public enum TextAnchor
    {
        UpperLeft = 0,
        UpperCenter = 1,
        UpperRight = 2,
        MiddleLeft = 3,
        MiddleCenter = 4,
        MiddleRight = 5,
        LowerLeft = 6,
        LowerCenter = 7,
        LowerRight = 8
    }

    public enum TextClipping
    {
        Overflow = 0,
        Clip = 1
    }

    public class Texture2D : Object
    {
        public Texture2D(int width, int height)
        {
            this.width = width;
            this.height = height;
        }

        public int width { get; }
        public int height { get; }

        public void SetPixel(int x, int y, Color color)
        {
        }

        public void Apply()
        {
        }

        public void Apply(bool updateMipmaps)
        {
        }

        public void Apply(bool updateMipmaps, bool makeNoLongerReadable)
        {
        }
    }
}
