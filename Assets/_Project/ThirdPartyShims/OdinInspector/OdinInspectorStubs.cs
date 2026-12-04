// No-op stand-ins for the Odin Inspector attribute API used by BitCraft.
// Compiled only when Odin Inspector is not installed. They carry no behaviour: attributes
// are inert metadata, so the game runs identically; only the inspector UI differs.
#if !ODIN_INSPECTOR
#pragma warning disable
namespace Sirenix.OdinInspector
{
    [System.AttributeUsage((System.AttributeTargets)32767, AllowMultiple = false, Inherited = true)]
    public class AssetsOnlyAttribute : global::System.Attribute
    {
        public AssetsOnlyAttribute() { }
    }

    [System.AttributeUsage((System.AttributeTargets)32767, AllowMultiple = true, Inherited = true)]
    public class BoxGroupAttribute : PropertyGroupAttribute
    {
        public bool ShowLabel;
        public bool CenterLabel;
        public string LabelText;
        public BoxGroupAttribute(string group, bool showLabel = true, bool centerLabel = false, float order = 0f) : base(default(string)) { }
        public BoxGroupAttribute() : base(default(string)) { }
    }

    [System.AttributeUsage((System.AttributeTargets)32767, AllowMultiple = false, Inherited = false)]
    public class ButtonAttribute : ShowInInspectorAttribute
    {
        public string Name;
        public ButtonStyle Style;
        public bool Expanded;
        public bool DisplayParameters;
        public bool DirtyOnClick;
        public SdfIconType Icon;
        public int ButtonHeight { get; set; }
        public IconAlignment IconAlignment { get; set; }
        public float ButtonAlignment { get; set; }
        public bool Stretch { get; set; }
        public bool DrawResult { get; set; }
        public bool DrawResultIsSet { get; }
        public bool HasDefinedButtonHeight { get; }
        public bool HasDefinedIcon { get; }
        public bool HasDefinedButtonIconAlignment { get; }
        public bool HasDefinedButtonAlignment { get; }
        public bool HasDefinedStretch { get; }
        public ButtonAttribute() { }
        public ButtonAttribute(ButtonSizes size) { }
        public ButtonAttribute(int buttonSize) { }
        public ButtonAttribute(string name) { }
        public ButtonAttribute(string name, ButtonSizes buttonSize) { }
        public ButtonAttribute(string name, int buttonSize) { }
        public ButtonAttribute(ButtonStyle parameterBtnStyle) { }
        public ButtonAttribute(int buttonSize, ButtonStyle parameterBtnStyle) { }
        public ButtonAttribute(ButtonSizes size, ButtonStyle parameterBtnStyle) { }
        public ButtonAttribute(string name, ButtonStyle parameterBtnStyle) { }
        public ButtonAttribute(string name, ButtonSizes buttonSize, ButtonStyle parameterBtnStyle) { }
        public ButtonAttribute(string name, int buttonSize, ButtonStyle parameterBtnStyle) { }
        public ButtonAttribute(SdfIconType icon, IconAlignment iconAlignment) { }
        public ButtonAttribute(SdfIconType icon) { }
        public ButtonAttribute(SdfIconType icon, string name) { }
    }

    public enum ButtonSizes
    {
        Small = 0,
        Medium = 22,
        Large = 31,
        Gigantic = 62,
    }

    public enum ButtonStyle
    {
        CompactBox = 0,
        FoldoutButton = 1,
        Box = 2,
    }

    [System.AttributeUsage((System.AttributeTargets)32767, AllowMultiple = false, Inherited = true)]
    public class DelayedPropertyAttribute : global::System.Attribute
    {
        public DelayedPropertyAttribute() { }
    }

    [System.AttributeUsage((System.AttributeTargets)32767, AllowMultiple = true, Inherited = true)]
    public class DisableIfAttribute : global::System.Attribute
    {
        public string Condition;
        public object Value;
        public string MemberName { get; set; }
        protected DisableIfAttribute() { }
        public DisableIfAttribute(string condition) { }
        public DisableIfAttribute(string condition, object optionalValue) { }
    }

    [System.AttributeUsage((System.AttributeTargets)32767, AllowMultiple = false, Inherited = true)]
    public class DisableInEditorModeAttribute : global::System.Attribute
    {
        public DisableInEditorModeAttribute() { }
    }

    [System.AttributeUsage((System.AttributeTargets)32767, AllowMultiple = false, Inherited = true)]
    public class DisableInPlayModeAttribute : global::System.Attribute
    {
        public DisableInPlayModeAttribute() { }
    }

    [System.AttributeUsage((System.AttributeTargets)32767, AllowMultiple = false, Inherited = true)]
    public class DisplayAsStringAttribute : global::System.Attribute
    {
        public bool Overflow;
        public global::UnityEngine.TextAlignment Alignment;
        public int FontSize;
        public bool EnableRichText;
        public string Format;
        public DisplayAsStringAttribute() { }
        public DisplayAsStringAttribute(bool overflow) { }
        public DisplayAsStringAttribute(global::UnityEngine.TextAlignment alignment) { }
        public DisplayAsStringAttribute(int fontSize) { }
        public DisplayAsStringAttribute(bool overflow, global::UnityEngine.TextAlignment alignment) { }
        public DisplayAsStringAttribute(bool overflow, int fontSize) { }
        public DisplayAsStringAttribute(int fontSize, global::UnityEngine.TextAlignment alignment) { }
        public DisplayAsStringAttribute(bool overflow, int fontSize, global::UnityEngine.TextAlignment alignment) { }
        public DisplayAsStringAttribute(global::UnityEngine.TextAlignment alignment, bool enableRichText) { }
        public DisplayAsStringAttribute(int fontSize, bool enableRichText) { }
        public DisplayAsStringAttribute(bool overflow, global::UnityEngine.TextAlignment alignment, bool enableRichText) { }
        public DisplayAsStringAttribute(bool overflow, int fontSize, bool enableRichText) { }
        public DisplayAsStringAttribute(int fontSize, global::UnityEngine.TextAlignment alignment, bool enableRichText) { }
        public DisplayAsStringAttribute(bool overflow, int fontSize, global::UnityEngine.TextAlignment alignment, bool enableRichText) { }
    }

    [System.AttributeUsage((System.AttributeTargets)32767, AllowMultiple = false, Inherited = true)]
    public class EnableGUIAttribute : global::System.Attribute
    {
        public EnableGUIAttribute() { }
    }

    [System.AttributeUsage((System.AttributeTargets)32767, AllowMultiple = true, Inherited = true)]
    public class EnableIfAttribute : global::System.Attribute
    {
        public string Condition;
        public object Value;
        public string MemberName { get; set; }
        protected EnableIfAttribute() { }
        public EnableIfAttribute(string condition) { }
        public EnableIfAttribute(string condition, object optionalValue) { }
    }

    public class EnumToggleButtonsAttribute : global::System.Attribute
    {
        public EnumToggleButtonsAttribute() { }
    }

    [System.AttributeUsage((System.AttributeTargets)32767, AllowMultiple = true, Inherited = true)]
    public class FoldoutGroupAttribute : PropertyGroupAttribute
    {
        public bool Expanded { get; set; }
        public bool HasDefinedExpanded { get; }
        protected FoldoutGroupAttribute() : base(default(string)) { }
        public FoldoutGroupAttribute(string groupName, float order = 0f) : base(default(string)) { }
        public FoldoutGroupAttribute(string groupName, bool expanded, float order = 0f) : base(default(string)) { }
    }

    [System.AttributeUsage((System.AttributeTargets)32767, AllowMultiple = false, Inherited = true)]
    public class GUIColorAttribute : global::System.Attribute
    {
        public global::UnityEngine.Color Color;
        public string GetColor;
        protected GUIColorAttribute() { }
        public GUIColorAttribute(float r, float g, float b, float a = 1f) { }
        public GUIColorAttribute(string getColor) { }
    }

    [System.AttributeUsage((System.AttributeTargets)32767, AllowMultiple = true, Inherited = true)]
    public class HideIfAttribute : global::System.Attribute
    {
        public string Condition;
        public object Value;
        public bool Animate;
        public string MemberName { get; set; }
        protected HideIfAttribute() { }
        public HideIfAttribute(string condition, bool animate = true) { }
        public HideIfAttribute(string condition, object optionalValue, bool animate = true) { }
    }

    [System.AttributeUsage((System.AttributeTargets)32767, AllowMultiple = false, Inherited = true)]
    public class HideInEditorModeAttribute : global::System.Attribute
    {
        public HideInEditorModeAttribute() { }
    }

    [System.AttributeUsage((System.AttributeTargets)32767, AllowMultiple = false, Inherited = true)]
    public class HideInInlineEditorsAttribute : global::System.Attribute
    {
        public HideInInlineEditorsAttribute() { }
    }

    [System.AttributeUsage((System.AttributeTargets)32767, AllowMultiple = false, Inherited = true)]
    public class HideInPlayModeAttribute : global::System.Attribute
    {
        public HideInPlayModeAttribute() { }
    }

    [System.AttributeUsage((System.AttributeTargets)32767, AllowMultiple = false, Inherited = true)]
    public class HideLabelAttribute : global::System.Attribute
    {
        public HideLabelAttribute() { }
    }

    [System.AttributeUsage((System.AttributeTargets)32767, AllowMultiple = false, Inherited = true)]
    public class HideReferenceObjectPickerAttribute : global::System.Attribute
    {
        public HideReferenceObjectPickerAttribute() { }
    }

    [System.AttributeUsage((System.AttributeTargets)32767, AllowMultiple = true, Inherited = true)]
    public class HorizontalGroupAttribute : PropertyGroupAttribute
    {
        public float Width;
        public float MarginLeft;
        public float MarginRight;
        public float PaddingLeft;
        public float PaddingRight;
        public float MinWidth;
        public float MaxWidth;
        public float Gap;
        public string Title;
        public bool DisableAutomaticLabelWidth;
        public float LabelWidth;
        protected HorizontalGroupAttribute() : base(default(string)) { }
        public HorizontalGroupAttribute(string group, float width = 0f, int marginLeft = 0, int marginRight = 0, float order = 0f) : base(default(string)) { }
        public HorizontalGroupAttribute(float width = 0f, int marginLeft = 0, int marginRight = 0, float order = 0f) : base(default(string)) { }
    }

    public enum IconAlignment
    {
        LeftOfText = 0,
        RightOfText = 1,
        LeftEdge = 2,
        RightEdge = 3,
    }

    [System.AttributeUsage((System.AttributeTargets)4, AllowMultiple = false, Inherited = true)]
    public class IncludeMyAttributesAttribute : global::System.Attribute
    {
        public IncludeMyAttributesAttribute() { }
    }

    [System.AttributeUsage((System.AttributeTargets)32767, AllowMultiple = true, Inherited = true)]
    public class IndentAttribute : global::System.Attribute
    {
        public int IndentLevel;
        protected IndentAttribute() { }
        public IndentAttribute(int indentLevel = 1) { }
    }

    [System.AttributeUsage((System.AttributeTargets)32767, AllowMultiple = true, Inherited = true)]
    public class InfoBoxAttribute : global::System.Attribute
    {
        public string Message;
        public InfoMessageType InfoMessageType;
        public string VisibleIf;
        public bool GUIAlwaysEnabled;
        public string IconColor;
        public SdfIconType Icon { get; set; }
        public bool HasDefinedIcon { get; }
        protected InfoBoxAttribute() { }
        public InfoBoxAttribute(string message, InfoMessageType infoMessageType = (InfoMessageType)1, string visibleIfMemberName = null) { }
        public InfoBoxAttribute(string message, string visibleIfMemberName) { }
        public InfoBoxAttribute(string message, SdfIconType icon, string visibleIfMemberName = null) { }
    }

    public enum InfoMessageType
    {
        None = 0,
        Info = 1,
        Warning = 2,
        Error = 3,
    }

    [System.AttributeUsage((System.AttributeTargets)32767, AllowMultiple = true, Inherited = true)]
    public class InlineButtonAttribute : global::System.Attribute
    {
        public string Action;
        public string Label;
        public string ShowIf;
        public string ButtonColor;
        public string TextColor;
        public SdfIconType Icon;
        public IconAlignment IconAlignment;
        public string MemberMethod { get; set; }
        protected InlineButtonAttribute() { }
        public InlineButtonAttribute(string action, string label = null) { }
        public InlineButtonAttribute(string action, SdfIconType icon, string label = null) { }
    }

    [System.AttributeUsage((System.AttributeTargets)32767, AllowMultiple = false, Inherited = true)]
    public class InlineEditorAttribute : global::System.Attribute
    {
        public bool DrawHeader;
        public bool DrawGUI;
        public bool DrawPreview;
        public float MaxHeight;
        public float PreviewWidth;
        public float PreviewHeight;
        public bool IncrementInlineEditorDrawerDepth;
        public InlineEditorObjectFieldModes ObjectFieldMode;
        public bool DisableGUIForVCSLockedAssets;
        public PreviewAlignment PreviewAlignment;
        public bool Expanded { get; set; }
        public bool ExpandedHasValue { get; }
        protected InlineEditorAttribute() { }
        public InlineEditorAttribute(InlineEditorModes inlineEditorMode = (InlineEditorModes)0, InlineEditorObjectFieldModes objectFieldMode = (InlineEditorObjectFieldModes)0) { }
        public InlineEditorAttribute(InlineEditorObjectFieldModes objectFieldMode) { }
    }

    public enum InlineEditorModes
    {
        GUIOnly = 0,
        GUIAndHeader = 1,
        GUIAndPreview = 2,
        SmallPreview = 3,
        LargePreview = 4,
        FullEditor = 5,
    }

    public enum InlineEditorObjectFieldModes
    {
        Boxed = 0,
        Foldout = 1,
        Hidden = 2,
        CompletelyHidden = 3,
    }

    [System.AttributeUsage((System.AttributeTargets)32767, AllowMultiple = false, Inherited = false)]
    public class InlinePropertyAttribute : global::System.Attribute
    {
        public int LabelWidth;
        public InlinePropertyAttribute() { }
    }

    public interface ISearchFilterable
    {
        bool IsMatch(string searchString);
    }

    public interface IValueDropdownItem
    {
        string GetText();
        object GetValue();
    }

    [System.AttributeUsage((System.AttributeTargets)32767, AllowMultiple = false, Inherited = true)]
    public class LabelTextAttribute : global::System.Attribute
    {
        public string Text;
        public bool NicifyText;
        public SdfIconType Icon;
        public string IconColor;
        protected LabelTextAttribute() { }
        public LabelTextAttribute(string text) { }
        public LabelTextAttribute(SdfIconType icon) { }
        public LabelTextAttribute(string text, bool nicifyText) { }
        public LabelTextAttribute(string text, SdfIconType icon) { }
        public LabelTextAttribute(string text, bool nicifyText, SdfIconType icon) { }
    }

    [System.AttributeUsage((System.AttributeTargets)32767, AllowMultiple = false, Inherited = true)]
    public class LabelWidthAttribute : global::System.Attribute
    {
        public float Width;
        protected LabelWidthAttribute() { }
        public LabelWidthAttribute(float width) { }
    }

    [System.AttributeUsage((System.AttributeTargets)32767, AllowMultiple = true, Inherited = true)]
    public class ListDrawerSettingsAttribute : global::System.Attribute
    {
        public bool HideAddButton;
        public bool HideRemoveButton;
        public string ListElementLabelName;
        public string CustomAddFunction;
        public string CustomRemoveIndexFunction;
        public string CustomRemoveElementFunction;
        public string OnBeginListElementGUI;
        public string OnEndListElementGUI;
        public bool AlwaysAddDefaultValue;
        public bool AddCopiesLastElement;
        public string ElementColor;
        public bool ShowFoldout;
        public bool ShowPaging { get; set; }
        public bool DraggableItems { get; set; }
        public int NumberOfItemsPerPage { get; set; }
        public bool IsReadOnly { get; set; }
        public bool ShowItemCount { get; set; }
        public bool Expanded { get; set; }
        public bool DefaultExpandedState { get; set; }
        public bool ShowIndexLabels { get; set; }
        public string OnTitleBarGUI { get; set; }
        public bool PagingHasValue { get; }
        public bool ShowItemCountHasValue { get; }
        public bool NumberOfItemsPerPageHasValue { get; }
        public bool DraggableHasValue { get; }
        public bool IsReadOnlyHasValue { get; }
        public bool ShowIndexLabelsHasValue { get; }
        public bool DefaultExpandedStateHasValue { get; }
        public ListDrawerSettingsAttribute() { }
    }

    [System.AttributeUsage((System.AttributeTargets)32767, AllowMultiple = false, Inherited = true)]
    public class MaxValueAttribute : global::System.Attribute
    {
        public double MaxValue;
        public string Expression;
        protected MaxValueAttribute() { }
        public MaxValueAttribute(double maxValue) { }
        public MaxValueAttribute(string expression) { }
    }

    [System.AttributeUsage((System.AttributeTargets)32767, AllowMultiple = false, Inherited = true)]
    public class MinMaxSliderAttribute : global::System.Attribute
    {
        public float MinValue;
        public float MaxValue;
        public string MinValueGetter;
        public string MaxValueGetter;
        public string MinMaxValueGetter;
        public bool ShowFields;
        public string MinMember { get; set; }
        public string MaxMember { get; set; }
        public string MinMaxMember { get; set; }
        protected MinMaxSliderAttribute() { }
        public MinMaxSliderAttribute(float minValue, float maxValue, bool showFields = false) { }
        public MinMaxSliderAttribute(string minValueGetter, float maxValue, bool showFields = false) { }
        public MinMaxSliderAttribute(float minValue, string maxValueGetter, bool showFields = false) { }
        public MinMaxSliderAttribute(string minValueGetter, string maxValueGetter, bool showFields = false) { }
        public MinMaxSliderAttribute(string minMaxValueGetter, bool showFields = false) { }
    }

    [System.AttributeUsage((System.AttributeTargets)32767, AllowMultiple = false, Inherited = true)]
    public class MinValueAttribute : global::System.Attribute
    {
        public double MinValue;
        public string Expression;
        protected MinValueAttribute() { }
        public MinValueAttribute(double minValue) { }
        public MinValueAttribute(string expression) { }
    }

    public enum ObjectFieldAlignment
    {
        Left = 0,
        Center = 1,
        Right = 2,
    }

    [System.AttributeUsage((System.AttributeTargets)32767, AllowMultiple = true, Inherited = true)]
    public class OnCollectionChangedAttribute : global::System.Attribute
    {
        public string Before;
        public string After;
        public OnCollectionChangedAttribute() { }
        public OnCollectionChangedAttribute(string after) { }
        public OnCollectionChangedAttribute(string before, string after) { }
    }

    [System.AttributeUsage((System.AttributeTargets)32767, AllowMultiple = true, Inherited = false)]
    public class OnInspectorDisposeAttribute : ShowInInspectorAttribute
    {
        public string Action;
        public OnInspectorDisposeAttribute() { }
        public OnInspectorDisposeAttribute(string action) { }
    }

    [System.AttributeUsage((System.AttributeTargets)32767, AllowMultiple = false, Inherited = true)]
    public class OnInspectorGUIAttribute : ShowInInspectorAttribute
    {
        public string Prepend;
        public string Append;
        public string PrependMethodName;
        public string AppendMethodName;
        public OnInspectorGUIAttribute() { }
        public OnInspectorGUIAttribute(string action, bool append = true) { }
        public OnInspectorGUIAttribute(string prepend, string append) { }
    }

    [System.AttributeUsage((System.AttributeTargets)32767, AllowMultiple = true, Inherited = false)]
    public class OnInspectorInitAttribute : ShowInInspectorAttribute
    {
        public string Action;
        public OnInspectorInitAttribute() { }
        public OnInspectorInitAttribute(string action) { }
    }

    [System.AttributeUsage((System.AttributeTargets)32767, AllowMultiple = true, Inherited = true)]
    public class OnValueChangedAttribute : global::System.Attribute
    {
        public string Action;
        public bool IncludeChildren;
        public bool InvokeOnUndoRedo;
        public bool InvokeOnInitialize;
        public string MethodName { get; set; }
        protected OnValueChangedAttribute() { }
        public OnValueChangedAttribute(string action, bool includeChildren = false) { }
    }

    [System.AttributeUsage((System.AttributeTargets)384, AllowMultiple = false, Inherited = true)]
    public class OptionalAttribute : global::System.Attribute
    {
        public OptionalAttribute() { }
    }

    public enum PreviewAlignment
    {
        Left = 0,
        Right = 1,
        Top = 2,
        Bottom = 3,
    }

    [System.AttributeUsage((System.AttributeTargets)32767, AllowMultiple = false, Inherited = true)]
    public class PreviewFieldAttribute : global::System.Attribute
    {
        public float Height;
        public global::UnityEngine.FilterMode FilterMode;
        public ObjectFieldAlignment Alignment { get; set; }
        public bool AlignmentHasValue { get; }
        public string PreviewGetter { get; set; }
        public bool PreviewGetterHasValue { get; }
        public PreviewFieldAttribute() { }
        public PreviewFieldAttribute(float height) { }
        public PreviewFieldAttribute(string previewGetter, global::UnityEngine.FilterMode filterMode = (global::UnityEngine.FilterMode)1) { }
        public PreviewFieldAttribute(string previewGetter, float height, global::UnityEngine.FilterMode filterMode = (global::UnityEngine.FilterMode)1) { }
        public PreviewFieldAttribute(float height, ObjectFieldAlignment alignment) { }
        public PreviewFieldAttribute(string previewGetter, ObjectFieldAlignment alignment, global::UnityEngine.FilterMode filterMode = (global::UnityEngine.FilterMode)1) { }
        public PreviewFieldAttribute(string previewGetter, float height, ObjectFieldAlignment alignment, global::UnityEngine.FilterMode filterMode = (global::UnityEngine.FilterMode)1) { }
        public PreviewFieldAttribute(ObjectFieldAlignment alignment) { }
    }

    [System.AttributeUsage((System.AttributeTargets)32767, AllowMultiple = true, Inherited = true)]
    public abstract class PropertyGroupAttribute : global::System.Attribute
    {
        public string GroupID;
        public string GroupName;
        public float Order;
        public bool HideWhenChildrenAreInvisible;
        public string VisibleIf;
        public bool AnimateVisibility;
        protected PropertyGroupAttribute() { }
        public PropertyGroupAttribute(string groupId, float order) { }
        public PropertyGroupAttribute(string groupId) { }
    }

    [System.AttributeUsage((System.AttributeTargets)32767, AllowMultiple = false, Inherited = true)]
    public class PropertyOrderAttribute : global::System.Attribute
    {
        public float Order;
        public PropertyOrderAttribute() { }
        public PropertyOrderAttribute(float order) { }
    }

    [System.AttributeUsage((System.AttributeTargets)32767, AllowMultiple = false, Inherited = true)]
    public class PropertyRangeAttribute : global::System.Attribute
    {
        public double Min;
        public double Max;
        public string MinGetter;
        public string MaxGetter;
        public string MinMember { get; set; }
        public string MaxMember { get; set; }
        protected PropertyRangeAttribute() { }
        public PropertyRangeAttribute(double min, double max) { }
        public PropertyRangeAttribute(string minGetter, double max) { }
        public PropertyRangeAttribute(double min, string maxGetter) { }
        public PropertyRangeAttribute(string minGetter, string maxGetter) { }
    }

    [System.AttributeUsage((System.AttributeTargets)32767, AllowMultiple = false, Inherited = true)]
    public class PropertySpaceAttribute : global::System.Attribute
    {
        public float SpaceBefore;
        public float SpaceAfter;
        public PropertySpaceAttribute() { }
        public PropertySpaceAttribute(float spaceBefore) { }
        public PropertySpaceAttribute(float spaceBefore, float spaceAfter) { }
    }

    [System.AttributeUsage((System.AttributeTargets)32767, AllowMultiple = false, Inherited = true)]
    public class PropertyTooltipAttribute : global::System.Attribute
    {
        public string Tooltip;
        protected PropertyTooltipAttribute() { }
        public PropertyTooltipAttribute(string tooltip) { }
    }

    [System.AttributeUsage((System.AttributeTargets)32767, AllowMultiple = false, Inherited = true)]
    public class ReadOnlyAttribute : global::System.Attribute
    {
        public ReadOnlyAttribute() { }
    }

    [System.AttributeUsage((System.AttributeTargets)32767, AllowMultiple = false, Inherited = true)]
    public class RequiredAttribute : global::System.Attribute
    {
        public string ErrorMessage;
        public InfoMessageType MessageType;
        public RequiredAttribute() { }
        public RequiredAttribute(string errorMessage, InfoMessageType messageType) { }
        public RequiredAttribute(string errorMessage) { }
        public RequiredAttribute(InfoMessageType messageType) { }
    }

    public enum SdfIconType
    {
        None = 0,
        AlarmFill = 1,
        Alarm = 2,
        AlignBottom = 3,
        AlignCenter = 4,
        AlignEnd = 5,
        AlignMiddle = 6,
        AlignStart = 7,
        AlignTop = 8,
        Alt = 9,
        AppIndicator = 10,
        App = 11,
        ArchiveFill = 12,
        Archive = 13,
        Arrow90degDown = 14,
        Arrow90degLeft = 15,
        Arrow90degRight = 16,
        Arrow90degUp = 17,
        ArrowBarDown = 18,
        ArrowBarLeft = 19,
        ArrowBarRight = 20,
        ArrowBarUp = 21,
        ArrowClockwise = 22,
        ArrowCounterclockwise = 23,
        ArrowDownCircleFill = 24,
        ArrowDownCircle = 25,
        ArrowDownLeftCircleFill = 26,
        ArrowDownLeftCircle = 27,
        ArrowDownLeftSquareFill = 28,
        ArrowDownLeftSquare = 29,
        ArrowDownLeft = 30,
        ArrowDownRightCircleFill = 31,
        ArrowDownRightCircle = 32,
        ArrowDownRightSquareFill = 33,
        ArrowDownRightSquare = 34,
        ArrowDownRight = 35,
        ArrowDownShort = 36,
        ArrowDownSquareFill = 37,
        ArrowDownSquare = 38,
        ArrowDownUp = 39,
        ArrowDown = 40,
        ArrowLeftCircleFill = 41,
        ArrowLeftCircle = 42,
        ArrowLeftRight = 43,
        ArrowLeftShort = 44,
        ArrowLeftSquareFill = 45,
        ArrowLeftSquare = 46,
        ArrowLeft = 47,
        ArrowRepeat = 48,
        ArrowReturnLeft = 49,
        ArrowReturnRight = 50,
        ArrowRightCircleFill = 51,
        ArrowRightCircle = 52,
        ArrowRightShort = 53,
        ArrowRightSquareFill = 54,
        ArrowRightSquare = 55,
        ArrowRight = 56,
        ArrowUpCircleFill = 57,
        ArrowUpCircle = 58,
        ArrowUpLeftCircleFill = 59,
        ArrowUpLeftCircle = 60,
        ArrowUpLeftSquareFill = 61,
        ArrowUpLeftSquare = 62,
        ArrowUpLeft = 63,
        ArrowUpRightCircleFill = 64,
        ArrowUpRightCircle = 65,
        ArrowUpRightSquareFill = 66,
        ArrowUpRightSquare = 67,
        ArrowUpRight = 68,
        ArrowUpShort = 69,
        ArrowUpSquareFill = 70,
        ArrowUpSquare = 71,
        ArrowUp = 72,
        ArrowsAngleContract = 73,
        ArrowsAngleExpand = 74,
        ArrowsCollapse = 75,
        ArrowsExpand = 76,
        ArrowsFullscreen = 77,
        ArrowsMove = 78,
        AspectRatioFill = 79,
        AspectRatio = 80,
        Asterisk = 81,
        At = 82,
        AwardFill = 83,
        Award = 84,
        Back = 85,
        BackspaceFill = 86,
        BackspaceReverseFill = 87,
        BackspaceReverse = 88,
        Backspace = 89,
        Badge3dFill = 90,
        Badge3d = 91,
        Badge4kFill = 92,
        Badge4k = 93,
        Badge8kFill = 94,
        Badge8k = 95,
        BadgeAdFill = 96,
        BadgeAd = 97,
        BadgeArFill = 98,
        BadgeAr = 99,
        BadgeCcFill = 100,
        BadgeCc = 101,
        BadgeHdFill = 102,
        BadgeHd = 103,
        BadgeTmFill = 104,
        BadgeTm = 105,
        BadgeVoFill = 106,
        BadgeVo = 107,
        BadgeVrFill = 108,
        BadgeVr = 109,
        BadgeWcFill = 110,
        BadgeWc = 111,
        BagCheckFill = 112,
        BagCheck = 113,
        BagDashFill = 114,
        BagDash = 115,
        BagFill = 116,
        BagPlusFill = 117,
        BagPlus = 118,
        BagXFill = 119,
        BagX = 120,
        Bag = 121,
        BarChartFill = 122,
        BarChartLineFill = 123,
        BarChartLine = 124,
        BarChartSteps = 125,
        BarChart = 126,
        BasketFill = 127,
        Basket = 128,
        Basket2Fill = 129,
        Basket2 = 130,
        Basket3Fill = 131,
        Basket3 = 132,
        BatteryCharging = 133,
        BatteryFull = 134,
        BatteryHalf = 135,
        Battery = 136,
        BellFill = 137,
        Bell = 138,
        Bezier = 139,
        Bezier2 = 140,
        Bicycle = 141,
        BinocularsFill = 142,
        Binoculars = 143,
        BlockquoteLeft = 144,
        BlockquoteRight = 145,
        BookFill = 146,
        BookHalf = 147,
        Book = 148,
        BookmarkCheckFill = 149,
        BookmarkCheck = 150,
        BookmarkDashFill = 151,
        BookmarkDash = 152,
        BookmarkFill = 153,
        BookmarkHeartFill = 154,
        BookmarkHeart = 155,
        BookmarkPlusFill = 156,
        BookmarkPlus = 157,
        BookmarkStarFill = 158,
        BookmarkStar = 159,
        BookmarkXFill = 160,
        BookmarkX = 161,
        Bookmark = 162,
        BookmarksFill = 163,
        Bookmarks = 164,
        Bookshelf = 165,
        BootstrapFill = 166,
        BootstrapReboot = 167,
        Bootstrap = 168,
        BorderAll = 169,
        BorderBottom = 170,
        BorderCenter = 171,
        BorderInner = 172,
        BorderLeft = 173,
        BorderMiddle = 174,
        BorderOuter = 175,
        BorderRight = 176,
        BorderStyle = 177,
        BorderTop = 178,
        BorderWidth = 179,
        Border = 180,
        BoundingBoxCircles = 181,
        BoundingBox = 182,
        BoxArrowDownLeft = 183,
        BoxArrowDownRight = 184,
        BoxArrowDown = 185,
        BoxArrowInDownLeft = 186,
        BoxArrowInDownRight = 187,
        BoxArrowInDown = 188,
        BoxArrowInLeft = 189,
        BoxArrowInRight = 190,
        BoxArrowInUpLeft = 191,
        BoxArrowInUpRight = 192,
        BoxArrowInUp = 193,
        BoxArrowLeft = 194,
        BoxArrowRight = 195,
        BoxArrowUpLeft = 196,
        BoxArrowUpRight = 197,
        BoxArrowUp = 198,
        BoxSeam = 199,
        Box = 200,
        Braces = 201,
        Bricks = 202,
        BriefcaseFill = 203,
        Briefcase = 204,
        BrightnessAltHighFill = 205,
        BrightnessAltHigh = 206,
        BrightnessAltLowFill = 207,
        BrightnessAltLow = 208,
        BrightnessHighFill = 209,
        BrightnessHigh = 210,
        BrightnessLowFill = 211,
        BrightnessLow = 212,
        BroadcastPin = 213,
        Broadcast = 214,
        BrushFill = 215,
        Brush = 216,
        BucketFill = 217,
        Bucket = 218,
        BugFill = 219,
        Bug = 220,
        Building = 221,
        Bullseye = 222,
        CalculatorFill = 223,
        Calculator = 224,
        CalendarCheckFill = 225,
        CalendarCheck = 226,
        CalendarDateFill = 227,
        CalendarDate = 228,
        CalendarDayFill = 229,
        CalendarDay = 230,
        CalendarEventFill = 231,
        CalendarEvent = 232,
        CalendarFill = 233,
        CalendarMinusFill = 234,
        CalendarMinus = 235,
        CalendarMonthFill = 236,
        CalendarMonth = 237,
        CalendarPlusFill = 238,
        CalendarPlus = 239,
        CalendarRangeFill = 240,
        CalendarRange = 241,
        CalendarWeekFill = 242,
        CalendarWeek = 243,
        CalendarXFill = 244,
        CalendarX = 245,
        Calendar = 246,
        Calendar2CheckFill = 247,
        Calendar2Check = 248,
        Calendar2DateFill = 249,
        Calendar2Date = 250,
        Calendar2DayFill = 251,
        Calendar2Day = 252,
        Calendar2EventFill = 253,
        Calendar2Event = 254,
        Calendar2Fill = 255,
        Calendar2MinusFill = 256,
        Calendar2Minus = 257,
        Calendar2MonthFill = 258,
        Calendar2Month = 259,
        Calendar2PlusFill = 260,
        Calendar2Plus = 261,
        Calendar2RangeFill = 262,
        Calendar2Range = 263,
        Calendar2WeekFill = 264,
        Calendar2Week = 265,
        Calendar2XFill = 266,
        Calendar2X = 267,
        Calendar2 = 268,
        Calendar3EventFill = 269,
        Calendar3Event = 270,
        Calendar3Fill = 271,
        Calendar3RangeFill = 272,
        Calendar3Range = 273,
        Calendar3WeekFill = 274,
        Calendar3Week = 275,
        Calendar3 = 276,
        Calendar4Event = 277,
        Calendar4Range = 278,
        Calendar4Week = 279,
        Calendar4 = 280,
        CameraFill = 281,
        CameraReelsFill = 282,
        CameraReels = 283,
        CameraVideoFill = 284,
        CameraVideoOffFill = 285,
        CameraVideoOff = 286,
        CameraVideo = 287,
        Camera = 288,
        Camera2 = 289,
        CapslockFill = 290,
        Capslock = 291,
        CardChecklist = 292,
        CardHeading = 293,
        CardImage = 294,
        CardList = 295,
        CardText = 296,
        CaretDownFill = 297,
        CaretDownSquareFill = 298,
        CaretDownSquare = 299,
        CaretDown = 300,
        CaretLeftFill = 301,
        CaretLeftSquareFill = 302,
        CaretLeftSquare = 303,
        CaretLeft = 304,
        CaretRightFill = 305,
        CaretRightSquareFill = 306,
        CaretRightSquare = 307,
        CaretRight = 308,
        CaretUpFill = 309,
        CaretUpSquareFill = 310,
        CaretUpSquare = 311,
        CaretUp = 312,
        CartCheckFill = 313,
        CartCheck = 314,
        CartDashFill = 315,
        CartDash = 316,
        CartFill = 317,
        CartPlusFill = 318,
        CartPlus = 319,
        CartXFill = 320,
        CartX = 321,
        Cart = 322,
        Cart2 = 323,
        Cart3 = 324,
        Cart4 = 325,
        CashStack = 326,
        Cash = 327,
        Cast = 328,
        ChatDotsFill = 329,
        ChatDots = 330,
        ChatFill = 331,
        ChatLeftDotsFill = 332,
        ChatLeftDots = 333,
        ChatLeftFill = 334,
        ChatLeftQuoteFill = 335,
        ChatLeftQuote = 336,
        ChatLeftTextFill = 337,
        ChatLeftText = 338,
        ChatLeft = 339,
        ChatQuoteFill = 340,
        ChatQuote = 341,
        ChatRightDotsFill = 342,
        ChatRightDots = 343,
        ChatRightFill = 344,
        ChatRightQuoteFill = 345,
        ChatRightQuote = 346,
        ChatRightTextFill = 347,
        ChatRightText = 348,
        ChatRight = 349,
        ChatSquareDotsFill = 350,
        ChatSquareDots = 351,
        ChatSquareFill = 352,
        ChatSquareQuoteFill = 353,
        ChatSquareQuote = 354,
        ChatSquareTextFill = 355,
        ChatSquareText = 356,
        ChatSquare = 357,
        ChatTextFill = 358,
        ChatText = 359,
        Chat = 360,
        CheckAll = 361,
        CheckCircleFill = 362,
        CheckCircle = 363,
        CheckSquareFill = 364,
        CheckSquare = 365,
        Check = 366,
        Check2All = 367,
        Check2Circle = 368,
        Check2Square = 369,
        Check2 = 370,
        ChevronBarContract = 371,
        ChevronBarDown = 372,
        ChevronBarExpand = 373,
        ChevronBarLeft = 374,
        ChevronBarRight = 375,
        ChevronBarUp = 376,
        ChevronCompactDown = 377,
        ChevronCompactLeft = 378,
        ChevronCompactRight = 379,
        ChevronCompactUp = 380,
        ChevronContract = 381,
        ChevronDoubleDown = 382,
        ChevronDoubleLeft = 383,
        ChevronDoubleRight = 384,
        ChevronDoubleUp = 385,
        ChevronDown = 386,
        ChevronExpand = 387,
        ChevronLeft = 388,
        ChevronRight = 389,
        ChevronUp = 390,
        CircleFill = 391,
        CircleHalf = 392,
        CircleSquare = 393,
        Circle = 394,
        ClipboardCheck = 395,
        ClipboardData = 396,
        ClipboardMinus = 397,
        ClipboardPlus = 398,
        ClipboardX = 399,
        Clipboard = 400,
        ClockFill = 401,
        ClockHistory = 402,
        Clock = 403,
        CloudArrowDownFill = 404,
        CloudArrowDown = 405,
        CloudArrowUpFill = 406,
        CloudArrowUp = 407,
        CloudCheckFill = 408,
        CloudCheck = 409,
        CloudDownloadFill = 410,
        CloudDownload = 411,
        CloudDrizzleFill = 412,
        CloudDrizzle = 413,
        CloudFill = 414,
        CloudFogFill = 415,
        CloudFog = 416,
        CloudFog2Fill = 417,
        CloudFog2 = 418,
        CloudHailFill = 419,
        CloudHail = 420,
        CloudHaze1 = 421,
        CloudHazeFill = 422,
        CloudHaze = 423,
        CloudHaze2Fill = 424,
        CloudLightningFill = 425,
        CloudLightningRainFill = 426,
        CloudLightningRain = 427,
        CloudLightning = 428,
        CloudMinusFill = 429,
        CloudMinus = 430,
        CloudMoonFill = 431,
        CloudMoon = 432,
        CloudPlusFill = 433,
        CloudPlus = 434,
        CloudRainFill = 435,
        CloudRainHeavyFill = 436,
        CloudRainHeavy = 437,
        CloudRain = 438,
        CloudSlashFill = 439,
        CloudSlash = 440,
        CloudSleetFill = 441,
        CloudSleet = 442,
        CloudSnowFill = 443,
        CloudSnow = 444,
        CloudSunFill = 445,
        CloudSun = 446,
        CloudUploadFill = 447,
        CloudUpload = 448,
        Cloud = 449,
        CloudsFill = 450,
        Clouds = 451,
        CloudyFill = 452,
        Cloudy = 453,
        CodeSlash = 454,
        CodeSquare = 455,
        Code = 456,
        CollectionFill = 457,
        CollectionPlayFill = 458,
        CollectionPlay = 459,
        Collection = 460,
        ColumnsGap = 461,
        Columns = 462,
        Command = 463,
        CompassFill = 464,
        Compass = 465,
        ConeStriped = 466,
        Cone = 467,
        Controller = 468,
        CpuFill = 469,
        Cpu = 470,
        CreditCard2BackFill = 471,
        CreditCard2Back = 472,
        CreditCard2FrontFill = 473,
        CreditCard2Front = 474,
        CreditCardFill = 475,
        CreditCard = 476,
        Crop = 477,
        CupFill = 478,
        CupStraw = 479,
        Cup = 480,
        CursorFill = 481,
        CursorText = 482,
        Cursor = 483,
        DashCircleDotted = 484,
        DashCircleFill = 485,
        DashCircle = 486,
        DashSquareDotted = 487,
        DashSquareFill = 488,
        DashSquare = 489,
        Dash = 490,
        Diagram2Fill = 491,
        Diagram2 = 492,
        Diagram3Fill = 493,
        Diagram3 = 494,
        DiamondFill = 495,
        DiamondHalf = 496,
        Diamond = 497,
        Dice1Fill = 498,
        Dice1 = 499,
        Dice2Fill = 500,
        Dice2 = 501,
        Dice3Fill = 502,
        Dice3 = 503,
        Dice4Fill = 504,
        Dice4 = 505,
        Dice5Fill = 506,
        Dice5 = 507,
        Dice6Fill = 508,
        Dice6 = 509,
        DiscFill = 510,
        Disc = 511,
        Discord = 512,
        DisplayFill = 513,
        Display = 514,
        DistributeHorizontal = 515,
        DistributeVertical = 516,
        DoorClosedFill = 517,
        DoorClosed = 518,
        DoorOpenFill = 519,
        DoorOpen = 520,
        Dot = 521,
        Download = 522,
        DropletFill = 523,
        DropletHalf = 524,
        Droplet = 525,
        Earbuds = 526,
        EaselFill = 527,
        Easel = 528,
        EggFill = 529,
        EggFried = 530,
        Egg = 531,
        EjectFill = 532,
        Eject = 533,
        EmojiAngryFill = 534,
        EmojiAngry = 535,
        EmojiDizzyFill = 536,
        EmojiDizzy = 537,
        EmojiExpressionlessFill = 538,
        EmojiExpressionless = 539,
        EmojiFrownFill = 540,
        EmojiFrown = 541,
        EmojiHeartEyesFill = 542,
        EmojiHeartEyes = 543,
        EmojiLaughingFill = 544,
        EmojiLaughing = 545,
        EmojiNeutralFill = 546,
        EmojiNeutral = 547,
        EmojiSmileFill = 548,
        EmojiSmileUpsideDownFill = 549,
        EmojiSmileUpsideDown = 550,
        EmojiSmile = 551,
        EmojiSunglassesFill = 552,
        EmojiSunglasses = 553,
        EmojiWinkFill = 554,
        EmojiWink = 555,
        EnvelopeFill = 556,
        EnvelopeOpenFill = 557,
        EnvelopeOpen = 558,
        Envelope = 559,
        EraserFill = 560,
        Eraser = 561,
        ExclamationCircleFill = 562,
        ExclamationCircle = 563,
        ExclamationDiamondFill = 564,
        ExclamationDiamond = 565,
        ExclamationOctagonFill = 566,
        ExclamationOctagon = 567,
        ExclamationSquareFill = 568,
        ExclamationSquare = 569,
        ExclamationTriangleFill = 570,
        ExclamationTriangle = 571,
        Exclamation = 572,
        Exclude = 573,
        EyeFill = 574,
        EyeSlashFill = 575,
        EyeSlash = 576,
        Eye = 577,
        Eyedropper = 578,
        Eyeglasses = 579,
        Facebook = 580,
        FileArrowDownFill = 581,
        FileArrowDown = 582,
        FileArrowUpFill = 583,
        FileArrowUp = 584,
        FileBarGraphFill = 585,
        FileBarGraph = 586,
        FileBinaryFill = 587,
        FileBinary = 588,
        FileBreakFill = 589,
        FileBreak = 590,
        FileCheckFill = 591,
        FileCheck = 592,
        FileCodeFill = 593,
        FileCode = 594,
        FileDiffFill = 595,
        FileDiff = 596,
        FileEarmarkArrowDownFill = 597,
        FileEarmarkArrowDown = 598,
        FileEarmarkArrowUpFill = 599,
        FileEarmarkArrowUp = 600,
        FileEarmarkBarGraphFill = 601,
        FileEarmarkBarGraph = 602,
        FileEarmarkBinaryFill = 603,
        FileEarmarkBinary = 604,
        FileEarmarkBreakFill = 605,
        FileEarmarkBreak = 606,
        FileEarmarkCheckFill = 607,
        FileEarmarkCheck = 608,
        FileEarmarkCodeFill = 609,
        FileEarmarkCode = 610,
        FileEarmarkDiffFill = 611,
        FileEarmarkDiff = 612,
        FileEarmarkEaselFill = 613,
        FileEarmarkEasel = 614,
        FileEarmarkExcelFill = 615,
        FileEarmarkExcel = 616,
        FileEarmarkFill = 617,
        FileEarmarkFontFill = 618,
        FileEarmarkFont = 619,
        FileEarmarkImageFill = 620,
        FileEarmarkImage = 621,
        FileEarmarkLockFill = 622,
        FileEarmarkLock = 623,
        FileEarmarkLock2Fill = 624,
        FileEarmarkLock2 = 625,
        FileEarmarkMedicalFill = 626,
        FileEarmarkMedical = 627,
        FileEarmarkMinusFill = 628,
        FileEarmarkMinus = 629,
        FileEarmarkMusicFill = 630,
        FileEarmarkMusic = 631,
        FileEarmarkPersonFill = 632,
        FileEarmarkPerson = 633,
        FileEarmarkPlayFill = 634,
        FileEarmarkPlay = 635,
        FileEarmarkPlusFill = 636,
        FileEarmarkPlus = 637,
        FileEarmarkPostFill = 638,
        FileEarmarkPost = 639,
        FileEarmarkPptFill = 640,
        FileEarmarkPpt = 641,
        FileEarmarkRichtextFill = 642,
        FileEarmarkRichtext = 643,
        FileEarmarkRuledFill = 644,
        FileEarmarkRuled = 645,
        FileEarmarkSlidesFill = 646,
        FileEarmarkSlides = 647,
        FileEarmarkSpreadsheetFill = 648,
        FileEarmarkSpreadsheet = 649,
        FileEarmarkTextFill = 650,
        FileEarmarkText = 651,
        FileEarmarkWordFill = 652,
        FileEarmarkWord = 653,
        FileEarmarkXFill = 654,
        FileEarmarkX = 655,
        FileEarmarkZipFill = 656,
        FileEarmarkZip = 657,
        FileEarmark = 658,
        FileEaselFill = 659,
        FileEasel = 660,
        FileExcelFill = 661,
        FileExcel = 662,
        FileFill = 663,
        FileFontFill = 664,
        FileFont = 665,
        FileImageFill = 666,
        FileImage = 667,
        FileLockFill = 668,
        FileLock = 669,
        FileLock2Fill = 670,
        FileLock2 = 671,
        FileMedicalFill = 672,
        FileMedical = 673,
        FileMinusFill = 674,
        FileMinus = 675,
        FileMusicFill = 676,
        FileMusic = 677,
        FilePersonFill = 678,
        FilePerson = 679,
        FilePlayFill = 680,
        FilePlay = 681,
        FilePlusFill = 682,
        FilePlus = 683,
        FilePostFill = 684,
        FilePost = 685,
        FilePptFill = 686,
        FilePpt = 687,
        FileRichtextFill = 688,
        FileRichtext = 689,
        FileRuledFill = 690,
        FileRuled = 691,
        FileSlidesFill = 692,
        FileSlides = 693,
        FileSpreadsheetFill = 694,
        FileSpreadsheet = 695,
        FileTextFill = 696,
        FileText = 697,
        FileWordFill = 698,
        FileWord = 699,
        FileXFill = 700,
        FileX = 701,
        FileZipFill = 702,
        FileZip = 703,
        File = 704,
        FilesAlt = 705,
        Files = 706,
        Film = 707,
        FilterCircleFill = 708,
        FilterCircle = 709,
        FilterLeft = 710,
        FilterRight = 711,
        FilterSquareFill = 712,
        FilterSquare = 713,
        Filter = 714,
        FlagFill = 715,
        Flag = 716,
        Flower1 = 717,
        Flower2 = 718,
        Flower3 = 719,
        FolderCheck = 720,
        FolderFill = 721,
        FolderMinus = 722,
        FolderPlus = 723,
        FolderSymlinkFill = 724,
        FolderSymlink = 725,
        FolderX = 726,
        Folder = 727,
        Folder2Open = 728,
        Folder2 = 729,
        Fonts = 730,
        ForwardFill = 731,
        Forward = 732,
        Front = 733,
        FullscreenExit = 734,
        Fullscreen = 735,
        FunnelFill = 736,
        Funnel = 737,
        GearFill = 738,
        GearWideConnected = 739,
        GearWide = 740,
        Gear = 741,
        Gem = 742,
        GeoAltFill = 743,
        GeoAlt = 744,
        GeoFill = 745,
        Geo = 746,
        GiftFill = 747,
        Gift = 748,
        Github = 749,
        Globe = 750,
        Globe2 = 751,
        Google = 752,
        GraphDown = 753,
        GraphUp = 754,
        Grid1x2Fill = 755,
        Grid1x2 = 756,
        Grid3x2GapFill = 757,
        Grid3x2Gap = 758,
        Grid3x2 = 759,
        Grid3x3GapFill = 760,
        Grid3x3Gap = 761,
        Grid3x3 = 762,
        GridFill = 763,
        Grid = 764,
        GripHorizontal = 765,
        GripVertical = 766,
        Hammer = 767,
        HandIndexFill = 768,
        HandIndexThumbFill = 769,
        HandIndexThumb = 770,
        HandIndex = 771,
        HandThumbsDownFill = 772,
        HandThumbsDown = 773,
        HandThumbsUpFill = 774,
        HandThumbsUp = 775,
        HandbagFill = 776,
        Handbag = 777,
        Hash = 778,
        HddFill = 779,
        HddNetworkFill = 780,
        HddNetwork = 781,
        HddRackFill = 782,
        HddRack = 783,
        HddStackFill = 784,
        HddStack = 785,
        Hdd = 786,
        Headphones = 787,
        Headset = 788,
        HeartFill = 789,
        HeartHalf = 790,
        Heart = 791,
        HeptagonFill = 792,
        HeptagonHalf = 793,
        Heptagon = 794,
        HexagonFill = 795,
        HexagonHalf = 796,
        Hexagon = 797,
        HourglassBottom = 798,
        HourglassSplit = 799,
        HourglassTop = 800,
        Hourglass = 801,
        HouseDoorFill = 802,
        HouseDoor = 803,
        HouseFill = 804,
        House = 805,
        Hr = 806,
        Hurricane = 807,
        ImageAlt = 808,
        ImageFill = 809,
        Image = 810,
        Images = 811,
        InboxFill = 812,
        Inbox = 813,
        InboxesFill = 814,
        Inboxes = 815,
        InfoCircleFill = 816,
        InfoCircle = 817,
        InfoSquareFill = 818,
        InfoSquare = 819,
        Info = 820,
        InputCursorText = 821,
        InputCursor = 822,
        Instagram = 823,
        Intersect = 824,
        JournalAlbum = 825,
        JournalArrowDown = 826,
        JournalArrowUp = 827,
        JournalBookmarkFill = 828,
        JournalBookmark = 829,
        JournalCheck = 830,
        JournalCode = 831,
        JournalMedical = 832,
        JournalMinus = 833,
        JournalPlus = 834,
        JournalRichtext = 835,
        JournalText = 836,
        JournalX = 837,
        Journal = 838,
        Journals = 839,
        Joystick = 840,
        JustifyLeft = 841,
        JustifyRight = 842,
        Justify = 843,
        KanbanFill = 844,
        Kanban = 845,
        KeyFill = 846,
        Key = 847,
        KeyboardFill = 848,
        Keyboard = 849,
        Ladder = 850,
        LampFill = 851,
        Lamp = 852,
        LaptopFill = 853,
        Laptop = 854,
        LayerBackward = 855,
        LayerForward = 856,
        LayersFill = 857,
        LayersHalf = 858,
        Layers = 859,
        LayoutSidebarInsetReverse = 860,
        LayoutSidebarInset = 861,
        LayoutSidebarReverse = 862,
        LayoutSidebar = 863,
        LayoutSplit = 864,
        LayoutTextSidebarReverse = 865,
        LayoutTextSidebar = 866,
        LayoutTextWindowReverse = 867,
        LayoutTextWindow = 868,
        LayoutThreeColumns = 869,
        LayoutWtf = 870,
        LifePreserver = 871,
        LightbulbFill = 872,
        LightbulbOffFill = 873,
        LightbulbOff = 874,
        Lightbulb = 875,
        LightningChargeFill = 876,
        LightningCharge = 877,
        LightningFill = 878,
        Lightning = 879,
        Link45deg = 880,
        Link = 881,
        Linkedin = 882,
        ListCheck = 883,
        ListNested = 884,
        ListOl = 885,
        ListStars = 886,
        ListTask = 887,
        ListUl = 888,
        List = 889,
        LockFill = 890,
        Lock = 891,
        Mailbox = 892,
        Mailbox2 = 893,
        MapFill = 894,
        Map = 895,
        MarkdownFill = 896,
        Markdown = 897,
        Mask = 898,
        MegaphoneFill = 899,
        Megaphone = 900,
        MenuAppFill = 901,
        MenuApp = 902,
        MenuButtonFill = 903,
        MenuButtonWideFill = 904,
        MenuButtonWide = 905,
        MenuButton = 906,
        MenuDown = 907,
        MenuUp = 908,
        MicFill = 909,
        MicMuteFill = 910,
        MicMute = 911,
        Mic = 912,
        MinecartLoaded = 913,
        Minecart = 914,
        Moisture = 915,
        MoonFill = 916,
        MoonStarsFill = 917,
        MoonStars = 918,
        Moon = 919,
        MouseFill = 920,
        Mouse = 921,
        Mouse2Fill = 922,
        Mouse2 = 923,
        Mouse3Fill = 924,
        Mouse3 = 925,
        MusicNoteBeamed = 926,
        MusicNoteList = 927,
        MusicNote = 928,
        MusicPlayerFill = 929,
        MusicPlayer = 930,
        Newspaper = 931,
        NodeMinusFill = 932,
        NodeMinus = 933,
        NodePlusFill = 934,
        NodePlus = 935,
        NutFill = 936,
        Nut = 937,
        OctagonFill = 938,
        OctagonHalf = 939,
        Octagon = 940,
        Option = 941,
        Outlet = 942,
        PaintBucket = 943,
        PaletteFill = 944,
        Palette = 945,
        Palette2 = 946,
        Paperclip = 947,
        Paragraph = 948,
        PatchCheckFill = 949,
        PatchCheck = 950,
        PatchExclamationFill = 951,
        PatchExclamation = 952,
        PatchMinusFill = 953,
        PatchMinus = 954,
        PatchPlusFill = 955,
        PatchPlus = 956,
        PatchQuestionFill = 957,
        PatchQuestion = 958,
        PauseBtnFill = 959,
        PauseBtn = 960,
        PauseCircleFill = 961,
        PauseCircle = 962,
        PauseFill = 963,
        Pause = 964,
        PeaceFill = 965,
        Peace = 966,
        PenFill = 967,
        Pen = 968,
        PencilFill = 969,
        PencilSquare = 970,
        Pencil = 971,
        PentagonFill = 972,
        PentagonHalf = 973,
        Pentagon = 974,
        PeopleFill = 975,
        People = 976,
        Percent = 977,
        PersonBadgeFill = 978,
        PersonBadge = 979,
        PersonBoundingBox = 980,
        PersonCheckFill = 981,
        PersonCheck = 982,
        PersonCircle = 983,
        PersonDashFill = 984,
        PersonDash = 985,
        PersonFill = 986,
        PersonLinesFill = 987,
        PersonPlusFill = 988,
        PersonPlus = 989,
        PersonSquare = 990,
        PersonXFill = 991,
        PersonX = 992,
        Person = 993,
        PhoneFill = 994,
        PhoneLandscapeFill = 995,
        PhoneLandscape = 996,
        PhoneVibrateFill = 997,
        PhoneVibrate = 998,
        Phone = 999,
        PieChartFill = 1000,
        PieChart = 1001,
        PinAngleFill = 1002,
        PinAngle = 1003,
        PinFill = 1004,
        Pin = 1005,
        PipFill = 1006,
        Pip = 1007,
        PlayBtnFill = 1008,
        PlayBtn = 1009,
        PlayCircleFill = 1010,
        PlayCircle = 1011,
        PlayFill = 1012,
        Play = 1013,
        PlugFill = 1014,
        Plug = 1015,
        PlusCircleDotted = 1016,
        PlusCircleFill = 1017,
        PlusCircle = 1018,
        PlusSquareDotted = 1019,
        PlusSquareFill = 1020,
        PlusSquare = 1021,
        Plus = 1022,
        Power = 1023,
        PrinterFill = 1024,
        Printer = 1025,
        PuzzleFill = 1026,
        Puzzle = 1027,
        QuestionCircleFill = 1028,
        QuestionCircle = 1029,
        QuestionDiamondFill = 1030,
        QuestionDiamond = 1031,
        QuestionOctagonFill = 1032,
        QuestionOctagon = 1033,
        QuestionSquareFill = 1034,
        QuestionSquare = 1035,
        Question = 1036,
        Rainbow = 1037,
        ReceiptCutoff = 1038,
        Receipt = 1039,
        Reception0 = 1040,
        Reception1 = 1041,
        Reception2 = 1042,
        Reception3 = 1043,
        Reception4 = 1044,
        RecordBtnFill = 1045,
        RecordBtn = 1046,
        RecordCircleFill = 1047,
        RecordCircle = 1048,
        RecordFill = 1049,
        Record = 1050,
        Record2Fill = 1051,
        Record2 = 1052,
        ReplyAllFill = 1053,
        ReplyAll = 1054,
        ReplyFill = 1055,
        Reply = 1056,
        RssFill = 1057,
        Rss = 1058,
        Rulers = 1059,
        SaveFill = 1060,
        Save = 1061,
        Save2Fill = 1062,
        Save2 = 1063,
        Scissors = 1064,
        Screwdriver = 1065,
        Search = 1066,
        SegmentedNav = 1067,
        Server = 1068,
        ShareFill = 1069,
        Share = 1070,
        ShieldCheck = 1071,
        ShieldExclamation = 1072,
        ShieldFillCheck = 1073,
        ShieldFillExclamation = 1074,
        ShieldFillMinus = 1075,
        ShieldFillPlus = 1076,
        ShieldFillX = 1077,
        ShieldFill = 1078,
        ShieldLockFill = 1079,
        ShieldLock = 1080,
        ShieldMinus = 1081,
        ShieldPlus = 1082,
        ShieldShaded = 1083,
        ShieldSlashFill = 1084,
        ShieldSlash = 1085,
        ShieldX = 1086,
        Shield = 1087,
        ShiftFill = 1088,
        Shift = 1089,
        ShopWindow = 1090,
        Shop = 1091,
        Shuffle = 1092,
        Signpost2Fill = 1093,
        Signpost2 = 1094,
        SignpostFill = 1095,
        SignpostSplitFill = 1096,
        SignpostSplit = 1097,
        Signpost = 1098,
        SimFill = 1099,
        Sim = 1100,
        SkipBackwardBtnFill = 1101,
        SkipBackwardBtn = 1102,
        SkipBackwardCircleFill = 1103,
        SkipBackwardCircle = 1104,
        SkipBackwardFill = 1105,
        SkipBackward = 1106,
        SkipEndBtnFill = 1107,
        SkipEndBtn = 1108,
        SkipEndCircleFill = 1109,
        SkipEndCircle = 1110,
        SkipEndFill = 1111,
        SkipEnd = 1112,
        SkipForwardBtnFill = 1113,
        SkipForwardBtn = 1114,
        SkipForwardCircleFill = 1115,
        SkipForwardCircle = 1116,
        SkipForwardFill = 1117,
        SkipForward = 1118,
        SkipStartBtnFill = 1119,
        SkipStartBtn = 1120,
        SkipStartCircleFill = 1121,
        SkipStartCircle = 1122,
        SkipStartFill = 1123,
        SkipStart = 1124,
        Slack = 1125,
        SlashCircleFill = 1126,
        SlashCircle = 1127,
        SlashSquareFill = 1128,
        SlashSquare = 1129,
        Slash = 1130,
        Sliders = 1131,
        Smartwatch = 1132,
        Snow = 1133,
        Snow2 = 1134,
        Snow3 = 1135,
        SortAlphaDownAlt = 1136,
        SortAlphaDown = 1137,
        SortAlphaUpAlt = 1138,
        SortAlphaUp = 1139,
        SortDownAlt = 1140,
        SortDown = 1141,
        SortNumericDownAlt = 1142,
        SortNumericDown = 1143,
        SortNumericUpAlt = 1144,
        SortNumericUp = 1145,
        SortUpAlt = 1146,
        SortUp = 1147,
        Soundwave = 1148,
        SpeakerFill = 1149,
        Speaker = 1150,
        Speedometer = 1151,
        Speedometer2 = 1152,
        Spellcheck = 1153,
        SquareFill = 1154,
        SquareHalf = 1155,
        Square = 1156,
        Stack = 1157,
        StarFill = 1158,
        StarHalf = 1159,
        Star = 1160,
        Stars = 1161,
        StickiesFill = 1162,
        Stickies = 1163,
        StickyFill = 1164,
        Sticky = 1165,
        StopBtnFill = 1166,
        StopBtn = 1167,
        StopCircleFill = 1168,
        StopCircle = 1169,
        StopFill = 1170,
        Stop = 1171,
        StoplightsFill = 1172,
        Stoplights = 1173,
        StopwatchFill = 1174,
        Stopwatch = 1175,
        Subtract = 1176,
        SuitClubFill = 1177,
        SuitClub = 1178,
        SuitDiamondFill = 1179,
        SuitDiamond = 1180,
        SuitHeartFill = 1181,
        SuitHeart = 1182,
        SuitSpadeFill = 1183,
        SuitSpade = 1184,
        SunFill = 1185,
        Sun = 1186,
        Sunglasses = 1187,
        SunriseFill = 1188,
        Sunrise = 1189,
        SunsetFill = 1190,
        Sunset = 1191,
        SymmetryHorizontal = 1192,
        SymmetryVertical = 1193,
        Table = 1194,
        TabletFill = 1195,
        TabletLandscapeFill = 1196,
        TabletLandscape = 1197,
        Tablet = 1198,
        TagFill = 1199,
        Tag = 1200,
        TagsFill = 1201,
        Tags = 1202,
        Telegram = 1203,
        TelephoneFill = 1204,
        TelephoneForwardFill = 1205,
        TelephoneForward = 1206,
        TelephoneInboundFill = 1207,
        TelephoneInbound = 1208,
        TelephoneMinusFill = 1209,
        TelephoneMinus = 1210,
        TelephoneOutboundFill = 1211,
        TelephoneOutbound = 1212,
        TelephonePlusFill = 1213,
        TelephonePlus = 1214,
        TelephoneXFill = 1215,
        TelephoneX = 1216,
        Telephone = 1217,
        TerminalFill = 1218,
        Terminal = 1219,
        TextCenter = 1220,
        TextIndentLeft = 1221,
        TextIndentRight = 1222,
        TextLeft = 1223,
        TextParagraph = 1224,
        TextRight = 1225,
        TextareaResize = 1226,
        TextareaT = 1227,
        Textarea = 1228,
        ThermometerHalf = 1229,
        ThermometerHigh = 1230,
        ThermometerLow = 1231,
        ThermometerSnow = 1232,
        ThermometerSun = 1233,
        Thermometer = 1234,
        ThreeDotsVertical = 1235,
        ThreeDots = 1236,
        ToggleOff = 1237,
        ToggleOn = 1238,
        Toggle2Off = 1239,
        Toggle2On = 1240,
        Toggles = 1241,
        Toggles2 = 1242,
        Tools = 1243,
        Tornado = 1244,
        TrashFill = 1245,
        Trash = 1246,
        Trash2Fill = 1247,
        Trash2 = 1248,
        TreeFill = 1249,
        Tree = 1250,
        TriangleFill = 1251,
        TriangleHalf = 1252,
        Triangle = 1253,
        TrophyFill = 1254,
        Trophy = 1255,
        TropicalStorm = 1256,
        TruckFlatbed = 1257,
        Truck = 1258,
        Tsunami = 1259,
        TvFill = 1260,
        Tv = 1261,
        Twitch = 1262,
        Twitter = 1263,
        TypeBold = 1264,
        TypeH1 = 1265,
        TypeH2 = 1266,
        TypeH3 = 1267,
        TypeItalic = 1268,
        TypeStrikethrough = 1269,
        TypeUnderline = 1270,
        Type = 1271,
        UiChecksGrid = 1272,
        UiChecks = 1273,
        UiRadiosGrid = 1274,
        UiRadios = 1275,
        UmbrellaFill = 1276,
        Umbrella = 1277,
        Union = 1278,
        UnlockFill = 1279,
        Unlock = 1280,
        UpcScan = 1281,
        Upc = 1282,
        Upload = 1283,
        VectorPen = 1284,
        ViewList = 1285,
        ViewStacked = 1286,
        VinylFill = 1287,
        Vinyl = 1288,
        Voicemail = 1289,
        VolumeDownFill = 1290,
        VolumeDown = 1291,
        VolumeMuteFill = 1292,
        VolumeMute = 1293,
        VolumeOffFill = 1294,
        VolumeOff = 1295,
        VolumeUpFill = 1296,
        VolumeUp = 1297,
        Vr = 1298,
        WalletFill = 1299,
        Wallet = 1300,
        Wallet2 = 1301,
        Watch = 1302,
        Water = 1303,
        Whatsapp = 1304,
        Wifi1 = 1305,
        Wifi2 = 1306,
        WifiOff = 1307,
        Wifi = 1308,
        Wind = 1309,
        WindowDock = 1310,
        WindowSidebar = 1311,
        Window = 1312,
        Wrench = 1313,
        XCircleFill = 1314,
        XCircle = 1315,
        XDiamondFill = 1316,
        XDiamond = 1317,
        XOctagonFill = 1318,
        XOctagon = 1319,
        XSquareFill = 1320,
        XSquare = 1321,
        X = 1322,
        Youtube = 1323,
        ZoomIn = 1324,
        ZoomOut = 1325,
        Bank = 1326,
        Bank2 = 1327,
        BellSlashFill = 1328,
        BellSlash = 1329,
        CashCoin = 1330,
        CheckLg = 1331,
        Coin = 1332,
        CurrencyBitcoin = 1333,
        CurrencyDollar = 1334,
        CurrencyEuro = 1335,
        CurrencyExchange = 1336,
        CurrencyPound = 1337,
        CurrencyYen = 1338,
        DashLg = 1339,
        ExclamationLg = 1340,
        FileEarmarkPdfFill = 1341,
        FileEarmarkPdf = 1342,
        FilePdfFill = 1343,
        FilePdf = 1344,
        GenderAmbiguous = 1345,
        GenderFemale = 1346,
        GenderMale = 1347,
        GenderTrans = 1348,
        HeadsetVr = 1349,
        InfoLg = 1350,
        Mastodon = 1351,
        Messenger = 1352,
        PiggyBankFill = 1353,
        PiggyBank = 1354,
        PinMapFill = 1355,
        PinMap = 1356,
        PlusLg = 1357,
        QuestionLg = 1358,
        Recycle = 1359,
        Reddit = 1360,
        SafeFill = 1361,
        Safe2Fill = 1362,
        Safe2 = 1363,
        SdCardFill = 1364,
        SdCard = 1365,
        Skype = 1366,
        SlashLg = 1367,
        Translate = 1368,
        XLg = 1369,
        Safe = 1370,
        Apple = 1371,
        Microsoft = 1372,
        Windows = 1373,
        Behance = 1374,
        Dribbble = 1375,
        Line = 1376,
        Medium = 1377,
        Paypal = 1378,
        Pinterest = 1379,
        Signal = 1380,
        Snapchat = 1381,
        Spotify = 1382,
        StackOverflow = 1383,
        Strava = 1384,
        Wordpress = 1385,
        Vimeo = 1386,
        Activity = 1387,
        Easel2Fill = 1388,
        Easel2 = 1389,
        Easel3Fill = 1390,
        Easel3 = 1391,
        Fan = 1392,
        Fingerprint = 1393,
        GraphDownArrow = 1394,
        GraphUpArrow = 1395,
        Hypnotize = 1396,
        Magic = 1397,
        PersonRolodex = 1398,
        PersonVideo = 1399,
        PersonVideo2 = 1400,
        PersonVideo3 = 1401,
        PersonWorkspace = 1402,
        Radioactive = 1403,
        WebcamFill = 1404,
        Webcam = 1405,
        YinYang = 1406,
        BandaidFill = 1407,
        Bandaid = 1408,
        Bluetooth = 1409,
        BodyText = 1410,
        Boombox = 1411,
        Boxes = 1412,
        DpadFill = 1413,
        Dpad = 1414,
        EarFill = 1415,
        Ear = 1416,
        EnvelopeCheck1 = 1417,
        EnvelopeCheckFill = 1418,
        EnvelopeCheck = 1419,
        EnvelopeDash1 = 1420,
        EnvelopeDashFill = 1421,
        EnvelopeDash = 1422,
        EnvelopeExclamation1 = 1423,
        EnvelopeExclamationFill = 1424,
        EnvelopeExclamation = 1425,
        EnvelopePlusFill = 1426,
        EnvelopePlus = 1427,
        EnvelopeSlash1 = 1428,
        EnvelopeSlashFill = 1429,
        EnvelopeSlash = 1430,
        EnvelopeX1 = 1431,
        EnvelopeXFill = 1432,
        EnvelopeX = 1433,
        ExplicitFill = 1434,
        Explicit = 1435,
        Git = 1436,
        Infinity = 1437,
        ListColumnsReverse = 1438,
        ListColumns = 1439,
        Meta = 1440,
        MortorboardFill = 1441,
        Mortorboard = 1442,
        NintendoSwitch = 1443,
        PcDisplayHorizontal = 1444,
        PcDisplay = 1445,
        PcHorizontal = 1446,
        Pc = 1447,
        Playstation = 1448,
        PlusSlashMinus = 1449,
        ProjectorFill = 1450,
        Projector = 1451,
        QrCodeScan = 1452,
        QrCode = 1453,
        Quora = 1454,
        Quote = 1455,
        Robot = 1456,
        SendCheckFill = 1457,
        SendCheck = 1458,
        SendDashFill = 1459,
        SendDash = 1460,
        SendExclamation1 = 1461,
        SendExclamationFill = 1462,
        SendExclamation = 1463,
        SendFill = 1464,
        SendPlusFill = 1465,
        SendPlus = 1466,
        SendSlashFill = 1467,
        SendSlash = 1468,
        SendXFill = 1469,
        SendX = 1470,
        Send = 1471,
        Steam = 1472,
        TerminalDash1 = 1473,
        TerminalDash = 1474,
        TerminalPlus = 1475,
        TerminalSplit = 1476,
        TicketDetailedFill = 1477,
        TicketDetailed = 1478,
        TicketFill = 1479,
        TicketPerforatedFill = 1480,
        TicketPerforated = 1481,
        Ticket = 1482,
        Tiktok = 1483,
        WindowDash = 1484,
        WindowDesktop = 1485,
        WindowFullscreen = 1486,
        WindowPlus = 1487,
        WindowSplit = 1488,
        WindowStack = 1489,
        WindowX = 1490,
        Xbox = 1491,
        Ethernet = 1492,
        HdmiFill = 1493,
        Hdmi = 1494,
        UsbCFill = 1495,
        UsbC = 1496,
        UsbFill = 1497,
        UsbPlugFill = 1498,
        UsbPlug = 1499,
        UsbSymbol = 1500,
        Usb = 1501,
        BoomboxFill = 1502,
        Displayport1 = 1503,
        Displayport = 1504,
        GpuCard = 1505,
        Memory = 1506,
        ModemFill = 1507,
        Modem = 1508,
        MotherboardFill = 1509,
        Motherboard = 1510,
        OpticalAudioFill = 1511,
        OpticalAudio = 1512,
        PciCard = 1513,
        RouterFill = 1514,
        Router = 1515,
        SsdFill = 1516,
        Ssd = 1517,
        ThunderboltFill = 1518,
        Thunderbolt = 1519,
        UsbDriveFill = 1520,
        UsbDrive = 1521,
        UsbMicroFill = 1522,
        UsbMicro = 1523,
        UsbMiniFill = 1524,
        UsbMini = 1525,
        CloudHaze2 = 1526,
        DeviceHddFill = 1527,
        DeviceHdd = 1528,
        DeviceSsdFill = 1529,
        DeviceSsd = 1530,
        DisplayportFill = 1531,
        MortarboardFill = 1532,
        Mortarboard = 1533,
        TerminalX = 1534,
    }

    public class SearchableAttribute : global::System.Attribute
    {
        public bool FuzzySearch;
        public SearchFilterOptions FilterOptions;
        public bool Recursive;
        public SearchableAttribute() { }
    }

    [System.Flags]
    public enum SearchFilterOptions
    {
        PropertyName = 1,
        PropertyNiceName = 2,
        TypeOfValue = 4,
        ValueToString = 8,
        ISearchFilterableInterface = 16,
        All = -1,
    }

    [System.AttributeUsage((System.AttributeTargets)32767, AllowMultiple = true, Inherited = true)]
    public class ShowIfAttribute : global::System.Attribute
    {
        public string Condition;
        public object Value;
        public bool Animate;
        public string MemberName { get; set; }
        protected ShowIfAttribute() { }
        public ShowIfAttribute(string condition, bool animate = true) { }
        public ShowIfAttribute(string condition, object optionalValue, bool animate = true) { }
    }

    [System.AttributeUsage((System.AttributeTargets)32767, AllowMultiple = false, Inherited = false)]
    public class ShowInInspectorAttribute : global::System.Attribute
    {
        public ShowInInspectorAttribute() { }
    }

    [System.AttributeUsage((System.AttributeTargets)32767, AllowMultiple = true, Inherited = false)]
    public class SuffixLabelAttribute : global::System.Attribute
    {
        public string Label;
        public bool Overlay;
        public string IconColor;
        public SdfIconType Icon { get; set; }
        public bool HasDefinedIcon { get; }
        protected SuffixLabelAttribute() { }
        public SuffixLabelAttribute(string label, bool overlay = false) { }
        public SuffixLabelAttribute(string label, SdfIconType icon, bool overlay = false) { }
        public SuffixLabelAttribute(SdfIconType icon) { }
    }

    [System.AttributeUsage((System.AttributeTargets)32767, AllowMultiple = true, Inherited = true)]
    public class TabGroupAttribute : PropertyGroupAttribute
    {
        public const string DEFAULT_NAME = "_DefaultTabGroup";
        public string TabName;
        public string TabId;
        public bool UseFixedHeight;
        public bool Paddingless;
        public bool HideTabGroupIfTabGroupOnlyHasOneTab;
        public string TextColor;
        public SdfIconType Icon;
        public TabLayouting TabLayouting;
        public global::System.Collections.Generic.List<TabGroupAttribute> Tabs;
        protected TabGroupAttribute() : base(default(string)) { }
        public TabGroupAttribute(string tab, bool useFixedHeight = false, float order = 0f) : base(default(string)) { }
        public TabGroupAttribute(string group, string tab, bool useFixedHeight = false, float order = 0f) : base(default(string)) { }
        public TabGroupAttribute(string group, string tab, SdfIconType icon, bool useFixedHeight = false, float order = 0f) : base(default(string)) { }
    }

    public enum TabLayouting
    {
        MultiRow = 0,
        Shrink = 1,
    }

    [System.AttributeUsage((System.AttributeTargets)32767, AllowMultiple = false, Inherited = true)]
    public class TableColumnWidthAttribute : global::System.Attribute
    {
        public int Width;
        public bool Resizable;
        protected TableColumnWidthAttribute() { }
        public TableColumnWidthAttribute(int width, bool resizable = true) { }
    }

    [System.AttributeUsage((System.AttributeTargets)32767, AllowMultiple = false, Inherited = true)]
    public class TableListAttribute : global::System.Attribute
    {
        public int NumberOfItemsPerPage;
        public bool IsReadOnly;
        public int DefaultMinColumnWidth;
        public bool ShowIndexLabels;
        public bool DrawScrollView;
        public int MinScrollViewHeight;
        public int MaxScrollViewHeight;
        public bool AlwaysExpanded;
        public bool HideToolbar;
        public int CellPadding;
        public bool ShowPaging { get; set; }
        public bool ShowPagingHasValue { get; }
        public int ScrollViewHeight { get; set; }
        public TableListAttribute() { }
    }

    public enum TitleAlignments
    {
        Left = 0,
        Centered = 1,
        Right = 2,
        Split = 3,
    }

    [System.AttributeUsage((System.AttributeTargets)32767, AllowMultiple = true, Inherited = true)]
    public class TitleAttribute : global::System.Attribute
    {
        public string Title;
        public string Subtitle;
        public bool Bold;
        public bool HorizontalLine;
        public TitleAlignments TitleAlignment;
        protected TitleAttribute() { }
        public TitleAttribute(string title, string subtitle = null, TitleAlignments titleAlignment = (TitleAlignments)0, bool horizontalLine = true, bool bold = true) { }
    }

    [System.AttributeUsage((System.AttributeTargets)32767, AllowMultiple = false, Inherited = true)]
    public class ToggleAttribute : global::System.Attribute
    {
        public string ToggleMemberName;
        public bool CollapseOthersOnExpand;
        protected ToggleAttribute() { }
        public ToggleAttribute(string toggleMemberName) { }
    }

    [System.AttributeUsage((System.AttributeTargets)1036, AllowMultiple = true, Inherited = true)]
    public class TypeInfoBoxAttribute : global::System.Attribute
    {
        public string Message;
        protected TypeInfoBoxAttribute() { }
        public TypeInfoBoxAttribute(string message) { }
    }

    [System.AttributeUsage((System.AttributeTargets)32767, AllowMultiple = false, Inherited = true)]
    public class UnitAttribute : global::System.Attribute
    {
        public Units Base;
        public Units Display;
        public string BaseName;
        public string DisplayName;
        public bool DisplayAsString;
        public bool ForceDisplayUnit;
        public UnitAttribute(Units unit) { }
        public UnitAttribute(string unit) { }
        public UnitAttribute(Units @base, Units display) { }
        public UnitAttribute(Units @base, string display) { }
        public UnitAttribute(string @base, Units display) { }
        public UnitAttribute(string @base, string display) { }
    }

    public enum Units
    {
        Unset = -1,
        Nanometer = 0,
        Micrometer = 1,
        Millimeter = 2,
        Centimeter = 3,
        Meter = 4,
        Kilometer = 5,
        Inch = 6,
        Feet = 7,
        Mile = 8,
        Yard = 9,
        NauticalMile = 10,
        LightYear = 11,
        Parsec = 12,
        AstronomicalUnit = 13,
        CubicMeter = 14,
        CubicKilometer = 15,
        CubicCentimeter = 16,
        CubicMillimeter = 17,
        Liter = 18,
        Milliliter = 19,
        Centiliter = 20,
        Deciliter = 21,
        Hectoliter = 22,
        CubicInch = 23,
        CubicFeet = 24,
        CubicYard = 25,
        AcreFeet = 26,
        BarrelOil = 27,
        TeaspoonUS = 28,
        TablespoonUS = 29,
        CupUS = 30,
        GillUS = 31,
        PintUS = 32,
        QuartUS = 33,
        GallonUS = 34,
        BarrelUS = 35,
        FluidOunceUS = 36,
        BarrelUK = 37,
        FluidOunceUK = 38,
        TeaspoonUK = 39,
        TablespoonUK = 40,
        CupUK = 41,
        GillUK = 42,
        PintUK = 43,
        QuartUK = 44,
        GallonUK = 45,
        SquareMeter = 46,
        SquareKilometer = 47,
        SquareCentimeter = 48,
        SquareMillimeter = 49,
        SquareMicrometer = 50,
        SquareInch = 51,
        SquareFeet = 52,
        SquareYard = 53,
        SquareMile = 54,
        Hectare = 55,
        Acre = 56,
        Are = 57,
        Joule = 58,
        Kilojoule = 59,
        WattHour = 60,
        KilowattHour = 61,
        HorsepowerHour = 62,
        Newton = 63,
        Kilonewton = 64,
        Meganewton = 65,
        Giganewton = 66,
        Teranewton = 67,
        Centinewton = 68,
        Millinewton = 69,
        JouleMeter = 70,
        JouleCentimeter = 71,
        GramForce = 72,
        KilogramForce = 73,
        TonForce = 74,
        PoundForce = 75,
        KilopoundForce = 76,
        OunceForce = 77,
        MetersPerSecond = 78,
        MetersPerMinute = 79,
        MetersPerHour = 80,
        KilometersPerSecond = 81,
        KilometersPerMinute = 82,
        KilometersPerHour = 83,
        CentimetersPerSecond = 84,
        CentimetersPerMinute = 85,
        CentimetersPerHour = 86,
        MillimetersPerSecond = 87,
        MillimetersPerMinute = 88,
        MillimetersPerHour = 89,
        FeetPerSecond = 90,
        FeetPerMinute = 91,
        FeetPerHour = 92,
        YardsPerSecond = 93,
        YardsPerMinute = 94,
        YardsPerHour = 95,
        MilesPerSecond = 96,
        MilesPerMinute = 97,
        MilesPerHour = 98,
        Knot = 99,
        KnotUK = 100,
        SpeedOfLight = 101,
        Bit = 102,
        Kilobit = 103,
        Megabit = 104,
        Gigabit = 105,
        Terabit = 106,
        Petabit = 107,
        Byte = 108,
        Kilobyte = 109,
        Kibibyte = 110,
        Megabyte = 111,
        Mebibyte = 112,
        Gigabyte = 113,
        Gibibyte = 114,
        Terabyte = 115,
        Tebibyte = 116,
        Petabyte = 117,
        Pebibyte = 118,
        Kilogram = 119,
        Hectogram = 120,
        Dekagram = 121,
        Gram = 122,
        Decigram = 123,
        Centigram = 124,
        Milligram = 125,
        MetricTon = 126,
        Pounds = 127,
        ShortTon = 128,
        LongTon = 129,
        Ounce = 130,
        StoneUS = 131,
        StoneUK = 132,
        QuarterUS = 133,
        QuarterUK = 134,
        Slug = 135,
        Grain = 136,
        Celsius = 137,
        Fahrenheit = 138,
        Kelvin = 139,
        Pascal = 140,
        Decipascal = 141,
        Centipascal = 142,
        Millipascal = 143,
        Micropascal = 144,
        Kilopascal = 145,
        Megapascal = 146,
        Gigapascal = 147,
        Bar = 148,
        Millibar = 149,
        Microbar = 150,
        PSI = 151,
        KSI = 152,
        StandardAtmosphere = 153,
        Watt = 154,
        Kilowatt = 155,
        Megawatt = 156,
        Gigawatt = 157,
        Terawatt = 158,
        Horsepower = 159,
        JouleSecond = 160,
        JouleMinute = 161,
        JouleHour = 162,
        KilojouleSecond = 163,
        KilojouleMinute = 164,
        KilojouleHour = 165,
        Second = 166,
        Millisecond = 167,
        Microsecond = 168,
        Nanosecond = 169,
        Minute = 170,
        Hour = 171,
        Day = 172,
        Week = 173,
        Radian = 174,
        Degree = 175,
        Turn = 176,
        Grad = 177,
        SecondsOfAngle = 178,
        MinutesOfAngle = 179,
        Mil = 180,
        MetersPerSecondSquared = 181,
        DecimetersPerSecondSquared = 182,
        CentimetersPerSecondSquared = 183,
        MillimetersPerSecondSquared = 184,
        MicrometersPerSecondSquared = 185,
        DekametersPerSecondSquared = 186,
        HectometersPerSecondSquared = 187,
        KilometersPerSecondSquared = 188,
        MilePerSecondSquared = 189,
        YardPerSecondSquared = 190,
        FeetPerSecondSquared = 191,
        InchPerSecondSquared = 192,
        GForce = 193,
        NewtonMeter = 194,
        NewtonCentimeter = 195,
        NewtonMillimeter = 196,
        KilonewtonMeter = 197,
        KilogramForceMeter = 198,
        KilogramForceCentimeter = 199,
        KilogramForceMillimeter = 200,
        GramForceMeter = 201,
        GramForceCentimeter = 202,
        GramForceMillimeter = 203,
        PoundFeet = 204,
        PoundInch = 205,
        OuncecFeet = 206,
        OuncecInch = 207,
        RadiansPerSecond = 208,
        RadiansPerMinute = 209,
        RadiansPerHour = 210,
        RadiansPerDay = 211,
        DegreesPerSecond = 212,
        DegreesPerMinute = 213,
        DegreesPerHour = 214,
        DegreesPerDay = 215,
        RevolutionsPerSecond = 216,
        RevolutionsPerMinute = 217,
        RevolutionsPerHour = 218,
        RevolutionsPerDay = 219,
        Hertz = 220,
        Kilohertz = 221,
        Megahertz = 222,
        Gigahertz = 223,
        PercentMultiplier = 224,
        Percent = 225,
        Permille = 226,
        Permyriad = 227,
    }

    [System.AttributeUsage((System.AttributeTargets)32767, AllowMultiple = true, Inherited = true)]
    public class ValidateInputAttribute : global::System.Attribute
    {
        public string DefaultMessage;
        public string Condition;
        public InfoMessageType MessageType;
        public bool IncludeChildren;
        public bool ContinuousValidationCheck;
        public string MemberName { get; set; }
        public bool ContiniousValidationCheck { get; set; }
        protected ValidateInputAttribute() { }
        public ValidateInputAttribute(string condition, string defaultMessage = null, InfoMessageType messageType = (InfoMessageType)3) { }
        public ValidateInputAttribute(string condition, string message, InfoMessageType messageType, bool rejectedInvalidInput) { }
    }

    [System.AttributeUsage((System.AttributeTargets)32767, AllowMultiple = false, Inherited = true)]
    public class ValueDropdownAttribute : global::System.Attribute
    {
        public string ValuesGetter;
        public int NumberOfItemsBeforeEnablingSearch;
        public bool IsUniqueList;
        public bool DrawDropdownForListElements;
        public bool DisableListAddButtonBehaviour;
        public bool ExcludeExistingValuesInList;
        public bool ExpandAllMenuItems;
        public bool AppendNextDrawer;
        public bool DisableGUIInAppendedDrawer;
        public bool DoubleClickToConfirm;
        public bool FlattenTreeView;
        public int DropdownWidth;
        public int DropdownHeight;
        public string DropdownTitle;
        public bool SortDropdownItems;
        public bool HideChildProperties;
        public bool CopyValues;
        public bool OnlyChangeValueOnConfirm;
        public string MemberName { get; set; }
        protected ValueDropdownAttribute() { }
        public ValueDropdownAttribute(string valuesGetter) { }
    }

    public struct ValueDropdownItem : IValueDropdownItem
    {
        public string Text;
        public object Value;
        public ValueDropdownItem(string text, object value) { Text = text; Value = value; }
        public override string ToString() => Text ?? (Value + "");
        string IValueDropdownItem.GetText() => Text;
        object IValueDropdownItem.GetValue() => Value;
    }

    [System.AttributeUsage((System.AttributeTargets)32767, AllowMultiple = true, Inherited = true)]
    public class VerticalGroupAttribute : PropertyGroupAttribute
    {
        public float PaddingTop;
        public float PaddingBottom;
        protected VerticalGroupAttribute() : base(default(string)) { }
        public VerticalGroupAttribute(string groupId, float order = 0f) : base(default(string)) { }
        public VerticalGroupAttribute(float order = 0f) : base(default(string)) { }
    }

}
#endif
