using System.Collections.Generic;
using UnityEngine;

namespace Slovercooked
{
    /// <summary>Finds ways round walls and furniture for staff and customers, and keeps players out of them.</summary>
    public class Nav
    {
        const float Cell = .25f, Body = .3f, MinX = -11.5f, MinZ = -7;
        const int W = 292, H = 64;
        List<Rect> solid = new List<Rect>();
        readonly bool[] blocked = new bool[W * H];
        readonly float[] cost = new float[W * H];
        readonly int[] from = new int[W * H];

        static Vector2 Centre(int i) => new Vector2(MinX + (i % W + .5f) * Cell, MinZ + (i / W + .5f) * Cell);

        public void Set(List<Rect> obstacles)
        {
            solid = obstacles;
            for (int i = 0; i < W * H; i++) blocked[i] = Hits(Centre(i), Body - .02f);
        }

        static float Gap(Rect r, Vector2 p) => Vector2.Distance(p, new Vector2(Mathf.Clamp(p.x, r.xMin, r.xMax), Mathf.Clamp(p.y, r.yMin, r.yMax)));
        bool Hits(Vector2 p, float radius) { foreach (var r in solid) if (Gap(r, p) < radius) return true; return false; }

        /// <summary>Moves a point out of anything solid.</summary>
        public Vector2 PushOut(Vector2 p)
        {
            for (int pass = 0; pass < 3; pass++)
                foreach (var r in solid)
                {
                    var near = new Vector2(Mathf.Clamp(p.x, r.xMin, r.xMax), Mathf.Clamp(p.y, r.yMin, r.yMax));
                    var d = p - near;
                    if (d.sqrMagnitude >= Body * Body) continue;
                    if (d.sqrMagnitude > 1e-6f) { p = near + d.normalized * Body; continue; }
                    // Inside: leave by the nearest side
                    float l = p.x - r.xMin, e = r.xMax - p.x, b = p.y - r.yMin, t = r.yMax - p.y, m = Mathf.Min(Mathf.Min(l, e), Mathf.Min(b, t));
                    if (m == l) p.x = r.xMin - Body; else if (m == e) p.x = r.xMax + Body; else if (m == b) p.y = r.yMin - Body; else p.y = r.yMax + Body;
                }
            return p;
        }

        int Open(Vector2 p)
        {
            int best = -1;
            float near = float.MaxValue;
            int cx = Mathf.Clamp((int)((p.x - MinX) / Cell), 0, W - 1), cz = Mathf.Clamp((int)((p.y - MinZ) / Cell), 0, H - 1);
            for (int reach = 6; best < 0 && reach < W; reach *= 3)
                for (int z = Mathf.Max(0, cz - reach); z <= Mathf.Min(H - 1, cz + reach); z++)
                    for (int x = Mathf.Max(0, cx - reach); x <= Mathf.Min(W - 1, cx + reach); x++)
                    {
                        int i = z * W + x;
                        float d = (Centre(i) - p).sqrMagnitude;
                        if (!blocked[i] && d < near) { near = d; best = i; }
                    }
            return best;
        }

        bool Clear(Vector2 a, Vector2 b)
        {
            int n = Mathf.CeilToInt(Vector2.Distance(a, b) / .1f);
            for (int i = 1; i < n; i++) if (Hits(Vector2.Lerp(a, b, i / (float)n), Body - .04f)) return false;
            return true;
        }

        /// <summary>
        /// Points to walk through, ending at the free spot nearest the goal, or exactly on it for a seat.
        /// </summary>
        public List<Vector2> Find(Vector2 a, Vector2 b, bool exact = false)
        {
            var path = new List<Vector2>();
            int start = Open(a), goal = Open(b);
            var end = Hits(b, Body - .02f) ? Centre(goal) : b;
            for (int i = 0; i < cost.Length; i++) cost[i] = float.MaxValue;
            var heap = new SortedSet<(float, int)>();
            cost[start] = 0; from[start] = -1;
            heap.Add((0, start));
            var target = Centre(goal);
            while (heap.Count > 0)
            {
                var top = heap.Min;
                heap.Remove(top);
                int i = top.Item2;
                if (i == goal) break;
                int x = i % W, z = i / W;
                for (int dz = -1; dz <= 1; dz++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int nx = x + dx, nz = z + dz, j = nz * W + nx;
                        if (nx < 0 || nz < 0 || nx >= W || nz >= H || blocked[j]) continue;
                        if (dx != 0 && dz != 0 && (blocked[z * W + nx] || blocked[nz * W + x])) continue;
                        float c = cost[i] + (dx != 0 && dz != 0 ? 1.414f : 1);
                        if (c >= cost[j] - .001f) continue;
                        cost[j] = c; from[j] = i;
                        heap.Add((c + Vector2.Distance(Centre(j), target) / Cell, j));
                    }
            }
            if (cost[goal] == float.MaxValue) { path.Add(end); return path; } // walled in: better to walk through than to be stuck
            var cells = new List<Vector2> { end };
            for (int i = goal; i >= 0; i = from[i]) cells.Add(Centre(i));
            cells.Reverse();
            // Leave out points that aren't needed to get round things
            var at = a;
            for (int i = 0; i < cells.Count;)
            {
                int far = i;
                for (int j = Mathf.Min(cells.Count - 1, i + 40); j > i; j--) if (Clear(at, cells[j])) { far = j; break; }
                path.Add(at = cells[far]);
                i = far + 1;
            }
            if (exact && at != b) path.Add(b);
            return path;
        }
    }
}
