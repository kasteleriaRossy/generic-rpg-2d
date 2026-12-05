using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using RpgProject.Battle.Data;
using RpgProject.Battle.Logic;
using RpgProject.Battle.Visuals;
using RpgProject.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RpgProject.EditorTools
{
    /// <summary>
    /// Editor utilities for Milestone 2: generates core ScriptableObject data assets
    /// (Skills, Items, Units, Encounters) and wires BattleSandbox to run dynamically from data.
    /// </summary>
    public static class Milestone2DataTools
    {
        private const string ArtRoot = "Assets/Art/SuperpowersBattle";
        private const string DataRoot = "Assets/_Project/Data";
        private const string SandboxScenePath = "Assets/_Project/Scenes/BattleSandbox.unity";
        private const string ShadowPath = "Assets/_Project/Materials/ContactShadow.png";

        private const string KnightSheet = ArtRoot + "/char/warrior2/sprite-sheet-183-123.png";
        private const string KnightFace = ArtRoot + "/char/warrior2/faceset.png";
        private const string PaladinSheet = ArtRoot + "/char/paladin/sprite-sheet-249x100.png";
        private const string PaladinFace = ArtRoot + "/char/paladin/faceset.png";
        private const string WizardSheet = ArtRoot + "/char/Wizard/sprite-sheet-161x106.png";
        private const string WizardFace = ArtRoot + "/char/Wizard/faceset.png";
        private const string GiantSheet = ArtRoot + "/monster/giant/sprite-sheet-385x318.png";
        private const string GiantPortrait = ArtRoot + "/monster/giant.png";
        private const string BatSheet = ArtRoot + "/monster/bat/sprite-sheet-2-121x89.png";
        private const string ArrowDownPath = ArtRoot + "/HUD/arrow-down.png";

        [MenuItem("Tools/RPG/Milestone 2/1. Generate Core RPG Data Assets")]
        public static void GenerateCoreDataAssets()
        {
            // 1. Skills
            SkillDataSO knightSlash = CreateOrUpdateAsset<SkillDataSO>($"{DataRoot}/Skills/Skill_KnightSlash.asset", s =>
                s.Configure("knight_slash", "Golpe de Espada", "Ataque físico direto com a espada.", 0,
                    SkillCategory.Physical, ElementType.Physical, TargetScope.SingleEnemy, 1.0f, true, "Attack"));

            SkillDataSO shieldBash = CreateOrUpdateAsset<SkillDataSO>($"{DataRoot}/Skills/Skill_ShieldBash.asset", s =>
                s.Configure("shield_bash", "Impacto de Escudo", "Golpe físico pesado com alto impacto.", 8,
                    SkillCategory.Physical, ElementType.Physical, TargetScope.SingleEnemy, 1.55f, false, "Attack"));

            SkillDataSO paladinThrust = CreateOrUpdateAsset<SkillDataSO>($"{DataRoot}/Skills/Skill_PaladinThrust.asset", s =>
                s.Configure("paladin_thrust", "Estocada", "Ataque rápido com rapieira.", 0,
                    SkillCategory.Physical, ElementType.Physical, TargetScope.SingleEnemy, 1.0f, true, "Attack"));

            SkillDataSO holyHeal = CreateOrUpdateAsset<SkillDataSO>($"{DataRoot}/Skills/Skill_HolyHeal.asset", s =>
                s.Configure("holy_heal", "Luz Curativa", "Restaura o HP de um aliado.", 10,
                    SkillCategory.Heal, ElementType.Holy, TargetScope.SingleAlly, 45f, false, "Cast"));

            SkillDataSO sacredLight = CreateOrUpdateAsset<SkillDataSO>($"{DataRoot}/Skills/Skill_SacredLight.asset", s =>
                s.Configure("sacred_light", "Raio Sagrado", "Magia de luz eficaz contra monstros pesados.", 12,
                    SkillCategory.Magical, ElementType.Holy, TargetScope.SingleEnemy, 1.45f, false, "Cast"));

            SkillDataSO wizardBolt = CreateOrUpdateAsset<SkillDataSO>($"{DataRoot}/Skills/Skill_WizardBolt.asset", s =>
                s.Configure("wizard_bolt", "Toque Arcano", "Ataque básico com o cajado.", 0,
                    SkillCategory.Magical, ElementType.Physical, TargetScope.SingleEnemy, 0.85f, true, "Attack"));

            SkillDataSO fireball = CreateOrUpdateAsset<SkillDataSO>($"{DataRoot}/Skills/Skill_Fireball.asset", s =>
                s.Configure("fireball", "Bola de Fogo", "Chamas em área que atingem todos os inimigos.", 14,
                    SkillCategory.Magical, ElementType.Fire, TargetScope.AllEnemies, 1.25f, false, "Cast"));

            SkillDataSO iceShard = CreateOrUpdateAsset<SkillDataSO>($"{DataRoot}/Skills/Skill_IceShard.asset", s =>
                s.Configure("ice_shard", "Lança de Gelo", "Projétil gélido focado em um inimigo.", 10,
                    SkillCategory.Magical, ElementType.Ice, TargetScope.SingleEnemy, 1.5f, false, "Cast"));

            SkillDataSO giantSmash = CreateOrUpdateAsset<SkillDataSO>($"{DataRoot}/Skills/Skill_GiantSmash.asset", s =>
                s.Configure("giant_smash", "Esmagar", "Golpe brutal com a maça gigante.", 0,
                    SkillCategory.Physical, ElementType.Physical, TargetScope.SingleEnemy, 1.05f, true, "Attack"));

            SkillDataSO giantThunder = CreateOrUpdateAsset<SkillDataSO>($"{DataRoot}/Skills/Skill_GiantThunder.asset", s =>
                s.Configure("giant_thunder", "Trovão Colossal", "Descarga elétrica que atinge todo o grupo.", 12,
                    SkillCategory.Magical, ElementType.Lightning, TargetScope.AllEnemies, 1.15f, false, "Special"));

            SkillDataSO batBite = CreateOrUpdateAsset<SkillDataSO>($"{DataRoot}/Skills/Skill_BatBite.asset", s =>
                s.Configure("bat_bite", "Investida Sônica", "Ataque veloz em mergulho.", 0,
                    SkillCategory.Physical, ElementType.Physical, TargetScope.SingleEnemy, 0.95f, true, "Attack"));

            // 2. Items
            CreateOrUpdateAsset<ItemDataSO>($"{DataRoot}/Items/Item_HealthPotion.asset", item =>
                item.Configure("health_potion", "Poção de Vida", "Restaura 85 de HP de um aliado.",
                    TargetScope.SingleAlly, hp: 85, mp: 0));

            CreateOrUpdateAsset<ItemDataSO>($"{DataRoot}/Items/Item_ManaPotion.asset", item =>
                item.Configure("mana_potion", "Elixir de MP", "Restaura 25 de MP de um aliado.",
                    TargetScope.SingleAlly, hp: 0, mp: 25));

            // 3. Units
            Sprite[] giantSprites = LoadOrderedSprites(GiantSheet);
            Sprite[] batSprites = LoadOrderedSprites(BatSheet);

            UnitDataSO knight = CreateOrUpdateAsset<UnitDataSO>($"{DataRoot}/Units/Unit_Knight.asset", u =>
            {
                u.ConfigureStats(
                    "knight", "Cavaleiro", TeamSide.Heroes,
                    AssetDatabase.LoadAssetAtPath<Sprite>(KnightFace),
                    hp: 220, mp: 32, atk: 34, magAtk: 14, def: 24, magDef: 14, spd: 12,
                    unitWeaknesses: new List<ElementType> { ElementType.Lightning },
                    unitResistances: new List<ElementType> { ElementType.Physical },
                    basic: knightSlash,
                    unitSkills: new List<SkillDataSO> { shieldBash });

                u.ConfigureVisuals(
                    BuildClips(KnightSheet,
                        ("Idle", 0, 6, 8f, true),
                        ("Attack", 6, 6, 12f, false),
                        ("Guard", 12, 10, 10f, false),
                        ("Hit", 22, 3, 10f, false)),
                    shadowSize: new Vector2(1.9f, 0.85f),
                    shadowY: 0.05f,
                    spriteY: 0f,
                    scale: 1f,
                    overheadOffset: new Vector2(0f, 1.85f));
            });

            UnitDataSO paladin = CreateOrUpdateAsset<UnitDataSO>($"{DataRoot}/Units/Unit_Paladin.asset", u =>
            {
                u.ConfigureStats(
                    "paladin", "Curandeira", TeamSide.Heroes,
                    AssetDatabase.LoadAssetAtPath<Sprite>(PaladinFace),
                    hp: 175, mp: 55, atk: 24, magAtk: 30, def: 16, magDef: 22, spd: 14,
                    unitWeaknesses: new List<ElementType> { ElementType.Dark },
                    unitResistances: new List<ElementType> { ElementType.Holy },
                    basic: paladinThrust,
                    unitSkills: new List<SkillDataSO> { holyHeal, sacredLight });

                u.ConfigureVisuals(
                    BuildClips(PaladinSheet,
                        ("Idle", 0, 8, 8f, true),
                        ("Attack", 8, 10, 14f, false),
                        ("Hit", 18, 5, 10f, false),
                        ("Cast", 23, 17, 14f, false)),
                    shadowSize: new Vector2(1.85f, 0.85f),
                    shadowY: 0.05f,
                    spriteY: 0f,
                    scale: 1f,
                    overheadOffset: new Vector2(0f, 1.75f));
            });

            UnitDataSO wizard = CreateOrUpdateAsset<UnitDataSO>($"{DataRoot}/Units/Unit_Wizard.asset", u =>
            {
                u.ConfigureStats(
                    "wizard", "Mago", TeamSide.Heroes,
                    AssetDatabase.LoadAssetAtPath<Sprite>(WizardFace),
                    hp: 135, mp: 75, atk: 14, magAtk: 38, def: 10, magDef: 24, spd: 11,
                    unitWeaknesses: new List<ElementType> { ElementType.Physical },
                    unitResistances: new List<ElementType> { ElementType.Fire, ElementType.Ice },
                    basic: wizardBolt,
                    unitSkills: new List<SkillDataSO> { fireball, iceShard });

                u.ConfigureVisuals(
                    BuildClips(WizardSheet,
                        ("Idle", 0, 6, 8f, true),
                        ("Attack", 6, 9, 12f, false),
                        ("Cast", 15, 17, 14f, false),
                        ("Hit", 32, 4, 10f, false)),
                    shadowSize: new Vector2(1.75f, 0.8f),
                    shadowY: 0.05f,
                    spriteY: 0f,
                    scale: 1f,
                    overheadOffset: new Vector2(0f, 1.90f));
            });

            Sprite giantPortraitSprite = AssetDatabase.LoadAssetAtPath<Sprite>(GiantPortrait);
            UnitDataSO giant = CreateOrUpdateAsset<UnitDataSO>($"{DataRoot}/Units/Unit_Giant.asset", u =>
            {
                u.ConfigureStats(
                    "giant", "Gigante Ciclope", TeamSide.Enemies,
                    giantPortraitSprite != null ? giantPortraitSprite : (giantSprites.Length > 0 ? giantSprites[0] : null),
                    hp: 260, mp: 30, atk: 36, magAtk: 24, def: 18, magDef: 10, spd: 7,
                    unitWeaknesses: new List<ElementType> { ElementType.Fire, ElementType.Holy },
                    unitResistances: new List<ElementType> { ElementType.Physical },
                    basic: giantSmash,
                    unitSkills: new List<SkillDataSO> { giantThunder });

                u.ConfigureVisuals(
                    BuildClips(GiantSheet,
                        ("Idle", 0, 7, 8f, true),
                        ("Attack", 7, 10, 12f, false),
                        ("Special", 17, 11, 12f, false),
                        ("Hit", 28, 4, 10f, false)),
                    shadowSize: new Vector2(4.2f, 1.4f),
                    shadowY: 0.15f,
                    spriteY: 0f,
                    scale: 1f,
                    overheadOffset: new Vector2(0.10f, 3.45f));
            });

            UnitDataSO yellowBat = CreateOrUpdateAsset<UnitDataSO>($"{DataRoot}/Units/Unit_YellowBat.asset", u =>
            {
                u.ConfigureStats(
                    "yellow_bat", "Morcego Dourado", TeamSide.Enemies,
                    batSprites.Length > 0 ? batSprites[0] : null,
                    hp: 85, mp: 20, atk: 22, magAtk: 14, def: 8, magDef: 10, spd: 16,
                    unitWeaknesses: new List<ElementType> { ElementType.Ice },
                    unitResistances: new List<ElementType>(),
                    basic: batBite,
                    unitSkills: new List<SkillDataSO>());

                u.ConfigureVisuals(
                    BuildClips(BatSheet,
                        ("Idle", 0, 6, 10f, true),
                        ("Attack", 6, 11, 12f, false),
                        ("Hit", 17, 2, 10f, false)),
                    shadowSize: new Vector2(1.35f, 0.7f),
                    shadowY: 0f,
                    spriteY: 0.7f,
                    scale: 1f,
                    overheadOffset: new Vector2(0f, 2.05f));
            });

            // 4. Encounters (demonstrating dynamic backgrounds, bosses, and 6-enemy swarms!)
            Sprite bg1 = AssetDatabase.LoadAssetAtPath<Sprite>($"{ArtRoot}/backgrounds/1.png");
            Sprite bg4 = AssetDatabase.LoadAssetAtPath<Sprite>($"{ArtRoot}/backgrounds/4.png");
            Sprite bg7Night = AssetDatabase.LoadAssetAtPath<Sprite>($"{ArtRoot}/backgrounds/7-night.png");

            CreateOrUpdateAsset<BattleEncounterSO>($"{DataRoot}/Encounters/Encounter_MockupDuo.asset", enc =>
            {
                enc.Configure("Planície: Gigante e Morcego", bg1, fleeAllowed: true, new List<BattleEncounterSO.EnemySpawnEntry>
                {
                    new() { UnitData = giant, ScaleMultiplier = 1f },
                    new() { UnitData = yellowBat, ScaleMultiplier = 1f }
                });
            });

            CreateOrUpdateAsset<BattleEncounterSO>($"{DataRoot}/Encounters/Encounter_BatSwarm6.asset", enc =>
            {
                var swarm = new List<BattleEncounterSO.EnemySpawnEntry>(6);
                for (int i = 0; i < 6; i++)
                {
                    swarm.Add(new BattleEncounterSO.EnemySpawnEntry { UnitData = yellowBat, ScaleMultiplier = 0.85f });
                }

                enc.Configure("Enxame: 6 Morcegos Dourados", bg4 != null ? bg4 : bg1, fleeAllowed: true, swarm);
            });

            CreateOrUpdateAsset<BattleEncounterSO>($"{DataRoot}/Encounters/Encounter_GiantBoss.asset", enc =>
            {
                enc.Configure("Chefe Noturno: Colosso Ciclope", bg7Night != null ? bg7Night : bg1, fleeAllowed: false,
                    new List<BattleEncounterSO.EnemySpawnEntry>
                    {
                        new()
                        {
                            UnitData = giant,
                            UseCustomPosition = true,
                            CustomPosition = new Vector2(-3.35f, -1.15f),
                            ScaleMultiplier = 1.18f
                        }
                    });
            });

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[RPG Milestone 2] Core ScriptableObjects created in Assets/_Project/Data/ (Skills, Items, Units, Encounters).");
        }

        [MenuItem("Tools/RPG/Milestone 2/2. Wire BattleSandbox for Milestone 2")]
        public static void WireBattleSandboxForMilestone2()
        {
            if (!File.Exists(SandboxScenePath))
            {
                Debug.LogError($"[RPG Milestone 2] Scene not found at {SandboxScenePath}. Run Milestone 1 step 2 first.");
                return;
            }

            Scene scene = EditorSceneManager.OpenScene(SandboxScenePath, OpenSceneMode.Single);

            GameObject arenaGo = GameObject.Find("BattleArena");
            if (arenaGo == null)
            {
                Debug.LogError("[RPG Milestone 2] BattleArena GameObject not found in BattleSandbox.");
                return;
            }

            // Remove old static Milestone 1 preview slots so units are spawned dynamically from ScriptableObjects
            Transform oldSlots = arenaGo.transform.Find("Slots");
            if (oldSlots != null)
            {
                UnityEngine.Object.DestroyImmediate(oldSlots.gameObject);
            }

            Transform bgTransform = arenaGo.transform.Find("Background");
            SpriteRenderer bgRenderer = bgTransform != null ? bgTransform.GetComponent<SpriteRenderer>() : null;

            Transform spawnedContainer = arenaGo.transform.Find("SpawnedUnits");
            if (spawnedContainer == null)
            {
                GameObject containerGo = new("SpawnedUnits");
                containerGo.transform.SetParent(arenaGo.transform, false);
                spawnedContainer = containerGo.transform;
            }

            BattleArenaView arenaView = arenaGo.GetComponent<BattleArenaView>();
            if (arenaView == null)
            {
                arenaView = arenaGo.AddComponent<BattleArenaView>();
            }

            Sprite shadowSprite = AssetDatabase.LoadAssetAtPath<Sprite>(ShadowPath);
            Sprite arrowSprite = AssetDatabase.LoadAssetAtPath<Sprite>(ArrowDownPath);
            arenaView.ConfigureReferences(bgRenderer, spawnedContainer, shadowSprite, arrowSprite);

            // BattleManager
            GameObject managerGo = GameObject.Find("BattleManager");
            if (managerGo == null)
            {
                managerGo = new GameObject("BattleManager");
            }

            BattleController controller = managerGo.GetComponent<BattleController>();
            if (controller == null)
            {
                controller = managerGo.AddComponent<BattleController>();
            }

            BattleTurnFlowDebugger debugger = managerGo.GetComponent<BattleTurnFlowDebugger>();
            if (debugger == null)
            {
                debugger = managerGo.AddComponent<BattleTurnFlowDebugger>();
            }

            UnitDataSO knight = AssetDatabase.LoadAssetAtPath<UnitDataSO>($"{DataRoot}/Units/Unit_Knight.asset");
            UnitDataSO paladin = AssetDatabase.LoadAssetAtPath<UnitDataSO>($"{DataRoot}/Units/Unit_Paladin.asset");
            UnitDataSO wizard = AssetDatabase.LoadAssetAtPath<UnitDataSO>($"{DataRoot}/Units/Unit_Wizard.asset");
            ItemDataSO hpPotion = AssetDatabase.LoadAssetAtPath<ItemDataSO>($"{DataRoot}/Items/Item_HealthPotion.asset");
            ItemDataSO mpPotion = AssetDatabase.LoadAssetAtPath<ItemDataSO>($"{DataRoot}/Items/Item_ManaPotion.asset");

            BattleEncounterSO mockupDuo = AssetDatabase.LoadAssetAtPath<BattleEncounterSO>($"{DataRoot}/Encounters/Encounter_MockupDuo.asset");
            BattleEncounterSO batSwarm = AssetDatabase.LoadAssetAtPath<BattleEncounterSO>($"{DataRoot}/Encounters/Encounter_BatSwarm6.asset");
            BattleEncounterSO giantBoss = AssetDatabase.LoadAssetAtPath<BattleEncounterSO>($"{DataRoot}/Encounters/Encounter_GiantBoss.asset");

            var party = new List<UnitDataSO>();
            if (knight != null) party.Add(knight);
            if (paladin != null) party.Add(paladin);
            if (wizard != null) party.Add(wizard);

            var items = new List<ItemStack>();
            if (hpPotion != null) items.Add(new ItemStack { Item = hpPotion, Quantity = 3 });
            if (mpPotion != null) items.Add(new ItemStack { Item = mpPotion, Quantity = 2 });

            var encounters = new List<BattleEncounterSO>();
            if (mockupDuo != null) encounters.Add(mockupDuo);
            if (batSwarm != null) encounters.Add(batSwarm);
            if (giantBoss != null) encounters.Add(giantBoss);

            controller.ConfigureSandbox(party, mockupDuo, items, arenaView);
            debugger.Configure(controller, party, encounters, items);

            EditorUtility.SetDirty(arenaView);
            EditorUtility.SetDirty(controller);
            EditorUtility.SetDirty(debugger);
            EditorSceneManager.SaveScene(scene, SandboxScenePath);
            Debug.Log("[RPG Milestone 2] BattleSandbox wired! Press Play and use SPACE (act), G (guard), TAB (switch encounters).");
        }

        private static T CreateOrUpdateAsset<T>(string assetPath, Action<T> configure) where T : ScriptableObject
        {
            string dir = Path.GetDirectoryName(assetPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            T asset = AssetDatabase.LoadAssetAtPath<T>(assetPath);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<T>();
                AssetDatabase.CreateAsset(asset, assetPath);
            }

            configure?.Invoke(asset);
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static Sprite[] LoadOrderedSprites(string sheetPath)
        {
            return AssetDatabase.LoadAllAssetsAtPath(sheetPath)
                .OfType<Sprite>()
                .OrderBy(s => s.name, StringComparer.Ordinal)
                .ToArray();
        }

        private static List<SpriteSheetAnimator.SpriteAnimationClip> BuildClips(
            string sheetPath,
            params (string Name, int Start, int Count, float Fps, bool Loop)[] definitions)
        {
            Sprite[] allSprites = LoadOrderedSprites(sheetPath);
            var list = new List<SpriteSheetAnimator.SpriteAnimationClip>(definitions.Length);

            foreach (var def in definitions)
            {
                int safeCount = Mathf.Clamp(def.Count, 0, Mathf.Max(0, allSprites.Length - def.Start));
                if (safeCount <= 0)
                {
                    continue;
                }

                Sprite[] frames = new Sprite[safeCount];
                Array.Copy(allSprites, def.Start, frames, 0, safeCount);

                list.Add(new SpriteSheetAnimator.SpriteAnimationClip
                {
                    Name = def.Name,
                    Frames = frames,
                    FramesPerSecond = def.Fps,
                    Loop = def.Loop
                });
            }

            return list;
        }
    }
}
