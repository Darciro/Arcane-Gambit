using ArcaneGambit.Game;
using ArcaneGambit.Rules;
using UnityEditor;
using UnityEngine;

namespace ArcaneGambit.EditorTools
{
    /// <summary>
    /// Development cheats, under "Arcane Gambit/Debug", on the GameManager component's context menu and as buttons on the
    /// "Debug Tools" object at the top of every scene. Ending a match needs Play Mode and an offline match; the
    /// XP and the wipe work in or out of Play Mode.
    /// </summary>
    static class DebugMenu
    {
        const string Root = "Arcane Gambit/Debug/";
        const string Context = "CONTEXT/GameManager/";
        const int XpGrant = 100;
        // Set while Play Mode is being left to wipe the saves, so nothing the game writes on its way out survives.
        const string WipePending = "ArcaneGambit.DebugMenu.WipePending";

        [MenuItem(Root + "Add 100 XP", priority = 0)]
        internal static void AddXp()
        {
            CareerStore.GrantXp(XpGrant);
            Debug.Log($"[Debug] +{XpGrant} XP → {CareerStore.TotalXp} XP, level {CareerStore.Level}, {CareerStore.CurrentRank}.");
        }

        // A won match against the AI pays 90 XP, so the next victory crosses into the next rank.
        [MenuItem(Root + "Set XP Just Before Next Rank", priority = 1)]
        internal static void NearNextRank()
        {
            if (Career.NextRank(CareerStore.CurrentRank) is not Rank next)
            {
                Debug.Log("[Debug] Already at the highest rank.");
                return;
            }
            long target = Career.RequiredXp(Career.RankLevel(next)) - 30;
            CareerStore.GrantXp(target - CareerStore.TotalXp);
            Debug.Log($"[Debug] {CareerStore.TotalXp} XP, level {CareerStore.Level}: win a match to become {next}.");
        }

        [MenuItem(Root + "Win Current Match", priority = 20)]
        internal static void WinMatch() => EndMatch(ActiveGame(), victory: true);

        [MenuItem(Root + "Lose Current Match", priority = 21)]
        internal static void LoseMatch() => EndMatch(ActiveGame(), victory: false);

        // The promotion ceremony only plays at a match's end, so the rank has to be crossed by the match itself.
        [MenuItem(Root + "Win Current Match With Promotion", priority = 22)]
        internal static void WinWithPromotion()
        {
            if (!CanEndMatch())
            {
                Debug.LogWarning("[Debug] No offline match is running in Play Mode.");
                return;
            }
            NearNextRank();
            WinMatch();
        }

        [MenuItem(Root + "Win Current Match", validate = true)]
        [MenuItem(Root + "Lose Current Match", validate = true)]
        [MenuItem(Root + "Win Current Match With Promotion", validate = true)]
        internal static bool CanEndMatch() => CanEnd(ActiveGame());

        [MenuItem(Context + "Debug: Win Match")]
        static void WinFromContext(MenuCommand command) => EndMatch(command.context as GameManager, victory: true);

        [MenuItem(Context + "Debug: Lose Match")]
        static void LoseFromContext(MenuCommand command) => EndMatch(command.context as GameManager, victory: false);

        [MenuItem(Context + "Debug: Win Match", validate = true)]
        [MenuItem(Context + "Debug: Lose Match", validate = true)]
        static bool CanEndFromContext(MenuCommand command) => CanEnd(command.context as GameManager);

        [MenuItem(Context + "Debug: Add 100 XP")]
        static void AddXpFromContext(MenuCommand command) => AddXp();

        [MenuItem(Context + "Debug: Set XP Just Before Next Rank")]
        static void NearNextRankFromContext(MenuCommand command) => NearNextRank();

        [MenuItem(Root + "Reset All Saved Data…", priority = 40)]
        internal static void ResetAll()
        {
            if (!EditorUtility.DisplayDialog("Reset all saved data",
                    "Deletes every PlayerPrefs key of this project: career and XP, decks, settings and war names.\n\n" +
                    (EditorApplication.isPlaying ? "Play Mode will be stopped first.\n\n" : "") + "This cannot be undone.",
                    "Reset", "Cancel"))
                return;
            if (!EditorApplication.isPlaying)
            {
                Wipe();
                return;
            }
            SessionState.SetBool(WipePending, true);
            EditorApplication.ExitPlaymode();
        }

        [InitializeOnLoadMethod]
        static void WatchPlayMode() => EditorApplication.playModeStateChanged += state =>
        {
            if (state != PlayModeStateChange.EnteredEditMode || !SessionState.GetBool(WipePending, false)) return;
            SessionState.EraseBool(WipePending);
            Wipe();
        };

        static void Wipe()
        {
            PlayerPrefs.DeleteAll();
            PlayerPrefs.Save();
            CareerStore.Forget();
            Debug.Log("[Debug] All saved data was reset.");
        }

        static GameManager ActiveGame() =>
            EditorApplication.isPlaying ? Object.FindAnyObjectByType<GameManager>() : null;

        static bool CanEnd(GameManager game) => EditorApplication.isPlaying && game != null && game.CanDebugEndMatch;

        static void EndMatch(GameManager game, bool victory)
        {
            if (!CanEnd(game))
            {
                Debug.LogWarning("[Debug] No offline match is running in Play Mode.");
                return;
            }
            game.DebugEndMatch(victory);
        }
    }

    [CustomEditor(typeof(DebugTools))]
    sealed class DebugToolsEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            EditorGUILayout.LabelField("Career", EditorStyles.boldLabel);
            EditorGUILayout.LabelField($"{CareerStore.TotalXp} XP · level {CareerStore.Level} · {CareerStore.CurrentRank}");
            if (GUILayout.Button("Add 100 XP")) DebugMenu.AddXp();
            if (GUILayout.Button("Set XP Just Before Next Rank")) DebugMenu.NearNextRank();

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Match", EditorStyles.boldLabel);
            using (new EditorGUI.DisabledScope(!DebugMenu.CanEndMatch()))
            {
                if (GUILayout.Button("Win Current Match")) DebugMenu.WinMatch();
                if (GUILayout.Button("Win Current Match With Promotion")) DebugMenu.WinWithPromotion();
                if (GUILayout.Button("Lose Current Match")) DebugMenu.LoseMatch();
            }

            EditorGUILayout.Space();
            if (GUILayout.Button("Reset All Saved Data…")) DebugMenu.ResetAll();
        }

        // The match buttons follow the scene: they light up once a match is running.
        public override bool RequiresConstantRepaint() => true;
    }
}
