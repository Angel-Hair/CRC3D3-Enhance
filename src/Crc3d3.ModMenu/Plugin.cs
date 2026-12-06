using System;
using BepInEx;
using BepInEx.Logging;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Crc3d3.ModMenu
{
    [BepInPlugin(PluginInfo.Guid, PluginInfo.Name, PluginInfo.Version)]
    public sealed class Plugin : BaseUnityPlugin
    {
        internal static Plugin Instance;
        internal static ManualLogSource Log;
        internal ModConfig ConfigModel;
        internal ModMenu Menu;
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
                Menu = new ModMenu(ConfigModel, FirstPerson);
                var poseObject = new GameObject("Crc3d3ModMenu.PoseDriver");
                poseObject.hideFlags = HideFlags.HideAndDontSave;
                DontDestroyOnLoad(poseObject);
                poseObject.AddComponent<FpsPoseDriver>();
                Menu.Opened += FirstPerson.OnMenuOpened;
                Menu.Closed += FirstPerson.OnMenuClosed;
                SceneManager.activeSceneChanged += OnSceneChanged;
                HarmonyPatches.Install(ConfigModel, Logger);
                FpsUnlocker.ApplyFromConfig(ConfigModel);
                Log.LogInfo($"{PluginInfo.Name} {PluginInfo.Version} loaded. Unity={Application.unityVersion}");
            }
            catch (Exception exception)
            {
                Log.LogError("初始化失败：" + exception);
            }
        }

        private void Update()
        {
            try
            {
                if (ConfigModel == null) return;
                Menu?.Tick();
                FpsUnlocker.Tick(ConfigModel);
                FirstPerson?.Tick(Time.deltaTime);
            }
            catch (Exception exception)
            {
                Log?.LogError(exception);
                try { FirstPerson?.StopExternally("更新异常，已恢复相机。", false); } catch { }
            }
        }

        private void LateUpdate()
        {
            // 第一人称位姿由 FpsPoseDriver 以更高的执行顺序写入，确保晚于游戏自身的 LateUpdate。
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
                FirstPerson?.StopExternally("场景切换，已退出第一人称。", false);
            }
            catch (Exception exception) { Log?.LogError(exception); }
        }

        private void OnDestroy()
        {
            try
            {
                SceneManager.activeSceneChanged -= OnSceneChanged;
                FirstPerson?.StopExternally("插件卸载");
                Menu?.Dispose();
                HarmonyPatches.Dispose();
                FpsUnlocker.Restore();
            }
            catch (Exception exception) { Log?.LogError(exception); }
        }
    }
}

