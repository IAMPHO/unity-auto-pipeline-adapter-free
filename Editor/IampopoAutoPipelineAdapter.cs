// Copyright (c) 2026 NITIPHAT BOONLUE (IAMPOPO Studio).
// Licensed under the MIT License. See LICENSE in the repository root.

using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Iampopo.PipelineAdapter.EditorTools
{
    /// <summary>
    /// Automatically detects the active Unity Render Pipeline (Built-in, URP, or HDRP)
    /// and upgrades materials, PBR texture assignments, scene lights, and cameras cleanly
    /// without external package dependencies.
    /// </summary>
    [InitializeOnLoad]
    public class IampopoAutoPipelineAdapter : AssetPostprocessor
    {
        private const string PrefAutoRunKey = "Iampopo_AutoPipelineAdapter_AutoRun";
        private static bool s_Scheduled;

        static IampopoAutoPipelineAdapter()
        {
            EditorSceneManager.sceneOpened += OnSceneOpened;
            if (EditorPrefs.GetBool(PrefAutoRunKey, true))
            {
                ScheduleUpgrade();
            }
        }

        private static void OnPostprocessAllAssets(
            string[] importedAssets,
            string[] deletedAssets,
            string[] movedAssets,
            string[] movedFromAssetPaths)
        {
            if (importedAssets == null || !EditorPrefs.GetBool(PrefAutoRunKey, true)) return;
            foreach (string path in importedAssets)
            {
                if (path.EndsWith(".mat", StringComparison.OrdinalIgnoreCase) &&
                    path.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase))
                {
                    ScheduleUpgrade();
                    return;
                }
            }
        }

        private static void OnSceneOpened(Scene scene, OpenSceneMode mode)
        {
            if (!EditorPrefs.GetBool(PrefAutoRunKey, true)) return;
            if (scene.IsValid() && scene.path.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase))
            {
                ConfigureSceneForActivePipeline(scene);
            }
        }

        private static void ScheduleUpgrade()
        {
            if (s_Scheduled) return;
            s_Scheduled = true;
            EditorApplication.delayCall += () =>
            {
                s_Scheduled = false;
                if (Application.isBatchMode) return;
                UpgradeMaterialsInFolder("Assets", verbose: false);
                Scene active = SceneManager.GetActiveScene();
                if (active.IsValid() && active.path.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase))
                {
                    ConfigureSceneForActivePipeline(active);
                }
            };
        }

        /// <summary>Detect Built-in, URP, or HDRP safely without compile-time SRP package dependencies.</summary>
        public static string DetectPipeline()
        {
            RenderPipelineAsset rp = GraphicsSettings.defaultRenderPipeline;
            if (rp == null) rp = QualitySettings.renderPipeline;
            if (rp == null) return "Builtin";
            string tn = rp.GetType().Name;
            if (tn.IndexOf("Universal", StringComparison.OrdinalIgnoreCase) >= 0) return "URP";
            if (tn.IndexOf("HD", StringComparison.OrdinalIgnoreCase) >= 0 ||
                tn.IndexOf("HighDefinition", StringComparison.OrdinalIgnoreCase) >= 0) return "HDRP";
            return "Builtin";
        }

        [MenuItem("Tools/IAMPOPO Studio/Auto Pipeline Adapter/Upgrade Selected Folder (Built-in, URP, HDRP)")]
        public static void UpgradeSelectedFolderMenu()
        {
            string folder = GetSelectedProjectFolderOrDefault();
            int updated = UpgradeMaterialsInFolder(folder, verbose: true);
            Scene active = SceneManager.GetActiveScene();
            if (active.IsValid()) ConfigureSceneForActivePipeline(active);
            EditorUtility.DisplayDialog(
                "IAMPOPO Auto Pipeline Adapter",
                $"Detected Pipeline: {DetectPipeline()}\nScanned Folder: {folder}\nMaterials Upgraded: {updated}",
                "OK"
            );
        }

        [MenuItem("Tools/IAMPOPO Studio/Auto Pipeline Adapter/Upgrade All Assets Materials")]
        public static void UpgradeAllAssetsMenu()
        {
            UpgradeMaterialsInFolder("Assets", verbose: true);
            Scene active = SceneManager.GetActiveScene();
            if (active.IsValid()) ConfigureSceneForActivePipeline(active);
        }

        [MenuItem("Tools/IAMPOPO Studio/Auto Pipeline Adapter/Toggle Auto-Run On Import")]
        public static void ToggleAutoRunMenu()
        {
            bool next = !EditorPrefs.GetBool(PrefAutoRunKey, true);
            EditorPrefs.SetBool(PrefAutoRunKey, next);
            Debug.Log($"[IAMPOPO AutoPipelineAdapter] Auto-run on import is now: {(next ? "ENABLED" : "DISABLED")}");
        }

        private static string GetSelectedProjectFolderOrDefault()
        {
            foreach (UnityEngine.Object obj in Selection.GetFiltered(typeof(UnityEngine.Object), SelectionMode.Assets))
            {
                string path = AssetDatabase.GetAssetPath(obj);
                if (string.IsNullOrEmpty(path)) continue;
                if (AssetDatabase.IsValidFolder(path)) return path;
                string dir = Path.GetDirectoryName(path)?.Replace("\\", "/");
                if (!string.IsNullOrEmpty(dir)) return dir;
            }
            return "Assets";
        }

        private static Texture2D FindSiblingTexture(string matDir, string baseName, string suffix)
        {
            string rootDir = Path.GetDirectoryName(matDir)?.Replace("\\", "/") ?? "Assets";
            string[] candidates =
            {
                $"{rootDir}/Textures/{baseName}_{suffix}.png",
                $"{rootDir}/Textures/{baseName}_{suffix}.tga",
                $"{matDir}/{baseName}_{suffix}.png",
                $"{matDir}/Textures/{baseName}_{suffix}.png",
            };
            foreach (string c in candidates)
            {
                Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(c);
                if (tex != null) return tex;
            }
            return null;
        }

        public static int UpgradeMaterialsInFolder(string folderPath, bool verbose)
        {
            if (string.IsNullOrEmpty(folderPath) || !AssetDatabase.IsValidFolder(folderPath)) return 0;
            string pipe = DetectPipeline();
            Shader targetShader = pipe == "URP"
                ? Shader.Find("Universal Render Pipeline/Lit")
                : (pipe == "HDRP" ? Shader.Find("HDRP/Lit") : Shader.Find("Standard"));
            if (targetShader == null) return 0;

            string[] guids = AssetDatabase.FindAssets("t:Material", new[] { folderPath });
            int changed = 0;
            foreach (string g in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(g);
                if (!path.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase)) continue;
                Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (m == null) continue;

                bool needsSwitch = m.shader == null ||
                                   (m.shader.name != targetShader.name &&
                                    (m.shader.name == "Standard" ||
                                     m.shader.name == "Universal Render Pipeline/Lit" ||
                                     m.shader.name == "HDRP/Lit" ||
                                     m.shader.name.Contains("Hidden/InternalErrorShader")));
                if (!needsSwitch && !verbose) continue;

                string matDir = Path.GetDirectoryName(path)?.Replace("\\", "/") ?? "Assets";
                string baseName = m.name;

                Texture2D alb = (Texture2D)GetFirstTexture(m, "_MainTex", "_BaseMap", "_BaseColorMap")
                                ?? FindSiblingTexture(matDir, baseName, "Albedo");
                Texture2D nrm = (Texture2D)GetFirstTexture(m, "_BumpMap", "_NormalMap")
                                ?? FindSiblingTexture(matDir, baseName, "Normal");
                Texture2D ms  = (Texture2D)GetFirstTexture(m, "_MetallicGlossMap", "_MaskMap")
                                ?? FindSiblingTexture(matDir, baseName, "MetallicSmoothness");
                Texture2D ao  = (Texture2D)GetFirstTexture(m, "_OcclusionMap")
                                ?? FindSiblingTexture(matDir, baseName, "AO");
                Texture2D em  = (Texture2D)GetFirstTexture(m, "_EmissionMap", "_EmissiveColorMap")
                                ?? FindSiblingTexture(matDir, baseName, "Emissive");

                m.shader = targetShader;
                if (pipe == "URP")
                {
                    if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white);
                    if (alb != null && m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", alb);
                    if (nrm != null && m.HasProperty("_BumpMap")) { m.EnableKeyword("_NORMALMAP"); m.SetTexture("_BumpMap", nrm); if (m.HasProperty("_BumpScale")) m.SetFloat("_BumpScale", 0.85f); }
                    if (ms != null && m.HasProperty("_MetallicGlossMap")) { m.EnableKeyword("_METALLICSPECGLOSSMAP"); m.SetTexture("_MetallicGlossMap", ms); if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.85f); }
                    if (ao != null && m.HasProperty("_OcclusionMap")) { m.SetTexture("_OcclusionMap", ao); if (m.HasProperty("_OcclusionStrength")) m.SetFloat("_OcclusionStrength", 0.55f); }
                    if (em != null && m.HasProperty("_EmissionMap")) { m.EnableKeyword("_EMISSION"); m.SetTexture("_EmissionMap", em); if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", new Color(1.25f, 1.25f, 1.25f)); }
                }
                else if (pipe == "HDRP")
                {
                    if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white);
                    if (alb != null && m.HasProperty("_BaseColorMap")) m.SetTexture("_BaseColorMap", alb);
                    if (nrm != null && m.HasProperty("_NormalMap")) { m.EnableKeyword("_NORMALMAP"); m.SetTexture("_NormalMap", nrm); if (m.HasProperty("_NormalScale")) m.SetFloat("_NormalScale", 0.85f); if (m.HasProperty("_NormalMapSpace")) m.SetFloat("_NormalMapSpace", 0f); }
                    if (ms != null && m.HasProperty("_MaskMap")) { m.EnableKeyword("_MASKMAP"); m.SetTexture("_MaskMap", ms); if (m.HasProperty("_MetallicRemapMax")) m.SetFloat("_MetallicRemapMax", 1.0f); if (m.HasProperty("_SmoothnessRemapMax")) m.SetFloat("_SmoothnessRemapMax", 0.88f); if (m.HasProperty("_AORemapMin")) m.SetFloat("_AORemapMin", 0.45f); }
                    if (em != null && m.HasProperty("_EmissiveColorMap")) { m.SetTexture("_EmissiveColorMap", em); if (m.HasProperty("_EmissiveColor")) m.SetColor("_EmissiveColor", new Color(1.25f, 1.25f, 1.25f)); }
                }
                else
                {
                    if (alb != null) m.SetTexture("_MainTex", alb);
                    if (nrm != null) { m.EnableKeyword("_NORMALMAP"); m.SetTexture("_BumpMap", nrm); m.SetFloat("_BumpScale", 0.85f); }
                    if (ms != null) { m.EnableKeyword("_METALLICGLOSSMAP"); m.SetTexture("_MetallicGlossMap", ms); m.SetFloat("_GlossMapScale", 0.9f); }
                    if (ao != null) { m.SetTexture("_OcclusionMap", ao); m.SetFloat("_OcclusionStrength", 0.55f); }
                    if (em != null) { m.EnableKeyword("_EMISSION"); m.SetTexture("_EmissionMap", em); m.SetColor("_EmissionColor", new Color(1.25f, 1.25f, 1.25f)); }
                }
                EditorUtility.SetDirty(m);
                changed++;
            }

            if (changed > 0)
            {
                AssetDatabase.SaveAssets();
                Debug.Log($"[IAMPOPO AutoPipelineAdapter] Upgraded {changed} materials in '{folderPath}' for {pipe} pipeline.");
            }
            return changed;
        }

        private static Texture GetFirstTexture(Material m, params string[] props)
        {
            foreach (string p in props)
            {
                if (m.HasProperty(p))
                {
                    Texture t = m.GetTexture(p);
                    if (t != null) return t;
                }
            }
            return null;
        }

        public static void ConfigureSceneForActivePipeline(Scene scene)
        {
            string pipe = DetectPipeline();
            if (pipe == "Builtin") return;

            Type addLightType = pipe == "HDRP"
                ? Type.GetType("UnityEngine.Rendering.HighDefinition.HDAdditionalLightData, Unity.RenderPipelines.HighDefinition.Runtime")
                : Type.GetType("UnityEngine.Rendering.Universal.UniversalAdditionalLightData, Unity.RenderPipelines.Universal.Runtime");
            Type addCamType = pipe == "HDRP"
                ? Type.GetType("UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData, Unity.RenderPipelines.HighDefinition.Runtime")
                : Type.GetType("UnityEngine.Rendering.Universal.UniversalAdditionalCameraData, Unity.RenderPipelines.Universal.Runtime");

            bool dirty = false;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Light l in root.GetComponentsInChildren<Light>(true))
                {
                    if (addLightType != null && l.GetComponent(addLightType) == null)
                    {
                        l.gameObject.AddComponent(addLightType);
                        dirty = true;
                    }
                    if (pipe == "HDRP" && l.type == LightType.Directional && l.intensity < 100f)
                    {
                        l.intensity = 35000f;
                        dirty = true;
                    }
                }
                foreach (Camera c in root.GetComponentsInChildren<Camera>(true))
                {
                    if (addCamType != null && c.GetComponent(addCamType) == null)
                    {
                        c.gameObject.AddComponent(addCamType);
                        dirty = true;
                    }
                }
            }
            if (dirty) EditorSceneManager.MarkSceneDirty(scene);
        }
    }
}
