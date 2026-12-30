// Reference-only stubs for the small MelonLoader surface used by
// ImNotHumanKit. Method/attribute signatures mirror the real MelonLoader
// 0.7.3 API (MelonMod callbacks, MelonLogger.Instance.Msg/Warning/Error,
// MelonInfoAttribute). At runtime MelonLoader supplies its real
// MelonLoader.dll (same simple name), so these stubs are never shipped.
using System;

namespace MelonLoader
{
    [AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
    public class MelonInfoAttribute : Attribute
    {
        public MelonInfoAttribute(Type type, string name, string version, string author, string downloadLink = null)
        {
        }
    }

    [AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
    public class MelonGameAttribute : Attribute
    {
        public MelonGameAttribute(string developer = null, string name = null)
        {
        }
    }

    public class MelonLogger
    {
        public class Instance
        {
            public Instance(string name)
            {
            }

            public void Msg(object obj)
            {
            }

            public void Msg(string txt)
            {
            }

            public void Msg(string txt, params object[] args)
            {
            }

            public void Warning(object obj)
            {
            }

            public void Warning(string txt)
            {
            }

            public void Warning(string txt, params object[] args)
            {
            }

            public void Error(object obj)
            {
            }

            public void Error(string txt)
            {
            }

            public void Error(string txt, Exception ex)
            {
            }
        }

        public static void Msg(string txt)
        {
        }

        public static void Warning(string txt)
        {
        }

        public static void Error(string txt)
        {
        }
    }

    public abstract class MelonMod
    {
        public MelonLogger.Instance LoggerInstance { get; internal set; }

        public virtual void OnInitializeMelon()
        {
        }

        public virtual void OnUpdate()
        {
        }

        public virtual void OnLateUpdate()
        {
        }

        public virtual void OnGUI()
        {
        }

        public virtual void OnSceneWasLoaded(int buildIndex, string sceneName)
        {
        }

        public virtual void OnSceneWasInitialized(int buildIndex, string sceneName)
        {
        }

        public virtual void OnSceneWasUnloaded(int buildIndex, string sceneName)
        {
        }

        public virtual void OnApplicationQuit()
        {
        }
    }
}
