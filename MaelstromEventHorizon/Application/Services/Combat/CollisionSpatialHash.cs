using MaelstromEventHorizon.Domain.Entities;

namespace MaelstromEventHorizon.Application.Services.Combat;

internal sealed class CollisionSpatialHash
{
    private const int CellSize = 128;
    private const int Columns = (int)GameEngine.Width / CellSize;
    private const int Rows = (int)GameEngine.Height / CellSize;
    private readonly List<Body>[] cells = [.. Enumerable.Range(0, Columns * Rows).Select(_ => new List<Body>(8))];
    private readonly List<Body>[][] neighborhoods = new List<Body>[Columns * Rows][];

    internal CollisionSpatialHash()
    {
        // Cache cell references, not bodies. The wrapped traversal order breaks ties between targets.
        for (int i = 0; i < cells.Length; i++)
        {
            List<Body>[] neighbors = neighborhoods[i] = new List<Body>[9];
            int index = 0;

            for (int oy = -1; oy <= 1; oy++)
            {
                int y = (i / Columns + oy + Rows) % Rows;

                for (int ox = -1; ox <= 1; ox++)
                {
                    int x = (i % Columns + ox + Columns) % Columns;
                    neighbors[index++] = cells[y * Columns + x];
                }
            }
        }
    }

    internal void Build(GameEngine game)
    {
        foreach (List<Body> cell in cells)
        {
            cell.Clear();
        }

        Add(game.Asteroids);
        Add(game.Fighters);
        Add(game.Bosses);
        Add(game.Mines);
        Add(game.Vortices);
        Add(game.Novas);
        Add(game.Comets);
        Add(game.Pickups);
    }

    internal ReadOnlySpan<List<Body>> NearbyCells(Body body)
    {
        return neighborhoods[CellIndex(body)];
    }

    private static int CellIndex(Body body)
    {
        int x = Math.Clamp((int)(body.Position.X / CellSize), 0, Columns - 1);
        int y = Math.Clamp((int)(body.Position.Y / CellSize), 0, Rows - 1);
        return y * Columns + x;
    }

    private void Add<T>(List<T> bodies) where T : Body
    {
        for (int i = 0; i < bodies.Count; i++)
        {
            T body = bodies[i];

            if (!body.Alive)
            {
                continue;
            }

            cells[CellIndex(body)].Add(body);
        }
    }
}
