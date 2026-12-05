using RpgProject.Battle.Visuals;
using UnityEditor;
using UnityEngine;

namespace RpgProject.EditorTools
{
    /// <summary>
    /// Custom Inspector for BattleUnitView allowing visual drag-and-save of OverheadAnchor
    /// directly back into the UnitDataSO asset (works even while testing in Play Mode!).
    /// </summary>
    [CustomEditor(typeof(BattleUnitView))]
    public sealed class BattleUnitViewEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();

            BattleUnitView view = (BattleUnitView)target;
            if (view.OverheadAnchor == null || view.Unit == null || view.Unit.Data == null)
            {
                return;
            }

            EditorGUILayout.Space(8f);
            EditorGUILayout.LabelField("Ajuste Visual do OverheadAnchor", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Arraste o filho 'OverheadAnchor' na aba Scene (com a ferramenta Move 'W') até a altura ideal acima da cabeça e clique no botão abaixo para salvar permanentemente no UnitDataSO.",
                MessageType.Info);

            if (GUILayout.Button("1. Selecionar OverheadAnchor na Cena"))
            {
                Selection.activeGameObject = view.OverheadAnchor.gameObject;
                SceneView.FrameLastActiveSceneView();
            }

            if (GUILayout.Button("2. Salvar Posição do OverheadAnchor no UnitDataSO"))
            {
                float scale = Mathf.Max(0.01f, view.AppliedScale);
                Vector3 localPos = view.OverheadAnchor.localPosition;
                Vector2 normalizedOffset = new(
                    Mathf.Round((localPos.x / scale) * 100f) / 100f,
                    Mathf.Round((localPos.y / scale) * 100f) / 100f);

                Undo.RecordObject(view.Unit.Data, "Save OverheadAnchor Offset");
                view.Unit.Data.SetOverheadAnchorOffset(normalizedOffset);
                EditorUtility.SetDirty(view.Unit.Data);
                AssetDatabase.SaveAssets();

                Debug.Log($"[RPG] OverheadAnchor de '{view.Unit.Data.DisplayName}' salvo permanentemente: ({normalizedOffset.x:F2}, {normalizedOffset.y:F2})");
            }
        }
    }
}
