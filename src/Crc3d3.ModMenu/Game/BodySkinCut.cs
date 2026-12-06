using System;
using System.Collections.Generic;
using UnityEngine;

namespace Crc3d3.ModMenu
{
    internal sealed class BodySkinCut
    {
        private sealed class Entry
        {
            internal SkinnedMeshRenderer Renderer;
            internal Mesh Original;
            internal Mesh Clone;
            internal bool FallbackDisabled;
            internal bool FallbackWasEnabled;
        }

        private readonly List<Entry> _entries = new List<Entry>();
        private TBody _body;
        private float _percent = -1f;
        private bool _enabled;

        internal bool IsApplied => _entries.Count > 0;

        internal void Apply(TBody body, Maid maid, float percent, bool enabled)
        {
            percent = Mathf.Clamp(percent, 0f, 100f);
            if (_body == body && _enabled == enabled &&
                Mathf.Abs(percent - _percent) < 0.01f && EntriesValid())
            {
                return;
            }

            Restore();
            _body = body;
            _percent = percent;
            _enabled = enabled;
            if (!enabled || body == null || percent <= 0.01f) return;

            try
            {
                int slot = (int)TBody.SlotID.body;
                if (body.goSlot == null || slot >= body.goSlot.Count) return;
                int count = body.goSlot.CountChildren(slot);
                for (int child = 0; child < count; child++)
                {
                    TBodySkin skin = body.GetSlot(slot, child);
                    if (skin == null) continue;
                    SkinnedMeshRenderer renderer = skin.m_mf;
                    if (renderer == null && skin.obj != null)
                        renderer = skin.obj.GetComponentInChildren<SkinnedMeshRenderer>(true);
                    if (renderer == null || renderer.sharedMesh == null) continue;
                    CutRenderer(body, renderer, percent);
                }
            }
            catch (Exception exception)
            {
                Plugin.Log?.LogWarning("身体皮肤裁剪失败：" + exception.Message);
            }
        }

        internal void Refresh(TBody body, Maid maid, float percent, bool enabled)
        {
            if (!enabled)
            {
                if (_entries.Count > 0) Restore();
                return;
            }
            if (_entries.Count == 0 && body != null && percent > 0.01f)
            {
                Apply(body, maid, percent, true);
                return;
            }
            if (_body != body || Mathf.Abs(Mathf.Clamp(percent, 0f, 100f) - _percent) >= 0.01f ||
                !EntriesValid())
            {
                Apply(body, maid, percent, true);
            }
        }

        internal void Restore()
        {
            foreach (Entry entry in _entries)
            {
                if (entry == null) continue;
                if (entry.Renderer != null)
                {
                    if (entry.FallbackDisabled)
                    {
                        entry.Renderer.enabled = entry.FallbackWasEnabled;
                    }
                    else if (entry.Clone != null && entry.Renderer.sharedMesh == entry.Clone)
                    {
                        entry.Renderer.sharedMesh = entry.Original;
                    }
                }
                if (entry.Clone != null) UnityEngine.Object.Destroy(entry.Clone);
            }
            _entries.Clear();
            _body = null;
            _percent = -1f;
            _enabled = false;
        }

        private bool EntriesValid()
        {
            if (_entries.Count == 0) return true;
            foreach (Entry entry in _entries)
            {
                if (entry.Renderer == null) return false;
                if (!entry.FallbackDisabled && (entry.Clone == null || entry.Renderer.sharedMesh != entry.Clone))
                    return false;
            }
            return true;
        }

        private void CutRenderer(TBody body, SkinnedMeshRenderer renderer, float percent)
        {
            Mesh original = renderer.sharedMesh;
            if (original == null) return;
            if (!original.isReadable)
            {
                AddFallback(renderer);
                return;
            }

            Vector3[] vertices = original.vertices;
            if (vertices == null || vertices.Length == 0) return;

            float top = float.MinValue;
            float bottom = float.MaxValue;
            foreach (Vector3 vertex in vertices)
            {
                if (vertex.y > top) top = vertex.y;
                if (vertex.y < bottom) bottom = vertex.y;
            }
            if (!float.IsFinite(top) || !float.IsFinite(bottom) || top <= bottom) return;

            float neckY = top - (top - bottom) * 0.2f;
            if (body.trsNeck != null)
            {
                Vector3 localNeck = renderer.transform.InverseTransformPoint(body.trsNeck.position);
                if (float.IsFinite(localNeck.y)) neckY = Mathf.Clamp(localNeck.y, bottom, top);
            }
            // 让 100% 稍微裁到颈线以下，避免留下脖子根部。
            float neckCut = Mathf.Clamp(neckY - (top - bottom) * 0.015f, bottom, top);
            float cutY = Mathf.Lerp(top, neckCut, percent / 100f);

            Mesh clone = UnityEngine.Object.Instantiate(original);
            clone.name = original.name + "_mod_cut";
            try
            {
                int subMeshCount = clone.subMeshCount;
                for (int sub = 0; sub < subMeshCount; sub++)
                {
                    int[] triangles = original.GetTriangles(sub);
                    var kept = new List<int>(triangles.Length);
                    for (int i = 0; i + 2 < triangles.Length; i += 3)
                    {
                        int a = triangles[i];
                        int b = triangles[i + 1];
                        int c = triangles[i + 2];
                        if (vertices[a].y <= cutY && vertices[b].y <= cutY && vertices[c].y <= cutY)
                        {
                            kept.Add(a);
                            kept.Add(b);
                            kept.Add(c);
                        }
                    }
                    clone.SetTriangles(kept, sub, false);
                }
                clone.RecalculateBounds();
            }
            catch (Exception exception)
            {
                UnityEngine.Object.Destroy(clone);
                Plugin.Log?.LogWarning("裁身体网格失败：" + exception.Message);
                AddFallback(renderer);
                return;
            }

            renderer.sharedMesh = clone;
            _entries.Add(new Entry
            {
                Renderer = renderer,
                Original = original,
                Clone = clone
            });
        }

        private void AddFallback(SkinnedMeshRenderer renderer)
        {
            Plugin.Log?.LogWarning("身体网格不可读，裁剪回退为隐藏整个身体皮肤：" + renderer.name);
            _entries.Add(new Entry
            {
                Renderer = renderer,
                FallbackDisabled = true,
                FallbackWasEnabled = renderer.enabled
            });
            renderer.enabled = false;
        }
    }
}
