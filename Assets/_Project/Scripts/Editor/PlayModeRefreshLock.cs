using UnityEditor;

namespace YBR.EditorTools
{
    /// <summary>
    /// N-203, a hard guard: while the editor is playing, assets are not refreshed by themselves. A file written into Assets/ during a
    /// playtest would otherwise make the editor import it at once ("Hold on…" over the player's game) and recompile.
    /// DisallowAutoRefresh counts, so it is taken once per play session and given back once; whether this session holds it is kept in
    /// SessionState, which survives a domain reload, and the state is set right again on every load: playing means held, edit mode
    /// means released, so a reload in the middle of Play can neither double-lock nor leave it locked for good.
    /// </summary>
    [InitializeOnLoad]
    static class PlayModeRefreshLock
    {
        const string k_Held = "ybr.playRefreshLock";

        static PlayModeRefreshLock()
        {
            EditorApplication.playModeStateChanged += OnChanged;
            // After a reload (or at editor start) bring the state in line with where the editor is now.
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                Hold();
            else
                Release();
        }

        static void OnChanged(PlayModeStateChange change)
        {
            switch (change)
            {
                case PlayModeStateChange.ExitingEditMode:
                case PlayModeStateChange.EnteredPlayMode:
                    Hold();
                    break;
                case PlayModeStateChange.EnteredEditMode:
                    Release();
                    break;
            }
        }

        static void Hold()
        {
            if (SessionState.GetBool(k_Held, false))
                return;
            SessionState.SetBool(k_Held, true);
            AssetDatabase.DisallowAutoRefresh();
        }

        static void Release()
        {
            if (!SessionState.GetBool(k_Held, false))
                return;
            SessionState.SetBool(k_Held, false);
            AssetDatabase.AllowAutoRefresh();
        }
    }
}
