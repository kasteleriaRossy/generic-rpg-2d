using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using RpgProject.Battle.Data;
using RpgProject.Battle.Logic;
using RpgProject.Battle.UI;
using RpgProject.Battle.Visuals;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;

namespace RpgProject.EditorTools
{
    /// <summary>
    /// Editor utility for Milestone 3: builds the mockup-inspired 16:9 Battle HUD,
    /// creates the URP 2D white outline material, wires EventSystem (InputSystemUIInputModule),
    /// and links all controllers cleanly inside BattleSandbox.unity.
    /// </summary>
    public static class Milestone3HudTools
    {
        private const string SandboxScenePath = "Assets/_Project/Scenes/BattleSandbox.unity";
        private const string ArtRoot = "Assets/Art/SuperpowersBattle";
        private const string DataRoot = "Assets/_Project/Data";
        private const string OutlineShaderName = "RPG/URP2D/SpriteOutline";
        private const string OutlineMaterialPath = "Assets/_Project/Materials/Mat_SpriteOutline2D.mat";
        private const string SolidWhitePath = "Assets/_Project/Materials/SolidWhite.png";
        private const string HudIconsSheetPath = ArtRoot + "/HUD/sprite-sheet-icon.png";

        [MenuItem("Tools/RPG/Milestone 3/Build Mockup Battle HUD in BattleSandbox")]
        public static void BuildMockupBattleHud()
        {
            if (!File.Exists(SandboxScenePath))
            {
                Debug.LogError($"[RPG Milestone 3] Scene not found at {SandboxScenePath}. Run Milestones 1 & 2 first.");
                return;
            }

            // Ensure TextMesh Pro Essential Resources are imported (silent, non-modal)
            if (!Directory.Exists("Assets/TextMesh Pro"))
            {
                TMP_PackageResourceImporter.ImportResources(importEssentials: true, importExamples: false, interactive: false);
                AssetDatabase.Refresh();
            }

            Material outlineMat = EnsureOutlineMaterial();

            Scene scene = EditorSceneManager.OpenScene(SandboxScenePath, OpenSceneMode.Single);

            GameObject arenaGo = GameObject.Find("BattleArena");
            GameObject managerGo = GameObject.Find("BattleManager");
            if (arenaGo == null || managerGo == null)
            {
                Debug.LogError("[RPG Milestone 3] BattleArena or BattleManager missing. Run Milestone 2 step 2 first.");
                return;
            }

            // Assign outline material to BattleArenaView & remove old static black placeholder strip
            BattleArenaView arenaView = arenaGo.GetComponent<BattleArenaView>();
            if (arenaView != null)
            {
                arenaView.SetOutlineMaterial(outlineMat);
                EditorUtility.SetDirty(arenaView);
            }

            Transform oldPlaceholder = arenaGo.transform.Find("HUDReserveArea_Placeholder");
            if (oldPlaceholder != null)
            {
                UnityEngine.Object.DestroyImmediate(oldPlaceholder.gameObject);
            }

            BattleController battleController = managerGo.GetComponent<BattleController>();

            // Replace Milestone 2 keyboard debugger with Milestone 3 automatic enemy basic-turn driver
            BattleTurnFlowDebugger oldDebugger = managerGo.GetComponent<BattleTurnFlowDebugger>();
            if (oldDebugger != null)
            {
                UnityEngine.Object.DestroyImmediate(oldDebugger);
            }

            BasicEnemyTurnDriver enemyDriver = managerGo.GetComponent<BasicEnemyTurnDriver>();
            if (enemyDriver == null)
            {
                enemyDriver = managerGo.AddComponent<BasicEnemyTurnDriver>();
            }

            WireSandboxDataToEnemyDriver(enemyDriver, battleController);

            // Ensure exactly one EventSystem with InputSystemUIInputModule
            EnsureEventSystem();

            // Rebuild BattleHUDCanvas cleanly
            GameObject existingCanvas = GameObject.Find("BattleHUDCanvas");
            if (existingCanvas != null)
            {
                UnityEngine.Object.DestroyImmediate(existingCanvas);
            }

            BuildBattleHudCanvas(battleController, arenaView);

            EditorUtility.SetDirty(enemyDriver);
            EditorSceneManager.SaveScene(scene, SandboxScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("[RPG Milestone 3] Mockup Battle HUD built and wired! Press Play to test keyboard/gamepad + mouse navigation and white target outlines.");
        }

        private static Material EnsureOutlineMaterial()
        {
            Shader shader = Shader.Find(OutlineShaderName);
            if (shader == null)
            {
                Debug.LogWarning($"[RPG Milestone 3] Shader '{OutlineShaderName}' not found yet. Reimport SpriteOutline2D.shader if needed.");
                return null;
            }

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(OutlineMaterialPath);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, OutlineMaterialPath);
            }
            else if (mat.shader != shader)
            {
                mat.shader = shader;
            }

            mat.SetFloat("_OutlineEnabled", 0f);
            mat.SetColor("_OutlineColor", Color.white);
            mat.SetFloat("_OutlineThickness", 2.5f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void WireSandboxDataToEnemyDriver(BasicEnemyTurnDriver driver, BattleController controller)
        {
            var party = new List<UnitDataSO>();
            AddIfNotNull(party, AssetDatabase.LoadAssetAtPath<UnitDataSO>($"{DataRoot}/Units/Unit_Knight.asset"));
            AddIfNotNull(party, AssetDatabase.LoadAssetAtPath<UnitDataSO>($"{DataRoot}/Units/Unit_Paladin.asset"));
            AddIfNotNull(party, AssetDatabase.LoadAssetAtPath<UnitDataSO>($"{DataRoot}/Units/Unit_Wizard.asset"));

            var encounters = new List<BattleEncounterSO>();
            AddIfNotNull(encounters, AssetDatabase.LoadAssetAtPath<BattleEncounterSO>($"{DataRoot}/Encounters/Encounter_MockupDuo.asset"));
            AddIfNotNull(encounters, AssetDatabase.LoadAssetAtPath<BattleEncounterSO>($"{DataRoot}/Encounters/Encounter_BatSwarm6.asset"));
            AddIfNotNull(encounters, AssetDatabase.LoadAssetAtPath<BattleEncounterSO>($"{DataRoot}/Encounters/Encounter_GiantBoss.asset"));

            var items = new List<ItemStack>();
            ItemDataSO hpPot = AssetDatabase.LoadAssetAtPath<ItemDataSO>($"{DataRoot}/Items/Item_HealthPotion.asset");
            ItemDataSO mpPot = AssetDatabase.LoadAssetAtPath<ItemDataSO>($"{DataRoot}/Items/Item_ManaPotion.asset");
            if (hpPot != null) items.Add(new ItemStack { Item = hpPot, Quantity = 3 });
            if (mpPot != null) items.Add(new ItemStack { Item = mpPot, Quantity = 2 });

            driver.Configure(controller, party, encounters, items);
        }

        private static void EnsureEventSystem()
        {
            EventSystem[] existing = UnityEngine.Object.FindObjectsByType<EventSystem>();
            EventSystem eventSystem;

            if (existing.Length > 0)
            {
                eventSystem = existing[0];
                for (int i = 1; i < existing.Length; i++)
                {
                    UnityEngine.Object.DestroyImmediate(existing[i].gameObject);
                }
            }
            else
            {
                GameObject esGo = new("EventSystem");
                eventSystem = esGo.AddComponent<EventSystem>();
            }

            StandaloneInputModule legacyModule = eventSystem.GetComponent<StandaloneInputModule>();
            if (legacyModule != null)
            {
                UnityEngine.Object.DestroyImmediate(legacyModule);
            }

            InputSystemUIInputModule uiModule = eventSystem.GetComponent<InputSystemUIInputModule>();
            if (uiModule == null)
            {
                uiModule = eventSystem.gameObject.AddComponent<InputSystemUIInputModule>();
            }

            uiModule.AssignDefaultActions();
        }

        private static void BuildBattleHudCanvas(BattleController controller, BattleArenaView arenaView)
        {
            Sprite solidWhite = AssetDatabase.LoadAssetAtPath<Sprite>(SolidWhitePath);
            Sprite barBg = AssetDatabase.LoadAssetAtPath<Sprite>($"{ArtRoot}/HUD/bar/background.png");
            Sprite barRed = AssetDatabase.LoadAssetAtPath<Sprite>($"{ArtRoot}/HUD/bar/red.png");
            Sprite barYellow = AssetDatabase.LoadAssetAtPath<Sprite>($"{ArtRoot}/HUD/bar/yellow.png");
            Sprite barPurple = AssetDatabase.LoadAssetAtPath<Sprite>($"{ArtRoot}/HUD/bar/purple.png");
            Sprite arrowLeft = AssetDatabase.LoadAssetAtPath<Sprite>($"{ArtRoot}/HUD/arrow-left.png");
            Sprite arrowRight = AssetDatabase.LoadAssetAtPath<Sprite>($"{ArtRoot}/HUD/arrow-right.png");
            Sprite arrowUp = AssetDatabase.LoadAssetAtPath<Sprite>($"{ArtRoot}/HUD/arrow-up.png");

            Sprite[] hudIcons = AssetDatabase.LoadAllAssetsAtPath(HudIconsSheetPath)
                .OfType<Sprite>()
                .OrderBy(s => s.name, StringComparer.Ordinal)
                .ToArray();

            Sprite iconBoot = GetIcon(hudIcons, 1);
            Sprite iconPotion = GetIcon(hudIcons, 2);
            Sprite iconSword = GetIcon(hudIcons, 3);
            Sprite iconShield = GetIcon(hudIcons, 4);
            Sprite iconSkull = GetIcon(hudIcons, 34);

            // Root Canvas (Screen Space - Overlay, 1920x1080)
            GameObject canvasGo = new("BattleHUDCanvas");
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;

            UnityEngine.UI.CanvasScaler scaler = canvasGo.AddComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = UnityEngine.UI.CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            canvasGo.AddComponent<UnityEngine.UI.GraphicRaycaster>();

            BattleHUDController hudController = canvasGo.AddComponent<BattleHUDController>();
            TargetSelectionController targetSelector = canvasGo.AddComponent<TargetSelectionController>();

            // 1. Bottom Black Bar (27.5% height)
            RectTransform bottomBar = CreateRect("BottomBar", canvasGo.transform,
                new Vector2(0f, 0f), new Vector2(1f, 0.275f), Vector2.zero, Vector2.zero);
            UnityEngine.UI.Image bottomBg = bottomBar.gameObject.AddComponent<UnityEngine.UI.Image>();
            bottomBg.sprite = solidWhite;
            bottomBg.color = Color.black;
            bottomBg.raycastTarget = false;

            // Crisp top divider line
            RectTransform topLine = CreateRect("TopDividerLine", bottomBar,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -3f), Vector2.zero);
            UnityEngine.UI.Image lineImg = topLine.gameObject.AddComponent<UnityEngine.UI.Image>();
            lineImg.sprite = solidWhite;
            lineImg.color = new Color(0.20f, 0.22f, 0.28f, 1f);
            lineImg.raycastTarget = false;

            // 2. Left Zone — Turn Timeline (Mockup Bottom-Left)
            TurnTimelineUI timelineUI = BuildTimelineZone(
                bottomBar, solidWhite, barBg, barYellow, barPurple, arrowUp, iconSkull);

            // 3. Center Zone — 2x2 Action Command Grid (Mockup Bottom-Center)
            var (attackBtn, defendBtn, itemsBtn, fleeBtn, captionText) = BuildCommandGridZone(
                bottomBar, solidWhite, iconSword, iconShield, iconPotion, iconBoot, arrowLeft, arrowRight);

            // 4. Right Zone — Active Hero Status & Large Portrait (Mockup Bottom-Right)
            ActiveHeroPanelUI activeHeroUI = BuildActiveHeroZone(
                bottomBar, solidWhite, barBg, barRed, barPurple);

            // 5. Submenu Overlay (Skills / Items) floating above Center Zone
            var (submenuRoot, subHeader, subDesc, subButtons) = BuildSubmenuPanel(canvasGo.transform, solidWhite);

            // 6. Top Target Selection Banner & Status Banner
            var (targetBannerRoot, targetBannerText) = BuildTopBanner(
                canvasGo.transform, "TargetPromptBanner", solidWhite, new Color(1f, 0.90f, 0.24f, 1f));
            var (statusBannerRoot, statusBannerText) = BuildTopBanner(
                canvasGo.transform, "StatusBanner", solidWhite, new Color(0.90f, 0.28f, 0.35f, 1f));

            Camera mainCam = Camera.main;
            targetSelector.ConfigureReferences(controller, arenaView, mainCam, targetBannerRoot, targetBannerText);
            hudController.ConfigureReferences(
                controller,
                targetSelector,
                timelineUI,
                activeHeroUI,
                attackBtn,
                defendBtn,
                itemsBtn,
                fleeBtn,
                captionText,
                submenuRoot,
                subHeader,
                subDesc,
                subButtons,
                statusBannerRoot,
                statusBannerText);

            EditorUtility.SetDirty(canvasGo);
        }

        private static TurnTimelineUI BuildTimelineZone(
            Transform bottomBar,
            Sprite solidWhite,
            Sprite barBg,
            Sprite barYellow,
            Sprite barPurple,
            Sprite arrowUp,
            Sprite iconSkull)
        {
            RectTransform leftZone = CreateRect("TurnTimelineZone", bottomBar,
                new Vector2(0.02f, 0.08f), new Vector2(0.45f, 0.92f), Vector2.zero, Vector2.zero);

            // Small header caption
            RectTransform headerRect = CreateRect("TimelineHeader", leftZone,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -26f), Vector2.zero);
            TextMeshProUGUI headerTmp = CreateText(headerRect, "ORDEM DOS TURNOS", 18, TextAlignmentOptions.Left, new Color(0.68f, 0.72f, 0.80f, 1f));
            headerTmp.fontStyle = FontStyles.Bold;

            RectTransform rowRect = CreateRect("SlotsRow", leftZone,
                new Vector2(0f, 0f), new Vector2(1f, 0.86f), Vector2.zero, Vector2.zero);

            UnityEngine.UI.HorizontalLayoutGroup hlg = rowRect.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            hlg.spacing = 12f;
            hlg.childAlignment = TextAnchor.LowerLeft;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            TurnTimelineUI timeline = leftZone.gameObject.AddComponent<TurnTimelineUI>();
            var slotList = new List<TurnPortraitSlotUI>(7);

            for (int i = 0; i < 7; i++)
            {
                slotList.Add(CreateTimelineSlot(rowRect, i, solidWhite, barBg, barYellow, barPurple, arrowUp, iconSkull));
            }

            timeline.SetSlots(slotList);
            return timeline;
        }

        private static TurnPortraitSlotUI CreateTimelineSlot(
            Transform parent,
            int index,
            Sprite solidWhite,
            Sprite barBg,
            Sprite barYellow,
            Sprite barPurple,
            Sprite arrowUp,
            Sprite iconSkull)
        {
            GameObject slotGo = new($"TurnSlot_{index}");
            slotGo.transform.SetParent(parent, false);
            slotGo.AddComponent<RectTransform>();

            UnityEngine.UI.LayoutElement layout = slotGo.AddComponent<UnityEngine.UI.LayoutElement>();
            layout.preferredWidth = index == 0 ? 114f : 86f;
            layout.preferredHeight = index == 0 ? 156f : 122f;

            // Portrait Frame (upper 68%)
            RectTransform frameRect = CreateRect("PortraitFrame", slotGo.transform,
                new Vector2(0f, 0.30f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
            UnityEngine.UI.Image frameImg = frameRect.gameObject.AddComponent<UnityEngine.UI.Image>();
            frameImg.sprite = solidWhite;
            frameImg.color = Color.white;
            frameImg.raycastTarget = false;

            RectTransform innerBgRect = CreateRect("InnerBg", frameRect,
                Vector2.zero, Vector2.one, new Vector2(4f, 4f), new Vector2(-4f, -4f));
            UnityEngine.UI.Image innerBgImg = innerBgRect.gameObject.AddComponent<UnityEngine.UI.Image>();
            innerBgImg.sprite = solidWhite;
            innerBgImg.color = new Color(0.11f, 0.12f, 0.16f, 1f);
            innerBgImg.raycastTarget = false;

            RectTransform portraitRect = CreateRect("Portrait", innerBgRect,
                Vector2.zero, Vector2.one, new Vector2(2f, 2f), new Vector2(-2f, -2f));
            UnityEngine.UI.Image portraitImg = portraitRect.gameObject.AddComponent<UnityEngine.UI.Image>();
            portraitImg.preserveAspect = true;
            portraitImg.raycastTarget = false;

            // Skull badge for defeated units
            RectTransform skullRect = CreateRect("SkullOverlay", innerBgRect,
                new Vector2(0.15f, 0.15f), new Vector2(0.85f, 0.85f), Vector2.zero, Vector2.zero);
            UnityEngine.UI.Image skullImg = skullRect.gameObject.AddComponent<UnityEngine.UI.Image>();
            skullImg.sprite = iconSkull;
            skullImg.preserveAspect = true;
            skullImg.raycastTarget = false;
            skullRect.gameObject.SetActive(false);

            // Mini HP Bar
            UnityEngine.UI.Image hpFill = CreateFillBar(slotGo.transform, "MiniHPBar",
                new Vector2(0f, 0.19f), new Vector2(1f, 0.27f), barBg, barYellow, new Color(1f, 0.88f, 0.25f, 1f));

            // Mini MP Bar
            UnityEngine.UI.Image mpFill = CreateFillBar(slotGo.transform, "MiniMPBar",
                new Vector2(0f, 0.10f), new Vector2(1f, 0.17f), barBg, barPurple, new Color(0.72f, 0.44f, 0.96f, 1f));

            // Bottom white active arrow
            RectTransform arrowRect = CreateRect("ActiveArrow", slotGo.transform,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-10f, 0f), new Vector2(10f, 14f));
            UnityEngine.UI.Image arrowImg = arrowRect.gameObject.AddComponent<UnityEngine.UI.Image>();
            arrowImg.sprite = arrowUp;
            arrowImg.color = Color.white;
            arrowImg.preserveAspect = true;
            arrowImg.raycastTarget = false;
            arrowRect.gameObject.SetActive(index == 0);

            TurnPortraitSlotUI slotUi = slotGo.AddComponent<TurnPortraitSlotUI>();
            slotUi.ConfigureReferences(frameImg, portraitImg, hpFill, mpFill, arrowImg, skullImg, layout);
            return slotUi;
        }

        private static (CommandButtonUI attack, CommandButtonUI defend, CommandButtonUI items, CommandButtonUI flee, TextMeshProUGUI caption)
            BuildCommandGridZone(
                Transform bottomBar,
                Sprite solidWhite,
                Sprite iconSword,
                Sprite iconShield,
                Sprite iconPotion,
                Sprite iconBoot,
                Sprite arrowLeft,
                Sprite arrowRight)
        {
            RectTransform centerZone = CreateRect("CommandGridZone", bottomBar,
                new Vector2(0.46f, 0.05f), new Vector2(0.68f, 0.95f), Vector2.zero, Vector2.zero);

            RectTransform captionRect = CreateRect("CommandCaption", centerZone,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -30f), Vector2.zero);
            TextMeshProUGUI caption = CreateText(captionRect, "ATACAR / HABILIDADES", 20, TextAlignmentOptions.Center, new Color(1f, 0.90f, 0.24f, 1f));
            caption.fontStyle = FontStyles.Bold;

            RectTransform gridRoot = CreateRect("Grid2x2", centerZone,
                new Vector2(0.5f, 0.44f), new Vector2(0.5f, 0.44f), new Vector2(-120f, -106f), new Vector2(120f, 106f));

            const float btnSize = 96f;
            const float gapX = 36f;
            const float gapY = 18f;

            CommandButtonUI attackBtn = CreateCommandButton(
                gridRoot, "Btn_AttackSkills", "ATACAR / HABILIDADES", iconSword, solidWhite, arrowLeft, arrowRight,
                new Vector2(-(btnSize * 0.5f + gapX * 0.5f), (btnSize * 0.5f + gapY * 0.5f)), btnSize);

            CommandButtonUI defendBtn = CreateCommandButton(
                gridRoot, "Btn_Defend", "DEFENDER (+MP)", iconShield, solidWhite, arrowLeft, arrowRight,
                new Vector2((btnSize * 0.5f + gapX * 0.5f), (btnSize * 0.5f + gapY * 0.5f)), btnSize);

            CommandButtonUI itemsBtn = CreateCommandButton(
                gridRoot, "Btn_Items", "ITENS", iconPotion, solidWhite, arrowLeft, arrowRight,
                new Vector2(-(btnSize * 0.5f + gapX * 0.5f), -(btnSize * 0.5f + gapY * 0.5f)), btnSize);

            CommandButtonUI fleeBtn = CreateCommandButton(
                gridRoot, "Btn_Flee", "FUGIR", iconBoot, solidWhite, arrowLeft, arrowRight,
                new Vector2((btnSize * 0.5f + gapX * 0.5f), -(btnSize * 0.5f + gapY * 0.5f)), btnSize);

            // Explicit 2x2 keyboard/gamepad navigation
            SetExplicitNavigation(attackBtn.Button, up: itemsBtn.Button, down: itemsBtn.Button, left: defendBtn.Button, right: defendBtn.Button);
            SetExplicitNavigation(defendBtn.Button, up: fleeBtn.Button, down: fleeBtn.Button, left: attackBtn.Button, right: attackBtn.Button);
            SetExplicitNavigation(itemsBtn.Button, up: attackBtn.Button, down: attackBtn.Button, left: fleeBtn.Button, right: fleeBtn.Button);
            SetExplicitNavigation(fleeBtn.Button, up: defendBtn.Button, down: defendBtn.Button, left: itemsBtn.Button, right: itemsBtn.Button);

            return (attackBtn, defendBtn, itemsBtn, fleeBtn, caption);
        }

        private static CommandButtonUI CreateCommandButton(
            Transform parent,
            string goName,
            string label,
            Sprite iconSprite,
            Sprite solidWhite,
            Sprite arrowLeft,
            Sprite arrowRight,
            Vector2 anchoredPos,
            float size)
        {
            GameObject btnGo = new(goName);
            btnGo.transform.SetParent(parent, false);
            RectTransform rt = btnGo.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = new Vector2(size, size);

            UnityEngine.UI.Image borderImg = btnGo.AddComponent<UnityEngine.UI.Image>();
            borderImg.sprite = solidWhite;
            borderImg.color = new Color(0.90f, 0.19f, 0.28f, 1f);
            borderImg.raycastTarget = true;

            UnityEngine.UI.Button button = btnGo.AddComponent<UnityEngine.UI.Button>();
            button.transition = UnityEngine.UI.Selectable.Transition.None;

            // Inner black fill so border appears crisp pixel-framed
            RectTransform innerRect = CreateRect("InnerFill", btnGo.transform,
                Vector2.zero, Vector2.one, new Vector2(5f, 5f), new Vector2(-5f, -5f));
            UnityEngine.UI.Image innerImg = innerRect.gameObject.AddComponent<UnityEngine.UI.Image>();
            innerImg.sprite = solidWhite;
            innerImg.color = Color.black;
            innerImg.raycastTarget = false;

            // Command icon
            RectTransform iconRect = CreateRect("Icon", innerRect,
                new Vector2(0.12f, 0.12f), new Vector2(0.88f, 0.88f), Vector2.zero, Vector2.zero);
            UnityEngine.UI.Image iconImg = iconRect.gameObject.AddComponent<UnityEngine.UI.Image>();
            iconImg.sprite = iconSprite;
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;

            // Flanking left/right white arrows (exact mockup touch!)
            RectTransform leftArrRect = CreateRect("ArrowLeft", btnGo.transform,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(-22f, -12f), new Vector2(-4f, 12f));
            UnityEngine.UI.Image leftArrImg = leftArrRect.gameObject.AddComponent<UnityEngine.UI.Image>();
            leftArrImg.sprite = arrowLeft;
            leftArrImg.color = Color.white;
            leftArrImg.preserveAspect = true;
            leftArrImg.raycastTarget = false;
            leftArrRect.gameObject.SetActive(false);

            RectTransform rightArrRect = CreateRect("ArrowRight", btnGo.transform,
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(4f, -12f), new Vector2(22f, 12f));
            UnityEngine.UI.Image rightArrImg = rightArrRect.gameObject.AddComponent<UnityEngine.UI.Image>();
            rightArrImg.sprite = arrowRight;
            rightArrImg.color = Color.white;
            rightArrImg.preserveAspect = true;
            rightArrImg.raycastTarget = false;
            rightArrRect.gameObject.SetActive(false);

            CommandButtonUI cmdUi = btnGo.AddComponent<CommandButtonUI>();
            cmdUi.ConfigureReferences(button, borderImg, iconImg, leftArrRect.gameObject, rightArrRect.gameObject, label);
            return cmdUi;
        }

        private static ActiveHeroPanelUI BuildActiveHeroZone(
            Transform bottomBar,
            Sprite solidWhite,
            Sprite barBg,
            Sprite barRed,
            Sprite barPurple)
        {
            RectTransform rightZone = CreateRect("ActiveHeroZone", bottomBar,
                new Vector2(0.69f, 0.08f), new Vector2(0.98f, 0.92f), Vector2.zero, Vector2.zero);

            // Stats column (left 58%)
            RectTransform statsCol = CreateRect("StatsColumn", rightZone,
                new Vector2(0f, 0f), new Vector2(0.58f, 1f), Vector2.zero, Vector2.zero);

            RectTransform nameRect = CreateRect("HeroName", statsCol,
                new Vector2(0f, 0.78f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
            TextMeshProUGUI nameTmp = CreateText(nameRect, "CAVALEIRO", 24, TextAlignmentOptions.Left, new Color(0.88f, 0.92f, 0.98f, 1f));
            nameTmp.fontStyle = FontStyles.Bold;

            // HP Row
            RectTransform hpLabelRect = CreateRect("HPLabel", statsCol,
                new Vector2(0f, 0.50f), new Vector2(0.35f, 0.76f), Vector2.zero, Vector2.zero);
            TextMeshProUGUI hpLbl = CreateText(hpLabelRect, "HP", 34, TextAlignmentOptions.Left, Color.white);
            hpLbl.fontStyle = FontStyles.Bold;

            RectTransform hpValRect = CreateRect("HPValue", statsCol,
                new Vector2(0.35f, 0.50f), new Vector2(1f, 0.76f), Vector2.zero, Vector2.zero);
            TextMeshProUGUI hpVal = CreateText(hpValRect, "220", 36, TextAlignmentOptions.Right, new Color(1f, 0.30f, 0.36f, 1f));
            hpVal.fontStyle = FontStyles.Bold;

            UnityEngine.UI.Image hpFill = CreateFillBar(statsCol, "HPBar",
                new Vector2(0f, 0.40f), new Vector2(1f, 0.50f), barBg, barRed, new Color(1f, 0.28f, 0.34f, 1f));

            // MP Row
            RectTransform mpLabelRect = CreateRect("MPLabel", statsCol,
                new Vector2(0f, 0.12f), new Vector2(0.35f, 0.37f), Vector2.zero, Vector2.zero);
            TextMeshProUGUI mpLbl = CreateText(mpLabelRect, "MP", 34, TextAlignmentOptions.Left, Color.white);
            mpLbl.fontStyle = FontStyles.Bold;

            RectTransform mpValRect = CreateRect("MPValue", statsCol,
                new Vector2(0.35f, 0.12f), new Vector2(1f, 0.37f), Vector2.zero, Vector2.zero);
            TextMeshProUGUI mpVal = CreateText(mpValRect, "32", 36, TextAlignmentOptions.Right, new Color(0.76f, 0.48f, 1f, 1f));
            mpVal.fontStyle = FontStyles.Bold;

            UnityEngine.UI.Image mpFill = CreateFillBar(statsCol, "MPBar",
                new Vector2(0f, 0.02f), new Vector2(1f, 0.12f), barBg, barPurple, new Color(0.68f, 0.40f, 0.96f, 1f));

            // Large Hero Portrait on far right (square)
            RectTransform portraitFrame = CreateRect("LargePortraitFrame", rightZone,
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-216f, -108f), new Vector2(0f, 108f));
            UnityEngine.UI.Image pFrameImg = portraitFrame.gameObject.AddComponent<UnityEngine.UI.Image>();
            pFrameImg.sprite = solidWhite;
            pFrameImg.color = new Color(0.24f, 0.26f, 0.34f, 1f);
            pFrameImg.raycastTarget = false;

            RectTransform pBgRect = CreateRect("PortraitBg", portraitFrame,
                Vector2.zero, Vector2.one, new Vector2(4f, 4f), new Vector2(-4f, -4f));
            UnityEngine.UI.Image pBgImg = pBgRect.gameObject.AddComponent<UnityEngine.UI.Image>();
            pBgImg.sprite = solidWhite;
            pBgImg.color = new Color(0.10f, 0.11f, 0.15f, 1f);
            pBgImg.raycastTarget = false;

            RectTransform pImgRect = CreateRect("PortraitImage", pBgRect,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            UnityEngine.UI.Image largePortrait = pImgRect.gameObject.AddComponent<UnityEngine.UI.Image>();
            largePortrait.preserveAspect = true;
            largePortrait.raycastTarget = false;

            ActiveHeroPanelUI panel = rightZone.gameObject.AddComponent<ActiveHeroPanelUI>();
            panel.ConfigureReferences(nameTmp, hpVal, mpVal, hpFill, mpFill, largePortrait);
            return panel;
        }

        private static (GameObject root, TextMeshProUGUI header, TextMeshProUGUI desc, List<SubmenuEntryButtonUI> buttons)
            BuildSubmenuPanel(Transform canvasRoot, Sprite solidWhite)
        {
            RectTransform outer = CreateRect("SubmenuOverlay", canvasRoot,
                new Vector2(0.34f, 0.295f), new Vector2(0.68f, 0.635f), Vector2.zero, Vector2.zero);
            UnityEngine.UI.Image borderImg = outer.gameObject.AddComponent<UnityEngine.UI.Image>();
            borderImg.sprite = solidWhite;
            borderImg.color = new Color(1f, 0.90f, 0.24f, 1f);
            borderImg.raycastTarget = false;

            RectTransform inner = CreateRect("InnerPanel", outer,
                Vector2.zero, Vector2.one, new Vector2(4f, 4f), new Vector2(-4f, -4f));
            UnityEngine.UI.Image innerImg = inner.gameObject.AddComponent<UnityEngine.UI.Image>();
            innerImg.sprite = solidWhite;
            innerImg.color = new Color(0.05f, 0.06f, 0.10f, 0.97f);
            innerImg.raycastTarget = true;

            RectTransform headerRect = CreateRect("Header", inner,
                new Vector2(0.03f, 0.84f), new Vector2(0.97f, 0.97f), Vector2.zero, Vector2.zero);
            TextMeshProUGUI header = CreateText(headerRect, "HABILIDADES", 20, TextAlignmentOptions.Left, new Color(1f, 0.90f, 0.24f, 1f));
            header.fontStyle = FontStyles.Bold;

            RectTransform listRect = CreateRect("EntriesList", inner,
                new Vector2(0.03f, 0.18f), new Vector2(0.97f, 0.82f), Vector2.zero, Vector2.zero);
            UnityEngine.UI.VerticalLayoutGroup vlg = listRect.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            vlg.spacing = 8f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var entries = new List<SubmenuEntryButtonUI>(5);
            for (int i = 0; i < 5; i++)
            {
                entries.Add(CreateSubmenuRow(listRect, i, solidWhite));
            }

            RectTransform descRect = CreateRect("DescriptionFooter", inner,
                new Vector2(0.03f, 0.03f), new Vector2(0.97f, 0.16f), Vector2.zero, Vector2.zero);
            TextMeshProUGUI desc = CreateText(descRect, string.Empty, 18, TextAlignmentOptions.Left, new Color(0.78f, 0.82f, 0.90f, 1f));

            outer.gameObject.SetActive(false);
            return (outer.gameObject, header, desc, entries);
        }

        private static SubmenuEntryButtonUI CreateSubmenuRow(Transform parent, int index, Sprite solidWhite)
        {
            GameObject rowGo = new($"SubmenuEntry_{index}");
            rowGo.transform.SetParent(parent, false);
            RectTransform rt = rowGo.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(0f, 44f);

            UnityEngine.UI.Image borderImg = rowGo.AddComponent<UnityEngine.UI.Image>();
            borderImg.sprite = solidWhite;
            borderImg.color = new Color(0.30f, 0.32f, 0.40f, 0.85f);
            borderImg.raycastTarget = true;

            UnityEngine.UI.Button btn = rowGo.AddComponent<UnityEngine.UI.Button>();
            btn.transition = UnityEngine.UI.Selectable.Transition.None;

            RectTransform bgRect = CreateRect("Bg", rowGo.transform,
                Vector2.zero, Vector2.one, new Vector2(2f, 2f), new Vector2(-2f, -2f));
            UnityEngine.UI.Image bgImg = bgRect.gameObject.AddComponent<UnityEngine.UI.Image>();
            bgImg.sprite = solidWhite;
            bgImg.color = new Color(0.08f, 0.09f, 0.13f, 0.96f);
            bgImg.raycastTarget = false;

            RectTransform titleRect = CreateRect("Title", bgRect,
                new Vector2(0.03f, 0f), new Vector2(0.72f, 1f), Vector2.zero, Vector2.zero);
            TextMeshProUGUI titleTmp = CreateText(titleRect, "Skill", 22, TextAlignmentOptions.Left, Color.white);
            titleTmp.fontStyle = FontStyles.Bold;

            RectTransform metaRect = CreateRect("Meta", bgRect,
                new Vector2(0.72f, 0f), new Vector2(0.97f, 1f), Vector2.zero, Vector2.zero);
            TextMeshProUGUI metaTmp = CreateText(metaRect, "10 MP", 20, TextAlignmentOptions.Right, new Color(0.75f, 0.62f, 1f, 1f));
            metaTmp.fontStyle = FontStyles.Bold;

            SubmenuEntryButtonUI entry = rowGo.AddComponent<SubmenuEntryButtonUI>();
            entry.ConfigureReferences(btn, bgImg, borderImg, titleTmp, metaTmp);
            return entry;
        }

        private static (GameObject root, TextMeshProUGUI text) BuildTopBanner(
            Transform canvasRoot,
            string goName,
            Sprite solidWhite,
            Color borderColor)
        {
            RectTransform outer = CreateRect(goName, canvasRoot,
                new Vector2(0.14f, 0.905f), new Vector2(0.86f, 0.972f), Vector2.zero, Vector2.zero);
            UnityEngine.UI.Image border = outer.gameObject.AddComponent<UnityEngine.UI.Image>();
            border.sprite = solidWhite;
            border.color = borderColor;
            border.raycastTarget = false;

            RectTransform inner = CreateRect("Inner", outer,
                Vector2.zero, Vector2.one, new Vector2(3f, 3f), new Vector2(-3f, -3f));
            UnityEngine.UI.Image bg = inner.gameObject.AddComponent<UnityEngine.UI.Image>();
            bg.sprite = solidWhite;
            bg.color = new Color(0.04f, 0.05f, 0.08f, 0.94f);
            bg.raycastTarget = false;

            RectTransform txtRect = CreateRect("Text", inner,
                new Vector2(0.02f, 0f), new Vector2(0.98f, 1f), Vector2.zero, Vector2.zero);
            TextMeshProUGUI tmp = CreateText(txtRect, string.Empty, 24, TextAlignmentOptions.Center, Color.white);
            tmp.fontStyle = FontStyles.Bold;

            outer.gameObject.SetActive(false);
            return (outer.gameObject, tmp);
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
                Vector2.zero, Vector2.one, new Vector2(2f, 2f), new Vector2(-2f, -2f));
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

        private static void SetExplicitNavigation(
            UnityEngine.UI.Selectable selectable,
            UnityEngine.UI.Selectable up,
            UnityEngine.UI.Selectable down,
            UnityEngine.UI.Selectable left,
            UnityEngine.UI.Selectable right)
        {
            var nav = new UnityEngine.UI.Navigation
            {
                mode = UnityEngine.UI.Navigation.Mode.Explicit,
                selectOnUp = up,
                selectOnDown = down,
                selectOnLeft = left,
                selectOnRight = right
            };
            selectable.navigation = nav;
        }

        private static Sprite GetIcon(Sprite[] icons, int index)
        {
            return icons != null && index >= 0 && index < icons.Length ? icons[index] : null;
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
