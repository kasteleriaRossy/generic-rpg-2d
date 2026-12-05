using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using RpgProject.Battle.Data;
using RpgProject.Battle.Logic;
using RpgProject.Battle.Visuals;
using RpgProject.Core;
using RpgProject.Overworld;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

namespace RpgProject.EditorTools
{
    /// <summary>
    /// Editor utility for Milestone 6: configures medieval-fantasy pixel art (PPU 16),
    /// slices the 16x16 tileset, builds the playable Overworld.unity scene with Tilemaps,
    /// props, Rest Shrine, patrolling enemies, Overworld HUD, and registers both scenes in Build Settings.
    /// </summary>
    public static class Milestone6OverworldTools
    {
        private const string OverworldArtRoot = "Assets/Art/SuperpowersOverworld";
        private const string BattleArtRoot = "Assets/Art/SuperpowersBattle";
        private const string DataRoot = "Assets/_Project/Data";
        private const string TilesRoot = DataRoot + "/OverworldTiles";
        private const string OverworldScenePath = "Assets/_Project/Scenes/Overworld.unity";
        private const string BattleScenePath = "Assets/_Project/Scenes/BattleSandbox.unity";
        private const string SolidWhitePath = "Assets/_Project/Materials/SolidWhite.png";
        private const string ShadowPath = "Assets/_Project/Materials/ContactShadow.png";

        private const string TilesetPath = OverworldArtRoot + "/background-elements/0-tileset.png";
        private const string CastlePropPath = OverworldArtRoot + "/background-elements/1.png";
        private const string KeepPropPath = OverworldArtRoot + "/background-elements/8.png";
        private const string FountainPropPath = OverworldArtRoot + "/background-elements/12.png";
        private const string StatuePropPath = OverworldArtRoot + "/background-elements/14.png";
        private const string KnightOverworldSpritePath = OverworldArtRoot + "/characters/3.png";
        private const string GoblinSpritePath = OverworldArtRoot + "/monsters/goblin.png";
        private const string BatSpritePath = OverworldArtRoot + "/monsters/bat.png";
        private const string CyclopSpritePath = OverworldArtRoot + "/monsters/cyclop.png";

        private const float OverworldPpu = 16f;

        [MenuItem("Tools/RPG/Milestone 6/Build Overworld Scene & Connect Battle Transitions")]
        public static void BuildOverworldAndConnectTransitions()
        {
            // 1. Configure all medieval-fantasy textures for crisp 16px pixel art
            try
            {
                AssetDatabase.StartAssetEditing();
                ConfigureOverworldTextures();
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
                AssetDatabase.Refresh();
            }

            // 2. Slice 0-tileset.png (320x192 => 20x12 tiles of 16x16)
            SliceTilesetGrid(TilesetPath, "MF_Tile", 20, 12);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Sprite[] tilesetSprites = AssetDatabase.LoadAllAssetsAtPath(TilesetPath)
                .OfType<Sprite>()
                .OrderBy(s => s.name, StringComparer.Ordinal)
                .ToArray();

            if (tilesetSprites.Length < 160)
            {
                Debug.LogError($"[RPG Milestone 6] Failed to slice tileset at {TilesetPath}.");
                return;
            }

            Tile grassTile = CreateOrUpdateTile($"{TilesRoot}/Tile_Grass.asset", tilesetSprites[21]);
            Tile flowerTile = CreateOrUpdateTile($"{TilesRoot}/Tile_FlowerGrass.asset", tilesetSprites[3]);
            Tile dirtTile = CreateOrUpdateTile($"{TilesRoot}/Tile_Dirt.asset", tilesetSprites[29]);
            Tile stoneTile = CreateOrUpdateTile($"{TilesRoot}/Tile_Stone.asset", tilesetSprites[33]);
            Tile waterTile = CreateOrUpdateTile($"{TilesRoot}/Tile_Water.asset", tilesetSprites[37]);

            Sprite greenTreeSprite = tilesetSprites[113];
            Sprite pineTreeSprite = tilesetSprites[114];
            Sprite deadTreeSprite = tilesetSprites[152];

            // 3. Build Overworld.unity
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Camera
            GameObject camGo = new("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.position = new Vector3(-6f, 0f, -10f);

            Camera cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5.2f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.12f, 0.34f, 0.44f, 1f);
            cam.allowHDR = false;
            cam.allowMSAA = false;
            cam.allowDynamicResolution = false;

            camGo.AddComponent<AudioListener>();
            UniversalAdditionalCameraData urpCam = camGo.AddComponent<UniversalAdditionalCameraData>();
            urpCam.antialiasing = AntialiasingMode.None;
            urpCam.renderPostProcessing = false;

            OverworldCameraFollow camFollow = camGo.AddComponent<OverworldCameraFollow>();

            // Tilemap Grid (28x18 island)
            BuildOverworldTilemaps(grassTile, flowerTile, dirtTile, stoneTile, waterTile);

            // Props & Landmarks
            Sprite shadowSprite = AssetDatabase.LoadAssetAtPath<Sprite>(ShadowPath);
            BuildWorldProps(greenTreeSprite, pineTreeSprite, deadTreeSprite);

            // Village Healing Fountain (Rest Shrine)
            CreateRestShrine(new Vector3(-8.5f, 1.8f, 0f));

            // Overworld Player (spawns in the stone village plaza)
            GameObject playerGo = CreateOverworldPlayer(new Vector3(-8.5f, -0.5f, 0f), shadowSprite);
            camFollow.Configure(playerGo.transform, new Vector2(-5.2f, -3.5f), new Vector2(5.2f, 3.5f));

            // 3 Visible Patrolling Enemies wired to our 3 BattleEncounterSOs
            BuildPatrollingEnemies(shadowSprite);

            // Overworld HUD
            OverworldHudUI hudUi = BuildOverworldHudCanvas();

            // Overworld Bootstrap & BGM
            GameObject bootstrapGo = new("OverworldManager");
            AudioSource bgmSource = bootstrapGo.AddComponent<AudioSource>();
            bgmSource.playOnAwake = false;
            bgmSource.loop = true;

            OverworldBootstrap bootstrap = bootstrapGo.AddComponent<OverworldBootstrap>();
            var party = new List<UnitDataSO>();
            AddIfNotNull(party, AssetDatabase.LoadAssetAtPath<UnitDataSO>($"{DataRoot}/Units/Unit_Knight.asset"));
            AddIfNotNull(party, AssetDatabase.LoadAssetAtPath<UnitDataSO>($"{DataRoot}/Units/Unit_Paladin.asset"));
            AddIfNotNull(party, AssetDatabase.LoadAssetAtPath<UnitDataSO>($"{DataRoot}/Units/Unit_Wizard.asset"));

            var items = new List<ItemStack>();
            ItemDataSO hpPot = AssetDatabase.LoadAssetAtPath<ItemDataSO>($"{DataRoot}/Items/Item_HealthPotion.asset");
            ItemDataSO mpPot = AssetDatabase.LoadAssetAtPath<ItemDataSO>($"{DataRoot}/Items/Item_ManaPotion.asset");
            if (hpPot != null) items.Add(new ItemStack { Item = hpPot, Quantity = 3 });
            if (mpPot != null) items.Add(new ItemStack { Item = mpPot, Quantity = 2 });

            AudioClip overworldMusic = AssetDatabase.LoadAssetAtPath<AudioClip>($"{OverworldArtRoot}/music/theme-1.ogg");
            bootstrap.ConfigureReferences(party, items, playerGo.transform, camFollow, hudUi, bgmSource, overworldMusic);

            EditorSceneManager.SaveScene(scene, OverworldScenePath);

            // 4. Register Overworld + BattleSandbox in EditorBuildSettings so SceneManager.LoadScene works immediately
            RegisterScenesInBuildSettings();

            AssetDatabase.SaveAssets();
            Debug.Log("[RPG Milestone 6] Overworld.unity created and linked to BattleSandbox in Build Settings! Press Play in Overworld to explore and battle.");
        }

        private static void ConfigureOverworldTextures()
        {
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { OverworldArtRoot });
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null)
                {
                    continue;
                }

                bool changed = false;
                if (importer.textureType != TextureImporterType.Sprite)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    changed = true;
                }

                if (importer.filterMode != FilterMode.Point)
                {
                    importer.filterMode = FilterMode.Point;
                    changed = true;
                }

                if (importer.mipmapEnabled)
                {
                    importer.mipmapEnabled = false;
                    changed = true;
                }

                if (importer.textureCompression != TextureImporterCompression.Uncompressed)
                {
                    importer.textureCompression = TextureImporterCompression.Uncompressed;
                    changed = true;
                }

                if (!Mathf.Approximately(importer.spritePixelsPerUnit, OverworldPpu))
                {
                    importer.spritePixelsPerUnit = OverworldPpu;
                    changed = true;
                }

                if (changed)
                {
                    importer.SaveAndReimport();
                }
            }
        }

        private static void SliceTilesetGrid(string assetPath, string prefix, int columns, int rows)
        {
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null)
            {
                return;
            }

            if (importer.spriteImportMode != SpriteImportMode.Multiple)
            {
                importer.spriteImportMode = SpriteImportMode.Multiple;
                importer.SaveAndReimport();
            }

            var factory = new SpriteDataProviderFactories();
            factory.Init();
            ISpriteEditorDataProvider dataProvider = factory.GetSpriteEditorDataProviderFromObject(importer);
            if (dataProvider == null)
            {
                return;
            }

            dataProvider.InitSpriteEditorDataProvider();

            var editCapability = dataProvider.GetDataProvider<ISpriteFrameEditCapability>();
            if (editCapability == null || !editCapability.GetEditCapability().HasCapability(EEditCapability.CreateAndDeleteSprite))
            {
                Debug.LogError($"[RPG Milestone 6] CreateAndDeleteSprite unsupported on {assetPath}");
                return;
            }

            var textureProvider = dataProvider.GetDataProvider<ITextureDataProvider>();
            if (textureProvider == null)
            {
                return;
            }

            textureProvider.GetTextureActualWidthAndHeight(out int texWidth, out int texHeight);
            int cellW = texWidth / columns;
            int cellH = texHeight / rows;

            var rects = new List<SpriteRect>(columns * rows);
            var pairs = new List<SpriteNameFileIdPair>(columns * rows);
            int index = 0;

            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < columns; c++)
                {
                    string name = $"{prefix}_{index:D3}";
                    GUID guid = GUID.Generate();
                    rects.Add(new SpriteRect
                    {
                        name = name,
                        spriteID = guid,
                        rect = new Rect(c * cellW, texHeight - (r + 1) * cellH, cellW, cellH),
                        alignment = SpriteAlignment.Center,
                        pivot = new Vector2(0.5f, 0.5f),
                        border = Vector4.zero
                    });
                    pairs.Add(new SpriteNameFileIdPair(name, guid));
                    index++;
                }
            }

            dataProvider.SetSpriteRects(rects.ToArray());
            var nameProvider = dataProvider.GetDataProvider<ISpriteNameFileIdDataProvider>();
            nameProvider?.SetNameFileIdPairs(pairs);
            dataProvider.Apply();
            importer.SaveAndReimport();
        }

        private static Tile CreateOrUpdateTile(string path, Sprite sprite)
        {
            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            Tile tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
            if (tile == null)
            {
                tile = ScriptableObject.CreateInstance<Tile>();
                AssetDatabase.CreateAsset(tile, path);
            }

            tile.sprite = sprite;
            tile.colliderType = Tile.ColliderType.Sprite;
            EditorUtility.SetDirty(tile);
            return tile;
        }

        private static void BuildOverworldTilemaps(
            Tile grass,
            Tile flower,
            Tile dirt,
            Tile stone,
            Tile water)
        {
            GameObject gridGo = new("OverworldGrid");
            gridGo.AddComponent<Grid>();

            // Ground Tilemap (walkable terrain)
            GameObject groundGo = new("GroundTilemap");
            groundGo.transform.SetParent(gridGo.transform, false);
            Tilemap groundMap = groundGo.AddComponent<Tilemap>();
            TilemapRenderer groundRenderer = groundGo.AddComponent<TilemapRenderer>();
            groundRenderer.sortingOrder = -50;

            // Water Border Tilemap (solid collider boundary)
            GameObject waterGo = new("WaterCollisionTilemap");
            waterGo.transform.SetParent(gridGo.transform, false);
            Tilemap waterMap = waterGo.AddComponent<Tilemap>();
            TilemapRenderer waterRenderer = waterGo.AddComponent<TilemapRenderer>();
            waterRenderer.sortingOrder = -40;
            waterGo.AddComponent<TilemapCollider2D>();

            const int halfW = 14;
            const int halfH = 9;

            for (int y = -halfH - 2; y <= halfH + 2; y++)
            {
                for (int x = -halfW - 2; x <= halfW + 2; x++)
                {
                    Vector3Int cell = new(x, y, 0);
                    bool isWaterBorder = Mathf.Abs(x) >= halfW || Mathf.Abs(y) >= halfH;

                    if (isWaterBorder)
                    {
                        waterMap.SetTile(cell, water);
                        continue;
                    }

                    // Village stone courtyard on the west side
                    if (x >= -12 && x <= -6 && y >= -3 && y <= 3)
                    {
                        groundMap.SetTile(cell, stone);
                    }
                    // Dirt road east-west & north fork to the Bat Woods
                    else if ((y >= -1 && y <= 0 && x >= -6 && x <= 10) ||
                             (x >= 0 && x <= 1 && y >= 0 && y <= 6) ||
                             (x >= 8 && x <= 11 && y >= -3 && y <= 2))
                    {
                        groundMap.SetTile(cell, dirt);
                    }
                    else
                    {
                        bool hasFlower = ((x * 31 + y * 17) & 7) == 0;
                        groundMap.SetTile(cell, hasFlower ? flower : grass);
                    }
                }
            }
        }

        private static void BuildWorldProps(Sprite greenTree, Sprite pineTree, Sprite deadTree)
        {
            GameObject propsRoot = new("EnvironmentProps");

            // Village Castle & Keep
            SpawnProp(propsRoot.transform, "VillageCastle", AssetDatabase.LoadAssetAtPath<Sprite>(CastlePropPath),
                new Vector3(-11.2f, 3.2f, 0f), scale: 1.5f, addCollider: true, colliderSize: new Vector2(1.5f, 1.0f));
            SpawnProp(propsRoot.transform, "VillageKeep", AssetDatabase.LoadAssetAtPath<Sprite>(KeepPropPath),
                new Vector3(-11.4f, -2.8f, 0f), scale: 1.4f, addCollider: true, colliderSize: new Vector2(1.0f, 0.8f));
            SpawnProp(propsRoot.transform, "KnightStatue", AssetDatabase.LoadAssetAtPath<Sprite>(StatuePropPath),
                new Vector3(-6.2f, 2.6f, 0f), scale: 1.2f, addCollider: true, colliderSize: new Vector2(0.7f, 0.6f));

            // Green forest trees framing north & south plains
            Vector3[] treePositions =
            {
                new(-4.5f, 5.5f, 0f), new(-2.8f, 6.4f, 0f), new(3.5f, 6.2f, 0f), new(5.4f, 5.1f, 0f),
                new(-4.2f, -5.2f, 0f), new(-1.8f, -6.1f, 0f), new(2.6f, -5.4f, 0f), new(5.8f, -4.8f, 0f),
                new(-11.8f, 6.2f, 0f), new(-8.5f, 6.5f, 0f), new(-11.5f, -6.2f, 0f)
            };

            for (int i = 0; i < treePositions.Length; i++)
            {
                Sprite treeSprite = (i % 2 == 0) ? greenTree : pineTree;
                SpawnProp(propsRoot.transform, $"Tree_{i:D2}", treeSprite, treePositions[i],
                    scale: 1.55f, addCollider: true, colliderSize: new Vector2(0.75f, 0.65f));
            }

            // Dead spooky trees around the East Boss Ruins
            Vector3[] ruinTrees =
            {
                new(8.2f, 4.4f, 0f), new(11.6f, 4.8f, 0f), new(12.0f, -4.4f, 0f), new(8.4f, -4.6f, 0f)
            };
            for (int i = 0; i < ruinTrees.Length; i++)
            {
                SpawnProp(propsRoot.transform, $"RuinTree_{i:D2}", deadTree, ruinTrees[i],
                    scale: 1.55f, addCollider: true, colliderSize: new Vector2(0.7f, 0.6f));
            }
        }

        private static void SpawnProp(
            Transform parent,
            string name,
            Sprite sprite,
            Vector3 pos,
            float scale,
            bool addCollider,
            Vector2 colliderSize)
        {
            if (sprite == null)
            {
                return;
            }

            GameObject go = new(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * scale;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;

            YSortSpriteOrder ySort = go.AddComponent<YSortSpriteOrder>();
            ySort.Configure(baseOrder: 100, offset: 0);

            if (addCollider)
            {
                BoxCollider2D col = go.AddComponent<BoxCollider2D>();
                col.size = colliderSize / scale;
            }
        }

        private static void CreateRestShrine(Vector3 pos)
        {
            GameObject shrineGo = new("VillageHealingFountain");
            shrineGo.transform.position = pos;
            shrineGo.transform.localScale = Vector3.one * 1.45f;

            SpriteRenderer sr = shrineGo.AddComponent<SpriteRenderer>();
            sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(FountainPropPath);

            YSortSpriteOrder ySort = shrineGo.AddComponent<YSortSpriteOrder>();
            ySort.Configure(baseOrder: 100, offset: 0);

            CircleCollider2D trigger = shrineGo.AddComponent<CircleCollider2D>();
            trigger.isTrigger = true;
            trigger.radius = 0.75f;

            OverworldRestShrine shrine = shrineGo.AddComponent<OverworldRestShrine>();
            shrine.Configure(AssetDatabase.LoadAssetAtPath<AudioClip>($"{BattleArtRoot}/sound/22.ogg"));
        }

        private static GameObject CreateOverworldPlayer(Vector3 spawnPos, Sprite shadowSprite)
        {
            GameObject playerGo = new("OverworldPlayer");
            playerGo.transform.position = spawnPos;

            Rigidbody2D rb = playerGo.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;

            CircleCollider2D col = playerGo.AddComponent<CircleCollider2D>();
            col.radius = 0.36f;

            if (shadowSprite != null)
            {
                GameObject shadowGo = new("Shadow");
                shadowGo.transform.SetParent(playerGo.transform, false);
                shadowGo.transform.localPosition = new Vector3(0f, -0.32f, 0f);
                shadowGo.transform.localScale = new Vector3(1.1f, 0.55f, 1f);
                SpriteRenderer sSr = shadowGo.AddComponent<SpriteRenderer>();
                sSr.sprite = shadowSprite;
                sSr.sortingOrder = -5;
            }

            GameObject visualGo = new("Visual");
            visualGo.transform.SetParent(playerGo.transform, false);
            visualGo.transform.localScale = Vector3.one * 1.65f;

            SpriteRenderer sr = visualGo.AddComponent<SpriteRenderer>();
            sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(KnightOverworldSpritePath);

            YSortSpriteOrder ySort = visualGo.AddComponent<YSortSpriteOrder>();
            ySort.Configure(baseOrder: 100, offset: 0, reference: playerGo.transform);

            OverworldPlayerController controller = playerGo.AddComponent<OverworldPlayerController>();
            controller.ConfigureVisual(sr);
            return playerGo;
        }

        private static void BuildPatrollingEnemies(Sprite shadowSprite)
        {
            GameObject enemiesRoot = new("OverworldEnemies");
            AudioClip alertClip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{BattleArtRoot}/sound/18.ogg");

            BattleEncounterSO duoEncounter = AssetDatabase.LoadAssetAtPath<BattleEncounterSO>($"{DataRoot}/Encounters/Encounter_MockupDuo.asset");
            BattleEncounterSO swarmEncounter = AssetDatabase.LoadAssetAtPath<BattleEncounterSO>($"{DataRoot}/Encounters/Encounter_BatSwarm6.asset");
            BattleEncounterSO bossEncounter = AssetDatabase.LoadAssetAtPath<BattleEncounterSO>($"{DataRoot}/Encounters/Encounter_GiantBoss.asset");

            // 1. Central Plains Guard -> Mockup Duo
            SpawnPatrolEnemy(
                enemiesRoot.transform,
                "Patrol_PlainsDuo",
                "overworld_plains_duo",
                duoEncounter,
                new Vector3(-1.2f, -0.5f, 0f),
                AssetDatabase.LoadAssetAtPath<Sprite>(GoblinSpritePath),
                shadowSprite,
                visualScale: 1.65f,
                patrolOffsets: new[] { new Vector2(-1.6f, 0.4f), new Vector2(1.6f, -0.6f) },
                patrolSpeed: 1.5f,
                chaseSpeed: 2.5f,
                aggro: 2.8f,
                alertClip);

            // 2. Northern Woods -> 6 Yellow Bats Swarm
            SpawnPatrolEnemy(
                enemiesRoot.transform,
                "Patrol_BatSwarm",
                "overworld_bat_swarm",
                swarmEncounter,
                new Vector3(0.5f, 4.4f, 0f),
                AssetDatabase.LoadAssetAtPath<Sprite>(BatSpritePath),
                shadowSprite,
                visualScale: 1.75f,
                patrolOffsets: new[] { new Vector2(-2.2f, 0.5f), new Vector2(2.2f, 0.5f), new Vector2(0f, -1.2f) },
                patrolSpeed: 2.2f,
                chaseSpeed: 3.1f,
                aggro: 3.3f,
                alertClip);

            // 3. Eastern Ruins -> Colossus Boss
            SpawnPatrolEnemy(
                enemiesRoot.transform,
                "Patrol_ColossusBoss",
                "overworld_colossus_boss",
                bossEncounter,
                new Vector3(9.6f, -0.4f, 0f),
                AssetDatabase.LoadAssetAtPath<Sprite>(CyclopSpritePath),
                shadowSprite,
                visualScale: 1.55f,
                patrolOffsets: new[] { new Vector2(0f, 1.4f), new Vector2(0f, -1.4f) },
                patrolSpeed: 1.1f,
                chaseSpeed: 2.0f,
                aggro: 3.4f,
                alertClip);
        }

        private static void SpawnPatrolEnemy(
            Transform parent,
            string goName,
            string instanceId,
            BattleEncounterSO encounter,
            Vector3 pos,
            Sprite sprite,
            Sprite shadowSprite,
            float visualScale,
            Vector2[] patrolOffsets,
            float patrolSpeed,
            float chaseSpeed,
            float aggro,
            AudioClip alertClip)
        {
            GameObject go = new(goName);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;

            CircleCollider2D trigger = go.AddComponent<CircleCollider2D>();
            trigger.isTrigger = true;
            trigger.radius = 0.55f;

            if (shadowSprite != null)
            {
                GameObject shadowGo = new("Shadow");
                shadowGo.transform.SetParent(go.transform, false);
                shadowGo.transform.localPosition = new Vector3(0f, -0.32f, 0f);
                shadowGo.transform.localScale = new Vector3(1.25f, 0.6f, 1f);
                SpriteRenderer sSr = shadowGo.AddComponent<SpriteRenderer>();
                sSr.sprite = shadowSprite;
                sSr.sortingOrder = -5;
            }

            GameObject visualGo = new("Visual");
            visualGo.transform.SetParent(go.transform, false);
            visualGo.transform.localScale = Vector3.one * visualScale;

            SpriteRenderer sr = visualGo.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;

            YSortSpriteOrder ySort = visualGo.AddComponent<YSortSpriteOrder>();
            ySort.Configure(baseOrder: 100, offset: 0, reference: go.transform);

            OverworldEnemyPatrol patrol = go.AddComponent<OverworldEnemyPatrol>();
            patrol.Configure(instanceId, encounter, patrolOffsets, sr, patrolSpeed, chaseSpeed, aggro, alertClip);
        }

        private static OverworldHudUI BuildOverworldHudCanvas()
        {
            Sprite solidWhite = AssetDatabase.LoadAssetAtPath<Sprite>(SolidWhitePath);
            Sprite barBg = AssetDatabase.LoadAssetAtPath<Sprite>($"{BattleArtRoot}/HUD/bar/background.png");
            Sprite barRed = AssetDatabase.LoadAssetAtPath<Sprite>($"{BattleArtRoot}/HUD/bar/red.png");
            Sprite barPurple = AssetDatabase.LoadAssetAtPath<Sprite>($"{BattleArtRoot}/HUD/bar/purple.png");

            GameObject canvasGo = new("OverworldHUDCanvas");
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;

            UnityEngine.UI.CanvasScaler scaler = canvasGo.AddComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            // Top-Left Party Panel
            RectTransform panelBorder = CreateRect("PartyStatusPanel", canvasGo.transform,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -280f), new Vector2(460f, -20f));
            UnityEngine.UI.Image borderImg = panelBorder.gameObject.AddComponent<UnityEngine.UI.Image>();
            borderImg.sprite = solidWhite;
            borderImg.color = new Color(1f, 0.90f, 0.24f, 0.9f);
            borderImg.raycastTarget = false;

            RectTransform panelInner = CreateRect("Inner", panelBorder,
                Vector2.zero, Vector2.one, new Vector2(3f, 3f), new Vector2(-3f, -3f));
            UnityEngine.UI.Image bgImg = panelInner.gameObject.AddComponent<UnityEngine.UI.Image>();
            bgImg.sprite = solidWhite;
            bgImg.color = new Color(0.05f, 0.06f, 0.10f, 0.88f);
            bgImg.raycastTarget = false;

            RectTransform counterRect = CreateRect("EncounterCounter", panelInner,
                new Vector2(0.04f, 0.82f), new Vector2(0.96f, 0.96f), Vector2.zero, Vector2.zero);
            TextMeshProUGUI counterTmp = CreateText(counterRect, "ENCONTROS VENCIDOS: 0/3", 19, TextAlignmentOptions.Left, new Color(1f, 0.90f, 0.24f, 1f));
            counterTmp.fontStyle = FontStyles.Bold;

            var rows = new List<OverworldHudUI.PartyMiniRow>(3);
            for (int i = 0; i < 3; i++)
            {
                float yTop = 0.78f - i * 0.25f;
                float yBot = yTop - 0.22f;
                RectTransform rowRect = CreateRect($"HeroRow_{i}", panelInner,
                    new Vector2(0.04f, yBot), new Vector2(0.96f, yTop), Vector2.zero, Vector2.zero);

                RectTransform portraitRect = CreateRect("Portrait", rowRect,
                    new Vector2(0f, 0.05f), new Vector2(0.14f, 0.95f), Vector2.zero, Vector2.zero);
                UnityEngine.UI.Image pImg = portraitRect.gameObject.AddComponent<UnityEngine.UI.Image>();
                pImg.preserveAspect = true;
                pImg.raycastTarget = false;

                RectTransform txtRect = CreateRect("StatsText", rowRect,
                    new Vector2(0.17f, 0.45f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
                TextMeshProUGUI statsTmp = CreateText(txtRect, "Heroi", 17, TextAlignmentOptions.Left, Color.white);
                statsTmp.fontStyle = FontStyles.Bold;

                UnityEngine.UI.Image hpFill = CreateFillBar(rowRect, "HPBar",
                    new Vector2(0.17f, 0.22f), new Vector2(0.62f, 0.40f), barBg, barRed, new Color(1f, 0.28f, 0.34f, 1f));

                UnityEngine.UI.Image mpFill = CreateFillBar(rowRect, "MPBar",
                    new Vector2(0.66f, 0.22f), new Vector2(1f, 0.40f), barBg, barPurple, new Color(0.68f, 0.40f, 0.96f, 1f));

                rows.Add(new OverworldHudUI.PartyMiniRow
                {
                    Root = rowRect.gameObject,
                    Portrait = pImg,
                    NameAndStatsText = statsTmp,
                    HpFill = hpFill,
                    MpFill = mpFill
                });
            }

            // Bottom-Left Controls Hint
            RectTransform hintRect = CreateRect("ControlsHint", canvasGo.transform,
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(24f, 18f), new Vector2(880f, 58f));
            UnityEngine.UI.Image hintBg = hintRect.gameObject.AddComponent<UnityEngine.UI.Image>();
            hintBg.sprite = solidWhite;
            hintBg.color = new Color(0.04f, 0.05f, 0.09f, 0.80f);
            hintBg.raycastTarget = false;

            RectTransform hintTxtRect = CreateRect("Text", hintRect,
                new Vector2(0.02f, 0f), new Vector2(0.98f, 1f), Vector2.zero, Vector2.zero);
            TextMeshProUGUI hintTmp = CreateText(hintTxtRect,
                "WASD / Setas / Gamepad: Explorar   |   Fonte na Vila: Recuperar HP/MP   |   Encoste nos inimigos para lutar",
                18, TextAlignmentOptions.Left, new Color(0.88f, 0.92f, 0.98f, 1f));
            hintTmp.fontStyle = FontStyles.Bold;

            OverworldHudUI hudUi = canvasGo.AddComponent<OverworldHudUI>();
            hudUi.ConfigureReferences(rows, counterTmp, totalEncounters: 3);
            return hudUi;
        }

        private static void RegisterScenesInBuildSettings()
        {
            var scenes = new List<EditorBuildSettingsScene>();
            if (File.Exists(OverworldScenePath))
            {
                scenes.Add(new EditorBuildSettingsScene(OverworldScenePath, true));
            }

            if (File.Exists(BattleScenePath))
            {
                scenes.Add(new EditorBuildSettingsScene(BattleScenePath, true));
            }

            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static UnityEngine.UI.Image CreateFillBar(
            Transform parent,
            string goName,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Sprite bgSprite,
            Sprite fillSprite,
            Color fallbackTint)
        {
            RectTransform barRoot = CreateRect(goName, parent, anchorMin, anchorMax, Vector2.zero, Vector2.zero);
            UnityEngine.UI.Image bgImg = barRoot.gameObject.AddComponent<UnityEngine.UI.Image>();
            bgImg.sprite = bgSprite;
            bgImg.color = bgSprite != null ? Color.white : new Color(0.16f, 0.16f, 0.20f, 1f);
            bgImg.raycastTarget = false;

            RectTransform fillRect = CreateRect("Fill", barRoot,
                Vector2.zero, Vector2.one, new Vector2(1f, 1f), new Vector2(-1f, -1f));
            UnityEngine.UI.Image fillImg = fillRect.gameObject.AddComponent<UnityEngine.UI.Image>();
            fillImg.sprite = fillSprite;
            fillImg.color = fillSprite != null ? Color.white : fallbackTint;
            fillImg.type = UnityEngine.UI.Image.Type.Filled;
            fillImg.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
            fillImg.fillOrigin = (int)UnityEngine.UI.Image.OriginHorizontal.Left;
            fillImg.fillAmount = 1f;
            fillImg.raycastTarget = false;
            return fillImg;
        }

        private static RectTransform CreateRect(
            string name,
            Transform parent,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 offsetMin,
            Vector2 offsetMax)
        {
            GameObject go = new(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
            return rt;
        }

        private static TextMeshProUGUI CreateText(
            Transform parent,
            string text,
            float fontSize,
            TextAlignmentOptions alignment,
            Color color)
        {
            TextMeshProUGUI tmp = parent.gameObject.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.alignment = alignment;
            tmp.color = color;
            tmp.raycastTarget = false;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Truncate;
            return tmp;
        }

        private static void AddIfNotNull<T>(List<T> list, T item) where T : UnityEngine.Object
        {
            if (item != null)
            {
                list.Add(item);
            }
        }
    }
}
