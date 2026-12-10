// HomeShoot — recherche de chemin A* sur la grille du sol, puis lissage en ligne droite.
// Les robots contournent ainsi les meubles connus et les zones interdites. Logique pure, testée.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace HomeShoot.PlayArea
{
    public static class GridPathfinder
    {
        const float Diagonal = 1.41421356f;

        /// <summary>Chemin (points du sol, du départ exclu à l'arrivée incluse). Vide si impossible.</summary>
        public static List<Vector2> FindPath(PlayAreaGrid grid, Vector2 from, Vector2 to, int maxExpanded = 6000)
        {
            var result = new List<Vector2>();
            if (!grid.TryNearestWalkable(from, 4, out var start)) return result;
            if (!grid.TryNearestWalkable(to, 6, out var goal)) return result;
            if (start == goal) { result.Add(grid.CellCenter(goal)); return result; }

            var open = new MinHeap();
            var g = new Dictionary<Vector2Int, float> { [start] = 0f };
            var parent = new Dictionary<Vector2Int, Vector2Int>();
            var closed = new HashSet<Vector2Int>();
            open.Push(start, Heuristic(start, goal));
            int expanded = 0;

            while (open.Count > 0 && expanded++ < maxExpanded)
            {
                var c = open.Pop();
                if (c == goal) break;
                if (!closed.Add(c)) continue;
                foreach (var n in grid.Neighbors(c))
                {
                    if (closed.Contains(n)) continue;
                    float step = (n.x != c.x && n.y != c.y) ? Diagonal : 1f;
                    // léger coût supplémentaire près des murs/meubles : les robots préfèrent l'espace dégagé
                    if (grid.Get(n) == CellState.Margin) step *= 1.4f;
                    float ng = g[c] + step;
                    if (g.TryGetValue(n, out var old) && old <= ng) continue;
                    g[n] = ng;
                    parent[n] = c;
                    open.Push(n, ng + Heuristic(n, goal));
                }
            }

            if (!parent.ContainsKey(goal)) return result;

            var cells = new List<Vector2Int>();
            for (var c = goal; c != start; c = parent[c]) cells.Add(c);
            cells.Reverse();

            // Lissage : on saute les points intermédiaires tant que la ligne droite reste praticable.
            var anchor = grid.CellCenter(start);
            int i = 0;
            while (i < cells.Count)
            {
                int far = i;
                for (int j = cells.Count - 1; j > i; j--)
                {
                    if (grid.HasClearLine(anchor, grid.CellCenter(cells[j]))) { far = j; break; }
                }
                var p = grid.CellCenter(cells[far]);
                result.Add(p);
                anchor = p;
                i = far + 1;
            }
            return result;
        }

        static float Heuristic(Vector2Int a, Vector2Int b)
        {
            int dx = Math.Abs(a.x - b.x), dy = Math.Abs(a.y - b.y);
            return (dx + dy) + (Diagonal - 2f) * Math.Min(dx, dy);
        }

        /// <summary>Petit tas binaire (évite les dépendances et les allocations de SortedSet).</summary>
        sealed class MinHeap
        {
            readonly List<(Vector2Int c, float f)> _items = new List<(Vector2Int, float)>();
            public int Count => _items.Count;

            public void Push(Vector2Int c, float f)
            {
                _items.Add((c, f));
                int i = _items.Count - 1;
                while (i > 0)
                {
                    int p = (i - 1) / 2;
                    if (_items[p].f <= _items[i].f) break;
                    (_items[p], _items[i]) = (_items[i], _items[p]);
                    i = p;
                }
            }

            public Vector2Int Pop()
            {
                var top = _items[0].c;
                int last = _items.Count - 1;
                _items[0] = _items[last];
                _items.RemoveAt(last);
                int i = 0;
                while (true)
                {
                    int l = i * 2 + 1, r = l + 1, m = i;
                    if (l < _items.Count && _items[l].f < _items[m].f) m = l;
                    if (r < _items.Count && _items[r].f < _items[m].f) m = r;
                    if (m == i) break;
                    (_items[m], _items[i]) = (_items[i], _items[m]);
                    i = m;
                }
                return top;
            }
        }
    }
}
