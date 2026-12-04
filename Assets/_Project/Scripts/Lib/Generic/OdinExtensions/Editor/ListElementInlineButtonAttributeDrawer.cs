#if UNITY_EDITOR && ODIN_INSPECTOR
namespace BitCraft
{
	using UnityEngine;
	using UnityEditor;
	using Sirenix.OdinInspector;
	using Sirenix.OdinInspector.Editor;
	using Sirenix.OdinInspector.Editor.ValueResolvers;
	using Sirenix.OdinInspector.Editor.ActionResolvers;
	using Sirenix.Utilities;
	using Sirenix.Utilities.Editor;

	[DrawerPriority(DrawerPriorityLevel.WrapperPriority)]
	public sealed class ListElementInlineButtonAttributeDrawer : OdinAttributeDrawer<ListElementInlineButtonAttribute>
	{
#region Internal Members

		private ValueResolver<string> _labelGetter;
		private ActionResolver _clickAction;
		private ValueResolver<bool> _showIfGetter;

		private bool _show = true;
		private string tooltip;

#endregion

#region Drawer Methods

		protected override bool CanDrawAttributeProperty(InspectorProperty property)
		{
			bool parentIsCollection = property.ParentValueProperty.ChildResolver is ICollectionResolver;
			return parentIsCollection;
		}

		protected override void Initialize()
		{
			InspectorProperty parentProperty = this.Property.ParentValueProperty;
			var collectionResolver = (ICollectionResolver)this.Property.ParentValueProperty.ChildResolver;

			Sirenix.OdinInspector.Editor.ActionResolvers.NamedValue[] actionNamedValues = new Sirenix.OdinInspector.Editor.ActionResolvers.NamedValue[2]
			{
				new Sirenix.OdinInspector.Editor.ActionResolvers.NamedValue("index", typeof(int), this.Property.Index),
				new Sirenix.OdinInspector.Editor.ActionResolvers.NamedValue("element", collectionResolver.ElementType)
			};

			Sirenix.OdinInspector.Editor.ValueResolvers.NamedValue[] valueNamedValues = new Sirenix.OdinInspector.Editor.ValueResolvers.NamedValue[2]
			{
				new Sirenix.OdinInspector.Editor.ValueResolvers.NamedValue("index", typeof(int), this.Property.Index),
				new Sirenix.OdinInspector.Editor.ValueResolvers.NamedValue("element", collectionResolver.ElementType)
			};

			if (this.Attribute.Label != null)
			{
				this._labelGetter = ValueResolver.GetForString(parentProperty, this.Attribute.Label, valueNamedValues);
			}
			else
			{
				this._labelGetter = ValueResolver.Get<string>(parentProperty, null, this.Attribute.Action.SplitPascalCase(), valueNamedValues);
			}

			this._clickAction = ActionResolver.Get(parentProperty, this.Attribute.Action, actionNamedValues);

			this._showIfGetter = ValueResolver.Get(parentProperty, this.Attribute.ShowIf, true, valueNamedValues);
			this._showIfGetter.Context.NamedValues.Set("element", this.Property.ValueEntry.WeakSmartValue);
			this._show = this._showIfGetter.GetValue();

			this.tooltip = this.Property.GetAttribute<PropertyTooltipAttribute>()?.Tooltip 
				?? this.Property.GetAttribute<TooltipAttribute>()?.tooltip;
		}

		protected override void DrawPropertyLayout(GUIContent label)
		{
			if (this._labelGetter.HasError || this._clickAction.HasError)
			{
				this._labelGetter.DrawError();
				this._clickAction.DrawError();
				this.CallNextDrawer(label);
			}
			else
			{
				if (Event.current.type == EventType.Layout)
				{
					this._showIfGetter.Context.NamedValues.Set("element", this.Property.ValueEntry.WeakSmartValue);
					this._show = this._showIfGetter.GetValue();
				}

				if (this._show)
				{
					EditorGUILayout.BeginHorizontal();

					EditorGUILayout.BeginVertical();
					this.CallNextDrawer(label);
					EditorGUILayout.EndVertical();

					this._labelGetter.Context.NamedValues.Set("element", this.Property.ValueEntry.WeakSmartValue);
					var btnLabel = new GUIContent(this._labelGetter.GetValue(), this.tooltip);
					SirenixEditorGUI.CalculateMinimumSDFIconButtonWidth(btnLabel.text, null, this.Attribute.Icon != SdfIconType.None, EditorGUIUtility.singleLineHeight, out _, out _, out _, out var btnWidth);

					var btnRect = EditorGUILayout.GetControlRect(false, EditorGUIUtility.singleLineHeight, GUILayout.MaxWidth(btnWidth));
					if (SirenixEditorGUI.SDFIconButton(btnRect, btnLabel, this.Attribute.Icon, this.Attribute.IconAlignment))
					{
						this.InvokeButton(btnLabel);
					}

					EditorGUILayout.EndHorizontal();
				}
				else
				{
					this.CallNextDrawer(label);
				}
			}
		}

		private void InvokeButton(GUIContent buttonLabel)
		{
			this.Property.RecordForUndo("Click " + buttonLabel);
			this._clickAction.Context.NamedValues.Set("element", this.Property.ValueEntry.WeakSmartValue);
			this._clickAction.DoActionForAllSelectionIndices();
		}

#endregion
	}
}
#endif