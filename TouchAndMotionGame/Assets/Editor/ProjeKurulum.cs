using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Proje_8 kurulumu: MainScene, zemin + oyuncu küresi + GameManager, mobil ayarlar ve Android build.
// Menü: Proje8/Sahneyi Kur, Proje8/Android APK Al
public static class ProjeKurulum
{
    const string ScenePath = "Assets/Scenes/MainScene.unity";
    const string ApkPath = "Build/TouchAndMotionGame.apk";

    [MenuItem("Proje8/Sahneyi Kur")]
    public static void Kur()
    {
        // 1. Proje oluşturma: sahne adı MainScene
        if (File.Exists("Assets/Scenes/SampleScene.unity") && !File.Exists(ScenePath))
            AssetDatabase.MoveAsset("Assets/Scenes/SampleScene.unity", ScenePath);

        // 2. Mobil ayarlar
        PlayerSettings.productName = "TouchAndMotionGame";
        PlayerSettings.companyName = "AtaUni";
        PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android, "com.atauni.touchandmotiongame");
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;   // Android + iOS
        PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto; // API Level → Automatic
        SetActiveInputHandling(2);                                              // Both

        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        foreach (var name in new[] { "Ground", "Sphere", "GameManager" })
        {
            var old = GameObject.Find(name);
            if (old != null) Object.DestroyImmediate(old);
        }

        // 3. Sahne kurulumu
        // Zemin: Cube, Scale 10,1,10, GroundMat
        var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
        ground.name = "Ground";
        ground.transform.localScale = new Vector3(10f, 1f, 10f);
        ground.GetComponent<MeshRenderer>().sharedMaterial =
            CreateMaterial("Assets/Materials/GroundMat.mat", new Color(0.85f, 0.25f, 0.25f));

        // Oyuncu küresi: Rigidbody, X ve Y dönüşü kilitli (yalnızca Z dönebilir)
        var sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        sphere.name = "Sphere";
        sphere.transform.position = new Vector3(0f, 3f, 0f);
        sphere.GetComponent<MeshRenderer>().sharedMaterial =
            CreateMaterial("Assets/Materials/PlayerMat.mat", new Color(0.2f, 0.45f, 0.9f));
        var rb = sphere.AddComponent<Rigidbody>();
        rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationY;
        rb.linearDamping = 0.5f; // eğim bırakılınca top yavaşça dursun

        // 5. Objeleri düzenleme: PlayerController, JumpForce 6, MoveSpeed 4
        var pc = sphere.AddComponent<PlayerController>();
        pc.jumpForce = 6f;
        pc.moveSpeed = 4f;

        // 6. Oyun döngüsü: boş GameManager objesi, Player Transform atanmış
        var gmObj = new GameObject("GameManager");
        gmObj.AddComponent<GameManager>().player = sphere.transform;

        // Kamera: topu ve zemini görecek şekilde (portrait ekran için)
        var cam = Camera.main;
        if (cam != null)
        {
            cam.transform.position = new Vector3(0f, 11f, -12f);
            cam.transform.LookAt(new Vector3(0f, 1f, 0f));
            var follow = cam.GetComponent<SmoothFollow>();
            if (follow == null) follow = cam.gameObject.AddComponent<SmoothFollow>();
            follow.target = sphere.transform;
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        // 7. Build Settings: Add Open Scenes
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();
        Debug.Log("[Proje8] Sahne ve ayarlar hazir.");
    }

    [MenuItem("Proje8/Android APK Al")]
    public static void AndroidBuild()
    {
        Directory.CreateDirectory("Build");
        var options = new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = ApkPath,
            target = BuildTarget.Android,
            targetGroup = BuildTargetGroup.Android,
            options = BuildOptions.None,
        };
        EditorUserBuildSettings.buildAppBundle = false;
        var report = BuildPipeline.BuildPlayer(options);
        Debug.Log($"[Proje8] Build sonucu: {report.summary.result}, boyut={report.summary.totalSize / (1024 * 1024)} MB, sure={report.summary.totalTime}");
        if (Application.isBatchMode)
            EditorApplication.Exit(report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded ? 0 : 1);
    }

    static void SetActiveInputHandling(int value)
    {
        var settings = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
        if (settings.Length == 0) return;
        var so = new SerializedObject(settings[0]);
        var prop = so.FindProperty("activeInputHandler");
        if (prop != null && prop.intValue != value)
        {
            prop.intValue = value;
            so.ApplyModifiedProperties();
        }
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
}
