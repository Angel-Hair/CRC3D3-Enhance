using CrcMove.Controller;

namespace Crc3d3.Enhance
{
    /// <summary>
    /// 全局主角隐身（H）。
    ///
    /// 只在城市自由活动、夜战主阶段生效，不要求处于第一人称；进入 ADV、拍照、
    /// 小游戏、场景切换或主角更换后自动解除。解除后不记忆状态，需要玩家再次按下 H。
    /// </summary>
    internal sealed class GlobalStealthController
    {
        private readonly ModConfig _config;
        private bool _active;
        private Maid _maid;
        private int _sceneHandle;

        internal GlobalStealthController(ModConfig config)
        {
            _config = config;
        }

        internal bool IsActive => _active;
        internal Maid TargetMaid => _active ? _maid : null;
        internal string StatusText =>
            _active ? S.T("fp.stealth.state.on") : S.T("fp.stealth.state.off");

        internal void Tick()
        {
            if (!GameProbe.IsReady)
            {
                Deactivate("notReady");
                return;
            }

            bool toggle = _config.Enabled.Value && !SettingsMenu.IsOpen && GameProbe.IsGameFocused &&
                          _config.StealthHotkey.IsDown();
            if (!_active && !toggle) return;

            if (_active)
            {
                if (!_config.Enabled.Value)
                {
                    Deactivate("modOff");
                    return;
                }
                int sceneHandle = GameProbe.SceneHandle;
                if (sceneHandle != _sceneHandle)
                {
                    Deactivate("sceneChanged");
                    return;
                }
            }

            bool allowed = TryResolve(out Maid target, out string unavailableReason);

            if (_active)
            {
                if (!allowed)
                {
                    Deactivate("leftAllowedContext:" + unavailableReason);
                    return;
                }
                if (!ReferenceEquals(target, _maid))
                {
                    Deactivate("protagonistChanged");
                    return;
                }
            }

            if (!toggle) return;

            if (_active)
            {
                Deactivate("manual");
                return;
            }

            if (!allowed)
            {
                if (_config.Debug.Value)
                    Plugin.Log?.LogInfo("[Stealth] unavailable: " + unavailableReason);
                return;
            }

            _active = true;
            _maid = target;
            _sceneHandle = GameProbe.SceneHandle;
            Plugin.Log?.LogInfo("[Stealth] global hide on: " + target.name);
        }

        internal void StopExternally(string reason)
        {
            Deactivate(reason);
        }

        private void Deactivate(string reason)
        {
            if (!_active) return;
            _active = false;
            _maid = null;
            Plugin.Log?.LogInfo("[Stealth] global hide off: " + reason);
        }

        private static bool TryResolve(out Maid maid, out string reason)
        {
            maid = null;
            reason = null;

            if (GameProbe.IsPhotoModeActive)
            {
                reason = "photo";
                return false;
            }

            // 夜战：正常流程里由外层 ADV 脚本挂起并启动，整个主阶段期间
            // GameManager.isADVMode 都为 true。因此必须先判断夜战会话，不能被
            // 全局 ADV 标志拦截；不限定第一人称还是原生视角。
            if (RomanceProbe.TryGetSession(out Maid actor, out _) && actor != null && actor.body0 != null)
            {
                maid = actor;
                return true;
            }

            if (GameProbe.IsAdvMode)
            {
                reason = "adv";
                return false;
            }

            // 城市自由活动。小游戏/拍照/菜单等会关闭场地操作，从而在这里自动解除。
            if (GameProbe.IsFieldOperationEnabled)
            {
                PlayerMoveController player = GameProbe.Player;
                if (player != null && player.maid != null && player.maid.body0 != null)
                {
                    maid = player.maid;
                    return true;
                }
            }

            reason = "notInFreeRoamOrNightBattle";
            return false;
        }
    }
}
