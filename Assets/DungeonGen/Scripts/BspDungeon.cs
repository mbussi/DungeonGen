using System;
using UnityEngine;

/// <summary>
/// ALGORITHM 2 — "BSP" (Binary Space Partitioning), the classic roguelike way.
///
/// Start with one big empty rectangle (the whole dungeon).
///   1. Cut it in two with a straight line (along its longer side).
///   2. Cut each half in two again... and again... (this is RECURSION:
///      the function calls itself on each half).
///   3. Stop cutting when a piece is too small. Each final piece ("leaf") gets one room.
///   4. On the way back up, join the two halves of every cut with a corridor,
///      so everything ends up connected.
/// The exit is the room that is furthest (as the crow flies) from the start.
/// </summary>
public class BspDungeon
{
    DungeonMap map;
    System.Random rng;
    int minLeafSize, minRoomSize, maxRoomSize, corridorWidth;

    public DungeonMap Generate(int width, int height, int minLeafSize,
                               int minRoomSize, int maxRoomSize, int corridorWidth, System.Random rng)
    {
        this.map = new DungeonMap();
        this.rng = rng;
        // A leaf must be big enough for the smallest room plus 1 square of wall on each side.
        this.minLeafSize = Mathf.Max(minLeafSize, minRoomSize + 2);
        this.minRoomSize = minRoomSize;
        this.maxRoomSize = maxRoomSize;
        this.corridorWidth = corridorWidth;

        Split(new RectInt(0, 0, width, height));

        // Start = first room made. Exit = the room whose centre is furthest from the start.
        map.startRoom = 0;
        Vector2 start = DungeonMap.Center(map.rooms[0]);
        float best = -1;
        for (int i = 0; i < map.rooms.Count; i++)
        {
            float d = Vector2.Distance(start, DungeonMap.Center(map.rooms[i]));
            if (d > best) { best = d; map.exitRoom = i; }
        }

        return map;
    }

    /// <summary>
    /// Cut an area in two, or make a room if it is too small to cut.
    /// Returns the index of one room inside this area, so the caller can connect to it.
    /// </summary>
    int Split(RectInt area)
    {
        bool canCutLeftRight = area.width >= minLeafSize * 2;
        bool canCutTopBottom = area.height >= minLeafSize * 2;

        // Too small to cut: this is a leaf, put a room in it.
        if (!canCutLeftRight && !canCutTopBottom)
            return MakeRoom(area);

        // Cut along the longer side (keeps pieces from becoming long thin strips).
        bool cutLeftRight = canCutLeftRight && (!canCutTopBottom || area.width >= area.height);

        RectInt a, b;
        if (cutLeftRight)
        {
            int cut = rng.Next(minLeafSize, area.width - minLeafSize + 1);
            a = new RectInt(area.x, area.y, cut, area.height);
            b = new RectInt(area.x + cut, area.y, area.width - cut, area.height);
        }
        else
        {
            int cut = rng.Next(minLeafSize, area.height - minLeafSize + 1);
            a = new RectInt(area.x, area.y, area.width, cut);
            b = new RectInt(area.x, area.y + cut, area.width, area.height - cut);
        }

        // Recursion: cut each half the same way.
        int roomA = Split(a);
        int roomB = Split(b);

        // Join the two halves together.
        map.AddCorridor(DungeonMap.Center(map.rooms[roomA]), DungeonMap.Center(map.rooms[roomB]), corridorWidth);

        // Hand one of the two rooms back up, for the next corridor.
        return rng.Next(2) == 0 ? roomA : roomB;
    }

    // A random-sized room somewhere inside the leaf, keeping 1 square free all around for walls.
    int MakeRoom(RectInt leaf)
    {
        int w = rng.Next(minRoomSize, Mathf.Max(minRoomSize, Mathf.Min(maxRoomSize, leaf.width - 2)) + 1);
        int h = rng.Next(minRoomSize, Mathf.Max(minRoomSize, Mathf.Min(maxRoomSize, leaf.height - 2)) + 1);
        int x = leaf.x + 1 + rng.Next(0, leaf.width - 2 - w + 1);
        int y = leaf.y + 1 + rng.Next(0, leaf.height - 2 - h + 1);
        return map.AddRoom(new RectInt(x, y, w, h));
    }
}
