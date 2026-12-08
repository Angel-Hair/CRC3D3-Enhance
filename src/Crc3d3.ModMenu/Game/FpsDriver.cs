using UnityEngine;

namespace Crc3d3.ModMenu
{
    /// <summary>
    /// 每帧的第一人称状态推进，固定在所有默认执行序的脚本之前。
    ///
    /// 视角积分、A/D 转身、回中必须在游戏移动控制器之前完成，否则"本帧用哪一帧的朝向算位移"
    /// 取决于引擎的组件顺序，会出现不可复现的一帧延迟。
    /// </summary>
    [DefaultExecutionOrder(-10000)]
    public sealed class FpsDriver : MonoBehaviour
    {
        private void Update()
        {
            try { Plugin.Instance?.UpdateFrame(); }
            catch (System.Exception exception) { Plugin.Log?.LogError(exception); }
        }
    }
}
