using BitCraft.StaticData;
using UnityEditor;
using UnityEngine;

public static class NpcEmpireEditorFields
{
    private const string PrefKeyName = "NpcEmpire_Name";
    private const string PrefKeyIcon = "NpcEmpire_Icon";
    private const string PrefKeyShape = "NpcEmpire_Shape";
    private const string PrefKeyColor1 = "NpcEmpire_Color1";
    private const string PrefKeyColor2 = "NpcEmpire_Color2";

    private const string DefaultIconPath = "Assets/_Project/StaticData/ScriptableObjects/EmpireIcon/EmpireIcon_Abstract1.asset";
    private const string DefaultShapePath = "Assets/_Project/StaticData/ScriptableObjects/EmpireIcon/EmpireIcon_Pattern1.asset";
    private const string DefaultColor1Path = "Assets/_Project/StaticData/ScriptableObjects/EmpireColor/EmpireColor_3799337.asset";
    private const string DefaultColor2Path = "Assets/_Project/StaticData/ScriptableObjects/EmpireColor/EmpireColor_37746827.asset";

    public static string EmpireName = "Ancient Dominion";
    public static EmpireIcon Icon;
    public static EmpireIcon Shape;
    public static EmpireColor Color1;
    public static EmpireColor Color2;

    public static int IconId => Icon ? Icon.id : 0;
    public static int ShapeId => Shape ? Shape.id : 0;
    public static int Color1Id => Color1 ? Color1.id : 0;
    public static int Color2Id => Color2 ? Color2.id : 0;

    public static void Load()
    {
        EmpireName = EditorPrefs.GetString(PrefKeyName, "Ancient Dominion");
        Icon = LoadAsset<EmpireIcon>(PrefKeyIcon, DefaultIconPath);
        Shape = LoadAsset<EmpireIcon>(PrefKeyShape, DefaultShapePath);
        Color1 = LoadAsset<EmpireColor>(PrefKeyColor1, DefaultColor1Path);
        Color2 = LoadAsset<EmpireColor>(PrefKeyColor2, DefaultColor2Path);
    }

    public static void DrawFields()
    {
        var oldName = EmpireName;
        EmpireName = EditorGUILayout.TextField("Empire Name", EmpireName);
        if (oldName != EmpireName)
            EditorPrefs.SetString(PrefKeyName, EmpireName);

        DrawAssetField("Icon", ref Icon, PrefKeyIcon);
        DrawAssetField("Shape", ref Shape, PrefKeyShape);
        DrawAssetField("Primary Color", ref Color1, PrefKeyColor1);
        DrawAssetField("Secondary Color", ref Color2, PrefKeyColor2);
    }

    /// <summary>
    /// Calls WorldFormNpcEmpire on the given global connection's reducers.
    /// From CheatsWindow (play mode): pass SpacetimeService.global.Reducers
    /// From ServerSetupWindow: pass T_WorldControllerConnection.GlobalConnection.Reducers
    /// </summary>
    public static void FormEmpire(BitCraft.Global.RemoteReducers reducers)
    {
        reducers.WorldFormNpcEmpire(
            EmpireName ?? "",
            IconId,
            ShapeId,
            Color1Id,
            Color2Id
        );
    }

    private static void DrawAssetField<T>(string label, ref T field, string prefKey) where T : Object
    {
        var oldValue = field;
        field = EditorGUILayout.ObjectField(label, field, typeof(T), false) as T;
        if (oldValue != field)
            EditorPrefs.SetString(prefKey, field ? AssetDatabase.GetAssetPath(field) : "");
    }

    private static T LoadAsset<T>(string prefKey, string defaultPath = "") where T : Object
    {
        var path = EditorPrefs.GetString(prefKey, "");
        if (string.IsNullOrEmpty(path) && !string.IsNullOrEmpty(defaultPath))
            path = defaultPath;
        return string.IsNullOrEmpty(path) ? null : AssetDatabase.LoadAssetAtPath<T>(path);
    }
}
