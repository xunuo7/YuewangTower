using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Collections;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

internal static class TourModelOptimization
{
    private const int DenseMeshTriangles = 180000;
    private const int VeryDenseMeshTriangles = 500000;
    private const string ExteriorTowerSource = "Assets/Art/Models/Environments/YueWangTower/越王楼.fbx";
    private const string ExteriorTowerMesh = "越王楼主楼";

    internal static void UseSourceMeshes(IEnumerable<Transform> structures, string meshAssetPath)
    {
        foreach (var filter in structures.SelectMany(structure => structure.GetComponentsInChildren<MeshFilter>()))
        {
            if (filter.sharedMesh != null && AssetDatabase.GetAssetPath(filter.sharedMesh) != meshAssetPath) continue;
            var original = PrefabUtility.GetCorrespondingObjectFromOriginalSource(filter);
            if (original != null) filter.sharedMesh = original.sharedMesh;
        }
    }

    internal static void Bake(IEnumerable<Transform> exterior, IEnumerable<Transform> interiors, string meshAssetPath)
    {
        var mainMesh = AssetDatabase.LoadMainAssetAtPath(meshAssetPath) as Mesh;
        var stored = AssetDatabase.LoadAllAssetsAtPath(meshAssetPath).OfType<Mesh>().ToDictionary(mesh => mesh.name);
        var baked = new Dictionary<Mesh, Mesh>();
        bool assetChanged = false;

        foreach (var (structure, distanceLods) in exterior.Select(item => (item, true))
            .Concat(interiors.Select(item => (item, false))))
        {
            long originalTriangles = 0;
            long closestTriangles = 0;
            long distantTriangles = 0;
            int replaced = 0;
            foreach (var filter in structure.GetComponentsInChildren<MeshFilter>())
            {
                if (filter.GetComponent<MeshRenderer>() is not { enabled: true }) continue;
                var source = filter.sharedMesh;
                if (source == null) continue;
                int count = TriangleCount(source, 0);
                var result = source;
                if (count >= DenseMeshTriangles)
                {
                    if (!baked.TryGetValue(source, out result))
                    {
                        if (!AssetDatabase.TryGetGUIDAndLocalFileIdentifier(source, out string guid, out long id))
                            throw new InvalidOperationException($"找不到模型来源 {source.name}。");
                        string meshName = $"{source.name} ({guid[..8]}_{id})";
                        bool isMainTower = source.name == ExteriorTowerMesh && AssetDatabase.GetAssetPath(source) == ExteriorTowerSource;
                        if (isMainTower && mainMesh != null)
                            result = mainMesh;
                        else if (!stored.TryGetValue(meshName, out result))
                        {
                            Debug.Log($"[Tour Models] Baking {structure.name}/{source.name} from {count:N0} triangles.");
                            result = BakeMesh(source, count >= VeryDenseMeshTriangles ? 2 : 1, meshName, distanceLods);
                            if (mainMesh == null)
                            {
                                if (!isMainTower) throw new InvalidOperationException("应先烘焙越王楼主楼网格。");
                                AssetDatabase.CreateAsset(result, meshAssetPath);
                                mainMesh = result;
                            }
                            else AssetDatabase.AddObjectToAsset(result, meshAssetPath);
                            stored.Add(meshName, result);
                            assetChanged = true;
                        }
                        if (result.subMeshCount != source.subMeshCount || result.bounds != source.bounds
                            || TriangleCount(result, 0) >= count)
                            throw new InvalidOperationException($"优化网格与来源不匹配 {structure.name}/{source.name}。");
                        if (!distanceLods && MeshUtility.GetMeshCompression(result) == ModelImporterMeshCompression.Off)
                        {
                            MeshUtility.SetMeshCompression(result, ModelImporterMeshCompression.Low);
                            EditorUtility.SetDirty(result);
                            assetChanged = true;
                        }
                        baked.Add(source, result);
                    }
                    filter.sharedMesh = result;
                    if (PrefabUtility.IsPartOfPrefabInstance(filter))
                        PrefabUtility.RecordPrefabInstancePropertyModifications(filter);
                    replaced++;
                }
                originalTriangles += count;
                closestTriangles += TriangleCount(result, 0);
                distantTriangles += TriangleCount(result, Mathf.Max(0, result.lodCount - 1));
            }
            Debug.Log($"[Tour Models] {structure.name} | {replaced} render meshes replaced | "
                + $"{originalTriangles:N0} original → {closestTriangles:N0} near / {distantTriangles:N0} lowest LOD triangles.");
        }
        if (mainMesh == null) throw new InvalidOperationException("越王楼主楼缺少优化网格。");
        if (assetChanged) AssetDatabase.SaveAssetIfDirty(mainMesh);
    }

    private static int TriangleCount(Mesh mesh, int level)
    {
        int indices = 0;
        for (int submesh = 0; submesh < mesh.subMeshCount; submesh++)
        {
            if (mesh.GetTopology(submesh) != MeshTopology.Triangles) continue;
            indices += (int)(level > 0 ? mesh.GetLod(submesh, level).indexCount : mesh.GetIndexCount(submesh));
        }
        return indices / 3;
    }

    internal static Mesh BakeMesh(Mesh source, int level, string meshName, bool distanceLods)
    {
        var indexedLods = Object.Instantiate(source);
        MeshLodUtility.GenerateMeshLods(indexedLods, level);
        int nearLevel = Mathf.Min(level, indexedLods.lodCount - 1);
        if (nearLevel < 1)
            throw new InvalidOperationException($"无法为 {source.name} 生成减面网格。");

        using var meshData = MeshUtility.AcquireReadOnlyMeshData(indexedLods);
        var input = meshData[0];
        bool wide = input.indexFormat == IndexFormat.UInt32;
        var indices32 = wide ? input.GetIndexData<uint>() : default;
        var indices16 = wide ? default : input.GetIndexData<ushort>();
        var remap = new int[input.vertexCount];
        Array.Fill(remap, -1);
        var usedVertices = new List<int>();
        var indices = new List<int>();
        var submeshes = new SubMeshDescriptor[input.subMeshCount];
        for (int s = 0; s < submeshes.Length; s++)
        {
            var submesh = input.GetSubMesh(s);
            var lod = indexedLods.GetLod(s, nearLevel);
            int start = submesh.indexStart + (int)lod.indexStart;
            int end = start + (int)lod.indexCount;
            int outputStart = indices.Count;
            for (int i = start; i < end; i++)
            {
                int vertex = (wide ? (int)indices32[i] : indices16[i]) + submesh.baseVertex;
                if (remap[vertex] < 0)
                {
                    remap[vertex] = usedVertices.Count;
                    usedVertices.Add(vertex);
                }
                indices.Add(remap[vertex]);
            }
            submeshes[s] = new SubMeshDescriptor(outputStart, indices.Count - outputStart, submesh.topology);
        }
        var mesh = new Mesh { name = meshName };
        var targetData = Mesh.AllocateWritableMeshData(1);
        var target = targetData[0];
        target.SetVertexBufferParams(usedVertices.Count, indexedLods.GetVertexAttributes());
        for (int stream = 0; stream < input.vertexBufferCount; stream++)
        {
            int stride = input.GetVertexBufferStride(stream);
            var from = input.GetVertexData<byte>(stream);
            var to = target.GetVertexData<byte>(stream);
            for (int i = 0; i < usedVertices.Count; i++)
                NativeArray<byte>.Copy(from, usedVertices[i] * stride, to, i * stride, stride);
        }
        var format = usedVertices.Count > ushort.MaxValue ? IndexFormat.UInt32 : IndexFormat.UInt16;
        target.SetIndexBufferParams(indices.Count, format);
        if (format == IndexFormat.UInt32)
        {
            var buffer = target.GetIndexData<int>();
            for (int i = 0; i < indices.Count; i++) buffer[i] = indices[i];
        }
        else
        {
            var buffer = target.GetIndexData<ushort>();
            for (int i = 0; i < indices.Count; i++) buffer[i] = (ushort)indices[i];
        }
        target.subMeshCount = submeshes.Length;
        for (int s = 0; s < submeshes.Length; s++) target.SetSubMesh(s, submeshes[s]);
        Mesh.ApplyAndDisposeWritableMeshData(targetData, mesh);
        mesh.bounds = source.bounds;
        mesh.Optimize();
        if (distanceLods) MeshLodUtility.GenerateMeshLods(mesh, 2);
        Object.DestroyImmediate(indexedLods);
        return mesh;
    }
}
