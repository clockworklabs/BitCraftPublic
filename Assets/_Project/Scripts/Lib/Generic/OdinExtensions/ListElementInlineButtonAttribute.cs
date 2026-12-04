namespace BitCraft
{
    using System;
    using Sirenix.OdinInspector;

    /// <summary>
    /// Apply this attribute to to a collection to draw an inline button for all members of the collection.
    /// Provides named values $index and $element to access either the index value, or the value of the list element itself
    /// as arguments for the action resolver.
    /// </summary>
    [System.Diagnostics.Conditional("UNITY_EDITOR")]
    [AttributeUsage(AttributeTargets.All, Inherited = true, AllowMultiple = true)]
    public sealed class ListElementInlineButtonAttribute : Attribute
    {
        #region Constructors

        public ListElementInlineButtonAttribute(string action, string label = null)
        {
            this.Action = action;
            this.Label = label;
        }

        public ListElementInlineButtonAttribute(string action, string label, SdfIconType icon) : this(action, label)
        {
            Icon = icon;
        }

        #endregion

        #region Fields

        public string Action;

        public string Label;

        public string ShowIf;

        public string ButtonColor;

        public string TextColor;

        public SdfIconType Icon;

        public IconAlignment IconAlignment;

        #endregion
    }
}