using System.Collections.Generic;
using UnityEngine;

namespace YBR.Core
{
    /// <summary>
    /// Something modal is open that owns the keyboard (a mini-game, a choice box): keys that open pages of their own (N, the achievements) wait.
    /// A panel calls Enter in OnEnable and Leave in OnDisable; destroyed ones drop out by themselves, and a scene change clears the lot.
    /// </summary>
    public static class UiBusy
    {
        static readonly HashSet<Object> s_Open = new();

        public static bool Any
        {
            get
            {
                s_Open.RemoveWhere(o => o == null);
                return s_Open.Count > 0;
            }
        }

        public static void Enter(Object who) => s_Open.Add(who);
        public static void Leave(Object who) => s_Open.Remove(who);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() => s_Open.Clear();
    }
}
