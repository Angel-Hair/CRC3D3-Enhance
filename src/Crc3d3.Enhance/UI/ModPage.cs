using UnityEngine;

namespace Crc3d3.Enhance
{
    internal abstract class ModPage
    {
        internal abstract string Title { get; }
        internal abstract void Draw(PageBuilder page);
    }

    /// <summary>菜单状态栏右下角的帧率统计。</summary>
    internal static class FpsMeter
    {
        private static int _frames;
        private static float _time;
        private static int _value;

        internal static int Value => _value;

        internal static void Tick()
        {
            _frames++;
            _time += Time.unscaledDeltaTime;
            if (_time < 0.5f) return;
            _value = Mathf.RoundToInt(_frames / _time);
            _frames = 0;
            _time = 0f;
        }
    }
}
