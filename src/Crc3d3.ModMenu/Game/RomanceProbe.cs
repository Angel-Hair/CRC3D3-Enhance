using CRCRomanceSystem;
using UnityEngine;

namespace Crc3d3.ModMenu
{
    internal static class RomanceProbe
    {
        internal static bool TryGet(out Maid actor, out string reason)
        {
            actor = null;
            reason = string.Empty;
            try
            {
                PlayController controller = PlayController.Active;
                if (controller == null || !controller.isActiveAndEnabled)
                {
                    reason = "夜战会话未开始";
                    return false;
                }

                SceneRomanceSystemController owner = SceneRomanceSystemController.Instance;
                if (owner == null || !owner.IsSessionOpen || owner.SessionParams == null ||
                    owner.SessionParams.PlayStatus == null)
                {
                    reason = "夜战会话未打开";
                    return false;
                }

                if (owner.RomanceSystemPhaseManager == null ||
                    owner.RomanceSystemPhaseManager.NowPhase != RomanceSystemPhaseObject.RomanceSystemPhaseName.Main)
                {
                    reason = "不在夜战主阶段";
                    return false;
                }

                actor = GameProbe.ActivePlayerActor();
                if (actor == null)
                {
                    reason = "夜战中没有玩家男主 actor";
                    return false;
                }
                if (!actor.Visible)
                {
                    reason = "男主当前被剧情隐藏";
                    return false;
                }
                if (actor.body0 == null || !actor.body0.isLoadedBody || actor.body0.trsHead == null)
                {
                    reason = "男主模型/头部骨骼尚未加载";
                    return false;
                }
                return true;
            }
            catch (System.Exception exception)
            {
                reason = "夜战状态读取失败：" + GameProbe.ShortError(exception);
                return false;
            }
        }

        internal static int SessionKey()
        {
            try
            {
                PlayController controller = PlayController.Active;
                return controller == null ? 0 : controller.GetInstanceID() * 397 ^ GameProbe.SceneHandle;
            }
            catch { return 0; }
        }

        internal static bool IsControllerActive
        {
            get
            {
                try { return PlayController.Active != null; }
                catch { return false; }
            }
        }
    }
}
