using System;
using System.Collections.Generic;
using UnityEngine;

namespace Crc3d3.Enhance
{
    /// <summary>
    /// 主角渲染器可见性的唯一写入点。
    ///
    /// 第一人称的头部隐藏、整角色隐藏，以及全局隐身、夜战固定机位，都会改同一批
    /// Renderer。这里按“隐藏来源”统一记账：只要还有任一来源要求隐藏，渲染器就保持
    /// 隐藏；最后一个来源释放时才按首次接管时的快照恢复。这样 H、B 和第一人称可以
    /// 以任意顺序开关。
    /// </summary>
    internal sealed class ProtagonistVisibility
    {
        [Flags]
        internal enum Sources
        {
            None = 0,
            Head = 1,
            WholeBody = 2,
            FixedCamera = 4,
            GlobalStealth = 8
        }

        private const float RefreshInterval = 0.15f;

        private static readonly TBody.SlotID[] HeadSlots =
        {
            TBody.SlotID.head, TBody.SlotID.eye, TBody.SlotID.hairF, TBody.SlotID.hairR, TBody.SlotID.hairS,
            TBody.SlotID.hairS_2, TBody.SlotID.hairT, TBody.SlotID.hairT_2, TBody.SlotID.hairAho,
            TBody.SlotID.headset, TBody.SlotID.accHead, TBody.SlotID.accHead_2, TBody.SlotID.accHana,
            TBody.SlotID.accHa, TBody.SlotID.accKami_1_, TBody.SlotID.accMiMiR, TBody.SlotID.accKamiSubR,
            TBody.SlotID.accMiMiL, TBody.SlotID.accKamiSubL, TBody.SlotID.accKami_2_, TBody.SlotID.accKami_3_,
            TBody.SlotID.accFace, TBody.SlotID.accHat, TBody.SlotID.accHat_2, TBody.SlotID.megane
        };

        private struct RendererState
        {
            internal bool Enabled;
            internal bool ForceRenderingOff;
        }

        private readonly Dictionary<Renderer, RendererState> _hidden =
            new Dictionary<Renderer, RendererState>();
        private readonly HashSet<Renderer> _wanted = new HashSet<Renderer>();
        private readonly List<Renderer> _scan = new List<Renderer>();
        private readonly List<Renderer> _stale = new List<Renderer>();

        private Maid _target;
        private Sources _sources;
        private float _nextRefresh;

        internal Maid Target => _target;
        internal Sources ActiveSources => _sources;
        internal int HiddenRendererCount => _hidden.Count;
        internal bool IsHiding => _target != null && _sources != Sources.None && _hidden.Count > 0;

        /// <summary>
        /// 同步当前目标与全部隐藏来源。来源或目标变化时立即应用；否则按间隔刷新。
        /// </summary>
        internal void Sync(Maid target, Sources sources, bool force)
        {
            if (target == null || sources == Sources.None)
            {
                RestoreAll();
                return;
            }

            if (!ReferenceEquals(target, _target))
            {
                RestoreAll();
                _target = target;
                force = true;
            }

            if (sources != _sources)
            {
                _sources = sources;
                force = true;
            }

            if (!force && Time.unscaledTime < _nextRefresh) return;
            _nextRefresh = Time.unscaledTime + RefreshInterval;
            Refresh();
        }

        internal void RestoreAll()
        {
            foreach (KeyValuePair<Renderer, RendererState> pair in _hidden)
            {
                Renderer renderer = pair.Key;
                if (renderer == null) continue;
                try
                {
                    renderer.enabled = pair.Value.Enabled;
                    renderer.forceRenderingOff = pair.Value.ForceRenderingOff;
                }
                catch { }
            }
            _hidden.Clear();
            _wanted.Clear();
            _target = null;
            _sources = Sources.None;
            _nextRefresh = 0f;
        }

        private void Refresh()
        {
            if (_target == null)
            {
                RestoreAll();
                return;
            }

            _wanted.Clear();
            bool all = (_sources & (Sources.WholeBody | Sources.FixedCamera | Sources.GlobalStealth)) != 0;
            bool head = (_sources & Sources.Head) != 0;

            if (all) CollectAll(_target, _wanted);

            if (head)
            {
                bool headOk = CollectHead(_target, _wanted);
                // 换体位/重载骨架时头和身体可能短暂消失。此时保留已经隐藏的头部，
                // 等下一轮刷新再同步新部件，不要在瞬间把头部露出来。
                if (!headOk && !all)
                {
                    ApplyExistingHidden();
                    return;
                }
            }

            _stale.Clear();
            foreach (KeyValuePair<Renderer, RendererState> pair in _hidden)
            {
                Renderer renderer = pair.Key;
                if (renderer == null || !_wanted.Contains(renderer)) _stale.Add(renderer);
            }
            for (int i = 0; i < _stale.Count; i++)
            {
                Renderer renderer = _stale[i];
                if (renderer == null)
                {
                    _hidden.Remove(renderer);
                    continue;
                }
                RendererState state = _hidden[renderer];
                try
                {
                    renderer.enabled = state.Enabled;
                    renderer.forceRenderingOff = state.ForceRenderingOff;
                }
                catch { }
                _hidden.Remove(renderer);
            }

            foreach (Renderer renderer in _wanted)
            {
                if (renderer == null) continue;
                if (!_hidden.TryGetValue(renderer, out RendererState state))
                {
                    state = new RendererState
                    {
                        Enabled = renderer.enabled,
                        ForceRenderingOff = renderer.forceRenderingOff
                    };
                    _hidden[renderer] = state;
                }
                ApplyHidden(renderer);
            }
        }

        private void ApplyExistingHidden()
        {
            foreach (Renderer renderer in _hidden.Keys)
            {
                if (renderer != null) ApplyHidden(renderer);
            }
        }

        private static void ApplyHidden(Renderer renderer)
        {
            if (!renderer.enabled && renderer.forceRenderingOff) return;
            renderer.enabled = false;
            renderer.forceRenderingOff = true;
        }

        private void CollectAll(Maid maid, HashSet<Renderer> into)
        {
            _scan.Clear();
            maid.GetComponentsInChildren(true, _scan);
            for (int i = 0; i < _scan.Count; i++)
            {
                Renderer renderer = _scan[i];
                if (renderer != null) into.Add(renderer);
            }
        }

        private bool CollectHead(Maid maid, HashSet<Renderer> into)
        {
            TBody body;
            Transform head;
            try
            {
                body = maid != null ? maid.body0 : null;
                if (body == null) return false;
                head = body.trsHead;
                if (head == null) return false;
            }
            catch
            {
                return false;
            }

            CollectObject(head.gameObject, into);
            try
            {
                if (body.goSlot != null)
                {
                    foreach (TBody.SlotID slot in HeadSlots)
                    {
                        int index = (int)slot;
                        if (index < 0 || index >= body.goSlot.Count) continue;
                        int count = body.goSlot.CountChildren(index);
                        for (int child = 0; child < count; child++)
                        {
                            TBodySkin skin = body.GetSlot(index, child);
                            if (skin != null && skin.obj != null) CollectObject(skin.obj, into);
                        }
                    }
                }
            }
            catch { }

            try
            {
                if (body.PrefabPresetObjects != null)
                {
                    if (body.PrefabPresetObjects.TryGetValue(TBody.PREFAB_PRESET_OBJ.OPAQUE_FACE, out GameObject face))
                        CollectObject(face, into);
                    if (body.PrefabPresetObjects.TryGetValue(TBody.PREFAB_PRESET_OBJ.TRANSPARENT_FACE,
                            out GameObject transparentFace))
                        CollectObject(transparentFace, into);
                }
            }
            catch { }

            return true;
        }

        private void CollectObject(GameObject root, HashSet<Renderer> into)
        {
            if (root == null) return;
            _scan.Clear();
            root.GetComponentsInChildren(true, _scan);
            for (int i = 0; i < _scan.Count; i++)
            {
                Renderer renderer = _scan[i];
                if (renderer != null) into.Add(renderer);
            }
        }
    }
}
