using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

// Ödev_7 sahnesini otomatik kurar: Ground tag'i, DustEffect prefab'ı, Plane + düşen Cube.
// Menü: Odev/Sahneyi Kur  (batchmode: -executeMethod OdevKurulum.Kur)
public static class OdevKurulum
{
    const string ScenePath = "Assets/Scenes/SampleScene.unity";
    const string PrefabPath = "Assets/Prefabs/DustEffect.prefab";
    const string SoundPath = "Assets/Audio/ImpactHit.wav";

    [MenuItem("Odev/Sahneyi Kur")]
    public static void Kur()
    {
        AddTag("Ground");
        Physics.simulationMode = SimulationMode.FixedUpdate;
        GameObject prefab = CreateDustPrefab();

        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        // Eski kurulum varsa temizle
        foreach (var name in new[] { "Plane", "Cube" })
        {
            var old = GameObject.Find(name);
            if (old != null) Object.DestroyImmediate(old);
        }

        // 1. Zemin: Plane + Ground tag
        var plane = GameObject.CreatePrimitive(PrimitiveType.Plane);
        plane.name = "Plane";
        plane.tag = "Ground";
        plane.transform.localScale = new Vector3(2f, 1f, 2f);
        plane.GetComponent<MeshRenderer>().sharedMaterial =
            CreateMaterial("Assets/Materials/GroundMat.mat", new Color(0.33f, 0.27f, 0.22f)); // toprak rengi
        // Küp: hocanın örneğindeki mavi tonu

        // 2. Düşen küp: Rigidbody + DustOnCollision
        var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.name = "Cube";
        cube.transform.position = new Vector3(0f, 3.67f, 0f);
        cube.GetComponent<MeshRenderer>().sharedMaterial =
            CreateMaterial("Assets/Materials/CubeMat.mat", new Color(0.25f, 0.45f, 0.8f));
        cube.AddComponent<Rigidbody>();
        var dust = cube.AddComponent<DustOnCollision>();
        dust.dustEffectPrefab = prefab;
        dust.hitSound = AssetDatabase.LoadAssetAtPath<AudioClip>(SoundPath);
        dust.volume = 1f;

        // Kamera: küpü ve zemini görsün
        var cam = Camera.main;
        if (cam != null)
        {
            cam.transform.position = new Vector3(0f, 2.5f, -7f);
            cam.transform.rotation = Quaternion.Euler(12f, 0f, 0f);
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();
        Debug.Log("[Odev7] Sahne kuruldu. Hit sound: " + (dust.hitSound != null));
    }

    static GameObject CreateDustPrefab()
    {
        Directory.CreateDirectory("Assets/Prefabs");
        var go = new GameObject("DustEffect");
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        // Main: Rehber'deki değerler
        var main = ps.main;
        main.playOnAwake = true;
        main.duration = 1f;
        main.loop = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1f);   // ~0.8
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.4f);    // ~1
        main.startSize = new ParticleSystem.MinMaxCurve(0.25f, 0.45f);   // ~0.3
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(0.85f, 0.78f, 0.66f, 0.9f), new Color(0.95f, 0.90f, 0.80f, 0.8f)); // açık toz rengi
        main.gravityModifier = 0.1f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.stopAction = ParticleSystemStopAction.Destroy;               // bitince silinsin

        // Emission: Rate over Time = 0, tek Burst (15 parçacık)
        var emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 15) });

        // Shape: yere yayılan toz için yarım küre
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Hemisphere;
        shape.radius = 0.3f;

        // Zamanla büyüyüp solsun
        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 1.6f));
        var col = ps.colorOverLifetime;
        col.enabled = true;
        var grad = new Gradient();
        grad.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        col.color = grad;

        // URP parçacık materyali (menüden eklenen Particle System ile aynı)
        var renderer = go.GetComponent<ParticleSystemRenderer>();
        var mat = AssetDatabase.LoadAssetAtPath<Material>(
            "Packages/com.unity.render-pipelines.universal/Runtime/Materials/ParticlesUnlit.mat");
        if (mat == null && GraphicsSettings.currentRenderPipeline != null)
            mat = GraphicsSettings.currentRenderPipeline.defaultParticleMaterial;
        renderer.sharedMaterial = mat;
        Debug.Log("[Odev7] Particle material: " + (mat != null ? mat.name : "YOK"));

        var prefab = PrefabUtility.SaveAsPrefabAsset(go, PrefabPath);
        Object.DestroyImmediate(go);
        return prefab;
    }

    static Material CreateMaterial(string path, Color color)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.SetColor("_BaseColor", color);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static void AddTag(string tag)
    {
        var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        var tags = tagManager.FindProperty("tags");
        for (int i = 0; i < tags.arraySize; i++)
            if (tags.GetArrayElementAtIndex(i).stringValue == tag) return;
        tags.InsertArrayElementAtIndex(tags.arraySize);
        tags.GetArrayElementAtIndex(tags.arraySize - 1).stringValue = tag;
        tagManager.ApplyModifiedProperties();
    }
}
