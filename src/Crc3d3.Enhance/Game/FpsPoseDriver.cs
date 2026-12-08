using UnityEngine;

namespace Crc3d3.Enhance
{
    [DefaultExecutionOrder(10000)]
    public sealed class FpsPoseDriver : MonoBehaviour
    {
        private void LateUpdate()
        {
            try { FirstPersonController.Instance?.Present(); }
            catch (System.Exception exception) { Plugin.Log?.LogError(exception); }
        }
    }
}

