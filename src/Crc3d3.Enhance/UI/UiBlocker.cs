using System;
using UnityEngine;
using UnityEngine.UI;

namespace Crc3d3.Enhance
{
    /// <summary>
    /// 菜单是 IMGUI，不参与 uGUI 的射线检测，所以点在菜单上的鼠标会穿透到下面的游戏 UI。
    ///
    /// 旧做法是菜单打开期间直接禁用游戏的 EventSystem：点击确实被挡住了，但也掐断了指针事件。
    /// 游戏里靠 <c>IPointerExitHandler</c> 收起的悬停高亮与帮助面板再也收不起来，
    /// 会一直停在展开状态留在屏幕上（<c>ToolHelpPopButton</c> / <c>SimpleExplanationPop</c> /
    /// <c>MouseOverItem</c> 等，全游戏有二十多个实现），看上去就像凭空多了一块背景。
    ///
    /// 现在改为在所有 Canvas 之上铺一张近乎全透明的 Graphic：uGUI 射线全被它吃掉，
    /// 点击到不了游戏按钮；而游戏控件会因为"指针移到别的东西上"正常收到 PointerExit，
    /// 悬停状态自行恢复。EventSystem 保持启用，不再被冻结。
    /// </summary>
    internal sealed class UiBlocker
    {
        /// <summary>必须压过游戏自己的所有 Canvas（含 ScreenSpaceCamera 的排序）。</summary>
        private const int SortingOrder = 30000;

        /// <summary>
        /// alpha 取一个极小的非零值：完全透明在部分渲染路径下会被当作不需要绘制，
        /// 连带 GraphicRaycaster 也拿不到这个 Graphic。
        /// </summary>
        private static readonly Color Invisible = new Color(0f, 0f, 0f, 0.001f);

        /// <summary>创建失败（例如画布被抢先销毁）后的重试间隔，避免每帧刷错误日志。</summary>
        private const float RetryInterval = 3f;

        private GameObject _root;
        private bool _wanted;
        private float _nextRetry;

        /// <summary>菜单打开期间每帧维护：场景切换后游戏可能重建 Canvas，对象丢了就重建。</summary>
        internal void Keep()
        {
            if (!_wanted) return;
            if (_root != null)
            {
                SetActive(true);
                return;
            }
            Ensure();
        }

        internal void Enable()
        {
            _wanted = true;
            Ensure();
        }

        internal void Disable()
        {
            _wanted = false;
            SetActive(false);
        }

        internal void Dispose()
        {
            _wanted = false;
            if (_root == null) return;
            try { UnityEngine.Object.Destroy(_root); } catch { }
            _root = null;
        }

        private void Ensure()
        {
            if (_root != null)
            {
                SetActive(true);
                return;
            }
            if (Time.unscaledTime < _nextRetry) return;
            _nextRetry = Time.unscaledTime + RetryInterval;

            try
            {
                var root = new GameObject("Crc3d3Enhance.UiBlocker");
                root.hideFlags = HideFlags.HideAndDontSave;
                UnityEngine.Object.DontDestroyOnLoad(root);

                var canvas = root.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = SortingOrder;
                canvas.pixelPerfect = false;

                // 没有 GraphicRaycaster 的 Canvas 不会参与 EventSystem 的射线遍历。
                root.AddComponent<GraphicRaycaster>();

                var image = root.AddComponent<Image>();
                image.color = Invisible;
                image.raycastTarget = true;

                var rect = (RectTransform)root.transform;
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = Vector2.zero;
                rect.offsetMax = Vector2.zero;
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.localScale = Vector3.one;
                rect.localPosition = Vector3.zero;

                _root = root;
                _nextRetry = 0f;
                SetActive(_wanted);
                Plugin.Log?.LogInfo("[UI] raycast blocker created");
            }
            catch (Exception exception)
            {
                Plugin.Log?.LogWarning("[UI] create raycast blocker failed: " + GameProbe.ShortError(exception));
                _root = null;
            }
        }

        private void SetActive(bool value)
        {
            if (_root == null) return;
            try
            {
                if (_root.activeSelf != value) _root.SetActive(value);
            }
            catch (Exception exception)
            {
                Plugin.Log?.LogWarning("[UI] toggle raycast blocker failed: " + GameProbe.ShortError(exception));
                _root = null;
            }
        }
    }
}
