using System;
using HarmonyLib;
using UnityEngine;

namespace MorePlayers
{
    // Treehouse roster: unlock every animal and stand them all in one row on the treehouse floor,
    // so nobody has to hunt for characters on the branches.
    static class Roster
    {
        public static void UnlockAll()
        {
            if (!MorePlayersMod.UnlockAllCharacters.Value)
            {
                return;
            }
            try
            {
                var save = StatTracker.Instance.GetSaveFileDataForMainUser();
                var stat = save.GetStat<StatBoolArray>("CharactersUnlocked");
                int n = 0;
                foreach (Character.Animals a in Enum.GetValues(typeof(Character.Animals)))
                {
                    int i = (int)a;
                    if (a == Character.Animals.NONE || i >= stat.values.Length)
                    {
                        continue;
                    }
                    if (!stat.values[i])
                    {
                        stat.values[i] = true;
                        n++;
                    }
                }
                if (n > 0)
                {
                    Debug.Log("[UCH8Local] unlocked " + n + " characters");
                }
            }
            catch (Exception e)
            {
                Debug.LogError("[UCH8Local] unlock characters failed: " + e);
            }
        }

        static bool FloorAt(float x, float fromY, out float y)
        {
            foreach (var h in Physics2D.RaycastAll(new Vector2(x, fromY), Vector2.down, 12f))
            {
                if (!h.collider.isTrigger && h.collider.name.StartsWith("Floor"))
                {
                    y = h.point.y;
                    return true;
                }
            }
            y = 0f;
            return false;
        }

        // the empty wooden planks of the tree (no level portal on them) that every cursor can reach,
        // three animals per plank
        static bool OnPlanks(LevelSelectController lsc, System.Collections.Generic.List<LobbyStartPoint> points)
        {
            if (lsc.CursorBounds == null)
            {
                return false;
            }
            var area = lsc.CursorBounds.bounds;
            var portals = UnityEngine.Object.FindObjectsOfType<LevelPortal>();
            var planks = new System.Collections.Generic.List<Bounds>();
            foreach (var col in UnityEngine.Object.FindObjectsOfType<Collider2D>())
            {
                if (col.isTrigger || col.transform.parent == null || col.transform.parent.name != "Geometry")
                {
                    continue;
                }
                var b = col.bounds;
                if (b.size.x < 3.5f || b.size.x > 9f || b.size.y > 1.5f)
                {
                    continue;
                }
                // fully inside the cursor area, with room above for a character
                if (b.min.x < area.min.x + 0.3f || b.max.x > area.max.x - 0.3f || b.max.y < area.min.y + 2.5f || b.max.y + 2f > area.max.y)
                {
                    continue;
                }
                bool hasLevel = false;
                foreach (var lp in portals)
                {
                    var q = lp.transform.position;
                    if (q.x > b.min.x - 1f && q.x < b.max.x + 1f && q.y > b.max.y - 0.5f && q.y < b.max.y + 1.5f)
                    {
                        hasLevel = true;
                        break;
                    }
                }
                if (!hasLevel)
                {
                    planks.Add(b);
                }
            }
            int per = 3;
            if (planks.Count * per < points.Count)
            {
                Debug.Log("[UCH8Local] line-up: only " + planks.Count + " free planks, using the floor instead");
                return false;
            }
            // top to bottom, then left to right
            planks.Sort((a, b) => Mathf.Abs(a.max.y - b.max.y) > 0.3f ? b.max.y.CompareTo(a.max.y) : a.min.x.CompareTo(b.min.x));
            // the widest animals go to the widest planks, so nobody overlaps
            var byWidth = new System.Collections.Generic.List<LobbyStartPoint>(points);
            byWidth.Sort((a, b) => Width(b).CompareTo(Width(a)));
            var plankOrder = new System.Collections.Generic.List<int>();
            for (int i = 0; i < planks.Count; i++) plankOrder.Add(i);
            plankOrder.Sort((a, b) => planks[b].size.x.CompareTo(planks[a].size.x));
            var groups = new System.Collections.Generic.List<LobbyStartPoint>[planks.Count];
            int k = 0;
            foreach (int pi in plankOrder)
            {
                groups[pi] = new System.Collections.Generic.List<LobbyStartPoint>();
                for (int j = 0; j < per && k < byWidth.Count; j++, k++)
                {
                    groups[pi].Add(byWidth[k]);
                }
                // keep the game's animal order inside a plank
                groups[pi].Sort((a, b) => ((int)a.AssociatedCharacter).CompareTo((int)b.AssociatedCharacter));
            }
            for (int pi = 0; pi < planks.Count; pi++)
            {
                var g = groups[pi];
                if (g == null || g.Count == 0) continue;
                var b = planks[pi];
                float total = 0f;
                foreach (var p in g) total += Width(p);
                float gap = (b.size.x - total) / (g.Count + 1);
                float x = b.min.x + Mathf.Max(gap, 0.05f);
                if (gap < 0f)
                {
                    // wider than the plank: overhang both ends evenly
                    x = b.center.x - total * 0.5f;
                    gap = 0f;
                }
                foreach (var p in g)
                {
                    float w = Width(p);
                    var t = p.transform;
                    t.position = new Vector3(x + w * 0.5f, b.max.y, t.position.z);
                    x += w + gap;
                }
                Debug.Log("[UCH8Local] plank x=" + b.min.x.ToString("F2") + ".." + b.max.x.ToString("F2") + " top=" + b.max.y.ToString("F2") + ": "
                    + string.Join(", ", g.ConvertAll(p => p.AssociatedCharacter + "(" + Width(p).ToString("F2") + ")").ToArray()));
            }
            return true;
        }

        static float Width(LobbyStartPoint p)
        {
            var ch = p.GetComponentInChildren<Character>(true);
            var sr = ch != null ? ch.SpriteRenderer : null;
            if (sr == null || sr.sprite == null)
            {
                return 1.3f;
            }
            // visible width of the idle frame, a bit tighter than the transparent sprite box
            return Mathf.Clamp(sr.sprite.bounds.size.x * Mathf.Abs(sr.transform.lossyScale.x) * 0.85f, 0.8f, 2.4f);
        }

        public static void LineUp(LevelSelectController lsc)
        {
            if (!MorePlayersMod.LineUpCharacters.Value || lsc.StartingPoints == null)
            {
                return;
            }
            try
            {
                var points = lsc.StartingPoints.FindAll(p => p != null && p.gameObject.activeInHierarchy);
                if (points.Count == 0)
                {
                    return;
                }
                points.Sort((a, b) => ((int)a.AssociatedCharacter).CompareTo((int)b.AssociatedCharacter));
                if (MorePlayersMod.LineUpOnPlanks.Value && OnPlanks(lsc, points))
                {
                    return;
                }

                // find the floor under the characters' area and how far it runs flat
                float cx = 0f;
                foreach (var p in points)
                {
                    cx += p.transform.position.x;
                }
                cx /= points.Count;
                float probeY = -float.MaxValue;
                foreach (var p in points)
                {
                    probeY = Mathf.Max(probeY, p.transform.position.y);
                }
                float floorY;
                if (!FloorAt(cx, probeY - 2.5f, out floorY))
                {
                    float best = float.MaxValue;
                    foreach (var p in points)
                    {
                        best = Mathf.Min(best, p.transform.position.y);
                    }
                    if (!FloorAt(cx, best - 0.5f, out floorY))
                    {
                        Debug.Log("[UCH8Local] line-up: no floor found, keeping vanilla spots");
                        return;
                    }
                }
                float startY = floorY + 1.5f;
                float min = cx, max = cx, y;
                const float step = 0.25f;
                while (FloorAt(min - step, startY, out y) && Mathf.Abs(y - floorY) < 0.05f && min > cx - 40f) min -= step;
                while (FloorAt(max + step, startY, out y) && Mathf.Abs(y - floorY) < 0.05f && max < cx + 40f) max += step;
                if (lsc.CameraBounds != null)
                {
                    // keep the row inside what the treehouse camera can show
                    var b = lsc.CameraBounds.bounds;
                    min = Mathf.Max(min, b.min.x);
                    max = Mathf.Min(max, b.max.x);
                }
                if (lsc.CursorBounds != null)
                {
                    // pad cursors can't leave the cursor area (only the mouse can), keep everyone reachable
                    var b = lsc.CursorBounds.bounds;
                    min = Mathf.Max(min, b.min.x);
                    max = Mathf.Min(max, b.max.x);
                }
                min += 1.2f;
                max -= 1.2f;
                float spacing = Mathf.Min(MorePlayersMod.LineUpSpacing.Value, (max - min) / Mathf.Max(1, points.Count - 1));
                // centre the row where the characters used to stand (under the tree), but keep it on the floor
                float width = spacing * (points.Count - 1);
                float left = Mathf.Clamp(cx - width * 0.5f, min, Mathf.Max(min, max - width));
                for (int i = 0; i < points.Count; i++)
                {
                    var t = points[i].transform;
                    t.position = new Vector3(left + spacing * i, floorY, t.position.z);
                }
                Debug.Log("[UCH8Local] lined up " + points.Count + " characters on the floor y=" + floorY.ToString("F2")
                    + " x=" + min.ToString("F2") + ".." + max.ToString("F2") + " spacing " + spacing.ToString("F2") + " row from " + left.ToString("F2"));
            }
            catch (Exception e)
            {
                Debug.LogError("[UCH8Local] line-up failed: " + e);
            }
        }
    }

    [HarmonyPatch(typeof(LevelSelectController), nameof(LevelSelectController.Awake))]
    static class RosterUnlockPatch
    {
        static void Prefix()
        {
            Roster.UnlockAll();
        }
    }

    [HarmonyPatch(typeof(LevelSelectController), nameof(LevelSelectController.Start))]
    static class RosterLineUpPatch
    {
        static void Postfix(LevelSelectController __instance)
        {
            Roster.LineUp(__instance);
        }
    }
}
