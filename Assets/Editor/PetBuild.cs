using System;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Phoebe.Editor
{
    public static class PetBuild
    {
        const string SceneFile="Assets/Scenes/Seaside.unity";
        static void Art(string file,bool mip,int width)
        {
            var importer=(TextureImporter)AssetImporter.GetAtPath(file);
            if(importer==null)throw new Exception("Missing artwork: "+file);
            importer.textureType=TextureImporterType.Default;
            importer.textureCompression=TextureImporterCompression.Uncompressed;
            importer.alphaIsTransparency=true;
            importer.npotScale=TextureImporterNPOTScale.None;
            importer.maxTextureSize=width;
            importer.mipmapEnabled=mip;
            importer.filterMode=mip?FilterMode.Trilinear:FilterMode.Bilinear;
            importer.wrapMode=TextureWrapMode.Clamp;
            importer.SaveAndReimport();
        }

        // Run once after creating the project. Later builds keep scene edits intact.
        public static void Setup()
        {
            Art("Assets/Resources/Phoebe.png",true,2048);
            Art("Assets/PreviewDesk.png",false,4096);
            Art("Assets/PhoebeIcon.png",false,512);
            PlayerSettings.productName="Phoebe Desktop";
            PlayerSettings.companyName="Seaside";
            PlayerSettings.bundleVersion="0.4.3";
            PlayerSettings.colorSpace=ColorSpace.Gamma;
            PlayerSettings.runInBackground=true;
            PlayerSettings.visibleInBackground=true;
            PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth=320;
            PlayerSettings.defaultScreenHeight=320;
            PlayerSettings.allowFullscreenSwitch=false;
            PlayerSettings.resizableWindow=false;
            PlayerSettings.forceSingleInstance=true;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone,ScriptingImplementation.Mono2x);
            var appIcon=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/PhoebeIcon.png");
            PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Unknown,new[]{appIcon});
            if(!AssetDatabase.LoadAssetAtPath<SceneAsset>(SceneFile))
            {
                var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
                var camera=new GameObject("Portrait camera",typeof(Camera)).GetComponent<Camera>();
                camera.tag="MainCamera";
                camera.transform.position=new Vector3(540,-337.5f,-20);
                camera.orthographic=true;camera.orthographicSize=337.5f;
                camera.backgroundColor=new Color(.32f,.36f,.55f,1);
                camera.clearFlags=CameraClearFlags.SolidColor;
                camera.allowMSAA=false;camera.allowHDR=false;
                var pet=new GameObject("Phoebe • Desktop Pet",typeof(DesktopPet)).GetComponent<DesktopPet>();
                var so=new SerializedObject(pet);
                so.FindProperty("portrait").objectReferenceValue=camera;
                so.FindProperty("previewDesk").objectReferenceValue=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/PreviewDesk.png");
                so.ApplyModifiedPropertiesWithoutUndo();
                if(!EditorSceneManager.SaveScene(scene,SceneFile))throw new Exception("Cannot save desktop scene");
            }
            EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(SceneFile,true)};
            AssetDatabase.SaveAssets();
            BuildWindows();
        }
        [MenuItem("Phoebe/Build Windows Pet")]
        public static void BuildWindows()
        {
            PetProof.CheckMotion();
            bool staged=Array.IndexOf(Environment.GetCommandLineArgs(),"-phoebeStage")>=0;
            var result=BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                scenes=new[]{SceneFile},locationPathName=staged?"Build/Stage/Windows/Phoebe.exe":"Build/Windows/Phoebe.exe",
                target=BuildTarget.StandaloneWindows64,options=BuildOptions.None
            });
            if(result.summary.result!=BuildResult.Succeeded)
                throw new Exception("Windows build: "+result.summary.result);
        }
    }
}
