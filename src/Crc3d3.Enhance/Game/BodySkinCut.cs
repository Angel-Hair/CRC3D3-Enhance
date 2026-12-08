using System;
using System.Collections.Generic;
using UnityEngine;

namespace Crc3d3.Enhance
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

        internal void Apply(TBody body, float percent, bool enabled)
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
                Plugin.Log?.LogWarning("[Body] body skin cut failed: " + exception.Message);
            }
        }

        internal void Refresh(TBody body, float percent, bool enabled)
        {
            if (!enabled)
            {
                if (_entries.Count > 0) Restore();
                return;
            }
            if (_entries.Count == 0 && body != null && percent > 0.01f)
            {
                Apply(body, percent, true);
                return;
            }
            if (_body != body || Mathf.Abs(Mathf.Clamp(percent, 0f, 100f) - _percent) >= 0.01f ||
                !EntriesValid())
            {
                Apply(body, percent, true);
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
            if (percent >= 99.5f) return;

            float height = top - bottom;
            float neckY = top - height * 0.2f;
            if (body.trsNeck != null)
            {
                Vector3 localNeck = renderer.transform.InverseTransformPoint(body.trsNeck.position);
                if (float.IsFinite(localNeck.y)) neckY = Mathf.Clamp(localNeck.y, bottom, top);
            }

            float chestY = neckY - height * 0.25f;
            if (body.trsNeck != null && body.trsNeck.parent != null)
            {
                Vector3 localChest = renderer.transform.InverseTransformPoint(body.trsNeck.parent.position);
                if (float.IsFinite(localChest.y)) chestY = Mathf.Clamp(localChest.y, bottom, neckY);
            }

            // 50% 的目标是肩线/颈根：裁到这里时脖子应该不再显示。
            float neckCut = neckY - height * 0.02f;
            if (TryBoneLocalY(body, renderer, "Bip01 L Clavicle", out float leftShoulder) &&
                TryBoneLocalY(body, renderer, "Bip01 R Clavicle", out float rightShoulder))
            {
                neckCut = (leftShoulder + rightShoulder) * 0.5f + height * 0.01f;
            }
            neckCut = Mathf.Clamp(neckCut, bottom, top);
            chestY = Mathf.Clamp(chestY, bottom, neckCut);

            float cutY;
            if (percent <= 50f)
                cutY = Mathf.Lerp(chestY, neckCut, percent / 50f);
            else
                cutY = Mathf.Lerp(neckCut, top, (percent - 50f) / 50f);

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
                Plugin.Log?.LogWarning("[Body] cutting body mesh failed: " + exception.Message);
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

        private static bool TryBoneLocalY(TBody body, SkinnedMeshRenderer renderer, string boneName,
            out float localY)
        {
            localY = 0f;
            try
            {
                Transform bone = body.GetBone(boneName);
                if (bone == null) return false;
                Vector3 local = renderer.transform.InverseTransformPoint(bone.position);
                if (!float.IsFinite(local.y)) return false;
                localY = local.y;
                return true;
            }
            catch { return false; }
        }

        private void AddFallback(SkinnedMeshRenderer renderer)
        {
            Plugin.Log?.LogWarning("[Body] mesh not readable, falling back to hiding the whole body skin: " +
                                   renderer.name);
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
