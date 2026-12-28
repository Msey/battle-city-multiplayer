using UnityEditor;
using UnityEditor.Tilemaps;
using UnityEngine;

[CustomGridBrush(false, true, false, "Environment")]
public sealed class EnvironmentBrush : GridBrush
{
    [SerializeField] private GameObject prefab;

    private static Transform FindCell(GridLayout grid, Transform parent, Vector3Int cell)
    {
        foreach (Transform child in parent)
            if (grid.WorldToCell(child.position) == cell)
                return child;
        return null;
    }

    public override void Paint(GridLayout grid, GameObject target, Vector3Int cell)
    {
        if (!prefab || !target || FindCell(grid, target.transform, cell)) return;

        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, target.transform);
        instance.transform.position = grid.LocalToWorld(grid.CellToLocalInterpolated(cell + Vector3.one * 0.5f));
        PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform);
        Undo.RegisterCreatedObjectUndo(instance, "Paint environment");
    }

    public override void Erase(GridLayout grid, GameObject target, Vector3Int cell)
    {
        if (!target) return;
        var child = FindCell(grid, target.transform, cell);
        if (child) Undo.DestroyObjectImmediate(child.gameObject);
    }
}
