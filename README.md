# DungeonGen — Room-based dungeon generation, Hades style
A minimum viable prototype for room-based dungeon generation, inspired by Hades.
Project built to illustrate two different generation algorithms.
## Installation
1. Download or clone the repository
2. Open the project in Unity. Wait for the scripts to compile.
3. Menu bar: **DungeonGen > Build Demo Scene**. This creates `Assets/DungeonGen/DungeonDemo.unity` and opens it.
4. Press **Play**.
   - **SPACE**: make a new dungeon
   - **TAB**: switch between the two algorithms
   - Change settings on the **Dungeon Generator** object in the Inspector, then press SPACE.

Green floor = start room. Red floor = exit room (the "boss" room). Brown = corridors.

## Code structure
The code is split into three areas:

```
 ALGORITHM            ->   DUNGEON MAP            ->   TILES ON AN ISOMETRIC GRID
 (RoomGridWalk.cs          (DungeonMap.cs:             (DungeonGenerator.cs +
  or BspDungeon.cs)         holds the dungeon           the Grid component)
                            room / corridor
                            structure)
```

The algorithms only work on a normal flat grid, like squared paper: x goes right, y goes up.
They never draw anything. They just determine which squares are rooms and which are corridors.

The actual visualization is done using the Unity built in Grid component.
The **Grid** component (Cell Layout = *Isometric*) does the 3D-looking trick. It turns every
square into a diamond. That's why the same code could also draw a top-down game.
To try it: select **Grid** and set Cell Layout to *Rectangle* with Cell Size 1, 1.

Walls are added at the end. Every empty square that touches a floor square becomes a wall.

## Algorithm 1: Room Grid Walk (`RoomGridWalk.cs`)
Used in games like *Hades* and *The Binding of Isaac*.

1. Imagine a giant chessboard where each square can hold one room.
2. Put the first room in the middle.
3. Pick a room you already have, then pick a direction: up, down, left or right.
4. If that square is empty, put a new room there and connect the two rooms with a corridor.
5. Repeat until you have enough rooms.
6. The exit is the room that took the most steps to reach.

**Keep Going Chance** decides which room you grow from. At 1, you always grow from the newest
room, which makes one long path like Hades. At 0, you grow from any room, which makes a blob
like Isaac.

## Algorithm 2: BSP, Binary Space Partitioning (`BspDungeon.cs`)
The classic roguelike method.

1. Start with one big empty rectangle.
2. Cut it in two with a straight line, across its longer side.
3. Cut each half in two again, and again. The `Split` function **calls itself** on each half.
   This is called **recursion**.
4. Stop when a piece is too small to cut. Put one room in each final piece (a "leaf").
5. On the way back, connect the two halves of every cut with a corridor, so every room can be reached.

Turn on **Animate** and watch: rooms appear in pairs, then the corridors join bigger and bigger groups.
That's the recursion unwinding.

## The seed
A random number generator always gives the same numbers if you start it with the same **seed**.
Write down a seed you like (it's shown on screen), type it into **Seed**, and you'll get the
exact same dungeon every time. Set Seed back to 0 to get random dungeons again.

## The tileset
`Tileset/Sprites` holds the tile images: one floor diamond is 64×32 pixels, the wall block is 64×64.
`Tileset/Tiles` holds the Tile assets that the generator paints with. Want to use a different
isometric tileset? Drag its tiles into the **Tileset** fields of the Dungeon Generator.

## License
All code is (c) 2026, Massimiliano Bussi
Licensed under the MIT License.
