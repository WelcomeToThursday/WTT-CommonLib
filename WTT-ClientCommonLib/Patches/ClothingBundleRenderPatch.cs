using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using EFT;
using EFT.Customization;
using HarmonyLib;
using SPTushonka.Reflection.Patching;
using UnityEngine;
using WTTClientCommonLib.Helpers;
using NativeTask = Il2CppSystem.Threading.Tasks;
using Object = UnityEngine.Object;
using RenderModelResult = IconCreatorBase<EFT.Customization.CustomizationClothing, EFT.Customization.ClothingIcon>.RenderModelResult;

namespace WTTClientCommonLib.Patches;

internal class ClothingBundleRendererPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(ClothingIconCreator), nameof(ClothingIconCreator.RenderModel));
    }

    [PatchPrefix]
    private static bool PatchPrefix(
        ClothingIconCreator __instance,
        CustomizationClothing clothing,
        IconCreatorBase<CustomizationClothing, ClothingIcon>.SpriteFactory spriteFactory,
        ref NativeTask.Task<RenderModelResult> __result
    )
    {
        try
        {
            // Get the asset and all SkinnedMeshRenderers
            GameObject asset = null;
            try
            {
                asset = __instance._easyAssets.GetAsset<GameObject>(clothing.Prefab.path, clothing.Prefab.rcid);
            }
            catch (Exception ex)
            {
                // Bundle not loaded, fall back to original method
                LogHelper.LogDebug($"Bundle not loaded for {clothing.Prefab.path}, using original method {ex.Message}");
                return true;
            }
            if (asset == null)
            {
                return true;
            }

            var allRenderers = new List<SkinnedMeshRenderer>();
            foreach (var renderer in asset.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                // Inactive models are other versions of the outfit, such as one with the hood up
                if (renderer.gameObject.activeSelf)
                {
                    allRenderers.Add(renderer);
                }
            }

            if (allRenderers.Count == 0)
            {
                return true;
            }

            if (allRenderers.Count == 1)
            {
                // The original only copies the first material, so the icon misses every other part of the mesh
                var model = allRenderers[0];
                if (model.sharedMesh == null || model.sharedMaterials.Length <= 1)
                {
                    return true;
                }

                var singleCompletion = new NativeTask.TaskCompletionSource<RenderModelResult>();
                WTTClientCommonLib.Instance.RunCoroutine(
                    RenderSingleModel(__instance, spriteFactory, model, asset.GetComponent<PreviewPivot>(), singleCompletion)
                );
                __result = singleCompletion.Task;
                return false;
            }

            // Count total unique materials across all renderers
            var uniqueMaterials = new HashSet<Material>();
            foreach (var renderer in allRenderers)
            {
                if (renderer.sharedMaterials != null)
                {
                    foreach (var mat in renderer.sharedMaterials)
                    {
                        if (mat != null)
                        {
                            uniqueMaterials.Add(mat);
                        }
                    }
                }
            }

            // Only apply patch if there are multiple materials (custom clothing)
            // Skip if 1 or fewer materials found
            if (uniqueMaterials.Count <= 1)
            {
                Logger.LogDebug($"Skipping patch: Only {uniqueMaterials.Count} unique materials found");
                return true;
            }

            // Create a parent object to hold all mesh objects
            var parentObject = new GameObject("ClothingBundleParent") { layer = LayersMaskController.WeaponPreview };
            parentObject.transform.SetPositionAndRotation(
                __instance._clothingMeshContainer.transform.position,
                __instance._clothingMeshContainer.transform.rotation
            );

            // Create a GameObject for each SkinnedMeshRenderer
            foreach (var skinnedRenderer in allRenderers)
            {
                if (skinnedRenderer.sharedMesh != null && skinnedRenderer.enabled)
                {
                    var meshObject = new GameObject(skinnedRenderer.name + "_Preview") { layer = parentObject.layer };
                    meshObject.transform.SetParent(parentObject.transform, false);

                    var mf = meshObject.AddComponent<MeshFilter>();
                    var mr = meshObject.AddComponent<MeshRenderer>();

                    mf.sharedMesh = skinnedRenderer.sharedMesh;
                    mr.sharedMaterials = skinnedRenderer.sharedMaterials;

                    // Copy transform from original skinned renderer
                    meshObject.transform.localPosition = skinnedRenderer.transform.localPosition;
                    meshObject.transform.localRotation = skinnedRenderer.transform.localRotation;
                    meshObject.transform.localScale = skinnedRenderer.transform.localScale;
                }
            }

            var completion = new NativeTask.TaskCompletionSource<RenderModelResult>();
            WTTClientCommonLib.Instance.RunCoroutine(CompleteRendering(__instance, spriteFactory, parentObject, asset, completion));
            __result = completion.Task;
            return false;
        }
        catch (Exception e)
        {
            Logger.LogError($"Error in ClothingBundleRendererPatch: {e}");
            return true; // Fall back to original method
        }
    }

    private static IEnumerator RenderSingleModel(
        ClothingIconCreator instance,
        IconCreatorBase<CustomizationClothing, ClothingIcon>.SpriteFactory spriteFactory,
        SkinnedMeshRenderer model,
        PreviewPivot pivot,
        NativeTask.TaskCompletionSource<RenderModelResult> completion
    )
    {
        while (instance._containerIsBusy)
        {
            yield return null;
        }

        var renderResult = new RenderModelResult();

        instance._containerIsBusy = true;
        try
        {
            // The container is gone when the clothing screen was closed while waiting
            if (instance._clothingMeshContainer == null)
            {
                yield break;
            }

            instance._clothingMeshContainer.SetActive(true);
            instance._filter.sharedMesh = model.sharedMesh;
            instance._renderer.sharedMaterials = model.sharedMaterials;

            var renderTask = spriteFactory.Invoke(instance._clothingMeshContainer, pivot);
            while (!renderTask.IsCompleted)
            {
                yield return null;
            }

            if (renderTask.IsCanceled)
            {
                yield break;
            }

            if (renderTask.IsFaulted)
            {
                Logger.LogError($"Clothing icon rendering failed: {renderTask.Exception}");
                yield break;
            }

            renderResult = new RenderModelResult(renderTask.Result, true);
        }
        finally
        {
            // The original only replaces the first material, so leftover ones would show up on the next icon
            if (instance._renderer != null)
            {
                instance._renderer.sharedMaterials = new[] { instance._renderer.sharedMaterial };
            }

            instance._containerIsBusy = false;
            completion.TrySetResult(renderResult);
        }
    }

    private static IEnumerator CompleteRendering(
        ClothingIconCreator instance,
        IconCreatorBase<CustomizationClothing, ClothingIcon>.SpriteFactory spriteFactory,
        GameObject parentObject,
        GameObject asset,
        NativeTask.TaskCompletionSource<RenderModelResult> completion
    )
    {
        while (instance._containerIsBusy)
        {
            yield return null;
        }

        var originalGameObject = instance._clothingMeshContainer;
        var originalMeshFilter = instance._filter;
        var originalMeshRenderer = instance._renderer;
        Mesh? boundsMesh = null;
        var renderResult = new RenderModelResult();

        instance._containerIsBusy = true;
        try
        {
            // Ensure the parent object is active
            if (!parentObject.activeSelf)
            {
                parentObject.SetActive(true);
            }

            // Rotate all child meshes
            foreach (Transform child in parentObject.transform)
            {
                child.Rotate(90f, 0f, 0f, Space.Self);
            }

            // NOW calculate combined bounds from all child meshes (with rotation applied)
            var combinedBounds = new Bounds(Vector3.zero, Vector3.zero);
            var boundsInitialized = false;
            var validMeshCount = 0;

            foreach (Transform child in parentObject.transform)
            {
                var mf = child.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null)
                {
                    var childBounds = mf.sharedMesh.bounds;

                    // Validate the bounds
                    if (childBounds.size.magnitude < 0.001f)
                    {
                        Logger.LogWarning($"Skipping mesh with invalid bounds: {child.name}");
                        continue;
                    }

                    // Calculate world-space bounds for this mesh
                    // Get all corners of the mesh bounds
                    var corners = new Vector3[8];
                    var center = childBounds.center;
                    var extents = childBounds.extents;

                    corners[0] = center + new Vector3(-extents.x, -extents.y, -extents.z);
                    corners[1] = center + new Vector3(extents.x, -extents.y, -extents.z);
                    corners[2] = center + new Vector3(-extents.x, extents.y, -extents.z);
                    corners[3] = center + new Vector3(extents.x, extents.y, -extents.z);
                    corners[4] = center + new Vector3(-extents.x, -extents.y, extents.z);
                    corners[5] = center + new Vector3(extents.x, -extents.y, extents.z);
                    corners[6] = center + new Vector3(-extents.x, extents.y, extents.z);
                    corners[7] = center + new Vector3(extents.x, extents.y, extents.z);

                    // Transform corners to parent space
                    for (var i = 0; i < corners.Length; i++)
                    {
                        corners[i] = child.TransformPoint(corners[i]);
                        corners[i] = parentObject.transform.InverseTransformPoint(corners[i]);
                    }

                    // Create bounds from transformed corners
                    var worldBounds = new Bounds(corners[0], Vector3.zero);
                    for (var i = 1; i < corners.Length; i++)
                    {
                        worldBounds.Encapsulate(corners[i]);
                    }

                    if (!boundsInitialized)
                    {
                        combinedBounds = worldBounds;
                        boundsInitialized = true;
                    }
                    else
                    {
                        combinedBounds.Encapsulate(worldBounds);
                    }

                    validMeshCount++;
                }
            }

            LogHelper.LogDebug($"Rendering with {validMeshCount} valid meshes. Bounds size: {combinedBounds.size}");

            if (validMeshCount == 0)
            {
                Logger.LogWarning("No valid meshes found for rendering");
                yield break;
            }

            // Temporarily replace the instance's GameObject with our multi-mesh object
            instance._clothingMeshContainer = parentObject;

            // Create a dummy mesh with the combined bounds
            boundsMesh = new Mesh { bounds = combinedBounds };

            var parentMeshFilter = parentObject.AddComponent<MeshFilter>();
            parentMeshFilter.sharedMesh = boundsMesh;
            instance._filter = parentMeshFilter;

            // Add a MeshRenderer to the parent
            var parentMeshRenderer = parentObject.AddComponent<MeshRenderer>();
            instance._renderer = parentMeshRenderer;

            // Get the PreviewPivot component
            var pivot = asset?.GetComponent<PreviewPivot>();

            // Use the sprite factory with our multi-mesh object
            var renderTask = spriteFactory.Invoke(parentObject, pivot);
            while (!renderTask.IsCompleted)
            {
                yield return null;
            }

            if (renderTask.IsCanceled)
            {
                yield break;
            }

            if (renderTask.IsFaulted)
            {
                Logger.LogError($"Clothing icon rendering failed: {renderTask.Exception}");
                yield break;
            }

            renderResult = new RenderModelResult(renderTask.Result, true);
        }
        finally
        {
            instance._clothingMeshContainer = originalGameObject;
            instance._filter = originalMeshFilter;
            instance._renderer = originalMeshRenderer;
            instance._containerIsBusy = false;

            if (parentObject != null)
            {
                Object.Destroy(parentObject);
            }

            if (boundsMesh != null)
            {
                Object.Destroy(boundsMesh);
            }

            completion.TrySetResult(renderResult);
        }
    }
}
