using System.Collections;
using UnityEngine;
using UnityEngine.Tilemaps;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Runs one of the two algorithms, then "paints" the result with tiles.
///
///   algorithm  ->  DungeonMap (plain grid of squares)  ->  tiles on an ISOMETRIC Tilemap
///
/// The algorithms work on a normal flat grid (x to the right, y up).
/// The Grid component (Cell Layout = Isometric) is what turns that grid
/// into the diamond-shaped, Hades-like view. The algorithms never know about it!
///
/// Press Play. SPACE = new dungeon, TAB = switch algorithm.
/// </summary>
public class DungeonGenerator : MonoBehaviour
{
    public enum Algorithm { RoomGridWalk, Bsp }

    [Header("Which algorithm?")]
    public Algorithm algorithm = Algorithm.RoomGridWalk;

    [Tooltip("Same seed = same dungeon every time. 0 = a new random seed on every generation.")]
    public int seed = 0;

    [Tooltip("Watch the dungeon being built room by room.")]
    public bool animate = true;
    public float stepDelay = 0.12f;

    [Header("Rooms (both algorithms)")]
    [Min(3)] public int minRoomSize = 5;
    [Min(3)] public int maxRoomSize = 10;
    [Range(1, 4)] public int corridorWidth = 2;

    [Header("Room Grid Walk")]
    [Min(1)] public int roomCount = 10;
    [Tooltip("1 = one long winding path (Hades). 0 = rooms grow in every direction (Isaac).")]
    [Range(0f, 1f)] public float keepGoingChance = 0.75f;

    [Header("BSP")]
    public int bspWidth = 50;
    public int bspHeight = 50;
    [Tooltip("Stop cutting when a piece would be smaller than this.")]
    public int minLeafSize = 12;

    [Header("Scene")]
    public Tilemap floorTilemap;
    public Tilemap wallTilemap;
    public Camera cam;

    [Header("Tileset")]
    public TileBase floorA;
    public TileBase floorB;
    public TileBase corridor;
    public TileBase startFloor;
    public TileBase exitFloor;
    public TileBase wall;

    private DungeonMap _map;
    private int _usedSeed;

    private void Start()
    {
        if (cam == null) cam = Camera.main;
        Generate();
    }

    private void Update()
    {
        if (Pressed(Key.Space)) Generate();
        if (Pressed(Key.Tab))
        {
            algorithm = algorithm == Algorithm.RoomGridWalk ? Algorithm.Bsp : Algorithm.RoomGridWalk;
            Generate();
        }
    }

    public void Generate()
    {
        // 1. Pick a seed. The Unity random number generator gives the same numbers for the same seed.
        _usedSeed = seed != 0 ? seed : Random.Range(1, 1000000);
        // The seed is used to initialize the C# system random number generator.
        var rng = new System.Random(_usedSeed);
        var maxRoom = Mathf.Max(minRoomSize, maxRoomSize);

        // 2. Run the chosen algorithm. It only fills in a DungeonMap.
        if (algorithm == Algorithm.RoomGridWalk)
            _map = (new RoomGridWalk()).Generate(roomCount, keepGoingChance, minRoomSize, maxRoom, corridorWidth, rng);
        else
            _map = new BspDungeon().Generate(bspWidth, bspHeight, minLeafSize, minRoomSize, maxRoom, corridorWidth, rng);

        // 3. Clear the old tiles and paint the new map.
        StopAllCoroutines();
        floorTilemap.ClearAllTiles();
        wallTilemap.ClearAllTiles();
        FitCamera();
        StartCoroutine(Paint());
    }

    private IEnumerator Paint()
    {
        // Floors: one step at a time (a room, a corridor, a room...).
        foreach (var step in _map.steps)
        {
            foreach (var c in step)
                floorTilemap.SetTile(new Vector3Int(c.x, c.y, 0), FloorTileFor(c));
            if (animate) yield return new WaitForSeconds(stepDelay);
        }

        // Walls last, all around the walkable squares.
        foreach (var c in _map.FindWallCells())
            wallTilemap.SetTile(new Vector3Int(c.x, c.y, 0), wall);
    }

    // Which tile from the tileset goes on this square?
    private TileBase FloorTileFor(Vector2Int c)
    {
        if (_map.cells[c] == CellType.Corridor) return corridor;
        if (_map.rooms[_map.startRoom].Contains(c)) return startFloor;
        if (_map.rooms[_map.exitRoom].Contains(c)) return exitFloor;
        return ((c.x + c.y) & 1) == 0 ? floorA : floorB; // checkerboard
    }

    // Move and zoom the camera so the whole dungeon is on screen.
    private void FitCamera()
    {
        if (cam == null || _map.cells.Count == 0) return;

        var min = new Vector2Int(int.MaxValue, int.MaxValue);
        var max = new Vector2Int(int.MinValue, int.MinValue);
        foreach (var c in _map.cells.Keys)
        {
            min = Vector2Int.Min(min, c);
            max = Vector2Int.Max(max, c);
        }

        // The four corners of the grid rectangle, converted to world (isometric) positions.
        var bounds = new Bounds(floorTilemap.CellToWorld(new Vector3Int(min.x, min.y, 0)), Vector3.zero);
        bounds.Encapsulate(floorTilemap.CellToWorld(new Vector3Int(max.x + 1, min.y, 0)));
        bounds.Encapsulate(floorTilemap.CellToWorld(new Vector3Int(min.x, max.y + 1, 0)));
        bounds.Encapsulate(floorTilemap.CellToWorld(new Vector3Int(max.x + 1, max.y + 1, 0)));

        cam.transform.position = new Vector3(bounds.center.x, bounds.center.y, -10f);
        cam.orthographicSize = Mathf.Max(bounds.extents.y, bounds.extents.x / cam.aspect) + 1.5f;
    }

    private void OnGUI()
    {
        if (_map == null) return;
        var style = new GUIStyle(GUI.skin.label) { fontSize = 22 };
        style.normal.textColor = Color.white;
        GUI.Label(new Rect(20, 15, 1000, 80),
            $"{algorithm}   |   seed {_usedSeed}   |   {_map.rooms.Count} rooms\n" +
            "SPACE = new dungeon      TAB = switch algorithm", style);
    }

    // Works with both the new Input System and the old Input Manager.
    private static bool Pressed(Key key)
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current[key].wasPressedThisFrame;
#else
        return Input.GetKeyDown(key == Key.Space ? KeyCode.Space : KeyCode.Tab);
#endif
    }

#if !ENABLE_INPUT_SYSTEM
    enum Key { Space, Tab }
#endif
}
