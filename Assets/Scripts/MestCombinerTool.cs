using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System.Linq;

public class MeshCombinerTool
{
    [MenuItem("GameObject/Combine Selected Meshes (Multi-Material)", false, 0)]
    static void CombineSelectedMeshes()
    {
        GameObject[] selected = Selection.gameObjects;
        if (selected.Length == 0) return;

        var meshRenderers = new List<MeshRenderer>();
        foreach (var go in selected)
            meshRenderers.AddRange(go.GetComponentsInChildren<MeshRenderer>());

        if (meshRenderers.Count == 0)
        {
            Debug.LogWarning("ไม่พบ MeshRenderer ใน object ที่เลือก");
            return;
        }

        // จัดกลุ่มตาม material (ใช้ material ตัวแรกของแต่ละ renderer)
        var materialGroups = new Dictionary<Material, List<CombineInstance>>();

        foreach (var mr in meshRenderers)
        {
            var mf = mr.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) continue;

            Material mat = mr.sharedMaterial;
            if (mat == null) continue;

            if (!materialGroups.ContainsKey(mat))
                materialGroups[mat] = new List<CombineInstance>();

            CombineInstance ci = new CombineInstance();
            ci.mesh = mf.sharedMesh;
            ci.transform = mf.transform.localToWorldMatrix;
            ci.subMeshIndex = 0;
            materialGroups[mat].Add(ci);
        }

        if (materialGroups.Count == 0)
        {
            Debug.LogWarning("ไม่พบ material ที่ใช้งานได้");
            return;
        }

        // Combine แต่ละ material group เป็น mesh ย่อยก่อน (submesh ละ 1 material)
        var finalCombine = new List<CombineInstance>();
        var finalMaterials = new List<Material>();

        foreach (var kvp in materialGroups)
        {
            Mesh subMesh = new Mesh();
            subMesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            subMesh.CombineMeshes(kvp.Value.ToArray(), true, true);

            CombineInstance ci = new CombineInstance();
            ci.mesh = subMesh;
            ci.transform = Matrix4x4.identity;
            ci.subMeshIndex = 0;
            finalCombine.Add(ci);
            finalMaterials.Add(kvp.Key);
        }

        // Combine รวมทุก submesh เป็น mesh เดียว โดยไม่ merge submesh (mergeSubMeshes = false)
        Mesh finalMesh = new Mesh();
        finalMesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        finalMesh.CombineMeshes(finalCombine.ToArray(), false, true);

        GameObject newObj = new GameObject(selected[0].name + "_Combined");
        newObj.transform.position = Vector3.zero;
        newObj.AddComponent<MeshFilter>().sharedMesh = finalMesh;
        newObj.AddComponent<MeshRenderer>().sharedMaterials = finalMaterials.ToArray();

        Selection.activeGameObject = newObj;

        int totalTris = finalMesh.triangles.Length / 3;
        Debug.Log($"รวม mesh สำเร็จ: {meshRenderers.Count} ชิ้น -> 1 object, {finalMaterials.Count} materials, {totalTris} tris");
    }
}