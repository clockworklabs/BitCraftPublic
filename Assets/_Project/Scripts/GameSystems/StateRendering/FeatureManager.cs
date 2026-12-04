using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.ResourceManagement.Util;

public class FeatureManager : MonoBehaviour
{
    [SerializeField] private Camera _mainCamera;
    [SerializeField] private FeaturePrefab _featurePrefab;

    public static GameObject FeatureRoot;

    private readonly List<CombatCanvas> _combatCanvasPool = new List<CombatCanvas>();
    private readonly List<Canvas> _canvasPool = new List<Canvas>();
    private readonly List<TextMesh> _labelPool = new List<TextMesh>();

    private static FeatureManager _instance;

    private void Awake()
    {
        if (_instance != null)
        {
            Destroy(gameObject);
            return;
        }

        _instance = this;
        if (FeatureRoot == null)
        {
            FeatureRoot = new GameObject("Features");
            var t = FeatureRoot.transform;
            t.localPosition = Vector3.zero;
            t.localRotation = Quaternion.identity;
            t.localScale = Vector3.one;
        }
    }

    public static Camera GetMainCamera()
    {
        return _instance == null ? null : _instance._mainCamera;
    }

    public static CombatCanvas GetCombatCanvas(Transform parent)
    {
        if (_instance._combatCanvasPool.Count == 0)
        {
            var newInst = Instantiate(_instance._featurePrefab.combatCanvasPrefab);
            newInst.gameObject.SetActive(false);
            CopyTransform(newInst.transform, _instance._featurePrefab.combatCanvasTransform, parent);
            return newInst;
        }

        var inst = _instance._combatCanvasPool[0];
        _instance._combatCanvasPool.RemoveAt(0);
        inst.gameObject.SetActive(true);
        CopyTransform(inst.transform, _instance._featurePrefab.combatCanvasTransform, parent);
        return inst;
    }

    public static void ReturnCombatCanvas(CombatCanvas canvas)
    {
        canvas.transform.SetParent(FeatureRoot.transform);
        canvas.gameObject.SetActive(false);
        _instance._combatCanvasPool.Add(canvas);
    }

    public static Canvas GetCanvas(Transform parent)
    {
        if (_instance._canvasPool.Count == 0)
        {
            var newInst = Instantiate(_instance._featurePrefab.canvasPrefab, parent);
            CopyTransform(newInst.transform, _instance._featurePrefab.canvasPrefabTransform, parent);
            newInst.gameObject.SetActive(false);
            newInst.worldCamera = _instance._mainCamera;
            return newInst;
        }

        var inst = _instance._canvasPool[0];
        _instance._canvasPool.RemoveAt(0);
        CopyTransform(inst.transform, _instance._featurePrefab.canvasPrefabTransform, parent);
        return inst;
    }

    public static void ReturnCanvas(Canvas canvas)
    {
        canvas.transform.SetParent(FeatureRoot.transform, false);
        canvas.gameObject.SetActive(false);
        _instance._canvasPool.Add(canvas);
    }

    public static TextMesh GetLabel(Transform parent)
    {
        if (_instance._labelPool.Count == 0)
        {
            var newInst = Instantiate(_instance._featurePrefab.labelPrefab);
            CopyTransform(newInst.transform, _instance._featurePrefab.labelPrefabTransform, parent);
            newInst.gameObject.SetActive(false);
            return newInst;
        }

        var inst = _instance._labelPool[0];
        _instance._labelPool.RemoveAt(0);
        CopyTransform(inst.transform, _instance._featurePrefab.labelPrefabTransform, parent);
        return inst;
    }

    public static void ReturnLabel(TextMesh label)
    {
        label.transform.parent = FeatureRoot.transform;
        label.gameObject.SetActive(false);
        _instance._labelPool.Add(label);
    }

    private static void CopyTransform(Transform dest, Transform src, Transform newParent)
    {
        dest.SetParent(newParent, false);
        dest.localPosition = src.localPosition;
        dest.localRotation = src.localRotation;
        dest.localScale = src.localScale;
    }
}