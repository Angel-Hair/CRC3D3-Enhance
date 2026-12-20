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
        internal FovController Fov;
        internal GlobalStealthController Stealth;
        internal ProtagonistVisibility Visibility;

        private void Awake()
        {
            Instance = this;
            Log = Logger;
            try
            {
                ConfigModel = new ModConfig(Config);
                FpsUnlocker.Initialize();
                Visibility = new ProtagonistVisibility();
                FirstPerson = new FirstPersonController(ConfigModel);
                Fov = new FovController(ConfigModel);
                Stealth = new GlobalStealthController(ConfigModel);
                Menu = new SettingsMenu(ConfigModel, FirstPerson, Stealth, Fov);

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
                if (ConfigModel.PendingFovMigration && GameProbe.TryGetGameFov(out float gameFov))
                    ConfigModel.CompleteFovMigration(gameFov);
                Menu?.Tick();
                FpsUnlocker.Tick(ConfigModel);
                FpsCounterTweak.Tick(ConfigModel);
                CursorForce.Tick(ConfigModel);
                FirstPerson?.Tick(Time.deltaTime);
                Stealth?.Tick();
                SyncVisibility(false);
            }
            catch (Exception exception)
            {
                Log?.LogError(exception);
                try { FirstPerson?.StopExternally("fps.stop.updateFailed", false); } catch { }
                try { Stealth?.StopExternally("updateFailed"); } catch { }
                try { SyncVisibility(true); } catch { }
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
                Stealth?.StopExternally("sceneChanged");
                SyncVisibility(true);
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
                Stealth?.StopExternally("pluginUnload");
                Fov?.Restore();
                Visibility?.RestoreAll();
                Menu?.Dispose();
                HarmonyPatches.Dispose();
                FpsUnlocker.Restore();
                FpsCounterTweak.Restore();
                CursorForce.Restore();
            }
            catch (Exception exception) { Log?.LogError(exception); }
        }

        /// <summary>
        /// 把第一人称与该帧的隐身请求汇总到唯一的主角可见性服务。
        /// 在城市自由活动 / 夜战之外由各自的控制器自动撤销来源，这里只做同步。
        /// </summary>
        internal void SyncVisibility(bool force)
        {
            ProtagonistVisibility visibility = Visibility;
            if (visibility == null) return;

            FirstPersonController fp = FirstPerson;
            GlobalStealthController stealth = Stealth;
            Maid fpsMaid = fp != null ? fp.VisibilityTarget : null;
            Maid stealthMaid = stealth != null ? stealth.TargetMaid : null;
            if (fpsMaid == null && stealthMaid == null)
            {
                visibility.Sync(null, ProtagonistVisibility.Sources.None, force);
                return;
            }

            Maid target = fpsMaid ?? stealthMaid;
            ProtagonistVisibility.Sources sources = ProtagonistVisibility.Sources.None;
            if (fpsMaid != null)
            {
                if (fp.HeadHideRequested) sources |= ProtagonistVisibility.Sources.Head;
                if (fp.WholeBodyHideRequested) sources |= ProtagonistVisibility.Sources.WholeBody;
                if (fp.FixedCameraHideRequested) sources |= ProtagonistVisibility.Sources.FixedCamera;
            }
            if (stealth != null && stealth.IsActive && stealthMaid != null &&
                (fpsMaid == null || fpsMaid == stealthMaid))
                sources |= ProtagonistVisibility.Sources.GlobalStealth;

            visibility.Sync(target, sources, force);
        }
    }
}
