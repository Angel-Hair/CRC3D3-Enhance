using UnityEngine;

namespace Crc3d3.Enhance
{
    // 相机最终呈现要排在所有游戏相机脚本之后（已知 RootMotion.CameraController 为 10200），
    // 否则固定机位等相机位姿可能被后续脚本改写。
    [DefaultExecutionOrder(20000)]
    public sealed class FpsPoseDriver : MonoBehaviour
    {
        private void LateUpdate()
        {
            try { FirstPersonController.Instance?.Present(); }
            catch (System.Exception exception) { Plugin.Log?.LogError(exception); }
            try { Plugin.Instance?.Fov?.Tick(FirstPersonController.IsActive); }
            catch (System.Exception exception) { Plugin.Log?.LogError(exception); }
            try { Plugin.Instance?.SyncVisibility(false); }
            catch (System.Exception exception) { Plugin.Log?.LogError(exception); }
        }
    }
}
