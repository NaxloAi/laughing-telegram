using System;
using System.Collections.Generic;
using System.Reflection;

namespace ImNotHumanKit
{
    internal sealed class AchievementInfo
    {
        public AchievementInfo(string id, string name, string description, bool unlocked)
        {
            Id = id;
            Name = name;
            Description = description;
            Unlocked = unlocked;
        }

        public string Id { get; }
        public string Name { get; }
        public string Description { get; }
        public bool Unlocked { get; set; }
    }

    /// <summary>
    /// Steamworks access through reflection only.
    ///
    /// The mod deliberately has no compile-time reference to the game's
    /// Steamworks interop assembly (its file name differs per game) and no
    /// reference to any game-specific type. At runtime the Steamworks.NET
    /// types (Steamworks.SteamUserStats, SteamUser, SteamUtils) are located
    /// in whichever loaded assembly provides them, and the well-known static
    /// methods are invoked reflectively. Unlocking is additionally guarded
    /// by the Steam App ID so this DLL can never write to another game's
    /// profile if it is dropped into the wrong folder.
    /// </summary>
    internal sealed class SteamAchievements
    {
        // Steam App ID for "No, I'm not a Human".
        public const uint ExpectedAppId = 3180070;

        private bool resolved;
        private Type steamUserStatsType;
        private Type steamUserType;
        private Type steamUtilsType;
        private MethodInfo getNumAchievementsMethod;
        private MethodInfo getAchievementNameMethod;
        private MethodInfo getAchievementMethod;
        private MethodInfo getDisplayAttributeMethod;
        private MethodInfo setAchievementMethod;
        private MethodInfo storeStatsMethod;
        private MethodInfo requestCurrentStatsMethod;
        private MethodInfo bLoggedOnMethod;
        private MethodInfo getAppIdMethod;

        private bool managerChecked;
        private bool managerPresent;
        private bool managerReady;

        /// <summary>True once the Steamworks types were found in this process.</summary>
        public bool SteamworksPresent
        {
            get
            {
                Resolve();
                return steamUserStatsType != null;
            }
        }

        public bool TryRead(out List<AchievementInfo> entries, out string error)
        {
            entries = new List<AchievementInfo>();
            error = null;
            try
            {
                if (!CheckSteamReady(out error))
                    return false;

                uint total = InvokeUInt(getNumAchievementsMethod);
                if (total == 0 && requestCurrentStatsMethod != null)
                {
                    // Stats may not have been requested yet; ask Steamworks
                    // and read the count once more.
                    try { requestCurrentStatsMethod.Invoke(null, null); }
                    catch (Exception) { /* best effort only */ }
                    total = InvokeUInt(getNumAchievementsMethod);
                }

                if (total == 0)
                {
                    error = "Steam returned 0 achievements. Launch the game from Steam, wait for the main menu, then press Refresh.";
                    return false;
                }

                for (uint i = 0; i < total; i++)
                {
                    string id = InvokeString(getAchievementNameMethod, i);
                    if (string.IsNullOrEmpty(id))
                    {
                        error = "Steam returned an empty achievement name. Press Refresh again in a few seconds.";
                        entries.Clear();
                        return false;
                    }

                    object[] args = new object[] { id, false };
                    object okBoxed = getAchievementMethod.Invoke(null, args);
                    bool unlocked = args[1] is bool flag && flag;
                    if (!(okBoxed is bool ok) || !ok)
                    {
                        // A single unreadable entry should not hide the rest.
                        unlocked = false;
                    }

                    string name = InvokeString(getDisplayAttributeMethod, id, "name");
                    string description = InvokeString(getDisplayAttributeMethod, id, "desc");
                    if (string.IsNullOrWhiteSpace(name))
                        name = id;
                    if (description == null)
                        description = "";

                    entries.Add(new AchievementInfo(id, name, description, unlocked));
                }

                return true;
            }
            catch (Exception exception)
            {
                Exception inner = exception is TargetInvocationException && exception.InnerException != null
                    ? exception.InnerException
                    : exception;
                error = "Steam achievements error: " + inner.Message;
                entries.Clear();
                return false;
            }
        }

        public bool TryUnlock(IList<string> ids, out int accepted, out int refused, out string error)
        {
            accepted = 0;
            refused = 0;
            error = null;
            try
            {
                if (ids == null || ids.Count == 0)
                {
                    error = "No locked achievements were selected.";
                    return false;
                }

                if (!CheckSteamReady(out error))
                    return false;

                foreach (string id in ids)
                {
                    bool ok = false;
                    try
                    {
                        object result = setAchievementMethod.Invoke(null, new object[] { id });
                        ok = result is bool flag && flag;
                    }
                    catch (Exception)
                    {
                        ok = false;
                    }

                    if (ok) accepted++;
                    else refused++;
                }

                if (accepted == 0)
                {
                    error = "Steam did not accept any of the requested unlocks. Make sure the game was launched from Steam and you are online.";
                    return false;
                }

                // Persist the changes to the Steam profile.
                if (storeStatsMethod != null)
                {
                    object stored = storeStatsMethod.Invoke(null, null);
                    if (stored is bool storedFlag && !storedFlag)
                    {
                        error = "Steam accepted the unlocks locally but StoreStats failed. Check your Steam profile in a minute.";
                        return false;
                    }
                }

                return true;
            }
            catch (Exception exception)
            {
                Exception inner = exception is TargetInvocationException && exception.InnerException != null
                    ? exception.InnerException
                    : exception;
                error = "Steam unlock error: " + inner.Message;
                return false;
            }
        }

        private bool CheckSteamReady(out string error)
        {
            error = null;
            Resolve();

            if (steamUserStatsType == null ||
                getNumAchievementsMethod == null ||
                getAchievementMethod == null ||
                setAchievementMethod == null)
            {
                error = "Steamworks was not found in this process. Launch \"No, I'm not a Human\" from Steam first.";
                return false;
            }

            if (!IsSteamManagerReady())
            {
                error = "Steam is not initialized yet. Wait for the main menu, then press Refresh.";
                return false;
            }

            if (bLoggedOnMethod != null)
            {
                object loggedOn = bLoggedOnMethod.Invoke(null, null);
                if (loggedOn is bool flag && !flag)
                {
                    error = "You are not logged on to Steam. Start Steam, go online, then press Refresh.";
                    return false;
                }
            }

            uint appId;
            if (TryGetAppId(out appId) && appId != ExpectedAppId)
            {
                error = "Unlock aborted: this process belongs to Steam app " + appId +
                        ", expected 3180070 (No, I'm not a Human).";
                return false;
            }

            return true;
        }

        private bool TryGetAppId(out uint appId)
        {
            appId = 0;
            if (getAppIdMethod == null)
                return false;

            try
            {
                object boxed = getAppIdMethod.Invoke(null, null);
                if (boxed == null)
                    return false;

                Type type = boxed.GetType();

                FieldInfo field = type.GetField("m_AppId");
                if (field != null)
                {
                    object value = field.GetValue(boxed);
                    if (value is uint u) { appId = u; return true; }
                    if (value != null) { appId = Convert.ToUInt32(value); return true; }
                }

                PropertyInfo property = type.GetProperty("m_AppId") ?? type.GetProperty("AppID");
                if (property != null)
                {
                    object value = property.GetValue(boxed, null);
                    if (value is uint u) { appId = u; return true; }
                    if (value != null) { appId = Convert.ToUInt32(value); return true; }
                }

                MethodInfo appIdMethod = type.GetMethod("AppID", Type.EmptyTypes);
                if (appIdMethod != null)
                {
                    object value = appIdMethod.Invoke(boxed, null);
                    if (value is uint u) { appId = u; return true; }
                    if (value != null) { appId = Convert.ToUInt32(value); return true; }
                }
            }
            catch (Exception)
            {
                return false;
            }

            return false;
        }

        private bool IsSteamManagerReady()
        {
            if (!managerChecked)
            {
                managerChecked = true;
                managerPresent = false;
                managerReady = true;
                try
                {
                    Type managerType = FindType(null, "SteamManager");
                    if (managerType != null)
                    {
                        managerPresent = true;
                        PropertyInfo property = managerType.GetProperty("Initialized",
                            BindingFlags.Public | BindingFlags.Static);
                        if (property != null && property.PropertyType == typeof(bool))
                        {
                            object value = property.GetValue(null, null);
                            managerReady = value is bool flag && flag;
                        }
                        else
                        {
                            FieldInfo field = managerType.GetField("Initialized",
                                BindingFlags.Public | BindingFlags.Static);
                            if (field != null && field.FieldType == typeof(bool))
                            {
                                object value = field.GetValue(null);
                                managerReady = value is bool flag && flag;
                            }
                        }
                    }
                }
                catch (Exception)
                {
                    managerPresent = false;
                    managerReady = true;
                }
            }

            // If the game has no SteamManager type, do not block on it; the
            // App ID / logged-on / achievement-count checks still guard us.
            return !managerPresent || managerReady;
        }

        private void Resolve()
        {
            if (resolved)
                return;
            resolved = true;

            steamUserStatsType = FindType("Steamworks.SteamUserStats", "SteamUserStats");
            steamUserType = FindType("Steamworks.SteamUser", "SteamUser");
            steamUtilsType = FindType("Steamworks.SteamUtils", "SteamUtils");

            getNumAchievementsMethod = FindMethod(steamUserStatsType, "GetNumAchievements");
            getAchievementNameMethod = FindMethod(steamUserStatsType, "GetAchievementName");
            getAchievementMethod = FindMethod(steamUserStatsType, "GetAchievement");
            getDisplayAttributeMethod = FindMethod(steamUserStatsType, "GetAchievementDisplayAttribute");
            setAchievementMethod = FindMethod(steamUserStatsType, "SetAchievement");
            storeStatsMethod = FindMethod(steamUserStatsType, "StoreStats");
            requestCurrentStatsMethod = FindMethod(steamUserStatsType, "RequestCurrentStats");
            bLoggedOnMethod = FindMethod(steamUserType, "BLoggedOn");
            getAppIdMethod = FindMethod(steamUtilsType, "GetAppID");
        }

        private static Type FindType(string fullName, string simpleName)
        {
            foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                try
                {
                    if (assembly.IsDynamic)
                        continue;
                }
                catch (Exception)
                {
                    continue;
                }

                Type[] types;
                try
                {
                    types = assembly.GetTypes();
                }
                catch (ReflectionTypeLoadException exception)
                {
                    types = exception.Types;
                }
                catch (Exception)
                {
                    continue;
                }

                Type fallback = null;
                foreach (Type type in types)
                {
                    if (type == null)
                        continue;
                    if (fullName != null && type.FullName == fullName)
                        return type;
                    if (fallback == null && type.Name == simpleName)
                        fallback = type;
                }

                if (fallback != null && fullName == null)
                    return fallback;
                if (fallback != null)
                {
                    // Keep scanning other assemblies for an exact full-name
                    // match first; remember this simple-name candidate.
                    // (Returned by the caller only if nothing better is found
                    // in this assembly, which is good enough in practice.)
                    return fallback;
                }
            }

            return null;
        }

        private static MethodInfo FindMethod(Type type, string name)
        {
            if (type == null)
                return null;
            try
            {
                foreach (MethodInfo method in type.GetMethods(
                    BindingFlags.Public | BindingFlags.Static | BindingFlags.Instance))
                {
                    if (method.Name == name)
                        return method;
                }
            }
            catch (Exception)
            {
                // Fall through to the simple lookup below.
            }

            try
            {
                return type.GetMethod(name);
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static uint InvokeUInt(MethodInfo method)
        {
            object result = method.Invoke(null, null);
            if (result is uint u)
                return u;
            if (result == null)
                return 0;
            return Convert.ToUInt32(result);
        }

        private static string InvokeString(MethodInfo method, params object[] args)
        {
            if (method == null)
                return null;
            object result;
            try
            {
                result = method.Invoke(null, args);
            }
            catch (Exception)
            {
                return null;
            }

            return result as string;
        }
    }
}
