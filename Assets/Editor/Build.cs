using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using System.IO;

public static class Build {
  [MenuItem("Taksi/APK yaratish")]
  static void Apk() {
    PreExport();
    BuildPipeline.BuildPlayer(new[] { "Assets/Main.unity" }, "TaksiToshkent.apk", BuildTarget.Android, BuildOptions.None);
  }

  // Unity Build Automation: Pre-Export Method = Build.PreExport
  public static void PreExport() {
    Directory.CreateDirectory("Assets/Resources");
    if (!File.Exists("Assets/Resources/M.mat"))
      AssetDatabase.CreateAsset(new Material(Shader.Find("Standard")), "Assets/Resources/M.mat");
    var s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
    EditorSceneManager.SaveScene(s, "Assets/Main.unity");
    PlayerSettings.productName = "TAKSI TOSHKENT REALISTIC";
    PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.taksitoshkent.realistic");
    PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
    EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene("Assets/Main.unity", true) };
    AssetDatabase.SaveAssets();
  }
}
