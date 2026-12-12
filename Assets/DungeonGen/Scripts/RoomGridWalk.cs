using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// ALGORITHM 1 — "Room Grid Walk" (the Hades / Binding of Isaac style).
///
/// Imagine a big chessboard where every square can hold ONE room.
///   1. Put the first room in the middle square.
///   2. Pick a room we already have, pick a direction (up/down/left/right).
///   3. If that neighbour square is free, put a new room there and join the two with a corridor.
///   4. Repeat until we have enough rooms.
/// The room that is the most steps away from the start becomes the exit.
/// </summary>
public class RoomGridWalk
{
    static readonly Vector2Int[] Directions = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

    public DungeonMap Generate(int roomCount, float keepGoingChance,
                               int minRoomSize, int maxRoomSize, int corridorWidth, System.Random rng)
    {
        var map = new DungeonMap();

        // How big one chessboard square is, in tiles: the biggest room + space for corridor and walls.
        int slotSize = maxRoomSize + 4;

        // For every used square: which room is in it, and how many rooms away from the start it is.
        var roomInSlot = new Dictionary<Vector2Int, int>();
        var distance = new Dictionary<Vector2Int, int>();
        var usedSlots = new List<Vector2Int>();

        // Step 1: the first room.
        var first = Vector2Int.zero;
        usedSlots.Add(first);
        distance[first] = 0;
        roomInSlot[first] = map.AddRoom(MakeRoom(first, slotSize, minRoomSize, maxRoomSize, rng));

        int attempts = 0;
        while (usedSlots.Count < roomCount && attempts++ < roomCount * 100)
        {
            // Step 2: which room do we grow from?
            // Usually the newest one (long winding path, like Hades),
            // sometimes a random older one (creates side branches).
            Vector2Int from = rng.NextDouble() < keepGoingChance
                ? usedSlots[usedSlots.Count - 1]
                : usedSlots[rng.Next(usedSlots.Count)];

            Vector2Int to = from + Directions[rng.Next(Directions.Length)];

            // Step 3: square already taken? Try again.
            if (roomInSlot.ContainsKey(to)) continue;

            usedSlots.Add(to);
            distance[to] = distance[from] + 1;
            roomInSlot[to] = map.AddRoom(MakeRoom(to, slotSize, minRoomSize, maxRoomSize, rng));

            // Rooms are centred in their squares, so this corridor is a straight line.
            map.AddCorridor(DungeonMap.Center(map.rooms[roomInSlot[from]]),
                            DungeonMap.Center(map.rooms[roomInSlot[to]]), corridorWidth);
        }

        // The start is the first room. The exit is the room furthest away (in rooms walked).
        map.startRoom = roomInSlot[first];
        Vector2Int furthest = first;
        foreach (var slot in usedSlots)
            if (distance[slot] > distance[furthest]) furthest = slot;
        map.exitRoom = roomInSlot[furthest];

        return map;
    }

    // A random-sized room centred on its chessboard square.
    static RectInt MakeRoom(Vector2Int slot, int slotSize, int minSize, int maxSize, System.Random rng)
    {
        int w = rng.Next(minSize, maxSize + 1);
        int h = rng.Next(minSize, maxSize + 1);
        Vector2Int center = slot * slotSize;
        return new RectInt(center.x - w / 2, center.y - h / 2, w, h);
    }
}
