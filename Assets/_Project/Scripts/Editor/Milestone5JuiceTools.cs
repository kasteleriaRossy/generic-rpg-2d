using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using RpgProject.Battle.Logic;
using RpgProject.Battle.Visuals;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RpgProject.EditorTools
{
    /// <summary>
    /// Editor utility for Milestone 5: slices combat VFX sprite sheets and wires World Health Bars,
    /// floating damage popups, elemental VFX, camera shake + hitstop, and battle BGM/SFX.
    /// </summary>
    public static class Milestone5JuiceTools
    {
        private const string SandboxScenePath = "Assets/_Project/Scenes/BattleSandbox.unity";
        private const string ArtRoot = "Assets/Art/SuperpowersBattle";
        private const string SolidWhitePath = "Assets/_Project/Materials/SolidWhite.png";

        private const string SlashFxPath = ArtRoot + "/fx/5.png";
        private const string FireFxPath = ArtRoot + "/fx/1.png";
        private const string LightningFxPath = ArtRoot + "/fx/2.png";
        private const string HolyFxPath = ArtRoot + "/fx/12.png";
        private const string HealFxPath = ArtRoot + "/fx/7.png";

        [MenuItem("Tools/RPG/Milestone 5/Slice VFX & Wire Combat Juice (HP Bars, Popups, VFX, Shake, Audio)")]
        public static void WireCombatJuice()
        {
            if (!File.Exists(SandboxScenePath))
            {
                Debug.LogError($"[RPG Milestone 5] Scene not found at {SandboxScenePath}. Run Milestones 1–4 first.");
                return;
            }

            // 1. Slice the 5 elemental/combat VFX horizontal strips
            SliceHorizontalStrip(SlashFxPath, "VfxSlash", 6);
            SliceHorizontalStrip(FireFxPath, "VfxFire", 6);
            SliceHorizontalStrip(LightningFxPath, "VfxLightning", 6);
            SliceHorizontalStrip(HolyFxPath, "VfxHoly", 6);
            SliceHorizontalStrip(HealFxPath, "VfxHeal", 7);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            // 2. Wire into BattleSandbox.unity
            Scene scene = EditorSceneManager.OpenScene(SandboxScenePath, OpenSceneMode.Single);

            GameObject arenaGo = GameObject.Find("BattleArena");
            GameObject managerGo = GameObject.Find("BattleManager");
            Camera mainCam = Camera.main;

            if (arenaGo == null || managerGo == null || mainCam == null)
            {
                Debug.LogError("[RPG Milestone 5] Missing BattleArena, BattleManager, or Main Camera in BattleSandbox.");
                return;
            }

            BattleController controller = managerGo.GetComponent<BattleController>();
            BattleArenaView arenaView = arenaGo.GetComponent<BattleArenaView>();

            // Assign SolidWhite sprite for crisp WorldHealthBar rendering
            Sprite solidWhite = AssetDatabase.LoadAssetAtPath<Sprite>(SolidWhitePath);
            if (arenaView != null && solidWhite != null)
            {
                arenaView.SetSolidWhiteSprite(solidWhite);
                EditorUtility.SetDirty(arenaView);
            }

            // Camera Shake + Hitstop on Main Camera
            CameraShake2D shake = mainCam.GetComponent<CameraShake2D>();
            if (shake == null)
            {
                shake = mainCam.gameObject.AddComponent<CameraShake2D>();
            }
            shake.Configure(controller);
            EditorUtility.SetDirty(shake);

            // BattleFeedback GameObject (VFX + Popups + Audio)
            GameObject feedbackGo = GameObject.Find("BattleFeedback");
            if (feedbackGo != null)
            {
                UnityEngine.Object.DestroyImmediate(feedbackGo);
            }
            feedbackGo = new GameObject("BattleFeedback");

            BattleFeedbackController feedbackController = feedbackGo.AddComponent<BattleFeedbackController>();
            feedbackController.ConfigureReferences(
                controller,
                arenaView,
                slash: LoadOrderedSprites(SlashFxPath),
                fire: LoadOrderedSprites(FireFxPath),
                lightning: LoadOrderedSprites(LightningFxPath),
                holy: LoadOrderedSprites(HolyFxPath),
                heal: LoadOrderedSprites(HealFxPath));

            // Audio Sources + BattleAudioController
            AudioSource bgmSource = feedbackGo.AddComponent<AudioSource>();
            bgmSource.playOnAwake = false;
            bgmSource.loop = true;

            AudioSource sfxSource = feedbackGo.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;
            sfxSource.loop = false;

            BattleAudioController audioController = feedbackGo.AddComponent<BattleAudioController>();
            audioController.ConfigureReferences(
                controller,
                bgmSource,
                sfxSource,
                normalBgm: LoadAudio($"{ArtRoot}/music/theme-1.ogg"),
                bossBgm: LoadAudio($"{ArtRoot}/music/theme-2.ogg"),
                attack: LoadAudio($"{ArtRoot}/sound/1.ogg"),
                magic: LoadAudio($"{ArtRoot}/sound/14.ogg"),
                hit: LoadAudio($"{ArtRoot}/sound/5.ogg"),
                weakHit: LoadAudio($"{ArtRoot}/sound/8.ogg"),
                heal: LoadAudio($"{ArtRoot}/sound/22.ogg"),
                guard: LoadAudio($"{ArtRoot}/sound/18.ogg"),
                defeated: LoadAudio($"{ArtRoot}/sound/12.ogg"),
                victory: LoadAudio($"{ArtRoot}/sound/35.ogg"));

            EditorUtility.SetDirty(feedbackGo);
            EditorSceneManager.SaveScene(scene, SandboxScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("[RPG Milestone 5] Combat Juice ready! World HP Bars (with red damage trail), Damage Popups, Elemental VFX, Camera Shake + Hitstop, and BGM/SFX wired.");
        }

        private static void SliceHorizontalStrip(string assetPath, string prefix, int columns)
        {
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null)
            {
                Debug.LogWarning($"[RPG Milestone 5] VFX texture not found at {assetPath}");
                return;
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.spritePixelsPerUnit = 64f;
            importer.SaveAndReimport();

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
                Debug.LogError($"[RPG Milestone 5] Importer does not support CreateAndDeleteSprite for {assetPath}.");
                return;
            }

            var textureProvider = dataProvider.GetDataProvider<ITextureDataProvider>();
            if (textureProvider == null)
            {
                return;
            }

            textureProvider.GetTextureActualWidthAndHeight(out int texWidth, out int texHeight);
            int cellWidth = texWidth / columns;

            var rects = new List<SpriteRect>(columns);
            var nameFileIds = new List<SpriteNameFileIdPair>(columns);

            for (int col = 0; col < columns; col++)
            {
                string spriteName = $"{prefix}_{col:D2}";
                GUID spriteGuid = GUID.Generate();

                rects.Add(new SpriteRect
                {
                    name = spriteName,
                    spriteID = spriteGuid,
                    rect = new Rect(col * cellWidth, 0f, cellWidth, texHeight),
                    alignment = SpriteAlignment.Center,
                    pivot = new Vector2(0.5f, 0.5f),
                    border = Vector4.zero
                });

                nameFileIds.Add(new SpriteNameFileIdPair(spriteName, spriteGuid));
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

        private static Sprite[] LoadOrderedSprites(string sheetPath)
        {
            return AssetDatabase.LoadAllAssetsAtPath(sheetPath)
                .OfType<Sprite>()
                .OrderBy(s => s.name, StringComparer.Ordinal)
                .ToArray();
        }

        private static AudioClip LoadAudio(string path)
        {
            return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }
    }
}
