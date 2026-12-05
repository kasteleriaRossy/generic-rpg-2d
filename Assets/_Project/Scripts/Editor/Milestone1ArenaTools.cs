using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using RpgProject.Battle.Visuals;
using RpgProject.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace RpgProject.EditorTools
{
    /// <summary>
    /// Editor utilities for Milestone 1: configures pixel-art import settings, slices battle sprite sheets,
    /// and builds the initial 16:9 BattleSandbox visual scene.
    /// </summary>
    public static class Milestone1ArenaTools
    {
        private const string BattleArtRoot = "Assets/Art/SuperpowersBattle";
        private const string ShadowTexturePath = "Assets/_Project/Materials/ContactShadow.png";
        private const string SolidWhiteTexturePath = "Assets/_Project/Materials/SolidWhite.png";
        private const string SandboxScenePath = "Assets/_Project/Scenes/BattleSandbox.unity";
        private const float BattlePixelsPerUnit = 64f;

        private const string BackgroundPath = BattleArtRoot + "/backgrounds/1.png";
        private const string KnightSheetPath = BattleArtRoot + "/char/warrior2/sprite-sheet-183-123.png";
        private const string PaladinSheetPath = BattleArtRoot + "/char/paladin/sprite-sheet-249x100.png";
        private const string WizardSheetPath = BattleArtRoot + "/char/Wizard/sprite-sheet-161x106.png";
        private const string GiantSheetPath = BattleArtRoot + "/monster/giant/sprite-sheet-385x318.png";
        private const string BatSheetPath = BattleArtRoot + "/monster/bat/sprite-sheet-2-121x89.png";
        private const string HudIconsSheetPath = BattleArtRoot + "/HUD/sprite-sheet-icon.png";

        private readonly struct SheetSliceConfig
        {
            public readonly string AssetPath;
            public readonly string Prefix;
            public readonly int Columns;
            public readonly int Rows;
            public readonly SpriteAlignment Alignment;
            public readonly Vector2 Pivot;

            public SheetSliceConfig(
                string assetPath,
                string prefix,
                int columns,
                int rows,
                SpriteAlignment alignment,
                Vector2 pivot)
            {
                AssetPath = assetPath;
                Prefix = prefix;
                Columns = columns;
                Rows = rows;
                Alignment = alignment;
                Pivot = pivot;
            }
        }

        private static readonly SheetSliceConfig[] CoreSheets =
        {
            new(KnightSheetPath, "Knight", 6, 5, SpriteAlignment.BottomCenter, new Vector2(0.5f, 0f)),
            new(PaladinSheetPath, "Paladin", 6, 7, SpriteAlignment.BottomCenter, new Vector2(0.5f, 0f)),
            new(WizardSheetPath, "Wizard", 6, 6, SpriteAlignment.BottomCenter, new Vector2(0.5f, 0f)),
            new(GiantSheetPath, "Giant", 8, 4, SpriteAlignment.BottomCenter, new Vector2(0.5f, 0f)),
            new(BatSheetPath, "YellowBat", 5, 4, SpriteAlignment.BottomCenter, new Vector2(0.5f, 0f)),
            new(HudIconsSheetPath, "HudIcon", 40, 1, SpriteAlignment.Center, new Vector2(0.5f, 0.5f))
        };

        [MenuItem("Tools/RPG/Milestone 1/1. Configure & Slice Battle Sprites")]
        public static void ConfigureAndSliceBattleSprites()
        {
            try
            {
                AssetDatabase.StartAssetEditing();
                ConfigureAllBattleTextures();
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
                AssetDatabase.Refresh();
            }

            foreach (SheetSliceConfig config in CoreSheets)
            {
                SliceSpriteSheet(config);
            }

            EnsureContactShadowAsset();
            EnsureSolidWhiteAsset();
            QualitySettings.antiAliasing = 0;

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[RPG Milestone 1] Battle textures configured (Point / Uncompressed / PPU 64) and core sprite sheets sliced.");
        }

        [MenuItem("Tools/RPG/Milestone 1/2. Create BattleSandbox Scene")]
        public static void CreateBattleSandboxScene()
        {
            EnsureContactShadowAsset();
            EnsureSolidWhiteAsset();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 1. Main Camera (16:9 orthographic, crisp pixel art)
            GameObject cameraGo = new("Main Camera");
            cameraGo.tag = "MainCamera";
            cameraGo.transform.position = new Vector3(0f, 0f, -10f);

            Camera cam = cameraGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 3.8f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.allowHDR = false;
            cam.allowMSAA = false;
            cam.allowDynamicResolution = false;

            cameraGo.AddComponent<AudioListener>();
            UniversalAdditionalCameraData urpCamData = cameraGo.AddComponent<UniversalAdditionalCameraData>();
            urpCamData.antialiasing = AntialiasingMode.None;
            urpCamData.renderPostProcessing = false;

            // 2. Battle Arena Root
            GameObject arenaRoot = new("BattleArena");

            Sprite bgSprite = AssetDatabase.LoadAssetAtPath<Sprite>(BackgroundPath);
            if (bgSprite != null)
            {
                GameObject bgGo = new("Background");
                bgGo.transform.SetParent(arenaRoot.transform, false);
                bgGo.transform.position = new Vector3(0f, 1.0f, 0f);
                bgGo.transform.localScale = new Vector3(1.36f, 0.85f, 1f);

                SpriteRenderer bgRenderer = bgGo.AddComponent<SpriteRenderer>();
                bgRenderer.sprite = bgSprite;
                bgRenderer.sortingOrder = -100;
            }
            else
            {
                Debug.LogWarning($"[RPG Milestone 1] Background sprite not found at {BackgroundPath}. Run step 1 first.");
            }

            // Bottom dark bar preview (will be replaced by the real Battle HUD in Milestone 3)
            CreateHudReserveStrip(arenaRoot.transform);

            Sprite shadowSprite = AssetDatabase.LoadAssetAtPath<Sprite>(ShadowTexturePath);

            // 3. Slots & Mockup Preview Units
            GameObject slotsRoot = new("Slots");
            slotsRoot.transform.SetParent(arenaRoot.transform, false);

            // Enemies (Left side)
            Transform giantSlot = CreateSlot(slotsRoot.transform, "EnemySlot_0", TeamSide.Enemies, 0, new Vector3(-3.0f, -0.75f, 0f));
            CreateUnitPreview(
                "Enemy_Giant",
                giantSlot,
                GiantSheetPath,
                shadowSprite,
                shadowScale: new Vector3(4.2f, 1.4f, 1f),
                shadowOffsetY: 0.15f,
                spriteOffsetY: 0f,
                clips: new[]
                {
                    ("Idle", 0, 7, 8f, true),
                    ("Attack", 7, 10, 12f, false),
                    ("Special", 17, 11, 12f, false),
                    ("Hit", 28, 4, 10f, false)
                });

            Transform batSlot = CreateSlot(slotsRoot.transform, "EnemySlot_1", TeamSide.Enemies, 1, new Vector3(-4.85f, -1.35f, 0f));
            CreateUnitPreview(
                "Enemy_YellowBat",
                batSlot,
                BatSheetPath,
                shadowSprite,
                shadowScale: new Vector3(1.35f, 0.7f, 1f),
                shadowOffsetY: 0f,
                spriteOffsetY: 0.7f,
                clips: new[]
                {
                    ("Idle", 0, 6, 10f, true),
                    ("Attack", 6, 11, 12f, false),
                    ("Hit", 17, 2, 10f, false)
                });

            // Heroes (Right side)
            Transform knightSlot = CreateSlot(slotsRoot.transform, "HeroSlot_0", TeamSide.Heroes, 0, new Vector3(1.55f, -0.70f, 0f));
            CreateUnitPreview(
                "Hero_Knight",
                knightSlot,
                KnightSheetPath,
                shadowSprite,
                shadowScale: new Vector3(1.9f, 0.85f, 1f),
                shadowOffsetY: 0.05f,
                spriteOffsetY: 0f,
                clips: new[]
                {
                    ("Idle", 0, 6, 8f, true),
                    ("Attack", 6, 6, 12f, false),
                    ("Guard", 12, 10, 10f, false),
                    ("Hit", 22, 3, 10f, false)
                });

            Transform paladinSlot = CreateSlot(slotsRoot.transform, "HeroSlot_1", TeamSide.Heroes, 1, new Vector3(3.25f, -1.42f, 0f));
            CreateUnitPreview(
                "Hero_Paladin",
                paladinSlot,
                PaladinSheetPath,
                shadowSprite,
                shadowScale: new Vector3(1.85f, 0.85f, 1f),
                shadowOffsetY: 0.05f,
                spriteOffsetY: 0f,
                clips: new[]
                {
                    ("Idle", 0, 8, 8f, true),
                    ("Attack", 8, 10, 14f, false),
                    ("Hit", 18, 5, 10f, false),
                    ("Cast", 23, 17, 14f, false)
                });

            Transform wizardSlot = CreateSlot(slotsRoot.transform, "HeroSlot_2", TeamSide.Heroes, 2, new Vector3(4.65f, -0.58f, 0f));
            CreateUnitPreview(
                "Hero_Wizard",
                wizardSlot,
                WizardSheetPath,
                shadowSprite,
                shadowScale: new Vector3(1.75f, 0.8f, 1f),
                shadowOffsetY: 0.05f,
                spriteOffsetY: 0f,
                clips: new[]
                {
                    ("Idle", 0, 6, 8f, true),
                    ("Attack", 6, 9, 12f, false),
                    ("Cast", 15, 17, 14f, false),
                    ("Hit", 32, 4, 10f, false)
                });

            string sceneDir = Path.GetDirectoryName(SandboxScenePath);
            if (!string.IsNullOrEmpty(sceneDir) && !Directory.Exists(sceneDir))
            {
                Directory.CreateDirectory(sceneDir);
            }

            EditorSceneManager.SaveScene(scene, SandboxScenePath);
            AssetDatabase.Refresh();
            Debug.Log($"[RPG Milestone 1] BattleSandbox scene created at {SandboxScenePath}. Press Play to preview the arena!");
        }

        private static void ConfigureAllBattleTextures()
        {
            string[] textureGuids = AssetDatabase.FindAssets("t:Texture2D", new[] { BattleArtRoot });
            foreach (string guid in textureGuids)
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

                if (!Mathf.Approximately(importer.spritePixelsPerUnit, BattlePixelsPerUnit))
                {
                    importer.spritePixelsPerUnit = BattlePixelsPerUnit;
                    changed = true;
                }

                if (importer.maxTextureSize < 4096)
                {
                    importer.maxTextureSize = 4096;
                    changed = true;
                }

                if (changed)
                {
                    importer.SaveAndReimport();
                }
            }
        }

        private static void SliceSpriteSheet(SheetSliceConfig config)
        {
            TextureImporter importer = AssetImporter.GetAtPath(config.AssetPath) as TextureImporter;
            if (importer == null)
            {
                Debug.LogWarning($"[RPG Milestone 1] TextureImporter not found for {config.AssetPath}");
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
                Debug.LogError($"[RPG Milestone 1] Could not get SpriteEditorDataProvider for {config.AssetPath}");
                return;
            }

            dataProvider.InitSpriteEditorDataProvider();

            var editCapability = dataProvider.GetDataProvider<ISpriteFrameEditCapability>();
            if (editCapability == null || !editCapability.GetEditCapability().HasCapability(EEditCapability.CreateAndDeleteSprite))
            {
                Debug.LogError($"[RPG Milestone 1] Importer does not support CreateAndDeleteSprite for {config.AssetPath}. Operation aborted.");
                return;
            }

            var textureProvider = dataProvider.GetDataProvider<ITextureDataProvider>();
            if (textureProvider == null)
            {
                Debug.LogError($"[RPG Milestone 1] ITextureDataProvider unavailable for {config.AssetPath}");
                return;
            }

            textureProvider.GetTextureActualWidthAndHeight(out int texWidth, out int texHeight);
            int cellWidth = texWidth / config.Columns;
            int cellHeight = texHeight / config.Rows;

            var rects = new List<SpriteRect>(config.Columns * config.Rows);
            var nameFileIds = new List<SpriteNameFileIdPair>(config.Columns * config.Rows);

            int index = 0;
            for (int row = 0; row < config.Rows; row++)
            {
                for (int col = 0; col < config.Columns; col++)
                {
                    float x = col * cellWidth;
                    float y = texHeight - (row + 1) * cellHeight;

                    string spriteName = $"{config.Prefix}_{index:D2}";
                    GUID spriteGuid = GUID.Generate();

                    rects.Add(new SpriteRect
                    {
                        name = spriteName,
                        spriteID = spriteGuid,
                        rect = new Rect(x, y, cellWidth, cellHeight),
                        alignment = config.Alignment,
                        pivot = config.Pivot,
                        border = Vector4.zero
                    });

                    nameFileIds.Add(new SpriteNameFileIdPair(spriteName, spriteGuid));
                    index++;
                }
            }

            dataProvider.SetSpriteRects(rects.ToArray());

            var nameFileIdProvider = dataProvider.GetDataProvider<ISpriteNameFileIdDataProvider>();
            if (nameFileIdProvider != null)
            {
                nameFileIdProvider.SetNameFileIdPairs(nameFileIds);
            }

            dataProvider.Apply();
            importer.SaveAndReimport();
        }

        private static void EnsureContactShadowAsset()
        {
            if (!File.Exists(ShadowTexturePath))
            {
                string dir = Path.GetDirectoryName(ShadowTexturePath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                const int width = 48;
                const int height = 18;
                var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
                Color shadowColor = new(0.18f, 0.17f, 0.24f, 0.55f);
                Color clear = new(0f, 0f, 0f, 0f);

                float rx = (width - 2) * 0.5f;
                float ry = (height - 2) * 0.5f;
                float cx = (width - 1) * 0.5f;
                float cy = (height - 1) * 0.5f;

                for (int y = 0; y < height; y++)
                {
                    for (int x = 0; x < width; x++)
                    {
                        float dx = (x - cx) / rx;
                        float dy = (y - cy) / ry;
                        tex.SetPixel(x, y, (dx * dx + dy * dy <= 1f) ? shadowColor : clear);
                    }
                }

                tex.Apply();
                File.WriteAllBytes(ShadowTexturePath, tex.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(ShadowTexturePath, ImportAssetOptions.ForceSynchronousImport);
            }

            TextureImporter importer = AssetImporter.GetAtPath(ShadowTexturePath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.filterMode = FilterMode.Point;
                importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.spritePixelsPerUnit = BattlePixelsPerUnit;
                importer.SaveAndReimport();
            }
        }

        private static void EnsureSolidWhiteAsset()
        {
            if (!File.Exists(SolidWhiteTexturePath))
            {
                string dir = Path.GetDirectoryName(SolidWhiteTexturePath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                const int size = 4;
                var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                Color[] pixels = Enumerable.Repeat(Color.white, size * size).ToArray();
                tex.SetPixels(pixels);
                tex.Apply();
                File.WriteAllBytes(SolidWhiteTexturePath, tex.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(SolidWhiteTexturePath, ImportAssetOptions.ForceSynchronousImport);
            }

            TextureImporter importer = AssetImporter.GetAtPath(SolidWhiteTexturePath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.filterMode = FilterMode.Point;
                importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.spritePixelsPerUnit = 4f;
                importer.SaveAndReimport();
            }
        }

        private static void CreateHudReserveStrip(Transform parent)
        {
            Sprite solidWhite = AssetDatabase.LoadAssetAtPath<Sprite>(SolidWhiteTexturePath);
            if (solidWhite == null)
            {
                return;
            }

            GameObject stripGo = new("HUDReserveArea_Placeholder");
            stripGo.transform.SetParent(parent, false);
            stripGo.transform.position = new Vector3(0f, -2.75f, 0f);
            stripGo.transform.localScale = new Vector3(16f, 2.2f, 1f);

            SpriteRenderer sr = stripGo.AddComponent<SpriteRenderer>();
            sr.sprite = solidWhite;
            sr.color = Color.black;
            sr.sortingOrder = 500;
        }

        private static Transform CreateSlot(Transform parent, string name, TeamSide side, int index, Vector3 position)
        {
            GameObject slotGo = new(name);
            slotGo.transform.SetParent(parent, false);
            slotGo.transform.position = position;

            BattleArenaSlot slot = slotGo.AddComponent<BattleArenaSlot>();
            slot.Configure(side, index);
            return slotGo.transform;
        }

        private static void CreateUnitPreview(
            string unitName,
            Transform slotParent,
            string sheetPath,
            Sprite shadowSprite,
            Vector3 shadowScale,
            float shadowOffsetY,
            float spriteOffsetY,
            (string Name, int Start, int Count, float Fps, bool Loop)[] clips)
        {
            Sprite[] allSprites = AssetDatabase.LoadAllAssetsAtPath(sheetPath)
                .OfType<Sprite>()
                .OrderBy(s => s.name, StringComparer.Ordinal)
                .ToArray();

            if (allSprites.Length == 0)
            {
                Debug.LogWarning($"[RPG Milestone 1] No sliced sprites found at {sheetPath}. Run step 1 first.");
                return;
            }

            GameObject unitRoot = new(unitName);
            unitRoot.transform.SetParent(slotParent, false);
            unitRoot.transform.localPosition = Vector3.zero;

            if (shadowSprite != null)
            {
                GameObject shadowGo = new("ContactShadow");
                shadowGo.transform.SetParent(unitRoot.transform, false);
                shadowGo.transform.localPosition = new Vector3(0f, shadowOffsetY, 0f);
                shadowGo.transform.localScale = shadowScale;

                SpriteRenderer shadowSr = shadowGo.AddComponent<SpriteRenderer>();
                shadowSr.sprite = shadowSprite;
                shadowSr.sortingOrder = -10;
            }

            GameObject visualGo = new("Visual");
            visualGo.transform.SetParent(unitRoot.transform, false);
            visualGo.transform.localPosition = new Vector3(0f, spriteOffsetY, 0f);

            SpriteRenderer sr = visualGo.AddComponent<SpriteRenderer>();
            sr.sprite = allSprites[0];

            YSortSpriteOrder ySort = visualGo.AddComponent<YSortSpriteOrder>();
            ySort.Configure(baseOrder: 100, offset: 0);

            var clipList = new List<SpriteSheetAnimator.SpriteAnimationClip>(clips.Length);
            foreach (var def in clips)
            {
                int safeCount = Mathf.Clamp(def.Count, 0, Mathf.Max(0, allSprites.Length - def.Start));
                if (safeCount <= 0)
                {
                    continue;
                }

                Sprite[] frames = new Sprite[safeCount];
                Array.Copy(allSprites, def.Start, frames, 0, safeCount);

                clipList.Add(new SpriteSheetAnimator.SpriteAnimationClip
                {
                    Name = def.Name,
                    Frames = frames,
                    FramesPerSecond = def.Fps,
                    Loop = def.Loop
                });
            }

            SpriteSheetAnimator animator = visualGo.AddComponent<SpriteSheetAnimator>();
            animator.SetClips(clipList, "Idle");
        }
    }
}
