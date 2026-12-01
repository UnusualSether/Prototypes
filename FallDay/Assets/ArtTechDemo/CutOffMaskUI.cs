using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

// Inverted mask image: draws only OUTSIDE the parent Mask's shape (stencil NotEqual),
// used for the "closing circle" style transition.
public class CutOffMaskUI : Image
{
    // The cutout material is created at runtime. It used to be re-created on every call and held by
    // nothing but the CanvasRenderer, so the Resources.UnloadUnusedAssets() that a scene load runs
    // destroyed it: the image stayed "active" but drew nothing until it was disabled/enabled again.
    // Keep one cached instance, flag it so it is never unloaded, and only rebuild it when the
    // material coming from the Mask changes.
    private Material cutoff_material;
    private Material cutoff_source;

    public override Material materialForRendering
    {
        get
        {
            Material source = base.materialForRendering;

            if (cutoff_material == null || cutoff_source != source)
            {
                DestroyCutoffMaterial();

                cutoff_material = new Material(source);
                cutoff_material.hideFlags = HideFlags.HideAndDontSave; // includes DontUnloadUnusedAsset
                cutoff_material.SetInt("_StencilComp", (int)CompareFunction.NotEqual);
                cutoff_source = source;
            }

            return cutoff_material;
        }
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    protected override void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        base.OnDisable();
    }

    // Safety net for objects kept alive with DontDestroyOnLoad: force the material to be
    // re-applied after every scene load.
    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        SetMaterialDirty();
    }

    protected override void OnDestroy()
    {
        DestroyCutoffMaterial();
        base.OnDestroy();
    }

    private void DestroyCutoffMaterial()
    {
        if (cutoff_material == null)
        {
            return;
        }

        if (Application.isPlaying)
        {
            Destroy(cutoff_material);
        }
        else
        {
            DestroyImmediate(cutoff_material);
        }

        cutoff_material = null;
        cutoff_source = null;
    }
}
