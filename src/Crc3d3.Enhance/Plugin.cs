using System;
using BepInEx;
using BepInEx.Logging;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Crc3d3.Enhance
{
    [BepInPlugin(PluginInfo.Guid, PluginInfo.Name, PluginInfo.Version)]
    public sealed class Plugin : BaseUnityPlugin
    {
        internal static Plugin Instance;
        internal static ManualLogSource Log;
        internal ModConfig ConfigModel;
        internal SettingsMenu Menu;
        internal FirstPersonController FirstPerson;

        private void Awake()
        {
            Instance = this;
            Log = Logger;
            try
            {
                ConfigModel = new ModConfig(Config);
                FpsUnlocker.Initialize();
                FirstPerson = new FirstPersonController(ConfigModel);
                Menu = new SettingsMenu(ConfigModel, FirstPerson);

                var driver = new GameObject("Crc3d3Enhance.Driver");
                driver.hideFlags = HideFlags.HideAndDontSave;
                DontDestroyOnLoad(driver);
                // 一个负责帧首推进（视角/转身/回中要先于游戏移动），一个负责帧末覆写相机。
                driver.AddComponent<FpsDriver>();
                driver.AddComponent<FpsPoseDriver>();

                Menu.Opened += FirstPerson.OnMenuOpened;
                Menu.Closed += FirstPerson.OnMenuClosed;
                SceneManager.activeSceneChanged += OnSceneChanged;
                HarmonyPatches.Install(ConfigModel, Logger);
                FpsUnlocker.ApplyFromConfig(ConfigModel);
                Log.LogInfo($"{PluginInfo.Name} {PluginInfo.Version} loaded. Unity={Application.unityVersion}");
            }
            catch (Exception exception)
            {
                Log.LogError("[Mod] init failed: " + exception);
            }
        }

        /// <summary>
        /// 由 <see cref="FpsDriver"/> 在帧首调用（执行序 -10000）。
        /// </summary>
        internal void UpdateFrame()
        {
            try
            {
                if (ConfigModel == null) return;
                Menu?.Tick();
                FpsUnlocker.Tick(ConfigModel);
                FpsCounterTweak.Tick(ConfigModel);
                CursorForce.Tick(ConfigModel);
                FirstPerson?.Tick(Time.deltaTime);
            }
            catch (Exception exception)
            {
                Log?.LogError(exception);
                try { FirstPerson?.StopExternally("fps.stop.updateFailed", false); } catch { }
            }
        }

        private void OnGUI()
        {
            try { Menu?.Draw(); }
            catch (Exception exception) { Log?.LogError(exception); }
        }

        private void OnSceneChanged(Scene previous, Scene next)
        {
            try
            {
                Menu?.Close();
                FirstPerson?.StopExternally("fps.stop.sceneChanged", false);
                FpsCounterTweak.Apply(ConfigModel);
            }
            catch (Exception exception) { Log?.LogError(exception); }
        }

        private void OnDestroy()
        {
            try
            {
                SceneManager.activeSceneChanged -= OnSceneChanged;
                FirstPerson?.StopExternally("fps.stop.pluginUnload");
                Menu?.Dispose();
                HarmonyPatches.Dispose();
                FpsUnlocker.Restore();
                FpsCounterTweak.Restore();
                CursorForce.Restore();
            }
            catch (Exception exception) { Log?.LogError(exception); }
        }
    }
}
