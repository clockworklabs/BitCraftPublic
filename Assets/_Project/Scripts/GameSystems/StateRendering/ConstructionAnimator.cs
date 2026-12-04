using System;
using System.Collections;
using System.Collections.Generic;
using BitCraft.GameSystems.AssetManagement;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public class ConstructionAnimator : MonoBehaviour
{
    [SerializeField, Tooltip("The time we should wait before animating")]
    private float animationWaitTime = 1;
    [SerializeField, Tooltip("The amount of time the animation should take")]
    private float animationAnimateTime = 2;
    [SerializeField, Tooltip("The amount of time to wait after the animation is complete")]
    private float animationEndTime = 2;
    [SerializeField, Tooltip("The amount of time to keep the dust effect alive for")]
    private float dustTime = 2.0f;

    struct ConstructionInstance
    {
        // submesh is only used for construction instancing
        public int submesh;
        public Mesh mesh;
        public Matrix4x4 instance;
        public int layer;
        public ShadowCastingMode shadowCasting;
        public MaterialPropertyBlock block;
        public bool receiveShadows;
    }

    public enum State
    {
        RenderingAnimation,
        DustPoof
    }

    private readonly List<ConstructionInstance> _constructionInstances = new List<ConstructionInstance>();
    private readonly List<ConstructionInstance> _blueprintInstances = new List<ConstructionInstance>();
    private readonly List<ConstructionInstance> _dirtDecalInstances = new List<ConstructionInstance>();
    private float _buildingOriginY;
    private float _buildingHeight;
    private bool _animationPlaying;
    private float _stateStartTime;
    private Material _constructionMat;
    private Material _blueprintMat;
    private Material _dirtDecalMat;
    private Material _basicFireMat;
    private bool _replayMode;
    private GameObject _dustEffectPrefab;
    private GameObject _dustEffectInst;
    private State _state = State.RenderingAnimation;

    private static readonly int BuildingOrigin = Shader.PropertyToID("_BuildingOrigin");
    private static readonly int BuildingHeight = Shader.PropertyToID("_BuildingHeight");
    private static readonly int Albedo = Shader.PropertyToID("_BaseColor");
    private static readonly int BaseMap = Shader.PropertyToID("_BaseMap");
    private static readonly int NormalMap = Shader.PropertyToID("_NormalMap");
    private static readonly int EnableNormalMap = Shader.PropertyToID("_EnableNormalMap");
    private static readonly int Cutoff = Shader.PropertyToID("_Cutoff");
    private static readonly int Metallic = Shader.PropertyToID("_Metallic");
    private static readonly int Smoothness = Shader.PropertyToID("_Smoothness");
    private static readonly int EnableMetallic = Shader.PropertyToID("_EnableMetallic");
    private static readonly int Tint = Shader.PropertyToID("Color_5EA3F93E");
    private static readonly int BaseTexture = Shader.PropertyToID("Texture2D_A163A804");
    private static readonly int AnimationStartTime = Shader.PropertyToID("_AnimationStartTime");
    private static readonly int AnimationWaitTime = Shader.PropertyToID("_AnimationWaitTime");
    private static readonly int AnimationAnimateTime = Shader.PropertyToID("_AnimationAnimateTime");
    private static readonly int AnimationEndTime = Shader.PropertyToID("_AnimationEndTime");
    private static readonly int RockSmoothness = Shader.PropertyToID("Vector1_369996F8");
    private static readonly int RockTexture = Shader.PropertyToID("Texture2D_9CC73F76");
    private static readonly int MetallicGloss = Shader.PropertyToID("_MetallicGlossMap");
    private static readonly int DirtTexture = Shader.PropertyToID("Texture2D_cacc835047f945bebc41d5f0828340a0");
    private static readonly int DirtNormal = Shader.PropertyToID("Texture2D_2f6ca13f9e9e44f5843a534e30a8007d");
    private static readonly int ConstructionProgress = Shader.PropertyToID("_ConstructionProgress");
    private static readonly int InnerColor = Shader.PropertyToID("Color_AD15ED16");

    private void Awake()
    {
        AddressableAssetsManager.LoadMaterial("ConstructionMat", mat => _constructionMat = mat);
        AddressableAssetsManager.LoadMaterial("BlueprintMat", mat => _blueprintMat = mat);
        AddressableAssetsManager.LoadMaterial("DirtDecal", mat => _dirtDecalMat = mat);
        AddressableAssetsManager.LoadMaterial("fire_basic", mat => _basicFireMat = mat);

        AddressableAssetsManager.LoadPrefab("Effects/ConstructionDustExplosion", effect => _dustEffectPrefab = effect);
    }

    private void OnDestroy()
    {
        // Spawn the dust poof when we are destroyed
        _dustEffectInst = Instantiate(_dustEffectPrefab);
        _dustEffectInst.transform.position = transform.position;
    }

    IEnumerator WaitForMaterials(float playTime, bool replayMode)
    {
        while (_constructionMat == null || _blueprintMat == null || _dirtDecalMat == null || _basicFireMat == null)
        {
            yield return null;
        }

#if UNITY_EDITOR
        this._replayMode = replayMode;
#endif
        _animationPlaying = true;
        _buildingOriginY = transform.position.y;
        _buildingHeight = DetectHeight();
        _stateStartTime = Time.time;
        animationAnimateTime = playTime - animationWaitTime;

        // If a building is supplied that contains no mesh, or has other rendering issues we may not
        // be able to detect the rendering bounds for this object.
        if (float.IsInfinity(_buildingHeight))
        {
            // Height could not be automatically detected.
            Debug.Log($"Height could not be automatically detected for: {name}, skipping render.");
            _animationPlaying = false;
            yield break;
        }

        foreach (var r in GetComponentsInChildren<Renderer>())
        {
            var mesh = r.GetComponent<MeshFilter>();
            if (mesh != null)
            {
                var instanceTransform = mesh.transform.localToWorldMatrix;
                var layer = r.gameObject.layer;

                // We want to skip the fire quad because otherwise it renders the quad as a blueprint
                if (r.sharedMaterial == _basicFireMat)
                {
                    r.enabled = false;
                    continue;
                }

                // Dirt decals are strange, we render them differently
                if (r.sharedMaterial == _dirtDecalMat)
                {
                    var dirtInst = new ConstructionInstance
                    {
                        instance = instanceTransform,
                        layer = layer,
                        mesh = mesh.sharedMesh,
                        shadowCasting = r.shadowCastingMode,
                        receiveShadows = r.receiveShadows,
                        block = new MaterialPropertyBlock(),
                    };
                    _dirtDecalInstances.Add(dirtInst);
                    r.enabled = false;
                    continue;
                }

                var materials = r.sharedMaterials;
                for (var x = 0; x < materials.Length; x++)
                {
                    if (materials[x] == null)
                    {
                        continue;
                    }

                    var blueprintInst = new ConstructionInstance
                    {
                        instance = instanceTransform,
                        layer = layer,
                        mesh = mesh.sharedMesh,
                        shadowCasting = r.shadowCastingMode,
                        receiveShadows = r.receiveShadows,
                        submesh = x,
                    };
                    blueprintInst.block = new MaterialPropertyBlock();
                    blueprintInst.block.SetFloat(BuildingOrigin, _buildingOriginY);
                    blueprintInst.block.SetFloat(BuildingHeight, _buildingHeight);
                    blueprintInst.block.SetFloat(AnimationStartTime, _stateStartTime);
                    blueprintInst.block.SetFloat(AnimationWaitTime, animationWaitTime);
                    blueprintInst.block.SetFloat(AnimationAnimateTime, animationAnimateTime);
                    blueprintInst.block.SetFloat(AnimationEndTime, animationEndTime);
                    _blueprintInstances.Add(blueprintInst);

                    var constructionInst = new ConstructionInstance
                    {
                        submesh = x,
                        instance = instanceTransform,
                        layer = layer,
                        mesh = mesh.sharedMesh,
                        shadowCasting = r.shadowCastingMode,
                        receiveShadows = r.receiveShadows,
                    };
                    constructionInst.block = new MaterialPropertyBlock();

                    // Copy important properties to the new material
                    CopyTexture(materials[x], constructionInst.block, BaseMap, BaseMap);
                    CopyTexture(materials[x], constructionInst.block, BaseTexture, BaseMap);
                    CopyTexture(materials[x], constructionInst.block, RockTexture, BaseMap);
                    CopyTexture(materials[x], constructionInst.block, DirtTexture, BaseMap);
                    if (CopyTexture(materials[x], constructionInst.block, DirtNormal, NormalMap))
                    {
                        constructionInst.block.SetFloat(EnableNormalMap, 1.0f);
                    }

                    // Most materials in the game don't specify a metallic map and just use a default value of 0,
                    // however some materials do use metallic so in order to emulate those materials we will need
                    // to copy the metallic map
                    if (CopyTexture(materials[x], constructionInst.block, MetallicGloss, Metallic))
                    {
                        constructionInst.block.SetFloat(EnableMetallic, 1.0f);
                    }

                    CopyColor(materials[x], constructionInst.block, Albedo, Albedo);
                    CopyColor(materials[x], constructionInst.block, Tint, Albedo);
                    CopyColor(materials[x], constructionInst.block, InnerColor, Albedo);
                    CopyFloat(materials[x], constructionInst.block, Cutoff, 0.0f);
                    CopyFloat(materials[x], constructionInst.block, Metallic);
                    CopyFloat(materials[x], constructionInst.block, RockSmoothness, Smoothness);
                    CopyFloat(materials[x], constructionInst.block, Smoothness);

                    // Set our building specifics
                    constructionInst.block.SetFloat(BuildingOrigin, _buildingOriginY);
                    constructionInst.block.SetFloat(BuildingHeight, _buildingHeight);
                    constructionInst.block.SetFloat(AnimationStartTime, _stateStartTime);
                    constructionInst.block.SetFloat(AnimationWaitTime, animationWaitTime);
                    constructionInst.block.SetFloat(AnimationAnimateTime, animationAnimateTime);
                    constructionInst.block.SetFloat(AnimationEndTime, animationEndTime);
                    _constructionInstances.Add(constructionInst);
                }
            }

            r.enabled = false;
        }
    }

    public void PlayAnimation(float playTime, bool replayMode = false)
    {
        if (_animationPlaying)
        {
            return;
        }

        StartCoroutine(WaitForMaterials(playTime, replayMode));
    }

    #region Utility Functions

    bool CopyTexture(Material source, MaterialPropertyBlock dest, int sourceName, int destName)
    {
        if (source.HasProperty(sourceName))
        {
            var tex = source.GetTexture(sourceName);
            if (tex == null)
            {
                return false;
            }

            dest.SetTexture(destName, tex);
            return true;
        }

        return false;
    }

    void CopyColor(Material source, MaterialPropertyBlock dest, int sourceName, int destName)
    {
        if (source.HasProperty(sourceName))
        {
            // Bug fix: Some of the albedo colors have no alpha, this causes issues
            var color = source.GetColor(sourceName);
            color.a = 1.0f;
            dest.SetColor(destName, color);
        }
    }

    void CopyFloat(Material source, MaterialPropertyBlock dest, int name)
    {
        if (source.HasProperty(name))
        {
            dest.SetFloat(name, source.GetFloat(name));
        }
    }

    void CopyFloat(Material source, MaterialPropertyBlock dest, int name, float defaultValue)
    {
        if (source.HasProperty(name))
        {
            dest.SetFloat(name, source.GetFloat(name));
        }
        else
        {
            dest.SetFloat(name, defaultValue);
        }
    }

    float DetectHeight()
    {
        var bottom = float.PositiveInfinity;
        var top = float.NegativeInfinity;

        foreach (var renderer in GetComponentsInChildren<Renderer>())
        {
            top = Mathf.Max(top, renderer.bounds.max.y);
            bottom = Mathf.Min(bottom, renderer.bounds.min.y);
        }

        return top - bottom;
    }

    #endregion

    private void Update()
    {
        if (!_animationPlaying || _constructionMat == null || _blueprintMat == null)
        {
            return;
        }

        switch (_state)
        {
            case State.RenderingAnimation:
                if (Time.time - _stateStartTime >= animationWaitTime + animationAnimateTime && !_replayMode)
                {
                    _stateStartTime = Time.time;
                    _state = State.DustPoof;
                    return;
                }

                var constructionProgress = Mathf.Clamp01((Time.time - _stateStartTime - animationWaitTime) %
                                                         (animationWaitTime + animationAnimateTime));

                // Draw construction instances
                foreach (var instance in _constructionInstances)
                {
                    Graphics.DrawMesh(instance.mesh, instance.instance, _constructionMat, instance.layer, null,
                                      instance.submesh, instance.block, instance.shadowCasting,
                                      instance.receiveShadows);
                }

                // Draw blueprint instances
                foreach (var instance in _blueprintInstances)
                {
                    Graphics.DrawMesh(instance.mesh, instance.instance, _blueprintMat, instance.layer, null,
                                      instance.submesh, instance.block, instance.shadowCasting, instance.receiveShadows);
                }

                // Draw dirt instances
                foreach (var instance in _dirtDecalInstances)
                {
                    instance.block.SetFloat(ConstructionProgress, constructionProgress);
                    Graphics.DrawMesh(instance.mesh, instance.instance, _dirtDecalMat, instance.layer, null,
                                      instance.submesh, instance.block, instance.shadowCasting,
                                      instance.receiveShadows);
                }

                break;
            case State.DustPoof:
                if (Time.time - _stateStartTime >= dustTime)
                {
                    _animationPlaying = false;
                    // Destroy(this);
                    // Destroy(dustEffectInst);
                    return;
                }
                break;
        }
    }

    #region Editor

#if UNITY_EDITOR

    [CustomEditor(typeof(ConstructionAnimator)), CanEditMultipleObjects]
    public class ConstructionAnimatorEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            base.OnInspectorGUI();

            var anim = (ConstructionAnimator)target;

            if (GUILayout.Button("Replace Materials"))
            {
                anim.PlayAnimation(anim.animationAnimateTime, true);
            }
        }
    }

#endif

    #endregion
}