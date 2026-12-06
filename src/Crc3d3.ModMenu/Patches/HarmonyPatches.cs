using System;
using System.Reflection;
using BepInEx.Logging;
using CrcMove;
using CrcMove.Controller;
using HarmonyLib;
using UnityEngine;

namespace Crc3d3.ModMenu
{
    internal static class HarmonyPatches
    {
        private static Harmony _harmony;
        private static ManualLogSource _log;

        internal static void Install(ModConfig config, ManualLogSource log)
        {
            _log = log;
            _harmony = new Harmony(PluginInfo.Guid);
            PatchSafe(typeof(PlayerInput), "ProcessInput", prefix: nameof(MenuInputPrefix));
            PatchSafe(typeof(CRC.GameInputLayer), "ProcessInput", prefix: nameof(MenuInputPrefix));
            PatchSafe(typeof(UltimateOrbitCamera), "Update", prefix: nameof(OrbitPrefix), postfix: nameof(OrbitPostfix));
            PatchSafe(typeof(BaseMoveController), "CalculateMoveVector", postfix: nameof(MoveVectorPostfix));
            PatchSafe(typeof(PlayerMoveController), "SetDirection", prefix: nameof(SetDirectionPrefix));
            PatchSafe(typeof(PlayerMoveController), "Update", postfix: nameof(PlayerUpdatePostfix));
            PatchSafe(typeof(PlayerInput), "ProcessAutoMove", prefix: nameof(NoAutoMovePrefix), parameters: new[] { typeof(bool), typeof(bool) });
            PatchSafe(typeof(AdvSystem.MessageManager), "ProcessInput", prefix: nameof(MessageInputPrefix));
            PatchSafe(typeof(ApplicationConfigManager.System), "Apply", postfix: nameof(GameConfigAppliedPostfix));
            log.LogInfo("Harmony patches installed.");
        }

        private static void PatchSafe(Type type, string methodName, string prefix = null, string postfix = null, Type[] parameters = null)
        {
            try
            {
                MethodInfo original = AccessTools.DeclaredMethod(type, methodName, parameters ?? Type.EmptyTypes);
                if (original == null)
                {
                    _log?.LogWarning("Patch target not found: " + type.FullName + "." + methodName);
                    return;
                }
                HarmonyMethod prefixMethod = prefix == null ? null : new HarmonyMethod(typeof(HarmonyPatches), prefix) { priority = Priority.Last };
                HarmonyMethod postfixMethod = postfix == null ? null : new HarmonyMethod(typeof(HarmonyPatches), postfix) { priority = Priority.Last };
                _harmony.Patch(original, prefix: prefixMethod, postfix: postfixMethod);
                _log?.LogInfo("Patched " + type.Name + "." + methodName);
            }
            catch (Exception exception)
            {
                _log?.LogWarning("Patch failed " + type.FullName + "." + methodName + ": " + exception.Message);
            }
        }

        private static bool MenuInputPrefix() => !ModMenu.IsOpen;

        private static void OrbitPrefix(UltimateOrbitCamera __instance, out bool __state)
        {
            __state = __instance.manualInputBlocked;
            try
            {
                if (ModMenu.IsOpen || FirstPersonController.BlocksOrbit(__instance))
                    __instance.manualInputBlocked = true;
                FirstPersonController.Instance?.BeforeOrbit(__instance);
            }
            catch (Exception exception)
            {
                Plugin.Log?.LogWarning("OrbitPrefix: " + exception.Message);
            }
        }

        private static void OrbitPostfix(UltimateOrbitCamera __instance, bool __state)
        {
            try
            {
                FirstPersonController.Instance?.AfterOrbit(__instance);
            }
            catch (Exception exception)
            {
                Plugin.Log?.LogWarning("OrbitPostfix: " + exception.Message);
            }
            __instance.manualInputBlocked = __state;
        }

        private static void MoveVectorPostfix(BaseMoveController __instance, ref Vector3 __result)
        {
            try { FirstPersonController.ModifyMoveVector(__instance, ref __result); }
            catch (Exception exception) { Plugin.Log?.LogWarning("MoveVectorPostfix: " + exception.Message); }
        }

        private static bool SetDirectionPrefix(PlayerMoveController __instance)
        {
            try { return !FirstPersonController.ShouldSkipDirection(__instance); }
            catch { return true; }
        }

        private static void PlayerUpdatePostfix(PlayerMoveController __instance)
        {
            try { FirstPersonController.AfterPlayerUpdate(__instance); }
            catch (Exception exception) { Plugin.Log?.LogWarning("PlayerUpdatePostfix: " + exception.Message); }
        }

        private static bool NoAutoMovePrefix() => !FirstPersonController.IsActive;

        private static bool MessageInputPrefix()
        {
            try { return !FirstPersonController.SuppressAdvanceClick; }
            catch { return true; }
        }

        private static void GameConfigAppliedPostfix()
        {
            try { FpsUnlocker.ReapplyFromGame(); }
            catch (Exception exception) { Plugin.Log?.LogWarning("Fps reapply: " + exception.Message); }
        }

        internal static void Dispose()
        {
            try { _harmony?.UnpatchSelf(); } catch { }
            _harmony = null;
        }
    }
}

