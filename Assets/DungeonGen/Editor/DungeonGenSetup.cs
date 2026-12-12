using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

/// <summary>
/// One-click setup: menu  DungeonGen > Build Demo Scene.
/// Turns the PNGs in Tileset/Sprites into Tile assets and builds a scene with an
/// isometric Grid, two Tilemaps (floor + walls), a camera and the DungeonGenerator.
/// Safe to run again: it just rebuilds everything.
/// </summary>
public static class DungeonGenSetup
{
    private const string Root = "Assets/DungeonGen";
    private const string SpriteFolder = Root + "/Tileset/Sprites";
    private const string TileFolder = Root + "/Tileset/Tiles";
    private const string ScenePath = Root + "/DungeonDemo.unity";
    private const int PixelsPerUnit = 64; // a floor diamond is 64 px wide = 1 Unity unit

    [MenuItem("DungeonGen/Build Demo Scene")]
    public static void BuildDemoScene()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        // ---------- 1. Tileset: PNG -> Sprite -> Tile ----------
        if (!AssetDatabase.IsValidFolder(TileFolder))
            AssetDatabase.CreateFolder(Root + "/Tileset", "Tiles");

        var center = new Vector2(0.5f, 0.5f);       // floor diamonds: pivot in the middle
        var wallBase = new Vector2(0.5f, 16f / 64f); // wall block: pivot in the middle of its bottom diamond

        Tile floorA = MakeTile("floor_a", center);
        Tile floorB = MakeTile("floor_b", center);
        Tile corridor = MakeTile("corridor", center);
        Tile start = MakeTile("floor_start", center);
        Tile exit = MakeTile("floor_exit", center);
        Tile wall = MakeTile("wall", wallBase);
        if (floorA == null || floorB == null || corridor == null || start == null || exit == null || wall == null)
            return;
        AssetDatabase.SaveAssets();

        // Sort sprites from top to bottom of the screen, so walls lower on screen are drawn in front.
        GraphicsSettings.transparencySortMode = TransparencySortMode.CustomAxis;
        GraphicsSettings.transparencySortAxis = Vector3.up;

        // ---------- 2. Scene ----------
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 10;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.06f, 0.03f, 0.07f);
        cam.transparencySortMode = TransparencySortMode.CustomAxis;
        cam.transparencySortAxis = Vector3.up;
        camGo.transform.position = new Vector3(0, 0, -10);

        // The Grid is what makes it isometric: cells become 1 x 0.5 diamonds.
        var gridGo = new GameObject("Grid");
        var grid = gridGo.AddComponent<Grid>();
        grid.cellLayout = GridLayout.CellLayout.Isometric;
        grid.cellSize = new Vector3(1f, 0.5f, 1f);

        Tilemap floorMap = MakeTilemap(gridGo.transform, "Floor", 0, TilemapRenderer.Mode.Chunk);
        // Walls overlap each other, so each wall tile is sorted on its own ("Individual").
        Tilemap wallMap = MakeTilemap(gridGo.transform, "Walls", 1, TilemapRenderer.Mode.Individual);

        var gen = new GameObject("Dungeon Generator").AddComponent<DungeonGenerator>();
        gen.floorTilemap = floorMap;
        gen.wallTilemap = wallMap;
        gen.cam = cam;
        gen.floorA = floorA;
        gen.floorB = floorB;
        gen.corridor = corridor;
        gen.startFloor = start;
        gen.exitFloor = exit;
        gen.wall = wall;

        EditorSceneManager.SaveScene(scene, ScenePath);
        Selection.activeGameObject = gen.gameObject;
        Debug.Log("[DungeonGen] Demo scene ready: " + ScenePath + ". Press Play! (SPACE = new dungeon, TAB = switch algorithm)");
    }

    private static Tile MakeTile(string name, Vector2 pivot)
    {
        string pngPath = $"{SpriteFolder}/{name}.png";
        var importer = AssetImporter.GetAtPath(pngPath) as TextureImporter;
        if (importer == null)
        {
            Debug.LogError("[DungeonGen] Missing tile image: " + pngPath);
            return null;
        }

        // Pixel-art sprite settings.
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = PixelsPerUnit;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteAlignment = (int)SpriteAlignment.Custom;
        settings.spritePivot = pivot;
        settings.spriteMeshType = SpriteMeshType.FullRect;
        importer.SetTextureSettings(settings);
        importer.SaveAndReimport();

        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(pngPath);

        string tilePath = $"{TileFolder}/{name}.asset";
        var tile = AssetDatabase.LoadAssetAtPath<Tile>(tilePath);
        if (tile == null)
        {
            tile = ScriptableObject.CreateInstance<Tile>();
            AssetDatabase.CreateAsset(tile, tilePath);
        }
        tile.sprite = sprite;
        tile.colliderType = Tile.ColliderType.None;
        EditorUtility.SetDirty(tile);
        return tile;
    }

    private static Tilemap MakeTilemap(Transform parent, string name, int sortingOrder, TilemapRenderer.Mode mode)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var map = go.AddComponent<Tilemap>();
        var renderer = go.AddComponent<TilemapRenderer>();
        renderer.sortingOrder = sortingOrder;
        renderer.mode = mode;

        // Unlit sprite material, so tiles show their true colours without any lights.
        var unlit = AssetDatabase.LoadAssetAtPath<Material>(
            "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat");
        if (unlit != null) renderer.sharedMaterial = unlit;
        return map;
    }
}
