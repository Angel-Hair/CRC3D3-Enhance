using CRCRomanceSystem;

namespace Crc3d3.Enhance
{
    internal static class RomanceProbe
    {
        /// <summary>进入第一人称的完整条件：会话 + Main 阶段 + 演员可见且身体已加载。</summary>
        internal static bool TryGet(out Maid actor, out Reason reason)
        {
            if (!TryGetSession(out actor, out reason)) return false;
            try
            {
                if (!actor.Visible)
                {
                    reason = new Reason("reason.romance.actorHidden");
                    return false;
                }
                if (actor.body0 == null || !actor.body0.isLoadedBody || actor.body0.trsHead == null)
                {
                    reason = new Reason("reason.romance.bodyNotLoaded");
                    return false;
                }
                return true;
            }
            catch (System.Exception exception)
            {
                reason = new Reason("reason.romance.readFailed", GameProbe.ShortError(exception));
                return false;
            }
        }

        /// <summary>
        /// 已激活时的维持条件：会话还在、阶段还是 Main、演员还在。
        /// 不看相机与可见性——换体位的黑屏淡入淡出、身体重载都是瞬时状态，不该把会话停掉。
        /// </summary>
        internal static bool TryGetSession(out Maid actor, out Reason reason)
        {
            actor = null;
            reason = Reason.None;
            try
            {
                PlayController controller = PlayController.Active;
                if (controller == null || !controller.isActiveAndEnabled)
                {
                    reason = new Reason("reason.romance.noSession");
                    return false;
                }

                SceneRomanceSystemController owner = SceneRomanceSystemController.Instance;
                if (owner == null || !owner.IsSessionOpen || owner.SessionParams == null ||
                    owner.SessionParams.PlayStatus == null)
                {
                    reason = new Reason("reason.romance.notOpen");
                    return false;
                }

                if (owner.RomanceSystemPhaseManager == null ||
                    owner.RomanceSystemPhaseManager.NowPhase != RomanceSystemPhaseObject.RomanceSystemPhaseName.Main)
                {
                    reason = new Reason("reason.romance.notMainPhase");
                    return false;
                }

                actor = GameProbe.ActivePlayerActor();
                if (actor == null)
                {
                    reason = new Reason("reason.romance.noActor");
                    return false;
                }
                if (actor.body0 == null)
                {
                    reason = new Reason("reason.romance.bodyNotLoaded");
                    return false;
                }
                return true;
            }
            catch (System.Exception exception)
            {
                reason = new Reason("reason.romance.readFailed", GameProbe.ShortError(exception));
                return false;
            }
        }
    }
}
