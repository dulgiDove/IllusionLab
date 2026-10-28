using System;
using System.Collections.Generic;
using UnityEngine;

namespace IllusionGame.Player
{
    public static class GameplayInputBlocker
    {
        private static readonly HashSet<object> blockers = new();
        private static readonly HashSet<object> activeGameplayOwners = new();

        public static event Action<bool> BlockedChanged;
        public static bool IsBlocked => blockers.Count > 0;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetState()
        {
            blockers.Clear();
            activeGameplayOwners.Clear();
            BlockedChanged = null;
            ApplyCursorState();
        }

        public static void SetBlocked(object owner, bool blocked)
        {
            if (owner == null) return;

            var changed = blocked ? blockers.Add(owner) : blockers.Remove(owner);
            if (!changed) return;

            ApplyCursorState();
            BlockedChanged?.Invoke(IsBlocked);
        }

        public static void SetGameplayActive(object owner, bool active)
        {
            if (owner == null) return;
            if (active) activeGameplayOwners.Add(owner);
            else activeGameplayOwners.Remove(owner);
            ApplyCursorState();
        }

        private static void ApplyCursorState()
        {
            var gameplayHasFocus = activeGameplayOwners.Count > 0 && !IsBlocked;
            Cursor.lockState = gameplayHasFocus ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !gameplayHasFocus;
        }
    }
}
