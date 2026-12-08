using CRCRomanceSystem;

namespace Crc3d3.Enhance
{
    internal static class RomanceProbe
    {
        internal static bool TryGet(out Maid actor, out Reason reason)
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

        internal static int SessionKey()
        {
            try
            {
                PlayController controller = PlayController.Active;
                return controller == null ? 0 : controller.GetInstanceID() * 397 ^ GameProbe.SceneHandle;
            }
            catch { return 0; }
        }
    }
}
