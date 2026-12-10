using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Hopka
{
    /* Przygotowanie projektu i build APK. Z wiersza poleceń:
       Unity -batchmode -quit -projectPath ... -executeMethod Hopka.HopkaBuild.Android
       APK ma ten sam identyfikator i klucz co stara apka WebView (gra-app), więc instaluje się jako aktualizacja. */
    static class HopkaBuild
    {
        public const string Version = "2.0.1";
        public const int VersionCode = 11;
        const string Keystore = "C:/Users/mckad/Desktop/skrypty/gra-app/keystore/app.keystore";
        const string ScenePath = "Assets/Scenes/Game.unity";
        public const string Output = "E:/Unity-projects/Hopka/Builds/gra.apk";

        [MenuItem("Hopka/Ustaw projekt")]
        public static void Setup()
        {
            if (!File.Exists(ScenePath))
            {
                Directory.CreateDirectory("Assets/Scenes");
                var sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                EditorSceneManager.SaveScene(sc, ScenePath);
            }
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

            var t = NamedBuildTarget.Android;
            PlayerSettings.SetApplicationIdentifier(t, "pl.kadrixter.gra");
            PlayerSettings.bundleVersion = Version;
            PlayerSettings.Android.bundleVersionCode = VersionCode;
            PlayerSettings.companyName = "Kadrixter";
            PlayerSettings.productName = "Hopka";
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel30;
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.SetScriptingBackend(t, ScriptingImplementation.IL2CPP);
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.Android.useCustomKeystore = true;
            PlayerSettings.Android.keystoreName = Keystore;
            PlayerSettings.Android.keystorePass = "android";
            PlayerSettings.Android.keyaliasName = "androiddebugkey";
            PlayerSettings.Android.keyaliasPass = "android";
            EditorUserBuildSettings.buildAppBundle = false;
            QualitySettings.antiAliasing = 4;
            IncludeShader("Standard");
            AssetDatabase.SaveAssets();
            Debug.Log("[Hopka] Projekt ustawiony");
        }

        /* materiały powstają w kodzie, więc bez tego build wyrzuca shader i wszystko jest różowe */
        static void IncludeShader(string name)
        {
            var sh = Shader.Find(name);
            var gs = new SerializedObject(AssetDatabase.LoadAssetAtPath<Object>("ProjectSettings/GraphicsSettings.asset"));
            var list = gs.FindProperty("m_AlwaysIncludedShaders");
            for (int i = 0; i < list.arraySize; i++)
                if (list.GetArrayElementAtIndex(i).objectReferenceValue == sh) return;
            list.InsertArrayElementAtIndex(list.arraySize);
            list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = sh;
            gs.ApplyModifiedProperties();
        }

        [MenuItem("Hopka/Build APK")]
        public static void Android()
        {
            Setup();
            Directory.CreateDirectory(Path.GetDirectoryName(Output));
            var rep = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath }, locationPathName = Output,
                target = BuildTarget.Android, targetGroup = BuildTargetGroup.Android, options = BuildOptions.None
            });
            var errs = string.Join("\n", rep.steps.SelectMany(s => s.messages)
                .Where(m => m.type is LogType.Error or LogType.Exception).Select(m => m.content).Take(8));
            string res = $"{rep.summary.result} size={rep.summary.totalSize} time={rep.summary.totalTime}\n{errs}";
            File.WriteAllText("Builds/build_result.txt", res);
            Debug.Log("[Hopka] Android build: " + res);
            if (Application.isBatchMode) EditorApplication.Exit(rep.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded ? 0 : 1);
        }
    }
}
