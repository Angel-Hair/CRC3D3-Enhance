using System.Collections.Generic;
using UnityEngine;

namespace Crc3d3.ModMenu
{
    internal sealed class HeadVisibility
    {
        private struct RendererState
        {
            internal bool ForceRenderingOff;
            internal bool Enabled;
        }

        private static readonly TBody.SlotID[] HeadSlots =
        {
            TBody.SlotID.head, TBody.SlotID.eye, TBody.SlotID.hairF, TBody.SlotID.hairR, TBody.SlotID.hairS,
            TBody.SlotID.hairS_2, TBody.SlotID.hairT, TBody.SlotID.hairT_2, TBody.SlotID.hairAho,
            TBody.SlotID.headset, TBody.SlotID.accHead, TBody.SlotID.accHead_2, TBody.SlotID.accHana,
            TBody.SlotID.accHa, TBody.SlotID.accKami_1_, TBody.SlotID.accMiMiR, TBody.SlotID.accKamiSubR,
            TBody.SlotID.accMiMiL, TBody.SlotID.accKamiSubL, TBody.SlotID.accKami_2_, TBody.SlotID.accKami_3_,
            TBody.SlotID.accFace, TBody.SlotID.accHat, TBody.SlotID.accHat_2, TBody.SlotID.megane
        };

        private readonly Dictionary<Renderer, RendererState> _headPrevious =
            new Dictionary<Renderer, RendererState>();
        private readonly HashSet<Renderer> _currentHead = new HashSet<Renderer>();
        private readonly List<Renderer> _buffer = new List<Renderer>();
        private readonly List<Renderer> _bodyRenderers = new List<Renderer>();
        private readonly List<bool> _bodyPrevious = new List<bool>();
        private TBody _body;
        private Transform _head;
        private int _mode;
        private bool _active;
        private bool _includeBodySkin;

        internal bool IsBodyHidden => _active && _mode == 1;

        internal void Start(TBody body, Transform head, Maid maid, int mode, bool includeBodySkin = false)
        {
            Stop();
            _body = body;
            _head = head;
            _mode = Mathf.Clamp(mode, 0, 2);
            _includeBodySkin = includeBodySkin;
            _active = true;
            if (_mode == 0) RefreshHead();
            else if (_mode == 1) HideBody(maid);
        }

        internal void SetMode(int mode, Maid maid, bool includeBodySkin = false)
        {
            if (!_active) return;
            mode = Mathf.Clamp(mode, 0, 2);
            if (mode == _mode && includeBodySkin == _includeBodySkin) return;
            RestoreAll();
            _mode = mode;
            _includeBodySkin = includeBodySkin;
            if (_mode == 0) RefreshHead();
            else if (_mode == 1) HideBody(maid);
        }

        internal void Refresh(Maid maid)
        {
            if (!_active) return;
            if (_mode == 0) RefreshHead();
            else if (_mode == 1 && _bodyRenderers.Count == 0) HideBody(maid);
        }

        private void RefreshHead()
        {
            if (_head == null) return;
            _currentHead.Clear();
            Collect(_head.gameObject);
            if (_includeBodySkin) CollectSlot(TBody.SlotID.body);
            if (_body != null && _body.goSlot != null)
            {
                foreach (TBody.SlotID slot in HeadSlots)
                {
                    CollectSlot(slot);
                }
            }

            if (_body != null && _body.PrefabPresetObjects != null)
            {
                try
                {
                    if (_body.PrefabPresetObjects.TryGetValue(TBody.PREFAB_PRESET_OBJ.OPAQUE_FACE, out GameObject face))
                        Collect(face);
                    if (_body.PrefabPresetObjects.TryGetValue(TBody.PREFAB_PRESET_OBJ.TRANSPARENT_FACE,
                            out GameObject transparentFace))
                        Collect(transparentFace);
                }
                catch { }
            }

            var stale = new List<Renderer>();
            foreach (KeyValuePair<Renderer, RendererState> pair in _headPrevious)
            {
                if (pair.Key == null || !_currentHead.Contains(pair.Key)) stale.Add(pair.Key);
            }
            foreach (Renderer renderer in stale)
            {
                if (renderer != null)
                {
                    RendererState state = _headPrevious[renderer];
                    renderer.forceRenderingOff = state.ForceRenderingOff;
                    renderer.enabled = state.Enabled;
                }
                _headPrevious.Remove(renderer);
            }

            foreach (Renderer renderer in _currentHead)
            {
                if (renderer == null || _headPrevious.ContainsKey(renderer)) continue;
                _headPrevious[renderer] = new RendererState
                {
                    ForceRenderingOff = renderer.forceRenderingOff,
                    Enabled = renderer.enabled
                };
                renderer.forceRenderingOff = true;
                renderer.enabled = false;
            }
        }

        private void Collect(GameObject root)
        {
            if (root == null) return;
            _buffer.Clear();
            root.GetComponentsInChildren(true, _buffer);
            foreach (Renderer renderer in _buffer)
                if (renderer != null) _currentHead.Add(renderer);
            _buffer.Clear();
        }

        private void CollectSlot(TBody.SlotID slot)
        {
            if (_body == null || _body.goSlot == null) return;
            try
            {
                int index = (int)slot;
                if (index < 0 || index >= _body.goSlot.Count) return;
                int count = _body.goSlot.CountChildren(index);
                for (int child = 0; child < count; child++)
                {
                    TBodySkin skin = _body.GetSlot(index, child);
                    if (skin != null) Collect(skin.obj);
                }
            }
            catch { }
        }

        private void HideBody(Maid maid)
        {
            if (maid == null) return;
            _bodyRenderers.Clear();
            _bodyPrevious.Clear();
            Renderer[] renderers = maid.GetComponentsInChildren<Renderer>(true);
            foreach (Renderer renderer in renderers)
            {
                if (renderer == null) continue;
                _bodyRenderers.Add(renderer);
                _bodyPrevious.Add(renderer.enabled);
                renderer.enabled = false;
            }
        }

        internal void Stop()
        {
            RestoreAll();
            _active = false;
            _body = null;
            _head = null;
            _mode = 0;
        }

        private void RestoreAll()
        {
            foreach (KeyValuePair<Renderer, RendererState> pair in _headPrevious)
            {
                if (pair.Key == null) continue;
                pair.Key.forceRenderingOff = pair.Value.ForceRenderingOff;
                pair.Key.enabled = pair.Value.Enabled;
            }
            _headPrevious.Clear();
            _currentHead.Clear();
            for (int i = 0; i < _bodyRenderers.Count; i++)
                if (_bodyRenderers[i] != null) _bodyRenderers[i].enabled = _bodyPrevious[i];
            _bodyRenderers.Clear();
            _bodyPrevious.Clear();
        }
    }
}
