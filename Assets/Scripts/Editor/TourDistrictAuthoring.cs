using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Unity.Collections;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using TMPro;

/// <summary>Builds and checks the outdoor tour district in the Unity editor.</summary>
public static class TourDistrictAuthoring
{
    private const string MainScenePath = "Assets/Scenes/MainScene.unity";
    private const string ArtPath = "Assets/Art/TourPreview";
    private const string MapLabelMaterialPath = ArtPath + "/TourDistrictMapLabels.mat";
    private const string MapTexturePath = ArtPath + "/TourDistrictMap.png";
    private const string GeometryPath = ArtPath + "/TourDistrictGeometry.asset";
    private const string ModelMeshPath = ArtPath + "/TourDistrictModelMeshes.asset";
    private const string GateModel = ArtPath + "/Landmarks/EntranceGate.glb";
    private const string BannerModel = ArtPath + "/Landmarks/Banner.glb";
    private const string BridgeModel = ArtPath + "/Landmarks/BridgeArch.glb";
    private const string BridgeLanternModel = ArtPath + "/Landmarks/BridgeLantern.glb";
    private const string BoundaryWallModel = ArtPath + "/Landmarks/BoundaryWall.glb";
    private const string BoundaryWallMesh = ArtPath + "/Landmarks/BoundaryWallMesh.asset";
    private const string RockPack = ArtPath + "/RockFREE";
    private const string DistrictName = "游览区地编";
    private const string BoundaryName = "游览区外围城墙";
    private const string InteriorName = "离图塔内空间";
    private const string CourtyardsName = "制陶坊与御马院";
    private const string PotteryHallName = "单层殿";
    private const string RidingHallName = "双层阁B";
    private const string TowerName = "越王楼";
    private const string TowerPlaqueName = "平面.065";
    private const string TowerShellName = "平面.208";
    private const string TowerWallGroupName = "一层门廊四面墙";
    private const string PlaqueDetailsName = "越王楼牌匾";
    private const string PlaqueFontPath = "Assets/Fonts/STXINWEI SDF.asset";
    private const string EavesSuffix = "青瓦曲檐";
    private const string EavesBeamName = "檐下梁";
    private const float Ground = 10.08f;
    private const float Plateau = 13.25f;
    private const float WaterHeight = 9.15f;
    private const float EntranceRise = 1.18f;
    private const float HillRelief = 5.2f;
    private const string LeafTree = "Assets/Standard Assets/Environment/SpeedTree/Broadleaf/Broadleaf_Mobile.spm";
    private const string PineTree = "Assets/Standard Assets/Environment/SpeedTree/Conifer/Conifer_Desktop.spm";
    private const string HorseModel = "Assets/Art/Models/Environments/YuScene/马.obj";
    private const string HorseCoat = "Assets/Art/Materials/YuScene/HORBODY.mat";
    private static readonly Vector3 Center = new(550f, 0f, 512f);
    private static readonly Vector2 MapCenter = new(6f, -9f);
    private const float MapRadius = 163f;
    private static readonly Vector2 PondCenter = new(88f, 37f);
    private static readonly Vector2 PondRadius = new(32f, 49f);
    private static readonly Vector2[] WestLoop =
    {
        new(0,-54), new(-15,-56), new(-36,-64), new(-64,-66), new(-84,-58), new(-93,-34),
        new(-88,-8), new(-75,10), new(-56,21), new(-37,25), new(-28,21)
    };
    private static readonly Vector2[] EastLoop =
    {
        new(0,-54), new(14,-56), new(34,-64), new(64,-67), new(83,-62),
        new(90,-46), new(86,-29), new(75,-24)
    };
    private static readonly Vector2[] GardenLoop =
    {
        new(-88,-8), new(-66,-17), new(-43,-19), new(-22,-16), new(0,-15),
        new(25,-16), new(46,-14), new(64,-3), new(68,13), new(58,26), new(36,29), new(28,22)
    };
    private static readonly Vector2[] EastBank =
    {
        new(107,4),new(113,4),new(121,16),new(129,34),new(125,55),new(118,73),
        new(101,89),new(82,93),new(68,85),new(61,68),new(58,49),new(61,34)
    };
    private static readonly Vector2[] Boundary =
    {
        new(-42,-147), new(36,-147), new(80,-124), new(116,-94), new(140,-54),
        new(150,-4), new(142,47), new(127,78), new(98,105), new(52,124),
        new(-19,124), new(-70,116), new(-106,88), new(-130,46), new(-142,-16),
        new(-131,-68), new(-100,-110), new(-65,-132)
    };
    private enum SurfacePattern { Ground, Paving, Stone, Wood, Tile, Water }

    [MenuItem("Tools/YuewangTower/Build Tour District")]
    public static void Build()
    {
        var scene = EditorSceneManager.OpenScene(MainScenePath);
        var groundLayer = LayerMask.NameToLayer("Ground");
        if (groundLayer < 0) throw new InvalidOperationException("缺少 Ground 层。");
        var gateModel = AssetDatabase.LoadAssetAtPath<GameObject>(GateModel);
        var bannerModel = AssetDatabase.LoadAssetAtPath<GameObject>(BannerModel);
        var bridgeModel = AssetDatabase.LoadAssetAtPath<GameObject>(BridgeModel);
        var bridgeLanternModel = AssetDatabase.LoadAssetAtPath<GameObject>(BridgeLanternModel);
        if (gateModel == null || bannerModel == null || bridgeModel == null || bridgeLanternModel == null)
            throw new InvalidOperationException("入口、旗幡、桥灯或石拱桥模型尚未导入。");
        var rockPrefabs = PrepareRockPrefabs();
        var oldDistrict = GameObject.Find(DistrictName);
        if (oldDistrict != null) UnityEngine.Object.DestroyImmediate(oldDistrict);
        var district = new GameObject(DistrictName).transform;
        var paths = Group(district, "石板主轴与环线");
        var planting = Group(district, "园景与沿岸植被");
        var buildings = GameObject.Find("Building").transform;

        var paving = Material("石灰色石板", Color.white, Finish("斑驳方砖", new(174,165,148,255), SurfacePattern.Paving));
        var stone = Material("灰白台基", Color.white, Finish("灰白页岩", new(168,160,143,255), SurfacePattern.Stone));
        var rock = Material("太湖石", Color.white, Finish("青灰层岩", new(115,117,105,255), SurfacePattern.Stone));
        var earth = Material("夯土", Color.white, Finish("赭色夯土", new(179,151,113,255)));
        var grass = Finish("灰绿苔草", new(112,119,83,255));
        var undergrowth = Finish("林下落叶与裸石", new(94,100,69,255));
        var plaster = Material("石灰抹墙", Color.white, Finish("旧石灰墙", new(177,165,138,255)));
        var board = Finish("旧木木纹", new(161,135,112,255), SurfacePattern.Wood);
        var wood = Material("旧木", new Color32(106,85,66,255), board);
        var roof = Material("青灰瓦", Color.white, Finish("手制青瓦", new(76,80,73,255), SurfacePattern.Tile));
        var water = Material("浅青水面", Color.white, Finish("疏密水纹", new(76,112,106,255), SurfacePattern.Water), .52f);
        var lotus = Material("荷叶", new Color32(95,116,68,255));
        var petal = Material("荷花与桃花", new Color32(192,143,133,255));
        var porcelain = Material("青釉陶", new Color32(125,145,126,255), null, .46f);
        var ochre = Material("陶土", new Color32(140,93,63,255));
        var lantern = Material("暖纸灯", new Color32(230,187,117,255), null, .2f);
        var terrain = GameObject.Find("Terrain").GetComponent<Terrain>();
        ShapeTerrain(terrain, grass, undergrowth);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = .0009f;
        RenderSettings.fogColor = new Color32(195,191,172,255);
        AddRoutes(paths, terrain, paving, stone, earth, groundLayer);

        var tower = buildings.Find(TowerName);
        var hall = buildings.Find(PotteryHallName);
        var ridingHall = buildings.Find(RidingHallName);
        var waterfront = buildings.Find("亭子");
        var westPavilion = buildings.Find("亭子 (1)");
        var eastPavilion = (GameObject)PrefabUtility.InstantiatePrefab(PrefabUtility.GetCorrespondingObjectFromSource(
            waterfront.gameObject), district);
        eastPavilion.name = "台基东侧亭";
        var exteriorBuildings = new[] { tower, hall, ridingHall, waterfront, westPavilion, eastPavilion.transform };
        TourModelOptimization.UseSourceMeshes(exteriorBuildings, ModelMeshPath);
        Fit(tower, new(0,67), Plateau, 52f, tower.eulerAngles.y, pitch: 0f, modelHeight: 52f);
        Fit(hall, new(-58,-29), Ground, 27f, 180f);
        Fit(ridingHall, new(64,-31), Ground, 24f, 180f);
        Fit(waterfront, new(64,36), Ground + .10f, 15f, 0f);
        Fit(westPavilion, new(-40,51), Plateau, 10f, 0f);
        Fit(eastPavilion.transform, new(40,51), Plateau, 10f, 0f);
        foreach (string name in new[] { "双层阁A", "带阳台楼", "双层阁A (1)", "双层阁B (1)", "带阳台楼 (1)" })
            buildings.Find(name).gameObject.SetActive(false);
        foreach (var structure in exteriorBuildings)
            ToneBuilding(structure);
        MoveNpc("ChinaMaster_npc", new(-62,-43));
        MoveNpc("guide_npc", new(61,-43));
        MoveBuildingChild("MemoryInscription_Pottery", new(-39,-56));
        MoveBuildingChild("MemoryInscription_Horse", new(40,-42));
        MoveBuildingChild("MemoryLamp", new(-75,-47));
        MoveBuildingChild("PrayerPattern_Repair", new(-50,-36));

        var gate = GameObject.Find("YueWangTower");
        gate.transform.SetPositionAndRotation(At(new(0,47), Plateau + 1.5f), Quaternion.identity);
        gate.transform.localScale = new Vector3(6, 4, 3);
        var rig = UnityEngine.Object.FindFirstObjectByType<PlayerControl>();
        var capsule = rig.GetComponent<CapsuleCollider>();
        float rootHeight = capsule.bounds.extents.y - (capsule.bounds.center.y - rig.transform.position.y);
        rig.transform.SetPositionAndRotation(At(new(0,-86), Ground + rootHeight + .1f), Quaternion.identity);

        Gatehouse(paths, gateModel, wood, roof, stone, lantern);
        var rockMeshes = BuildRockMeshes();
        Pond(district, bridgeModel, bridgeLanternModel, water, stone, rock, lotus, petal, rockMeshes, groundLayer);
        var courtyards = Group(district, CourtyardsName);
        Courtyards(courtyards, wood, roof, plaster, stone, ochre, porcelain);
        Fence(district, new[] { new Vector2(-5.95f,-94), new(-39,-86), new(-63,-78), new(-88,-67), new(-101,-43),
            new(-102,-14), new(-91,12), new(-68,33), new(-53,46) }, plaster, roof);
        Fence(district, new[] { new Vector2(5.95f,-94), new(39,-86), new(64,-78), new(90,-72),
            new(100,-49), new(97,-28) }, plaster, roof);
        foreach (var sign in new (string Name, Vector2 Point)[]
        {
            ("制陶坊", new(-30,-55)), ("御马院", new(31,-56)), ("临水亭", new(55,29)),
            ("楼前广场", new(-23,1)), ("越王楼", new(13,36))
        })
            Sign(paths, sign.Name, sign.Point, 2f, wood, lantern);
        for (int i = 0; i < 6; i++)
        {
            Lamp(paths, new(-7.8f,-77 + i * 14), wood, lantern);
            Lamp(paths, new(7.8f,-77 + i * 14), wood, lantern);
        }
        AxisDetails(paths, bannerModel, stone, lantern);

        PlantGardens(planting, terrain, rockPrefabs);
        AddTourBoundary(district, terrain);
        var towerRooms = BindInteriors(groundLayer, rootHeight, stone, wood, lantern);
        SetTourObjectives();
        ValidateWalkways(groundLayer, terrain);
        TourModelOptimization.Bake(exteriorBuildings, towerRooms, ModelMeshPath);
        UpdateTowerAndCourtyardDetails(buildings, courtyards, wood, lantern);
        AddMiniMap(district, buildings, gate.transform);
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[Tour] MainScene tour district and all three floor bindings saved.");
        CaptureLayout();

        void MoveBuildingChild(string name, Vector2 point)
        {
            var item = buildings.Find(name);
            item.position = At(point, item.position.y);
        }

        void MoveNpc(string id, Vector2 point)
        {
            var npc = UnityEngine.Object.FindObjectsByType<NPCInteraction>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Single(item => item.npcID == id);
            var focus = npc.cameraFocusPoint;
            var destination = At(point, npc.transform.position.y);
            if (focus != null && !focus.IsChildOf(npc.transform)) focus.position += destination - npc.transform.position;
            npc.transform.position = destination;
        }
    }

    private static Vector3 At(Vector2 point, float height) => Center + new Vector3(point.x, height, point.y);

    private static Transform Group(Transform parent, string name)
    {
        var item = new GameObject(name).transform;
        item.SetParent(parent, false);
        return item;
    }

    private static Bounds VisibleBounds(Transform item)
    {
        var renderers = item.GetComponentsInChildren<MeshRenderer>().Where(renderer => renderer.enabled).ToArray();
        var bounds = renderers.First().bounds;
        foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
        return bounds;
    }

    private static void Fit(Transform item, Vector2 point, float height, float width, float yaw, float pitch = 90f,
        float modelHeight = 0f)
    {
        item.rotation = Quaternion.Euler(pitch, yaw, 0f);
        item.localScale *= width / VisibleBounds(item).size.x;
        if (modelHeight > 0f)
        {
            var scale = item.localScale;
            scale.y *= modelHeight / VisibleBounds(item).size.y;
            item.localScale = scale;
        }
        var bounds = VisibleBounds(item);
        item.position += At(point, height) - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
    }

    private static void ToneBuilding(Transform structure)
    {
        foreach (var renderer in structure.GetComponentsInChildren<MeshRenderer>())
        {
            var materials = renderer.sharedMaterials;
            var sourceRenderer = PrefabUtility.GetCorrespondingObjectFromSource(renderer);
            var sourceMaterials = sourceRenderer != null ? sourceRenderer.sharedMaterials : materials;
            for (int slot = 0; slot < materials.Length; slot++)
            {
                var source = sourceMaterials[slot];
                if (source == null || AssetDatabase.GetAssetPath(source) == GeometryPath) continue;
                string colorProperty = source.HasProperty("baseColorFactor") ? "baseColorFactor" : "_BaseColor";
                if (!source.HasProperty(colorProperty)
                    || !AssetDatabase.TryGetGUIDAndLocalFileIdentifier(source, out string guid, out long fileId)) continue;
                string name = $"古建色调_{source.name}_{guid.Substring(0, 6)}_{fileId}";
                var material = AssetDatabase.LoadAllAssetsAtPath(GeometryPath).OfType<Material>()
                    .FirstOrDefault(item => item.name == name);
                if (material == null)
                {
                    material = new Material(source) { name = name };
                    AssetDatabase.AddObjectToAsset(material, GeometryPath);
                }
                material.SetColor(colorProperty, source.GetColor(colorProperty) * new Color(.90f,.76f,.57f,1f));
                EditorUtility.SetDirty(material);
                materials[slot] = material;
            }
            renderer.sharedMaterials = materials;
        }
    }

    private static Material Material(string name, Color color, Texture texture = null, float smoothness = .15f)
    {
        var material = AssetDatabase.LoadAllAssetsAtPath(GeometryPath).OfType<Material>().FirstOrDefault(item => item.name == name);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name };
            if (AssetDatabase.LoadMainAssetAtPath(GeometryPath) == null) AssetDatabase.CreateAsset(material, GeometryPath);
            else AssetDatabase.AddObjectToAsset(material, GeometryPath);
        }
        material.color = color;
        material.mainTexture = texture;
        material.SetFloat("_Smoothness", smoothness);
        material.enableInstancing = true;
        EditorUtility.SetDirty(material);
        return material;
    }

    private static Texture2D Finish(string name, Color32 color, SurfacePattern pattern = SurfacePattern.Ground)
    {
        const int resolution = 256;
        var texture = AssetDatabase.LoadAllAssetsAtPath(GeometryPath).OfType<Texture2D>()
            .FirstOrDefault(item => item.name == name);
        if (texture == null)
        {
            texture = new Texture2D(resolution, resolution, TextureFormat.RGB24, true)
                { name = name, wrapMode = TextureWrapMode.Repeat, anisoLevel = 8 };
            AssetDatabase.AddObjectToAsset(texture, GeometryPath);
        }
        var pixels = new Color32[resolution * resolution];
        for (int y = 0; y < resolution; y++)
        for (int x = 0; x < resolution; x++)
        {
            float u = x / (float)resolution, v = y / (float)resolution;
            float grain = Mathf.PerlinNoise(u * 65f, v * 62f);
            float clouds = Mathf.PerlinNoise(u * 7f + 13f, v * 7f);
            float shade = .83f + .24f * clouds + .076f * grain;
            if (pattern == SurfacePattern.Paving)
            {
                float row = v * 3f;
                float column = u * 3f + Mathf.Floor(row) * .333333f;
                float joint = Mathf.Min(Mathf.Abs(Mathf.Repeat(column + .5f, 1f) - .5f),
                    Mathf.Abs(Mathf.Repeat(row + .5f, 1f) - .5f));
                shade += .22f * (Mathf.PerlinNoise(Mathf.Floor(column) * .66f, Mathf.Floor(row) * .68f) - .5f);
                shade *= Mathf.Lerp(.59f, 1f, Mathf.SmoothStep(0f, 1f, (joint + (grain - .5f) * .028f) / .062f));
            }
            else if (pattern == SurfacePattern.Stone)
                shade += .18f * Mathf.PerlinNoise(u * 8f + 2f, v * 39f) - .12f;
            else if (pattern == SurfacePattern.Wood)
                shade += .46f * Mathf.PerlinNoise(u * 37f, v * 3f) - .24f;
            else if (pattern == SurfacePattern.Tile)
                shade *= .72f + .40f * Mathf.Sin(u * 16f * Mathf.PI) * Mathf.Sin(u * 16f * Mathf.PI)
                    - .16f * Mathf.Pow(Mathf.Abs(Mathf.Cos(v * 9f * Mathf.PI)), 18f);
            else if (pattern == SurfacePattern.Water)
            {
                float wave = Mathf.Sin((v * 15f + Mathf.PerlinNoise(u * 4f, v * 3f) * 1.05f) * Mathf.PI);
                shade = .91f + .15f * clouds + .24f * Mathf.Pow(Mathf.Max(0f, wave), 13f)
                    * Mathf.SmoothStep(0f, 1f, (clouds - .35f) * 3f);
            }
            pixels[y * resolution + x] = new Color32((byte)Mathf.Clamp(color.r * shade, 0f, 255f),
                (byte)Mathf.Clamp(color.g * shade, 0f, 255f), (byte)Mathf.Clamp(color.b * shade, 0f, 255f), 255);
        }
        texture.SetPixels32(pixels);
        texture.Apply();
        EditorUtility.SetDirty(texture);
        return texture;
    }

    private static float BankRadius(float angle) =>
        1f + .10f * Mathf.Sin(angle * 3f + .8f) + .075f * Mathf.Cos(angle * 5f + .9f);

    private static void ShapeTerrain(Terrain terrain, Texture2D grass, Texture2D undergrowth)
    {
        var data = terrain.terrainData;
        var origin = terrain.transform.position;
        var brushMin = new Vector2(-207f,-194f);
        var brushMax = new Vector2(220f,192f);
        var bottomLeft = At(brushMin, 0) - origin;
        var topRight = At(brushMax, 0) - origin;
        var size = data.size;
        int intervals = data.heightmapResolution - 1;
        int x0 = Mathf.FloorToInt(bottomLeft.x / size.x * intervals);
        int z0 = Mathf.FloorToInt(bottomLeft.z / size.z * intervals);
        int x1 = Mathf.CeilToInt(topRight.x / size.x * intervals);
        int z1 = Mathf.CeilToInt(topRight.z / size.z * intervals);
        var heights = data.GetHeights(x0, z0, x1 - x0 + 1, z1 - z0 + 1);
        for (int z = 0; z < heights.GetLength(0); z++)
        for (int x = 0; x < heights.GetLength(1); x++)
        {
            Vector2 p = new(origin.x + (x + x0) * size.x / intervals - Center.x,
                origin.z + (z + z0) * size.z / intervals - Center.z);
            float weight = Mathf.SmoothStep(0f, 1f, BrushMargin(p) / 35f);
            if (weight <= 0f) continue;
            var rim = new Vector2(Mathf.Abs(p.x-13f),Mathf.Abs(p.y+3f)) - new Vector2(108f,83f);
            float edge = Vector2.Max(rim,Vector2.zero).magnitude + Mathf.Min(Mathf.Max(rim.x,rim.y),0f) - 18f;
            float hillside = HillRelief * Mathf.SmoothStep(0f,1f,(edge+1f)/43f);
            var pondPoint = (p - PondCenter) / PondRadius;
            float bank = pondPoint.magnitude / BankRadius(Mathf.Atan2(pondPoint.x, pondPoint.y));
            float depth = 3.4f * Mathf.SmoothStep(0f, 1f, (1.10f - bank) * 3.5f);
            float bankGrade = Mathf.Max(RouteGrade(EastBank, p), RouteGrade(GardenLoop, p),
                1f - Mathf.SmoothStep(0,1,(Vector2.Distance(p,new(64,35))-10f)/4f));
            float terraceGrade = 1f - Mathf.SmoothStep(0f,1f,
                Mathf.Max(Mathf.Abs(p.x) - 51f, Mathf.Abs(p.y - 65f) - 23f) / 7f);
            float knolls = 3.7f * Knoll(new(45,107),31f) + 2.8f * Knoll(new(-63,98),38f)
                + 1.8f * Knoll(new(-106,65),27f) + 1.5f * Knoll(new(-116,-14),21f);
            float approach = EntranceRise * Mathf.Clamp01((-102f - p.y) / 7f)
                + 3.25f * Mathf.SmoothStep(0f,1f,(-109f - p.y) / 32f);
            float approachWeight = (1f - Mathf.SmoothStep(0f,1f,(Mathf.Abs(p.x)-7f)/13f))
                * Mathf.SmoothStep(0f,1f,(p.y+173f)/23f)
                * (1f - Mathf.SmoothStep(0f,1f,(p.y+102f)/7f));
            float land = Mathf.Lerp((knolls - depth - hillside) * (1f - Mathf.Max(bankGrade,terraceGrade)),
                -approach, approachWeight);
            float elevation = (Ground - .085f + land - origin.y) / size.y;
            heights[z,x] = Mathf.Lerp(heights[z,x], elevation, weight);

            float Knoll(Vector2 center, float radius) => 1f - Mathf.SmoothStep(0f,1f,Vector2.Distance(p, center)/radius);
        }
        data.SetHeights(x0, z0, heights);
        var lawnLayer = GardenLayer("舆图青苔园地", grass, 7f);
        var loamLayer = GardenLayer("舆图林下土", undergrowth, 11f);
        var layers = data.terrainLayers;
        int grassIndex = Array.IndexOf(layers, lawnLayer);
        int loamIndex = Array.IndexOf(layers, loamLayer);
        int alphaX = Mathf.FloorToInt(bottomLeft.x / size.x * data.alphamapWidth);
        int alphaZ = Mathf.FloorToInt(bottomLeft.z / size.z * data.alphamapHeight);
        int width = Mathf.CeilToInt(topRight.x / size.x * data.alphamapWidth) - alphaX;
        int height = Mathf.CeilToInt(topRight.z / size.z * data.alphamapHeight) - alphaZ;
        var weights = data.GetAlphamaps(alphaX, alphaZ, width, height);
        for (int z = 0; z < height; z++)
        for (int x = 0; x < width; x++)
        {
            float px = origin.x + (x + alphaX + .5f) * size.x / data.alphamapWidth - Center.x;
            float pz = origin.z + (z + alphaZ + .5f) * size.z / data.alphamapHeight - Center.z;
            float blend = Mathf.SmoothStep(0f,1f,BrushMargin(new Vector2(px,pz)) / 46f);
            float cover = Mathf.SmoothStep(.05f, .92f,
                Mathf.PerlinNoise(px*.056f+71f,pz*.050f+71f) + .30f*Mathf.PerlinNoise(px*.014f+36f,pz*.018f+28f)-.36f);
            for (int i = 0; i < layers.Length; i++)
            {
                if (i == grassIndex) weights[z,x,i] = blend * (1f - cover);
                else if (i == loamIndex) weights[z,x,i] = blend * cover;
                else if (i == 0) weights[z,x,i] = 1f - blend;
                else weights[z,x,i] = 0f;
            }
        }
        data.SetAlphamaps(alphaX, alphaZ, weights);
        terrain.Flush();
        EditorUtility.SetDirty(data);

        float BrushMargin(Vector2 p) => Mathf.Min(p.x - brushMin.x, brushMax.x - p.x, p.y - brushMin.y, brushMax.y - p.y);

        TerrainLayer GardenLayer(string name, Texture2D diffuse, float tiling)
        {
            var layer = AssetDatabase.LoadAllAssetsAtPath(GeometryPath).OfType<TerrainLayer>()
                .FirstOrDefault(item => item.name == name);
            if (layer == null)
            {
                layer = new TerrainLayer { name = name };
                AssetDatabase.AddObjectToAsset(layer, GeometryPath);
            }
            layer.diffuseTexture = diffuse;
            layer.tileSize = new Vector2(tiling, tiling);
            layer.smoothness = .03f;
            EditorUtility.SetDirty(layer);
            if (!data.terrainLayers.Contains(layer)) data.terrainLayers = data.terrainLayers.Append(layer).ToArray();
            return layer;
        }

        static float RouteGrade(Vector2[] route, Vector2 p)
        {
            float distanceSquared = float.PositiveInfinity;
            for (int i = 1; i < route.Length; i++)
            {
                var a = route[i-1];
                var direction = route[i] - a;
                float t = Mathf.Clamp01(Vector2.Dot(p-a,direction) / direction.sqrMagnitude);
                distanceSquared = Mathf.Min(distanceSquared, (p-a-t*direction).sqrMagnitude);
            }
            return 1f - Mathf.SmoothStep(0,1,(Mathf.Sqrt(distanceSquared)-5.5f)/4f);
        }
    }

    private static GameObject Solid(Transform parent, string name, PrimitiveType primitive, Vector3 position,
        Vector3 scale, Material material, bool collider = false, int layer = 0)
    {
        var item = GameObject.CreatePrimitive(primitive);
        item.name = name;
        item.transform.SetParent(parent);
        item.transform.position = position;
        item.transform.localScale = scale;
        item.GetComponent<Renderer>().sharedMaterial = material;
        if (!collider) UnityEngine.Object.DestroyImmediate(item.GetComponent<Collider>());
        item.layer = layer;
        GameObjectUtility.SetStaticEditorFlags(item, StaticEditorFlags.BatchingStatic);
        return item;
    }

    private static GameObject Block(Transform parent, string name, Vector3 position, Vector3 size,
        Material material, bool collider = false, int layer = 0) =>
        Solid(parent, name, PrimitiveType.Cube, position, size, material, collider, layer);

    private static Transform SaveMesh(Transform parent, string name, List<Vector3> vertices, List<int> triangles,
        Material material, List<Vector2> uv = null)
    {
        var piece = Group(parent, name).gameObject;
        piece.AddComponent<MeshFilter>().sharedMesh = StoreMesh(name, vertices, triangles, uv);
        piece.AddComponent<MeshRenderer>().sharedMaterial = material;
        GameObjectUtility.SetStaticEditorFlags(piece, StaticEditorFlags.BatchingStatic);
        return piece.transform;
    }

    private static Mesh StoreMesh(string name, List<Vector3> vertices, List<int> triangles, List<Vector2> uv)
    {
        var mesh = AssetDatabase.LoadAllAssetsAtPath(GeometryPath).OfType<Mesh>().FirstOrDefault(item => item.name == name);
        if (mesh == null)
        {
            mesh = new Mesh { name = name };
            AssetDatabase.AddObjectToAsset(mesh, GeometryPath);
        }
        mesh.Clear();
        mesh.SetVertices(vertices);
        mesh.SetUVs(0, uv ?? vertices.Select(v => new Vector2((v.x - Center.x) / 4f, (v.z - Center.z) / 4f)).ToList());
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        EditorUtility.SetDirty(mesh);
        return mesh;
    }

    private static void Surface(Transform parent, string name, Vector2 center, Vector2 size, float height, Material material)
    {
        var min = center - size * .5f;
        var max = center + size * .5f;
        SaveMesh(parent, name, new() { At(min,height), At(new(min.x,max.y),height), At(max,height), At(new(max.x,min.y),height) },
            new() { 0,1,2,0,2,3 }, material);
    }

    private static void AddRoutes(Transform paths, Terrain terrain, Material paving, Material stone, Material earth, int groundLayer)
    {
        Ribbon(paths, "南北石板主轴", new[] { new Vector2(0,-102), new Vector2(0,35) }, 12f, Ground, paving);
        Ribbon(paths, "山脚至入口缓坡", new[] { new Vector2(-6,-141),new(-2,-128),new(0,-118),new(0,-109) },
            8.2f, .045f, paving, terrain);
        Ribbon(paths, "制陶外环路", WestLoop, 6.3f, Ground + .015f, paving);
        Ribbon(paths, "御马院前路", EastLoop, 6.3f, Ground + .015f, paving);
        Ribbon(paths, "花园与水岸环线", GardenLoop, 6f, Ground + .018f, paving);
        Ribbon(paths, "御马院北口", new[] { new Vector2(75,-24),new(67,-16),new(58,-11) }, 4.4f, Ground + .021f, paving);
        Ribbon(paths, "制陶坊南口", new[] { new Vector2(-62,-66),new(-60,-55),new(-61,-45) }, 5.4f, Ground + .022f, paving);
        Ribbon(paths, "御马院南口", new[] { new Vector2(62,-67),new(60,-57),new(60,-50) }, 5.4f, Ground + .022f, paving);
        Ribbon(paths, "亭前小径", new[] { new Vector2(60,24),new(62,32),new(65,36) }, 5.0f, Ground + .023f, paving);
        Surface(paths, "楼前广场", new(0,16), new(58,44), Ground + .028f, paving);
        CourtyardFloor("制陶院", new(-59,-42), new[] { new Vector2(-75,-61),new(-83,-54),new(-84,-37),new(-77,-25),
            new(-65,-21),new(-42,-22),new(-36,-33),new(-36,-52),new(-46,-61) }, Ground + .008f, paving);
        CourtyardFloor("御马院夯土", new(63,-44), new[] { new Vector2(46,-58),new(39,-48),new(42,-32),new(54,-25),
            new(74,-25),new(86,-36),new(89,-47),new(81,-57),new(67,-62),new(55,-62) }, Ground + .006f, earth);
        Block(paths, "越王楼台基", At(new(0,65), (Plateau + Ground) * .5f - .1f),
            new(100, Plateau - Ground + .2f, 44), stone, true, groundLayer);
        Surface(paths, "台基石板", new(0,65), new(99.6f,43.6f), Plateau + .015f, paving);
        Steps("入口石阶", -109f, -102f, Ground - EntranceRise, Ground, 12f, 8);
        var stairSlope = Steps("楼前主台阶", 31f, 43f, Ground, Plateau, 17f, 20);
        foreach (int side in new[] { -1, 1 })
        {
            for (int i = 0; i < 8; i++)
            {
                float x = side * (10f + i * 5.4f);
                Block(paths, "台基望柱", At(new(x,43.3f), Plateau + .74f), new(.44f,1.48f,.44f), stone);
            }
            Block(paths, "台基栏板", At(new(side*29.5f,43.3f), Plateau + .55f), new(39f,.72f,.27f), stone, true);
            var rail = Block(paths, "石阶扶栏", At(new(side*8.65f,37), (Plateau + Ground) * .5f + .67f),
                new(.4f,.68f,12.5f), stone, true);
            rail.transform.rotation = stairSlope;
        }
        var medallion = Group(paths, "广场石刻");
        medallion.position = At(new(0,17), Ground + .041f);
        for (int ring = 0; ring < 3; ring++)
        {
            float radius = 3.1f + ring * .47f;
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            for (int i = 0; i <= 64; i++)
            {
                float angle = i * (2f * Mathf.PI / 64);
                Vector3 direction = new(Mathf.Sin(angle),0f,Mathf.Cos(angle));
                vertices.Add(direction * radius);
                vertices.Add(direction * (radius + .07f));
                if (i > 0) triangles.AddRange(new[] { i*2-2,i*2-1,i*2,i*2-1,i*2+1,i*2 });
            }
            SaveMesh(medallion, $"石刻圆纹{ring}", vertices, triangles, stone);
        }

        Quaternion Steps(string name, float start, float end, float bottom, float top, float width, int count)
        {
            var stairs = Group(paths, name);
            float length = end - start;
            float rise = top - bottom;
            for (int i = 0; i < count; i++)
            {
                float height = rise * (i+1) / count;
                float z = start + (i+.5f) * length / count;
                Block(stairs, "石阶踏步", At(new(0,z),bottom+height*.5f),new(width,height,length/count+.01f),stone);
            }
            var walk = Block(stairs,"石阶行走面",At(new(0,(start+end)*.5f),(bottom+top)*.5f-.07f),
                new(width,.14f,Mathf.Sqrt(length*length+rise*rise)+.21f),stone,true,groundLayer);
            walk.transform.rotation = Quaternion.Euler(-Mathf.Atan2(rise,length)*Mathf.Rad2Deg,0f,0f);
            walk.GetComponent<Renderer>().enabled = false;
            return walk.transform.rotation;
        }

        void CourtyardFloor(string name, Vector2 center, Vector2[] perimeter, float height, Material floor)
        {
            var vertices = perimeter.Select(point => At(point, height)).Prepend(At(center, height)).ToList();
            var triangles = new List<int>();
            for (int i = 0; i < perimeter.Length; i++)
                triangles.AddRange(new[] { 0, i + 1, (i + 1) % perimeter.Length + 1 });
            SaveMesh(paths, name, vertices, triangles, floor);
        }
    }

    private static void Ribbon(Transform parent, string name, Vector2[] knots, float width, float height, Material material,
        Terrain terrain = null)
    {
        var points = new List<Vector2>();
        for (int segment = 0; segment < knots.Length - 1; segment++)
        {
            Vector2 a = knots[Mathf.Max(0, segment - 1)], b = knots[segment];
            Vector2 c = knots[segment + 1], d = knots[Mathf.Min(knots.Length - 1, segment + 2)];
            for (int step = 0; step < 12; step++)
            {
                float t = step / 12f;
                points.Add(.5f * (2f*b + (c-a)*t + (2f*a-5f*b+4f*c-d)*t*t + (3f*b-a-3f*c+d)*t*t*t));
            }
        }
        points.Add(knots.Last());
        var vertices = new List<Vector3>();
        var triangles = new List<int>();
        for (int i = 0; i < points.Count; i++)
        {
            Vector2 direction = (points[Mathf.Min(i + 1, points.Count - 1)] - points[Mathf.Max(i - 1, 0)]).normalized;
            var side = new Vector2(direction.y, -direction.x) * (width * .5f);
            var left = At(points[i] - side, height);
            var right = At(points[i] + side, height);
            if (terrain != null)
            {
                left.y += terrain.SampleHeight(left) + terrain.transform.position.y;
                right.y += terrain.SampleHeight(right) + terrain.transform.position.y;
            }
            vertices.Add(left);
            vertices.Add(right);
            if (i > 0)
            {
                int n = i * 2;
                triangles.AddRange(new[] { n-2,n,n-1,n-1,n,n+1 });
            }
        }
        SaveMesh(parent, name, vertices, triangles, material);
    }

    private static void Fence(Transform parent, Vector2[] points, Material material, Material coping = null)
    {
        bool masonry = coping != null;
        for (int i = 1; i < points.Length; i++)
        {
            Vector2 a = points[i-1], b = points[i];
            Vector2 difference = b-a;
            int sections = Mathf.CeilToInt(difference.magnitude / (masonry ? 8f : 3.5f));
            for (int j = i == 1 ? 0 : 1; j <= sections; j++)
                Block(parent, masonry ? "院墙柱" : "围栏柱", At(Vector2.Lerp(a,b,j/(float)sections), Ground+.68f),
                    masonry ? new Vector3(.57f,1.7f,.57f) : new Vector3(.19f,1.36f,.19f), material);
            foreach (float level in masonry ? new[] { .68f, 1.43f } : new[] { .45f, .94f })
            {
                bool cap = masonry && level > 1f;
                var beam = Block(parent, masonry ? cap ? "墙头压瓦" : "石灰围墙" : "木栏杆", At((a+b)*.5f,Ground+level),
                    new Vector3(masonry ? cap ? .66f : .43f : .14f, masonry && !cap ? 1.43f : .16f, difference.magnitude),
                    cap ? coping : material, !cap);
                beam.transform.rotation = Quaternion.LookRotation(new Vector3(difference.x,0f,difference.y));
            }
        }
    }

    private static Transform PlaceLandmark(GameObject prefab, Transform parent, string name, Vector3 position,
        Vector3 dimensions, float yaw)
    {
        var item = ((GameObject)PrefabUtility.InstantiatePrefab(prefab, parent)).transform;
        item.name = name;
        item.rotation = Quaternion.identity;
        var renderers = item.GetComponentsInChildren<Renderer>();
        Vector3 size = BoundsOfRenderers().size;
        item.localScale = Vector3.Scale(item.localScale, new Vector3(dimensions.x / size.x, dimensions.y / size.y, dimensions.z / size.z));
        item.rotation = Quaternion.Euler(0f, yaw, 0f);
        Bounds bounds = BoundsOfRenderers();
        item.position += position - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
        return item;

        Bounds BoundsOfRenderers()
        {
            var bounds = renderers[0].bounds;
            foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
            return bounds;
        }
    }

    [MenuItem("Tools/YuewangTower/Update Tour Boundary")]
    public static void RefreshTourBoundary()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (Application.isBatchMode && scene.path != MainScenePath) scene = EditorSceneManager.OpenScene(MainScenePath);
        if (scene.path != MainScenePath) throw new InvalidOperationException("请先打开 MainScene。");
        var district = GameObject.Find(DistrictName).transform;
        var terrain = GameObject.Find("Terrain").GetComponent<Terrain>();
        AddTourBoundary(district, terrain);
        BakeMiniMapTexture(At(MapCenter, 0f));
        var map = new SerializedObject(district.GetComponentInChildren<TourDistrictMap>(true));
        map.FindProperty("worldRadius").floatValue = MapRadius;
        map.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    private static void AddTourBoundary(Transform district, Terrain terrain)
    {
        const float wallHeight = 8.8f;
        const float wallDepth = 3.2f;
        const float buriedCollision = .9f;
        const float collisionHeight = 10.6f;
        const float maxSectionLength = 13f;
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(BoundaryWallModel);
        if (prefab == null) throw new InvalidOperationException("城墙 GLB 尚未导入。");
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(BoundaryWallMesh);
        if (mesh == null)
        {
            var source = prefab.GetComponentInChildren<MeshFilter>().sharedMesh;
            mesh = TourModelOptimization.BakeMesh(source, 2, BoundaryName, true);
            AssetDatabase.CreateAsset(mesh, BoundaryWallMesh);
        }

        var oldBoundary = district.Find(BoundaryName);
        if (oldBoundary != null) UnityEngine.Object.DestroyImmediate(oldBoundary.gameObject);
        var boundary = Group(district, BoundaryName);
        var probes = new List<(BoxCollider Collider, Vector3 Start, Vector3 End, Vector3 Normal)>();
        for (int i = 0; i < Boundary.Length; i++)
        {
            Vector2 a = Boundary[i];
            Vector2 b = Boundary[(i + 1) % Boundary.Length];
            int count = Mathf.CeilToInt(Vector2.Distance(a, b) / maxSectionLength);
            for (int section = 0; section < count; section++)
            {
                var start = GroundPoint(Vector2.Lerp(a, b, section / (float)count));
                var end = GroundPoint(Vector2.Lerp(a, b, (section + 1f) / count));
                Vector3 center = (start + end) * .5f;
                float midHeight = terrain.SampleHeight(center) + terrain.transform.position.y;
                Vector3 basePoint = center - Vector3.up * (Mathf.Max(0f, center.y - midHeight) + .45f);
                Vector3 direction = (end - start).normalized;
                Vector3 normal = Vector3.Cross(direction, Vector3.up).normalized;
                float length = Vector3.Distance(start, end);
                var wall = PlaceLandmark(prefab, boundary, $"城墙 {probes.Count + 1:00}", basePoint,
                    new(length + .85f, wallHeight, wallDepth), 0f);
                var localBase = wall.InverseTransformPoint(basePoint);
                wall.rotation = Quaternion.LookRotation(normal, Vector3.Cross(normal, direction));
                wall.position += basePoint - wall.TransformPoint(localBase);

                var filter = wall.GetComponentInChildren<MeshFilter>();
                filter.sharedMesh = mesh;
                PrefabUtility.RecordPrefabInstancePropertyModifications(filter);
                var collider = wall.gameObject.AddComponent<BoxCollider>();
                Vector3 scale = wall.lossyScale;
                collider.center = localBase + Vector3.up * ((collisionHeight - buriedCollision) * .5f / scale.y);
                collider.size = new Vector3((length + 1.8f) / scale.x,
                    (collisionHeight + buriedCollision) / scale.y, wallDepth / scale.z);
                probes.Add((collider, start, end, normal));
            }
        }

        Physics.SyncTransforms();
        float jumpSpeed = UnityEngine.Object.FindFirstObjectByType<PlayerControl>().jumpForce;
        float jumpHeight = jumpSpeed * jumpSpeed / (-2f * Physics.gravity.y);
        foreach (var (collider, start, end, normal) in probes)
        foreach (var point in new[] { start, (start + end) * .5f, end })
        {
            Vector3 inside = point + normal * 5f;
            if (!collider.Raycast(new Ray(inside + Vector3.up * 2f, -normal), out _, 10f))
                throw new InvalidOperationException($"城墙碰撞在 {collider.name} 有断点。");
            inside.y = terrain.SampleHeight(inside) + terrain.transform.position.y + jumpHeight;
            if (!Physics.RaycastAll(inside, -normal, 10f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                    .Any(hit => hit.transform.IsChildOf(boundary)))
                throw new InvalidOperationException($"可从 {collider.name} 附近跳出游览区。");
        }
        CheckLandmark(boundary);
        Debug.Log($"[Tour] Closed boundary built and collision checked at {probes.Count} sections, including joints and jump height.");

        Vector3 GroundPoint(Vector2 point)
        {
            var world = At(point, 0f);
            world.y = terrain.SampleHeight(world) + terrain.transform.position.y;
            return world;
        }
    }

    private static void CheckLandmark(Transform item)
    {
        var renderers = item.GetComponentsInChildren<Renderer>();
        var materials = renderers.SelectMany(renderer => renderer.sharedMaterials).Distinct().ToArray();
        if (materials.Length == 0)
            throw new InvalidOperationException($"地标模型没有可渲染材质：{item.name}。");
        foreach (var renderer in renderers)
        {
            var mesh = renderer is SkinnedMeshRenderer skinned ? skinned.sharedMesh : renderer.GetComponent<MeshFilter>()?.sharedMesh;
            if (mesh == null)
                throw new InvalidOperationException($"地标网格缺失：{item.name}/{renderer.name}。");
            if (renderer.sharedMaterials.Any(material => material == null || material.shader == null
                    || !material.shader.isSupported || material.shader.name == "Hidden/InternalErrorShader"))
                throw new InvalidOperationException($"地标材质缺失或不支持：{item.name}/{renderer.name}。"
                    + string.Join(", ", renderer.sharedMaterials.Select(m => m == null ? "无材质" : $"{m.name}/{m.shader?.name}")));
        }
        Debug.Log($"[Tour Landmarks] {item.name}: {renderers.Length} renderers, {materials.Length} materials.");
    }

    private static GameObject[] PrepareRockPrefabs()
    {
        var lit = Shader.Find("Universal Render Pipeline/Lit");
        var slate = new Color(.74f,.79f,.77f,1);
        return new[] { 2, 4, 6 }.Select(index =>
        {
            string prefabPath = $"{RockPack}/LODGroups/rock{index}_LOD0.prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            var material = AssetDatabase.LoadAssetAtPath<Material>($"{RockPack}/Materials/rock{index}_Albedo.mat");
            var albedo = AssetDatabase.LoadAssetAtPath<Texture2D>($"{RockPack}/Textures/rock{index}_Albedo.png");
            var normal = AssetDatabase.LoadAssetAtPath<Texture2D>($"{RockPack}/Textures/rock{index}_Normal.png");
            var occlusion = AssetDatabase.LoadAssetAtPath<Texture2D>($"{RockPack}/Textures/rock{index}_Occlusion.png");
            if (prefab == null || material == null || albedo == null || normal == null || occlusion == null || lit == null)
                throw new InvalidOperationException($"RockFREE rock{index} 的 URP 渲染资源不完整。");
            if (material.shader != lit || material.GetColor("_BaseColor") != slate)
            {
                material.shader = lit;
                material.SetColor("_BaseColor", slate);
                material.SetTexture("_BaseMap", albedo);
                material.SetTexture("_BumpMap", normal);
                material.SetTexture("_OcclusionMap", occlusion);
                material.SetTexture("_MetallicGlossMap", null);
                material.SetFloat("_Metallic", .02f);
                material.SetFloat("_Smoothness", .19f);
                material.EnableKeyword("_NORMALMAP");
                material.EnableKeyword("_OCCLUSIONMAP");
                material.DisableKeyword("_METALLICGLOSSMAP");
                EditorUtility.SetDirty(material);
                AssetDatabase.SaveAssetIfDirty(material);
            }
            if (prefab.GetComponent<LODGroup>().lodCount != 3 || prefab.GetComponentsInChildren<MeshRenderer>().Any(renderer =>
                    renderer.sharedMaterial != material || renderer.GetComponent<MeshFilter>().sharedMesh == null))
            {
                var contents = PrefabUtility.LoadPrefabContents(prefabPath);
                try
                {
                    var group = contents.GetComponent<LODGroup>();
                    var levels = group.GetLODs();
                    foreach (var renderer in levels.Skip(3).SelectMany(level => level.renderers))
                        UnityEngine.Object.DestroyImmediate(renderer.gameObject);
                    Array.Resize(ref levels, 3);
                    for (int level = 0; level < levels.Length; level++)
                    {
                        var mesh = AssetDatabase.LoadAllAssetsAtPath($"{RockPack}/mesh/rock{index}_LOD{level}.fbx")
                            .OfType<Mesh>().Single();
                        foreach (var renderer in levels[level].renderers)
                        {
                            renderer.sharedMaterial = material;
                            renderer.GetComponent<MeshFilter>().sharedMesh = mesh;
                        }
                    }
                    levels[2].screenRelativeTransitionHeight = .018f;
                    group.SetLODs(levels);
                    group.RecalculateBounds();
                    PrefabUtility.SaveAsPrefabAsset(contents, prefabPath);
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(contents);
                }
                prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            }
            return prefab;
        }).ToArray();
    }

    private static void Gatehouse(Transform parent, GameObject prefab, Material wood, Material roof, Material stone, Material paper)
    {
        var gate = PlaceLandmark(prefab, parent, "游览区入口 牌楼", At(new(0,-94),Ground),
            new(5.75f,8.6f,17.9f), 90f);
        foreach (var renderer in gate.GetComponentsInChildren<Renderer>())
        {
            var materials = renderer.sharedMaterials;
            for (int i = 0; i < materials.Length; i++)
            {
                string name = materials[i].name;
                if (name.StartsWith("wapian", StringComparison.Ordinal) || name.StartsWith("Roof_material", StringComparison.Ordinal)
                    || name.StartsWith("wuding", StringComparison.Ordinal))
                    materials[i] = roof;
            }
            renderer.sharedMaterials = materials;
        }
        foreach (var pillar in gate.GetComponentsInChildren<MeshFilter>().Where(part => part.name is "Cube.001" or "Cube.002"))
        {
            var collision = pillar.gameObject.AddComponent<BoxCollider>();
            collision.center = pillar.sharedMesh.bounds.center;
            collision.size = pillar.sharedMesh.bounds.size;
            var bounds = pillar.GetComponent<MeshRenderer>().bounds;
            Block(parent, "入口柱础", new Vector3(bounds.center.x,Ground+.23f,bounds.center.z),
                new Vector3(bounds.size.x+.48f,.46f,bounds.size.z+.48f),stone,true);
        }
        Sign(parent, "入口", new(0,-97.05f), 5.82f, wood, paper, false);
        CheckLandmark(gate);
    }

    private static void TileRoof(Transform parent, string name, Vector2 center, float eaves, Vector2 size, float rise,
        Material tile, Material wood)
    {
        var group = Group(parent, name);
        var vertices = new List<Vector3>();
        var triangles = new List<int>();
        var uv = new List<Vector2>();
        for (int row = 0; row <= 10; row++)
        for (int col = 0; col <= 16; col++)
        {
            float u = col / 16f, v = row / 10f;
            float overhang = Mathf.Pow(Mathf.Abs(2f * u - 1f), 5f);
            float height = eaves + rise * Mathf.Pow(1f - Mathf.Abs(2f * v - 1f), 1.55f) + rise * overhang * .29f;
            vertices.Add(At(center + (new Vector2(u,v) - Vector2.one*.5f) * size, height));
            uv.Add(new Vector2(u * size.x / 3f, v * size.y / 3f));
            if (row == 0 || col == 0) continue;
            int index = row * 17 + col;
            triangles.AddRange(new[] {index-18,index-1,index-17,index-17,index-1,index});
        }
        SaveMesh(group, name, vertices, triangles, tile, uv);
        Block(group, "屋脊", At(center,eaves+rise),new(size.x*.99f,.23f,.22f),tile);
        Block(group, EavesBeamName, At(center,eaves-.14f),new(size.x*.91f,.37f,size.y*.71f),wood);
    }

    [MenuItem("Tools/YuewangTower/Update Tower and Courtyard Details")]
    public static void RefreshTowerAndCourtyardDetails()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (Application.isBatchMode && scene.path != MainScenePath) scene = EditorSceneManager.OpenScene(MainScenePath);
        if (scene.path != MainScenePath)
            throw new InvalidOperationException("请先打开 MainScene。");

        var materials = AssetDatabase.LoadAllAssetsAtPath(GeometryPath).OfType<Material>().ToArray();
        UpdateTowerAndCourtyardDetails(GameObject.Find("Building").transform, GameObject.Find(DistrictName).transform.Find(CourtyardsName),
            materials.Single(item => item.name == "旧木"), materials.Single(item => item.name == "暖纸灯"));
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    private static void UpdateTowerAndCourtyardDetails(Transform buildings, Transform courtyards, Material wood, Material trim)
    {
        foreach (string name in new[] { PotteryHallName, RidingHallName })
            AddMeshCollision(buildings.Find(name).GetComponentInChildren<MeshFilter>());

        var kilnYard = courtyards.Find("制陶作坊");
        var ridingYard = courtyards.Find("御马院");
        foreach (var shed in new[] { kilnYard.Find("陶器棚"), kilnYard.Find("晒坯棚"),
                     ridingYard.Find("马厩"), ridingYard.Find("马具棚") })
        {
            string roofName = shed.name + EavesSuffix;
            Transform roof = shed.Find(roofName);
            AddMeshCollision(roof.Find(roofName).GetComponent<MeshFilter>());
            var beam = roof.Find(EavesBeamName);
            if (!beam.TryGetComponent<BoxCollider>(out _)) beam.gameObject.AddComponent<BoxCollider>();
        }
        AddMeshCollision(kilnYard.Find("柴烧馒头窑/砖砌窑身").GetComponent<MeshFilter>());
        foreach (Transform post in ridingYard)
        {
            if (post.name == "围栏柱" && !post.TryGetComponent<BoxCollider>(out _))
                post.gameObject.AddComponent<BoxCollider>();
        }

        var tower = buildings.Find(TowerName);
        AddTowerEntranceWalls(tower);
        var plaque = tower.Find(TowerPlaqueName);
        var plaqueSurface = plaque.GetComponent<MeshRenderer>();
        plaqueSurface.sharedMaterial = wood;
        PrefabUtility.RecordPrefabInstancePropertyModifications(plaqueSurface);
        using var data = MeshUtility.AcquireReadOnlyMeshData(plaque.GetComponent<MeshFilter>().sharedMesh);
        using var vertices = new NativeArray<Vector3>(data[0].vertexCount, Allocator.Temp);
        data[0].GetVertices(vertices);
        Vector3 a = plaque.TransformPoint(vertices[0]);
        Vector3 b = plaque.TransformPoint(vertices[1]);
        Vector3 c = plaque.TransformPoint(vertices[2]);
        Vector3 outward = Vector3.Cross(b - a, c - a).normalized;
        if (Vector3.Dot(outward, At(new(0,25), Ground) - a) < 0f) outward = -outward;
        Quaternion rotation = Quaternion.LookRotation(-outward);
        Quaternion inverse = Quaternion.Inverse(rotation);
        var faceBounds = new Bounds(inverse * a, Vector3.zero);
        foreach (Vector3 vertex in vertices) faceBounds.Encapsulate(inverse * plaque.TransformPoint(vertex));
        Vector3 center = rotation * faceBounds.center;
        float width = faceBounds.size.x;
        float height = faceBounds.size.y;

        var details = plaque.Find(PlaqueDetailsName);
        if (details == null)
        {
            // Build the lettering and rim at world scale before attaching them to the imported plane.
            details = new GameObject(PlaqueDetailsName).transform;
            details.SetPositionAndRotation(center, rotation);
            float rim = height * .045f;
            foreach (int side in new[] { -1, 1 })
            {
                AddRim("横框", new(0f, side * (height-rim)*.5f, -.03f), new(width, rim, .095f));
                AddRim("竖框", new(side * (width-rim)*.5f, 0f, -.03f), new(rim, height-2f*rim, .095f));
            }

            var label = new GameObject("越王楼", typeof(RectTransform)).AddComponent<TextMeshPro>();
            label.transform.SetParent(details, false);
            label.transform.localPosition = Vector3.back * .055f;
            label.rectTransform.sizeDelta = new Vector2(width * .92f, height * .86f);
            label.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(PlaqueFontPath);
            label.fontSize = height * 7.6f;
            label.fontStyle = FontStyles.Bold;
            label.alignment = TextAlignmentOptions.Center;
            label.color = new Color32(244,205,119,255);
            label.text = "越王楼";
            details.SetParent(plaque, true);

            void AddRim(string name, Vector3 offset, Vector3 size)
            {
                var piece = Block(details, name, details.TransformPoint(offset), size, trim);
                piece.transform.localRotation = Quaternion.identity;
            }
        }

        string preview = Environment.GetEnvironmentVariable("YUEWANG_TOUR_PLAQUE");
        if (!string.IsNullOrEmpty(preview))
        {
            Vector3 offset = outward * 15f - Vector3.up * 4f;
            const int previewWidth = 1200;
            const int previewHeight = 650;
            float size = Mathf.Max(height * 1.7f, width * previewHeight / previewWidth * .64f);
            var image = RenderImage(center + offset, Quaternion.LookRotation(-offset), size, previewWidth, previewHeight);
            File.WriteAllBytes(preview, image.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(image);
        }
        Debug.Log($"[Tour] {TowerName}/{TowerPlaqueName} and entrance walls checked. Courtyard collision installed.");

        static void AddMeshCollision(MeshFilter surface)
        {
            if (!surface.TryGetComponent<MeshCollider>(out var collision))
                collision = surface.gameObject.AddComponent<MeshCollider>();
            collision.sharedMesh = surface.sharedMesh;
            if (PrefabUtility.IsPartOfPrefabInstance(surface))
                PrefabUtility.RecordPrefabInstancePropertyModifications(collision);
        }
    }

    private static void AddTowerEntranceWalls(Transform tower)
    {
        if (tower.Find(TowerWallGroupName) != null) return;

        // 平面.208 的墙线和门洞，以下坐标以越王楼模型根物体为基准。
        const float east = -29.586f;
        const float west = -21.111f;
        const float north = -4.912f;
        const float south = 4.464f;
        const float bottom = 15.08f;
        const float top = 20.49f;
        const float doorEast = -27.521f;
        const float doorWest = -23.237f;
        const float doorHead = 18.378f;
        const float half = .09f;

        var material = tower.Find(TowerShellName).GetComponent<MeshRenderer>().sharedMaterial;
        var walls = Group(tower, TowerWallGroupName);
        Wall(walls, "东墙", east-half, east+half, bottom, top, north-half, south+half);
        Wall(walls, "西墙", west-half, west+half, bottom, top, north-half, south+half);
        Wall(walls, "后墙", east-half, west+half, bottom, top, north-half, north+half);
        var front = Group(walls, "大门正墙");
        Wall(front, "东门旁墙", east-half, doorEast, bottom, top, south-half, south+half);
        Wall(front, "西门旁墙", doorWest, west+half, bottom, top, south-half, south+half);
        Wall(front, "门楣墙", doorEast, doorWest, doorHead, top, south-half, south+half);

        void Wall(Transform parent, string name, float x0, float x1, float y0, float y1, float z0, float z1)
        {
            Vector3 min = new(x0, y0, z0);
            Vector3 max = new(x1, y1, z1);
            var block = Block(parent, name, parent.TransformPoint((min+max)*.5f), max-min, material, true);
            block.transform.localRotation = Quaternion.identity;
        }
    }

    private static void Lamp(Transform parent, Vector2 point, Material wood, Material paper)
    {
        Block(parent, "灯杆", At(point, Ground+1.23f), new(.18f,2.46f,.18f), wood);
        Block(parent, "灯架", At(point, Ground+2.47f), new(.83f,.12f,.54f), wood);
        Solid(parent, "檐灯", PrimitiveType.Cylinder, At(point, Ground+2.18f), new(.48f,.29f,.48f), paper);
    }

    private static void AxisDetails(Transform paths, GameObject prefab, Material stone, Material paper)
    {
        var banners = Group(paths, "主轴旗幡");
        foreach (int side in new[] { -1, 1 })
        {
            foreach (float z in new[] { -72f, -42f, -19f })
            {
                var point = new Vector2(side*7.4f,z);
                Block(banners,"旗幡石座",At(point,Ground+.20f),new(.68f,.40f,.68f),stone);
                PlaceLandmark(prefab, banners, "中轴旗幡", At(point,Ground+.36f), new(2.15f,7.1f,.31f), side*10f);
            }
            PlaceLandmark(prefab, banners, "台基旗幡", At(new(side*31.4f,45.7f),Plateau), new(2.55f,8.3f,.36f), side*8f);
            foreach (float z in new[] { 5f, 29f })
            {
                var p = new Vector2(side*(z < 20f ? 23f : 17f),z);
                Block(paths,"石灯台座",At(p,Ground+.16f),new(1.12f,.32f,1.12f),stone);
                Block(paths,"石灯柱",At(p,Ground+.81f),new(.36f,1.44f,.36f),stone);
                Block(paths,"石灯龛",At(p,Ground+1.66f),new(.56f,.58f,.56f),paper);
                for (int x = -1; x <= 1; x += 2)
                for (int y = -1; y <= 1; y += 2)
                    Block(paths,"石灯龛框",At(p + new Vector2(x*.30f,y*.30f),Ground+1.66f),new(.13f,.67f,.13f),stone);
                var cap = Block(paths,"石灯盖",At(p,Ground+2.05f),new(.86f,.24f,.86f),stone);
                cap.transform.rotation = Quaternion.Euler(0,45f,0);
            }
        }
        CheckLandmark(banners);
    }

    private static void Sign(Transform parent, string title, Vector2 point, float height,
        Material wood, Material paper, bool post = true)
    {
        if (post)
            Block(parent, "木牌立柱", At(point, Ground + height*.54f), new Vector3(.21f,height*1.08f,.21f), wood);
        var sign = Block(parent, title + "路牌", At(point, Ground+height), new Vector3(3.2f,.74f,.18f), paper);
        var label = new GameObject(title, typeof(RectTransform)).AddComponent<TextMeshPro>();
        label.transform.SetParent(parent);
        label.transform.SetPositionAndRotation(sign.transform.position - Vector3.forward*.105f, Quaternion.identity);
        label.rectTransform.sizeDelta = new Vector2(3.12f,.7f);
        label.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/SIMSUN SDF.asset");
        label.fontSize = 4.8f;
        label.alignment = TextAlignmentOptions.Center;
        label.color = new Color32(74,49,35,255);
        label.text = title;
    }

    private static void Courtyards(Transform parent, Material wood, Material roof, Material plaster, Material stone,
        Material ochre, Material porcelain)
    {
        var kilnYard = Group(parent, "制陶作坊");
        var ridingYard = Group(parent, "御马院");
        var kiln = new Vector2(-78f,-37f);
        // Kiln rings narrow into a chimney, with a recessed firing mouth on the south side.
        var kilnBody = Group(kilnYard, "柴烧馒头窑");
        float[] radii = { 3.6f, 3.75f, 3.25f, 2.15f, 1.06f, .85f, .84f };
        float[] heights = { 0f, 1.32f, 2.7f, 3.9f, 4.7f, 6.2f, 6.5f };
        var vertices = new List<Vector3>();
        var triangles = new List<int>();
        var uv = new List<Vector2>();
        for (int y = 0; y < heights.Length; y++)
        for (int i = 0; i <= 24; i++)
        {
            float angle = i * Mathf.PI / 12f;
            vertices.Add(At(kiln + new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) * radii[y], Ground + heights[y]));
            uv.Add(new Vector2(i / 4f, heights[y] * .8f));
            if (i == 0 || y == 0 || y <= 2 && i >= 11 && i <= 14) continue;
            int index = y * 25 + i;
            triangles.AddRange(new[] { index-26,index-25,index-1,index-1,index-25,index });
        }
        SaveMesh(kilnBody, "砖砌窑身", vertices, triangles, plaster, uv);
        Block(kilnBody, "窑口内壁", At(kiln + new Vector2(0,-1.95f), Ground+1.2f), new(3.2f,2.4f,.35f), wood);
        Block(kilnBody, "窑基", At(kiln, Ground+.07f), new(8f,.14f,8f), stone);

        Shed(kilnYard, "陶器棚", new(-43,-31), new(13,8));
        Shed(kilnYard, "晒坯棚", new(-77,-51), new(8,6));
        Shed(ridingYard, "马厩", new(76,-29), new(15,7));
        Shed(ridingYard, "马具棚", new(83,-46), new(8,6));
        var horse = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(HorseModel), ridingYard);
        horse.name = "马厩旁的马";
        horse.GetComponentInChildren<MeshRenderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(HorseCoat);
        Fit(horse.transform, new(74,-39), Ground, 3.85f, 123f, pitch: 0f);
        Fence(ridingYard, new[] { new Vector2(42,-30),new(41,-47),new(46,-58),new(54,-60) }, wood);
        Fence(ridingYard, new[] { new Vector2(66,-60),new(78,-58),new(85,-51),new(86,-37) }, wood);

        for (int row = 0; row < 3; row++)
        {
            var table = new Vector2(-45f - row * 8f, -48f - row * 2.5f);
            Block(kilnYard, "晾坯案", At(table,Ground+.98f), new(4f,.18f,1.3f), wood);
            foreach (int side in new[] { -1, 1 })
                Block(kilnYard, "晾坯案脚", At(table+new Vector2(side*1.45f,0f),Ground+.46f), new(.22f,.92f,1.02f), wood);
            for (int i = 0; i < 5; i++)
            {
                var at = table + new Vector2((i-2)*.74f, .08f);
                float height = .48f + (i % 3) * .12f;
                var finish = (row + i) % 3 == 0 ? porcelain : ochre;
                Solid(kilnYard,"陶罐",PrimitiveType.Sphere,At(at,Ground+1.08f+height*.36f),new(.60f,height,.60f),finish);
                Solid(kilnYard,"陶罐口沿",PrimitiveType.Cylinder,At(at,Ground+1.08f+height*.78f),new(.30f,.055f,.30f),finish);
            }
        }

        Block(ridingYard, "靶架", At(new(51,-34),Ground+1.20f), new(.19f,2.4f,.39f), wood);
        var target = Solid(ridingYard, "练习靶", PrimitiveType.Cylinder, At(new(51,-34.2f),Ground+2.2f), new(2.0f,.115f,2.0f), ochre);
        target.transform.rotation = Quaternion.Euler(90f,0f,0f);
        var targetFace = Solid(ridingYard, "靶心", PrimitiveType.Cylinder, At(new(51,-34.33f),Ground+2.2f), new(.77f,.028f,.77f), plaster);
        targetFace.transform.rotation = target.transform.rotation;

        void Shed(Transform yard, string name, Vector2 p, Vector2 size)
        {
            Transform shed = Group(yard, name);
            foreach (int x in new[] { -1, 1 })
            foreach (int z in new[] { -1, 1 })
            {
                var pillar = p + new Vector2(x * (size.x * .5f - .62f), z * (size.y * .5f - .75f));
                Block(shed, "木柱石脚", At(pillar,Ground+.19f), new(.62f,.38f,.62f), stone);
                Block(shed, "木柱", At(pillar,Ground+1.92f), new(.31f,3.64f,.31f), wood, true);
            }
            TileRoof(shed, name + EavesSuffix, p, Ground+3.78f, size, 1.18f, roof, wood);
        }
    }

    private static void PlantGardens(Transform parent, Terrain terrain, GameObject[] rockPrefabs)
    {
        var broadleaf = AssetDatabase.LoadAssetAtPath<GameObject>(LeafTree);
        var conifer = AssetDatabase.LoadAssetAtPath<GameObject>(PineTree);
        var random = new System.Random(233);
        var zones = new (Vector2 Center, Vector2 Spread, int Count)[]
        {
            (new(-114,-68),new(10,25),14), (new(-117,-22),new(12,25),20),
            (new(-95,33),new(17,17),16), (new(-66,67),new(15,20),16),
            (new(-59,98),new(34,16),26), (new(28,107),new(32,14),28),
            (new(67,103),new(14,13),15), (new(137,64),new(7,17),12),
            (new(-30,-28),new(7,9),8), (new(27,-33),new(7,12),9),
            (new(-54,4),new(11,9),13), (new(42,5),new(8,9),10),
            (new(-34,-78),new(14,7),8), (new(39,-81),new(16,7),10),
            (new(-24,-98),new(9,8),7), (new(27,-99),new(10,8),8),
            (new(-104,-90),new(14,12),12), (new(105,-75),new(13,17),15),
            (new(-114,56),new(18,26),17), (new(113,102),new(22,12),15),
            (new(-68,79),new(24,16),18), (new(12,110),new(27,16),20),
            (new(-47,-51),new(5,8),6), (new(79,-14),new(9,7),7),
            (new(-35,33),new(5,5),6), (new(39,38),new(5,4),6)
        };
        var bounds = new[] { VisibleBounds(broadleaf.transform), VisibleBounds(conifer.transform) };
        int placed = 0;
        foreach (var zone in zones)
        for (int i = 0; i < zone.Count; i++)
        {
            float angle = (float)random.NextDouble() * 2f * Mathf.PI;
            var point = zone.Center + new Vector2(Mathf.Cos(angle),Mathf.Sin(angle)) * zone.Spread
                * Mathf.Sqrt((float)random.NextDouble());
            var at = At(point, 0f);
            at.y = terrain.SampleHeight(at) + terrain.transform.position.y;
            if (at.y < WaterHeight + .15f && ((point - PondCenter) / PondRadius).sqrMagnitude < 1.3f) continue;
            int kind = random.Next(6) == 0 ? 1 : 0;
            float height = 4.15f + (float)random.NextDouble() * 10.8f;
            PlaceTree(at, kind, height);
        }

        var ledges = new (Vector2 Point, Vector3 Size, int Type, float Yaw)[]
        {
            (new(-14,-105),new(8,4.6f,7),1,22), (new(17,-103),new(7,4.1f,6),2,-28),
            (new(-89,-69),new(10,5.8f,8),1,40), (new(89,-74),new(9,5,7),0,25),
            (new(-67,4),new(13,6,9),2,-15), (new(-63,9),new(7,4,7),0,30),
            (new(-102,12),new(13,6,11),1,18), (new(-108,19),new(9,4,8),0,60),
            (new(-63,66),new(12,7,12),1,-17), (new(-55,72),new(9,5,9),2,65),
            (new(52,95),new(17,12,16),2,14), (new(61,101),new(16,8.4f,15),0,50),
            (new(38,96),new(15,9.7f,14),1,-28), (new(49,108),new(16,10.2f,14),2,20),
            (new(26,106),new(14,6,12),0,60), (new(73,43),new(7,3.3f,5),0,41),
            (new(52,12),new(9,4.5f,7),1,14), (new(48,15),new(5,3.2f,6),0,68),
            (new(119,34),new(8,3.7f,7),2,0), (new(105,74),new(8,3.7f,8),1,38)
        };
        var ledgeGroup = Group(parent, "入口、园路及塔后假山");
        foreach (var ledge in ledges)
        {
            var p = At(ledge.Point, 0f);
            p.y = terrain.SampleHeight(p) + terrain.transform.position.y - ledge.Size.y * .18f;
            var item = PlaceLandmark(rockPrefabs[ledge.Type], ledgeGroup, "叠石", p, ledge.Size, ledge.Yaw);
            if (item.GetComponentInChildren<Collider>() == null)
            {
                var renderer = item.GetComponentInChildren<LODGroup>().GetLODs()[0].renderers[0];
                renderer.gameObject.AddComponent<MeshCollider>().sharedMesh = renderer.GetComponent<MeshFilter>().sharedMesh;
            }
        }
        CheckLandmark(ledgeGroup);

        foreach (var p in new[] { new Vector2(-16,-90),new(18,-91),new(-36,-31),new(34,-33),new(-33,-8),
            new(33,-5),new(-36,34),new(40,34),new(54,23),new(66,77),new(113,71),new(121,19) })
        {
            var at = At(p, 0f);
            at.y = terrain.SampleHeight(at) + terrain.transform.position.y;
            PlaceTree(at, 0, p.x >= 66f ? 8.5f : 5.65f);
        }
        Debug.Log($"[Tour Models] {placed} connected tree instances from {LeafTree} and {PineTree}.");

        void PlaceTree(Vector3 position, int kind, float height)
        {
            var tree = (GameObject)PrefabUtility.InstantiatePrefab(kind == 0 ? broadleaf : conifer, parent);
            tree.name = kind == 0 ? "园林阔叶" : "坡地松";
            tree.transform.localScale *= height / bounds[kind].size.y;
            tree.transform.SetPositionAndRotation(position, Quaternion.Euler(0, random.Next(360), 0));
            placed++;
        }
    }

    private static Mesh[] BuildRockMeshes()
    {
        var meshes = new Mesh[5];
        for (int variant = 0; variant < meshes.Length; variant++)
        {
            var random = new System.Random(304 + variant * 7);
            var points = new List<Vector3>();
            var indices = new List<int>();
            float[] elevations = { -.16f, .26f, .65f, 1f };
            float[] radii = { .47f, .61f, .48f, .19f };
            const int sides = 9;
            var ridges = Enumerable.Range(0, sides).Select(_ => .71f + .56f * (float)random.NextDouble()).ToArray();
            for (int row = 0; row < elevations.Length; row++)
            for (int col = 0; col <= sides; col++)
            {
                float angle = (col % sides) * (2f * Mathf.PI / sides) - .11f * row;
                float radius = radii[row] * ridges[col % sides] * (.88f + .25f * (float)random.NextDouble());
                float height = elevations[row] + ((float)random.NextDouble() - .5f) * .27f;
                var point = new Vector3(Mathf.Sin(angle)*radius - row*.064f, height,
                    Mathf.Cos(angle)*radius + row*.045f);
                if (col == sides) point = points[points.Count - sides];
                points.Add(point);
                if (row == 0 || col == 0) continue;
                int index = points.Count - 1;
                indices.AddRange(new[] { index-sides-2,index-sides-1,index-1,index-1,index-sides-1,index });
                if (row == elevations.Length - 1 && col >= 2)
                    indices.AddRange(new[] { index-col,index-1,index });
            }
            var corners = new List<Vector3>();
            var faces = new List<int>();
            var uv = new List<Vector2>();
            var normals = new Vector3[points.Count];
            for (int i = 0; i < indices.Count; i += 3)
            {
                int a = indices[i], b = indices[i+1], c = indices[i+2];
                Vector3 normal = Vector3.Cross(points[b] - points[a], points[c] - points[a]);
                normals[a] += normal;
                normals[b] += normal;
                normals[c] += normal;
            }
            for (int row = 0; row < elevations.Length; row++)
            {
                int first = row*(sides+1), last = first+sides;
                normals[first] = normals[last] = normals[first] + normals[last];
            }
            var surfaceNormals = new List<Vector3>();
            foreach (int index in indices)
            {
                Vector3 v = points[index];
                faces.Add(corners.Count);
                corners.Add(v);
                uv.Add(new Vector2((v.x-v.z)*1.9f,v.y*1.78f-v.x*.64f));
                surfaceNormals.Add(normals[index].normalized);
            }
            meshes[variant] = StoreMesh($"园石网格{variant}", corners, faces, uv);
            var faceNormals = meshes[variant].normals;
            for (int i = 0; i < surfaceNormals.Count; i++)
                surfaceNormals[i] = (surfaceNormals[i] * .54f + faceNormals[i] * .46f).normalized;
            meshes[variant].SetNormals(surfaceNormals);
        }
        return meshes;
    }

    private static void Boulder(Transform parent, Vector3 position, Vector3 scale, Material material, Mesh[] meshes,
        int seed)
    {
        var mesh = meshes[seed % meshes.Length];
        var item = Group(parent, "叠层园石");
        item.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        item.gameObject.AddComponent<MeshRenderer>().sharedMaterial = material;
        GameObjectUtility.SetStaticEditorFlags(item.gameObject, StaticEditorFlags.BatchingStatic);
        item.SetPositionAndRotation(position, Quaternion.Euler(0,seed % 360,0));
        item.localScale = scale;
        if (scale.x > 4.5f) item.gameObject.AddComponent<MeshCollider>().sharedMesh = mesh;
    }

    private static void Pond(Transform parent, GameObject bridgeModel, GameObject lanternModel, Material water, Material stone, Material rock, Material lotus,
        Material petal, Mesh[] rockMeshes, int groundLayer)
    {
        var pond = Group(parent, "临水亭、石拱桥与荷池");
        var vertices = new List<Vector3> { At(PondCenter, WaterHeight) };
        var triangles = new List<int>();
        var uv = new List<Vector2> { new(PondCenter.x/30f,PondCenter.y/22f) };
        var random = new System.Random(119);
        for (int i = 0; i <= 96; i++)
        {
            float phase = i * (2f * Mathf.PI / 96f);
            var direction = new Vector2(Mathf.Sin(phase),Mathf.Cos(phase));
            var shore = PondCenter + direction * PondRadius * BankRadius(phase);
            var margin = PondCenter + (shore - PondCenter) * 1.11f;
            vertices.Add(At(margin, WaterHeight));
            uv.Add(new Vector2(margin.x/30f, margin.y/22f));
            if (i > 0) triangles.AddRange(new[] {0,i,i+1});
            if (i == 96 || i%3 != 0 || Mathf.Abs(shore.y - 4f) < 4.5f || i >= 65 && i <= 79) continue;
            float scale = 1.5f + (float)random.NextDouble() * 3.25f;
            Boulder(pond, At(shore + direction * 1.2f, Ground-.53f), new(scale,.34f*scale,.67f*scale),rock,rockMeshes,random.Next());
        }
        SaveMesh(pond, "浅青池面", vertices, triangles, water, uv);
        foreach (var cluster in new[] { new Vector2(79,22),new(104,36),new(87,66),new(77,48),new(92,8) })
        for (int i = 0; i < 9; i++)
        {
            float angle = (float)random.NextDouble() * 2f * Mathf.PI;
            var p = cluster + new Vector2(Mathf.Cos(angle),Mathf.Sin(angle)) * ((float)random.NextDouble()*4f);
            var pad = Solid(pond,"荷叶",PrimitiveType.Cylinder,At(p,WaterHeight+.045f+i*.002f),
                new(.7f+i*.085f,.012f,.86f+i*.045f),lotus);
            pad.transform.rotation = Quaternion.Euler(0,random.Next(360),0);
            if (i % 4 != 0) continue;
            for (int leaf = 0; leaf < 5; leaf++)
            {
                float phase = leaf * (2f*Mathf.PI/5f);
                var offset = new Vector2(Mathf.Sin(phase),Mathf.Cos(phase))*.14f;
                var bloom = Solid(pond,"荷花瓣",PrimitiveType.Sphere,At(p+offset,WaterHeight+.24f),
                    new(.20f,.34f,.11f),petal);
                bloom.transform.rotation=Quaternion.Euler(25f,phase*Mathf.Rad2Deg,0f);
            }
        }

        const float west = 67f, east = 107f, bridgeZ = 4f;
        const float width = 5.4f;
        float center = (west + east) * .5f;
        var bridge = ((GameObject)PrefabUtility.InstantiatePrefab(bridgeModel, pond)).transform;
        bridge.name = "临水石拱桥";
        var bridgeRenderers = bridge.GetComponentsInChildren<MeshRenderer>();
        var deck = bridgeRenderers.Single(part => part.name == "BridgeDeck");
        Bounds bounds = deck.bounds;
        bridge.localScale = new Vector3((east-west) / bounds.size.x, 1.36f, width / bounds.size.z);
        bounds = deck.bounds;
        bridge.position += At(new(center,bridgeZ),Ground-.11f) - new Vector3(bounds.center.x,0,bounds.center.z);
        foreach (var part in bridgeRenderers)
            part.sharedMaterial = stone;
        bridgeRenderers.Single(part => part.name == "BridgeInnerArch").enabled = false;
        var sourceDeck = deck.gameObject.AddComponent<MeshCollider>();
        sourceDeck.sharedMesh = deck.GetComponent<MeshFilter>().sharedMesh;

        Ribbon(pond, "西桥头", new[] { new Vector2(65,.1f),new(66,3),new(west,bridgeZ) }, width, Ground+.021f, stone);
        Ribbon(pond, "东岸回路", EastBank, 4.6f, Ground+.021f, stone);
        var guards = Group(pond, "桥栏碰撞");
        const int spans = 20;
        float step = (east-west) / spans;
        // The source arch is split at the crown. Sample its grade to make one continuous walking surface.
        var flight = new List<Vector3>();
        var flightIndices = new List<int>();
        AddDeckSection(west - .18f, Ground);
        Physics.SyncTransforms();
        for (int i = 0; i < spans; i++)
        {
            float x = west + (i+.5f)*step;
            var ray = new Ray(At(new(x,bridgeZ),Ground+10f), Vector3.down);
            if (!sourceDeck.Raycast(ray, out var contact, 14f))
                throw new InvalidOperationException($"拱桥通行面在 x={x:F2} 处不连续。");
            AddDeckSection(x, contact.point.y);
            foreach (int side in new[] { -1, 1 })
            {
                var rail = Block(guards, "护栏", At(new(x,bridgeZ+side*1.94f),contact.point.y+.58f),
                    new(step+.08f,1.43f,.27f),stone,true);
                rail.GetComponent<Renderer>().enabled = false;
            }
        }
        AddDeckSection(east + .18f, Ground);
        UnityEngine.Object.DestroyImmediate(sourceDeck);
        var floor = Group(pond, "连续桥面碰撞").gameObject;
        floor.layer = groundLayer;
        floor.AddComponent<MeshCollider>().sharedMesh = StoreMesh("连续石拱桥行走面", flight, flightIndices, null);
        var masonry = new List<Vector3>();
        var masonryIndices = new List<int>();
        var masonryUvs = new List<Vector2>();
        for (int i = 0; i < flight.Count; i += 2)
        {
            float x = flight[i].x - Center.x;
            float u = Mathf.Clamp01((x-west)/(east-west));
            float bottom = WaterHeight-.57f + 4.62f*Mathf.Sin(Mathf.PI*u);
            float top = flight[i].y-.10f;
            foreach (float z in new[] { bridgeZ-width*.477f, bridgeZ+width*.477f })
            {
                masonry.Add(At(new(x,z),bottom));
                masonry.Add(At(new(x,z),top));
                masonryUvs.Add(new Vector2(x/4f,bottom/4f));
                masonryUvs.Add(new Vector2(x/4f,top/4f));
            }
            if (i == 0) continue;
            int n = masonry.Count-4, p = n-4;
            masonryIndices.AddRange(new[]
            {
                p,p+1,n,p+1,n+1,n, p+2,n+2,p+3,p+3,n+2,n+3,
                p,n,p+2,p+2,n,n+2, p+1,p+3,n+1,p+3,n+3,n+1
            });
        }
        SaveMesh(pond, "桥身砌石", masonry, masonryIndices, stone, masonryUvs);
        foreach (var cap in bridgeRenderers.Where(part => part.name.StartsWith("BridgeDetail_3257_", StringComparison.Ordinal)))
        {
            var capBounds = cap.bounds;
            float height = capBounds.min.y - (Ground-.16f);
            Block(pond, "桥头望柱", new Vector3(capBounds.center.x,Ground-.16f+height*.5f,capBounds.center.z),
                new(.43f,height,.43f),stone);
        }
        CheckLandmark(bridge);

        var lanterns = Group(pond, "桥头灯笼");
        foreach (float x in new[] { west-1.45f, east+1.5f })
        foreach (int side in new[] { -1, 1 })
        {
            var p = new Vector2(x,bridgeZ+side*3.05f);
            Block(lanterns, "灯笼石座", At(p,Ground+.21f), new(.88f,.42f,.88f),stone);
            PlaceLandmark(lanternModel, lanterns, "桥灯", At(p,Ground+.43f), new(.87f,1.86f,.87f), side*20f);
        }
        CheckLandmark(lanterns);

        void AddDeckSection(float x, float height)
        {
            int start = flight.Count;
            flight.Add(At(new(x, bridgeZ-2.21f),height));
            flight.Add(At(new(x, bridgeZ+2.21f),height));
            if (start > 0)
                flightIndices.AddRange(new[] { start-2,start-1,start,start-1,start+1,start });
        }
    }


    private static void ValidateWalkways(int groundLayer, Terrain terrain)
    {
        Physics.SyncTransforms();
        foreach (var (name, point, min, max) in new (string, Vector2, float, float)[]
        {
            ("山脚步道", new(-2,-129), 6.5f,7.0f), ("入口台阶", new(0,-106), 9.3f,9.65f),
            ("入口", new(0,-86), 9.95f,10.15f),
            ("制陶坊", new(-62,-43),9.95f,10.15f),
            ("御马院", new(61,-43),9.95f,10.15f), ("楼前广场", new(0,16),9.95f,10.15f),
            ("楼梯下段", new(0,34),10.6f,11.2f), ("楼梯上段", new(0,39),12f,12.5f),
            ("越王楼入口", new(0,47),13.2f,13.5f), ("台基东北角", new(45,85),13.2f,13.5f),
            ("石拱桥西坡", new(73,4),11.8f,13f), ("拱桥桥面", new(87,4),14.2f,14.7f),
            ("石拱桥东坡", new(101,4),11.8f,13f),
            ("东桥头", new(110,4),9.95f,10.15f), ("东岸步道", new(129,34),9.95f,10.15f),
            ("北岸步道", new(82,93),9.95f,10.15f), ("临水亭外", new(64,31),9.95f,10.15f)
        })
        {
            if (!Physics.Raycast(At(point,32f),Vector3.down,out var contact,30f,1 << groundLayer,QueryTriggerInteraction.Ignore)
                || contact.point.y < min || contact.point.y > max)
                throw new InvalidOperationException($"游览区地面检查失败 {name}，实测高度 {contact.point.y:F2} m。");
        }
        Debug.Log("[Tour] Ground contact checked at entrance stairs, courtyards, plaza, tower stairs, gate, bridge and waterfront paths.");
        float summit = terrain.SampleHeight(At(new(0,16), 0));
        float foot = terrain.SampleHeight(At(new(-156,-28), 0));
        if (summit - foot < 4.7f || summit - foot > 5.6f)
            throw new InvalidOperationException($"低山山肩的实测落差异常 {summit - foot:F2} m。");
        Debug.Log($"[Tour] Plateau sampled at {summit:F2} m, western hillside foot at {foot:F2} m.");
    }


    private static Transform[] BindInteriors(int groundLayer, float rootHeight, Material stone, Material wood, Material lantern)
    {
        var manager = UnityEngine.Object.FindFirstObjectByType<TowerTeleportManager>();
        var settings = new SerializedObject(manager);
        const string firstAsset = "Assets/Prefabs/MainScene/Tower1.prefab";
        var first = GameObject.FindObjectsByType<Transform>(FindObjectsSortMode.None).Single(item =>
            item.name == "Tower1" && PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(item.gameObject) == firstAsset);
        var second = GameObject.Find("Tower2").transform;
        var third = GameObject.Find("Tower3").transform;
        var thirdSpawn = (Transform)settings.FindProperty("tower3SpawnPoint").objectReferenceValue;
        var outside = (Transform)settings.FindProperty("towerExitPoint").objectReferenceValue;
        var thirdExit = third.Find("Trigger_Floor3Exit");
        if (thirdExit == null) throw new InvalidOperationException("三层的既有出口未找到。");

        var existing = GameObject.Find(InteriorName);
        var interiors = existing != null ? existing.transform : new GameObject(InteriorName).transform;
        var rooms = new[] { first, second, third };
        TourModelOptimization.UseSourceMeshes(rooms, ModelMeshPath);
        foreach (var room in rooms) room.SetParent(interiors, true);
        var previous = interiors.Find("生成的落台与楼梯标记");
        if (previous != null) UnityEngine.Object.DestroyImmediate(previous.gameObject);
        var routes = Group(interiors, "生成的落台与楼梯标记");
        PlaceRoom(first, new Vector3(1250,180,1250), 24f);
        PlaceRoom(second, new Vector3(1450,180,1250), 24f);
        PlaceRoom(third, new Vector3(1680,180,1250), VisibleBounds(third).size.x);

        var firstSpawn = RoomConnections(first, 1, 0, 2);
        var secondSpawn = RoomConnections(second, 2, 1, 3);
        settings.FindProperty("tower1SpawnPoint").objectReferenceValue = firstSpawn;
        settings.FindProperty("tower2SpawnPoint").objectReferenceValue = secondSpawn;
        settings.ApplyModifiedPropertiesWithoutUndo();
        outside.SetPositionAndRotation(At(new(0,27), Ground + rootHeight+.08f), Quaternion.Euler(0,180,0));
        thirdSpawn.name = "三层落点";
        Physics.SyncTransforms();
        if (Physics.Raycast(thirdSpawn.position + Vector3.up * 6f, Vector3.down, out var thirdFloor, 20f,
            1 << groundLayer, QueryTriggerInteraction.Ignore))
            thirdSpawn.position = thirdFloor.point + Vector3.up * (rootHeight + .08f);
        else throw new InvalidOperationException("三层落点下方没有可行走的 Ground 碰撞体。");
        thirdSpawn.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(thirdExit.position - thirdSpawn.position, Vector3.up));
        thirdExit.position = new Vector3(thirdExit.position.x, thirdSpawn.position.y, thirdExit.position.z);
        if (thirdExit.TryGetComponent<BoxCollider>(out var trigger)) trigger.enabled = false;
        return rooms;

        void PlaceRoom(Transform room, Vector3 position, float width)
        {
            room.localScale *= width / VisibleBounds(room).size.x;
            var bounds = VisibleBounds(room);
            room.position += position - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
        }

        Transform RoomConnections(Transform room, int floor, int down, int up)
        {
            var bounds = VisibleBounds(room);
            var center = new Vector3(bounds.center.x, bounds.min.y + .30f, bounds.center.z);
            var size = new Vector3(bounds.size.x * .88f, .35f, bounds.size.z * .88f);
            var deck = Group(routes, $"{floor}层行走面与楼梯标记");
            Block(deck, "室内地坪", center - Vector3.up * (.5f * size.y), size, stone, true, groundLayer);
            foreach (int side in new[] { -1, 1 })
            {
                var wall = Block(deck, "室内侧界", center + new Vector3(side*size.x*.5f,3f,0f),
                    new Vector3(.3f,6f,size.z), wood, true);
                wall.GetComponent<Renderer>().enabled = false;
                wall = Block(deck, "室内端界", center + new Vector3(0f,3f,side*size.z*.5f),
                    new Vector3(size.x,6f,.3f), wood, true);
                wall.GetComponent<Renderer>().enabled = false;
            }
            float depth = size.z*.5f - 2.2f;
            var spawn = Group(deck, $"{floor}层落点");
            spawn.position = center + new Vector3(0f,rootHeight+.08f,-depth*.37f);
            StairMark("下楼", -depth, down);
            StairMark("上楼", depth, up);
            return spawn;

            void StairMark(string label, float z, int destination)
            {
                var marker = Group(deck, $"Trigger_Floor{floor}_{label}");
                marker.position = center + new Vector3(0f,rootHeight+.08f,z);
                var bridge = marker.gameObject.AddComponent<TriggerBridge>();
                var data = new SerializedObject(bridge);
                data.FindProperty("fromFloor").intValue = floor;
                data.FindProperty("destinationFloor").intValue = destination;
                data.FindProperty("checkRadius").floatValue = 1.45f;
                data.ApplyModifiedPropertiesWithoutUndo();
                for (int i = 0; i < 3; i++)
                    Block(deck, "楼梯踏步", center + new Vector3(0f,.06f * (i+1),z+Mathf.Sign(z)*i*.4f),
                        new Vector3(3.4f,.12f*(i+1),.42f), stone);
                foreach (int side in new[] { -1, 1 })
                {
                    Block(deck, "楼梯灯柱", center + new Vector3(side*1.8f,.72f,z), new(.16f,1.44f,.16f), wood);
                    Solid(deck, "楼梯灯", PrimitiveType.Cylinder, center + new Vector3(side*1.8f,1.53f,z),
                        new(.38f,.24f,.38f), lantern);
                }
                var labelObject = new GameObject(label, typeof(RectTransform));
                labelObject.transform.SetParent(deck, false);
                labelObject.transform.SetPositionAndRotation(marker.position + new Vector3(0, 1.4f, Mathf.Sign(z) * .3f),
                    Quaternion.Euler(0f,z < 0f ? 180f : 0f,0f));
                var nameplate = labelObject.AddComponent<TextMeshPro>();
                nameplate.rectTransform.sizeDelta = new Vector2(4,1);
                nameplate.alignment = TextAlignmentOptions.Center;
                nameplate.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/SIMSUN SDF.asset");
                nameplate.fontSize = 7f;
                nameplate.color = new Color32(222,181,106,255);
                nameplate.text = label;
            }
        }
    }

    private static void SetTourObjectives()
    {
        const string storyPath = "Assets/Settings/StoryProgression.asset";
        var story = AssetDatabase.LoadAssetAtPath<StoryConfig>(storyPath);
        var visit = story.objectives.Single(item => item.id == "visit_yue_wang");
        visit.instruction = "从楼前广场进入越王楼，沿楼梯前往三层。与越王交谈结束后自动返回楼外。";
        EditorUtility.SetDirty(story);
    }

    private static void BakeMiniMapTexture(Vector3 mapFocus)
    {
        var image = RenderImage(mapFocus + Vector3.up * 190f, Quaternion.Euler(90f, 0f, 0f), MapRadius, 768, 768);
        var pixels = image.GetPixels32();
        for (int y = 0; y < image.height; y++)
        for (int x = 0; x < image.width; x++)
        {
            int i = y * image.width + x;
            var unit = new Vector2((x + .5f) / image.width - .5f, (y + .5f) / image.height - .5f);
            float radius = unit.magnitude * 2f;
            if (radius > 1f) pixels[i].a = 0;
            else if (radius > .967f) pixels[i] = new Color32(117,91,62,255);
            else if (radius > .94f) pixels[i] = new Color32(223,207,164,255);
            else pixels[i] = Color.Lerp(pixels[i], new Color32(236,222,193,255), .24f);
        }
        image.SetPixels32(pixels);
        image.Apply();
        File.WriteAllBytes(MapTexturePath, image.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(image);
        AssetDatabase.ImportAsset(MapTexturePath, ImportAssetOptions.ForceSynchronousImport);
    }

    private static void AddMiniMap(Transform district, Transform buildings, Transform gate)
    {
        var mapFocus = At(MapCenter, 0f);
        BakeMiniMapTexture(mapFocus);
        var container = new GameObject("游览小地图", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(TourDistrictMap));
        container.transform.SetParent(district, false);
        var canvas = container.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 8;
        var scaler = container.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920,1080);
        scaler.matchWidthOrHeight = 1f;

        var panel = new GameObject("舆图底图", typeof(RectTransform), typeof(RawImage));
        var map = panel.GetComponent<RectTransform>();
        map.SetParent(container.transform, false);
        map.anchorMin = map.anchorMax = new Vector2(0f,1f);
        map.pivot = new Vector2(0f,1f);
        map.anchoredPosition = new Vector2(32f,-82f);
        map.sizeDelta = new Vector2(236f,236f);
        var art = panel.GetComponent<RawImage>();
        art.texture = AssetDatabase.LoadAssetAtPath<Texture2D>(MapTexturePath);
        art.raycastTarget = false;
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/SIMSUN SDF.asset");
        var labelMaterial = AssetDatabase.LoadAssetAtPath<Material>(MapLabelMaterialPath);
        Text("图名","越王楼舆图",new(0,136),25,new Color32(249,232,190,255),150);
        Text("北","北",new(0,95),16,new Color32(74,54,40,255),32);
        var player = Text("玩家","▲",Vector2.zero,32,new Color32(70,251,240,255),40);
        var main = Text("当前目标","●",Vector2.zero,22,new Color32(161,52,37,255),31);
        var side = Text("支线","◆",Vector2.zero,21,new Color32(230,175,61,255),31);
        var horse = GameObject.Find("NPC-HourseMaster").transform;
        var potter = GameObject.Find("制陶师1").transform;
        container.GetComponent<TourDistrictMap>().Configure(canvas, player, main, side,
            new Vector2(mapFocus.x,mapFocus.z), MapRadius, new[]
            {
                Destination("restore_inscription", buildings.Find("MemoryInscription_Pottery")),
                Destination("horse_training", horse),
                Destination("make_prayer_cup", potter),
                Destination("hear_old_cup_story", potter),
                Destination("visit_yue_wang", gate),
                Destination("witness_prayer", gate),
                Destination("repair_prayer_pattern", buildings.Find("PrayerPattern_Repair")),
                Destination("deliver_old_letter", potter),
                Destination("resolve_memory_lamp", buildings.Find("MemoryLamp")),
                Destination("record_witness_names", horse)
            });
        canvas.enabled = false;

        RectTransform Text(string name, string content, Vector2 position, float size, Color color, float width)
        {
            var item = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            item.rectTransform.SetParent(map, false);
            item.rectTransform.anchoredPosition = position;
            item.rectTransform.sizeDelta = new Vector2(width,34f);
            item.font = font;
            item.fontSharedMaterial = labelMaterial;
            item.text = content;
            item.fontSize = size;
            item.alignment = TextAlignmentOptions.Center;
            item.color = color;
            item.raycastTarget = false;
            return item.rectTransform;
        }

        static TourDistrictMap.ObjectiveLocation Destination(string id, Transform point) =>
            new() { objectiveId = id, point = point };
    }

    [MenuItem("Tools/YuewangTower/Export Tour District View")]
    public static void CaptureLayout()
    {
        string destination = Environment.GetEnvironmentVariable("YUEWANG_TOUR_VIEW");
        if (string.IsNullOrEmpty(destination))
        {
            if (Application.isBatchMode) return;
            destination = EditorUtility.SaveFilePanel("导出游览区总览", "", "YueWangTour", "png");
            if (string.IsNullOrEmpty(destination)) return;
        }
        Export(destination, At(new(-1,-12), 23f), new Vector3(-7,164,-225), 106f, 1680, 1180);
        string detail = Environment.GetEnvironmentVariable("YUEWANG_TOUR_DETAIL");
        if (!string.IsNullOrEmpty(detail))
            Export(detail, At(new(25,27), 27f), new Vector3(-35,69,-115), 66f, 1500, 1030);
        string hillside = Environment.GetEnvironmentVariable("YUEWANG_TOUR_HILLSIDE");
        if (!string.IsNullOrEmpty(hillside))
            Export(hillside, At(new(9,-18), 17f), new Vector3(-134,82,-174), 93f, 1680, 1180);
        string entrance = Environment.GetEnvironmentVariable("YUEWANG_TOUR_ENTRANCE");
        if (!string.IsNullOrEmpty(entrance))
            Export(entrance, At(new(0,-87), 14.5f), new Vector3(-12,17,-35), 15f, 1500, 960);
        string bridge = Environment.GetEnvironmentVariable("YUEWANG_TOUR_BRIDGE");
        if (!string.IsNullOrEmpty(bridge))
            Export(bridge, At(new(86,8), 12.4f), new Vector3(-13,18,37), 23f, 1500, 980);

        static void Export(string file, Vector3 target, Vector3 offset, float size, int width, int height)
        {
            var image = RenderImage(target + offset, Quaternion.LookRotation(-offset), size, width, height);
            File.WriteAllBytes(file, image.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(image);
            Debug.Log($"[Tour] Exported render to {file}");
        }
    }

    private static Texture2D RenderImage(Vector3 position, Quaternion rotation, float size, int width, int height)
    {
        var go = new GameObject("Tour District Export Camera") { hideFlags = HideFlags.HideAndDontSave };
        var camera = go.AddComponent<Camera>();
        camera.enabled = false;
        go.transform.SetPositionAndRotation(position, rotation);
        camera.orthographic = true;
        camera.orthographicSize = size;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color32(235,226,207,255);
        var previous = RenderTexture.active;
        var pipeline = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        float previousShadowDistance = pipeline != null ? pipeline.shadowDistance : 0f;
        var rt = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32);
        var image = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false);
        try
        {
            if (pipeline != null) pipeline.shadowDistance = Mathf.Max(previousShadowDistance, 420f);
            var request = new RenderPipeline.StandardRequest { destination = rt };
            RenderPipeline.SubmitRenderRequest(camera, request);
            RenderTexture.active = rt;
            image.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);
            image.Apply();
            return image;
        }
        finally
        {
            RenderTexture.active = previous;
            if (pipeline != null) pipeline.shadowDistance = previousShadowDistance;
            RenderTexture.ReleaseTemporary(rt);
            UnityEngine.Object.DestroyImmediate(go);
        }
    }
}
