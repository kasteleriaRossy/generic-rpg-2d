using System.Collections.Generic;
using System.IO;
using RpgProject.Battle.Data;
using RpgProject.Battle.Logic;
using RpgProject.Battle.UI;
using RpgProject.Core;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RpgProject.EditorTools
{
    /// <summary>
    /// Editor utility for Milestone 4: adds the Curandeira's group heal skill (preserving user anchor offsets),
    /// upgrades BattleManager to tactical EnemyAIController + BattleSandboxRunner, and builds BattleEndOverlay.
    /// </summary>
    public static class Milestone4BattleFlowTools
    {
        private const string SandboxScenePath = "Assets/_Project/Scenes/BattleSandbox.unity";
        private const string DataRoot = "Assets/_Project/Data";
        private const string SolidWhitePath = "Assets/_Project/Materials/SolidWhite.png";
        private const string GroupBlessingPath = DataRoot + "/Skills/Skill_GroupBlessing.asset";

        [MenuItem("Tools/RPG/Milestone 4/Build Complete Battle Loop (AI + End Screen + Skills)")]
        public static void BuildCompleteBattleLoop()
        {
            if (!File.Exists(SandboxScenePath))
            {
                Debug.LogError($"[RPG Milestone 4] Scene not found at {SandboxScenePath}. Run Milestones 1–3 first.");
                return;
            }

            // 1. Add Group Blessing AoE Heal skill to Paladin without overwriting saved OverheadAnchorOffset
            EnsureGroupBlessingSkill();

            Scene scene = EditorSceneManager.OpenScene(SandboxScenePath, OpenSceneMode.Single);

            GameObject managerGo = GameObject.Find("BattleManager");
            GameObject canvasGo = GameObject.Find("BattleHUDCanvas");
            if (managerGo == null || canvasGo == null)
            {
                Debug.LogError("[RPG Milestone 4] BattleManager or BattleHUDCanvas missing. Run Milestone 3 first.");
                return;
            }

            BattleController battleController = managerGo.GetComponent<BattleController>();
            BattleHUDController hudController = canvasGo.GetComponent<BattleHUDController>();

            // 2. Replace Milestone 3 BasicEnemyTurnDriver with tactical EnemyAIController + BattleSandboxRunner
            BasicEnemyTurnDriver oldDriver = managerGo.GetComponent<BasicEnemyTurnDriver>();
            if (oldDriver != null)
            {
                UnityEngine.Object.DestroyImmediate(oldDriver);
            }

            EnemyAIController enemyAi = managerGo.GetComponent<EnemyAIController>();
            if (enemyAi == null)
            {
                enemyAi = managerGo.AddComponent<EnemyAIController>();
            }
            enemyAi.Configure(battleController);

            BattleSandboxRunner sandboxRunner = managerGo.GetComponent<BattleSandboxRunner>();
            if (sandboxRunner == null)
            {
                sandboxRunner = managerGo.AddComponent<BattleSandboxRunner>();
            }
            WireSandboxRunner(sandboxRunner, battleController);

            // 3. Build / Rebuild BattleEndOverlay inside BattleHUDCanvas
            Transform existingOverlay = canvasGo.transform.Find("BattleEndOverlay");
            if (existingOverlay != null)
            {
                UnityEngine.Object.DestroyImmediate(existingOverlay.gameObject);
            }

            Sprite solidWhite = AssetDatabase.LoadAssetAtPath<Sprite>(SolidWhitePath);
            BattleEndOverlayUI endOverlay = BuildEndOverlay(canvasGo.transform, solidWhite);

            if (hudController != null)
            {
                hudController.SetEndOverlayReferences(endOverlay, sandboxRunner);
                EditorUtility.SetDirty(hudController);
            }

            EditorUtility.SetDirty(enemyAi);
            EditorUtility.SetDirty(sandboxRunner);
            EditorUtility.SetDirty(endOverlay);
            EditorSceneManager.SaveScene(scene, SandboxScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("[RPG Milestone 4] Complete battle loop wired! Tactical EnemyAI, Group Blessing AoE heal, elemental hints, action banners and End Overlay are ready.");
        }

        private static void EnsureGroupBlessingSkill()
        {
            SkillDataSO blessing = AssetDatabase.LoadAssetAtPath<SkillDataSO>(GroupBlessingPath);
            if (blessing == null)
            {
                blessing = ScriptableObject.CreateInstance<SkillDataSO>();
                AssetDatabase.CreateAsset(blessing, GroupBlessingPath);
            }

            blessing.Configure(
                "group_blessing",
                "Bênção em Grupo",
                "Cura sagrada em área que restaura o HP de todos os aliados.",
                cost: 18,
                skillCategory: SkillCategory.Heal,
                skillElement: ElementType.Holy,
                scope: TargetScope.AllAllies,
                skillPower: 36f,
                basicAttack: false,
                animClip: "Cast");
            EditorUtility.SetDirty(blessing);

            // Safely append to Unit_Paladin.asset using SerializedObject so OverheadAnchorOffset stays untouched
            UnitDataSO paladin = AssetDatabase.LoadAssetAtPath<UnitDataSO>($"{DataRoot}/Units/Unit_Paladin.asset");
            if (paladin != null)
            {
                SerializedObject so = new(paladin);
                SerializedProperty skillsProp = so.FindProperty("skills");
                if (skillsProp != null && skillsProp.isArray)
                {
                    bool alreadyExists = false;
                    for (int i = 0; i < skillsProp.arraySize; i++)
                    {
                        if (skillsProp.GetArrayElementAtIndex(i).objectReferenceValue == blessing)
                        {
                            alreadyExists = true;
                            break;
                        }
                    }

                    if (!alreadyExists)
                    {
                        int newIndex = skillsProp.arraySize;
                        skillsProp.InsertArrayElementAtIndex(newIndex);
                        skillsProp.GetArrayElementAtIndex(newIndex).objectReferenceValue = blessing;
                        so.ApplyModifiedPropertiesWithoutUndo();
                        EditorUtility.SetDirty(paladin);
                    }
                }
            }
        }

        private static void WireSandboxRunner(BattleSandboxRunner runner, BattleController controller)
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

            runner.Configure(controller, party, encounters, items);
        }

        private static BattleEndOverlayUI BuildEndOverlay(Transform canvasRoot, Sprite solidWhite)
        {
            // Fullscreen dimmed backdrop
            RectTransform overlayRoot = CreateRect("BattleEndOverlay", canvasRoot,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            UnityEngine.UI.Image backdrop = overlayRoot.gameObject.AddComponent<UnityEngine.UI.Image>();
            backdrop.sprite = solidWhite;
            backdrop.color = new Color(0f, 0f, 0f, 0.72f);
            backdrop.raycastTarget = true;

            // Centered modal card
            RectTransform cardBorder = CreateRect("ModalCard", overlayRoot,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-430f, -210f), new Vector2(430f, 210f));
            UnityEngine.UI.Image borderImg = cardBorder.gameObject.AddComponent<UnityEngine.UI.Image>();
            borderImg.sprite = solidWhite;
            borderImg.color = new Color(1f, 0.88f, 0.25f, 1f);
            borderImg.raycastTarget = false;

            RectTransform cardInner = CreateRect("Inner", cardBorder,
                Vector2.zero, Vector2.one, new Vector2(5f, 5f), new Vector2(-5f, -5f));
            UnityEngine.UI.Image innerImg = cardInner.gameObject.AddComponent<UnityEngine.UI.Image>();
            innerImg.sprite = solidWhite;
            innerImg.color = new Color(0.05f, 0.06f, 0.10f, 0.98f);
            innerImg.raycastTarget = false;

            // Title
            RectTransform titleRect = CreateRect("Title", cardInner,
                new Vector2(0.05f, 0.68f), new Vector2(0.95f, 0.92f), Vector2.zero, Vector2.zero);
            TextMeshProUGUI titleTmp = CreateText(titleRect, "VITÓRIA!", 54, TextAlignmentOptions.Center, new Color(1f, 0.88f, 0.25f, 1f));
            titleTmp.fontStyle = FontStyles.Bold;

            // Subtitle
            RectTransform subRect = CreateRect("Subtitle", cardInner,
                new Vector2(0.05f, 0.52f), new Vector2(0.95f, 0.68f), Vector2.zero, Vector2.zero);
            TextMeshProUGUI subTmp = CreateText(subRect, "Encontro vencido", 26, TextAlignmentOptions.Center, Color.white);

            // Stats Summary
            RectTransform summaryRect = CreateRect("Summary", cardInner,
                new Vector2(0.05f, 0.34f), new Vector2(0.95f, 0.50f), Vector2.zero, Vector2.zero);
            TextMeshProUGUI summaryTmp = CreateText(summaryRect, "Turnos: 0", 22, TextAlignmentOptions.Center, new Color(0.75f, 0.80f, 0.90f, 1f));

            // Buttons row
            var (primaryBtn, primaryLbl) = CreateModalButton(
                cardInner, "Btn_Primary", "JOGAR NOVAMENTE", solidWhite,
                new Vector2(0.08f, 0.09f), new Vector2(0.47f, 0.26f),
                new Color(0.95f, 0.78f, 0.18f, 1f));

            var (secondaryBtn, secondaryLbl) = CreateModalButton(
                cardInner, "Btn_Secondary", "PRÓXIMO ENCONTRO", solidWhite,
                new Vector2(0.53f, 0.09f), new Vector2(0.92f, 0.26f),
                new Color(0.28f, 0.66f, 0.92f, 1f));

            var navPrimary = new UnityEngine.UI.Navigation
            {
                mode = UnityEngine.UI.Navigation.Mode.Explicit,
                selectOnRight = secondaryBtn,
                selectOnLeft = secondaryBtn
            };
            primaryBtn.navigation = navPrimary;

            var navSecondary = new UnityEngine.UI.Navigation
            {
                mode = UnityEngine.UI.Navigation.Mode.Explicit,
                selectOnLeft = primaryBtn,
                selectOnRight = primaryBtn
            };
            secondaryBtn.navigation = navSecondary;

            BattleEndOverlayUI overlay = overlayRoot.gameObject.AddComponent<BattleEndOverlayUI>();
            overlay.ConfigureReferences(
                overlayRoot.gameObject,
                borderImg,
                titleTmp,
                subTmp,
                summaryTmp,
                primaryBtn,
                primaryLbl,
                secondaryBtn,
                secondaryLbl);

            overlayRoot.gameObject.SetActive(false);
            return overlay;
        }

        private static (UnityEngine.UI.Button button, TextMeshProUGUI label) CreateModalButton(
            Transform parent,
            string name,
            string labelText,
            Sprite solidWhite,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Color highlightColor)
        {
            RectTransform btnRect = CreateRect(name, parent, anchorMin, anchorMax, Vector2.zero, Vector2.zero);
            UnityEngine.UI.Image bgImg = btnRect.gameObject.AddComponent<UnityEngine.UI.Image>();
            bgImg.sprite = solidWhite;
            bgImg.color = Color.white;
            bgImg.raycastTarget = true;

            UnityEngine.UI.Button btn = btnRect.gameObject.AddComponent<UnityEngine.UI.Button>();
            btn.transition = UnityEngine.UI.Selectable.Transition.ColorTint;
            UnityEngine.UI.ColorBlock colors = btn.colors;
            colors.normalColor = new Color(0.16f, 0.18f, 0.24f, 1f);
            colors.highlightedColor = highlightColor;
            colors.selectedColor = highlightColor;
            colors.pressedColor = highlightColor * 0.8f;
            colors.fadeDuration = 0.06f;
            btn.colors = colors;

            RectTransform txtRect = CreateRect("Label", btnRect,
                Vector2.zero, Vector2.one, new Vector2(10f, 4f), new Vector2(-10f, -4f));
            TextMeshProUGUI tmp = CreateText(txtRect, labelText, 24, TextAlignmentOptions.Center, Color.white);
            tmp.fontStyle = FontStyles.Bold;

            return (btn, tmp);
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
