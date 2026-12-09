using System;
using System.Reflection;
using BepInEx.Logging;
using CrcMove;
using CrcMove.Controller;
using HarmonyLib;
using UnityEngine;

namespace Crc3d3.Enhance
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
            PatchSafe(typeof(ApplicationConfigManager.System), "Apply", postfix: nameof(GameConfigAppliedPostfix));
            PatchSafe(typeof(ApplicationConfigManager.Game), "Apply", postfix: nameof(GameFpsCounterPostfix));
            // 游戏打开/关闭帧数显示时走 visible setter → Initialize；这是它被启用的唯一时刻。
            PatchSafe(typeof(SystemFpsCounter), "Initialize", postfix: nameof(GameFpsCounterPostfix));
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

        private static bool MenuInputPrefix() => !SettingsMenu.IsOpen;

        private static void OrbitPrefix(UltimateOrbitCamera __instance, out bool __state)
        {
            __state = __instance.manualInputBlocked;
            try
            {
                if (SettingsMenu.IsOpen || FirstPersonController.BlocksOrbit(__instance) || CursorForce.Active)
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

        private static void GameConfigAppliedPostfix()
        {
            try { FpsUnlocker.ReapplyFromGame(); }
            catch (Exception exception) { Plugin.Log?.LogWarning("Fps reapply: " + exception.Message); }
        }

        private static void GameFpsCounterPostfix()
        {
            try { FpsCounterTweak.Apply(Plugin.Instance != null ? Plugin.Instance.ConfigModel : null); }
            catch (Exception exception) { Plugin.Log?.LogWarning("Fps text: " + exception.Message); }
        }

        internal static void Dispose()
        {
            try { _harmony?.UnpatchSelf(); } catch { }
            _harmony = null;
        }
    }
}
