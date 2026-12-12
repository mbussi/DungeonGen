using System.Collections.Generic;
using UnityEngine;

public enum CellType { Room, Corridor }

/// <summary>
/// This class is the data storage for the generated dungeon.
/// It keeps a list of rooms, in the order they were created, in the form of
/// a RectInt, and a dictionary of all walkable squares, using the coordinates as keys.
///
/// It has methods to add rooms and corridors, and to retrieve the list of rooms and walkable squares.
///
/// It also holds a reference to the start and end rooms of the dungeon.
///
/// This class is algorithm-agnostic, its data structures are filled by the generation algorithms
/// and consumed by DungeonGenerator.
/// </summary>
public class DungeonMap
{
    // Every walkable square. If a position is not in here, it is empty (void).
    public readonly Dictionary<Vector2Int, CellType> cells = new();

    // Every room, in the order it was created.
    public readonly List<RectInt> rooms = new();

    // The order things were built in, so we can watch the dungeon appear step by step.
    // Each step is the list of squares added by one room or one corridor.
    public readonly List<List<Vector2Int>> steps = new();

    public int startRoom; // index in rooms
    public int exitRoom;  // index in rooms

    /// <summary>Carve a rectangular room.</summary>
    public int AddRoom(RectInt room)
    {
        var step = new List<Vector2Int>();
        foreach (var p in room.allPositionsWithin)
        {
            cells[p] = CellType.Room;
            step.Add(p);
        }
        rooms.Add(room);
        steps.Add(step);
        return rooms.Count - 1;
    }

    /// <summary>
    /// Carve an L-shaped corridor: first walk sideways (x) until we are in line with b,
    /// then walk up or down (y) until we reach b.
    /// </summary>
    public void AddCorridor(Vector2Int a, Vector2Int b, int width)
    {
        var step = new List<Vector2Int>();
        var p = a;
        while (p.x != b.x) { Carve(p, width, step); p.x += b.x > p.x ? 1 : -1; }
        while (p.y != b.y) { Carve(p, width, step); p.y += b.y > p.y ? 1 : -1; }
        Carve(p, width, step);
        steps.Add(step);
    }

    // Carve a small width x width square of corridor around p (never over a room).
    void Carve(Vector2Int p, int width, List<Vector2Int> step)
    {
        int from = -width / 2;
        for (int dx = from; dx < from + width; dx++)
        for (int dy = from; dy < from + width; dy++)
        {
            var c = new Vector2Int(p.x + dx, p.y + dy);
            if (!cells.ContainsKey(c))
            {
                cells[c] = CellType.Corridor;
                step.Add(c);
            }
        }
    }

    /// <summary>A wall goes on every empty square that touches a walkable square (8 directions).</summary>
    public HashSet<Vector2Int> FindWallCells()
    {
        var walls = new HashSet<Vector2Int>();
        foreach (var c in cells.Keys)
        {
            for (int dx = -1; dx <= 1; dx++)
            for (int dy = -1; dy <= 1; dy++)
            {
                var n = new Vector2Int(c.x + dx, c.y + dy);
                if (!cells.ContainsKey(n)) walls.Add(n);
            }
        }
        return walls;
    }

    public static Vector2Int Center(RectInt r) => new(r.x + r.width / 2, r.y + r.height / 2);
}
