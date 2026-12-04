using System.Linq;
using RishUI;
using RishUI.MemoryManagement;
using Sappy;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class UserPrefDropdown : RishElement<UserPrefDropdownProps, UserPrefDropdownState>, IPropsListener
    {
        private UserPrefEnum Pref { get; set; }

        void IPropsListener.PropsDidChange()
        {
            Pref = UserPrefs.Get(Props.userPrefName) as UserPrefEnum;

            if (Pref == null) return;

            Pref.OnNewLabel += Sappy.SetLabel;
            Pref.ValueChanged += SappyState.SetIndex;
            Pref.OnDirty += Sappy.OnDirtyValue;

            SetLabel(Pref.Label);
            using (ManagedContext.New())
            {
                SetOptions(Pref.AllOptions.Select(x => (DropdownOption)x).ToArray());
            }
            OnDirtyValue();
        }

        void IPropsListener.PropsWillChange()
        {
            if (Pref == null) return;

            Pref.OnNewLabel -= Sappy.SetLabel;
            Pref.ValueChanged -= SappyState.SetIndex;
            Pref.OnDirty -= Sappy.OnDirtyValue;
        }

        protected override Element Render() => Pref != null
            ? HStack.Create(
                className: "align-items-center",
                gap: 3,
                children: new Children
                {
                    P.Create(text: State.label),
                    FlexibleRTL.Create(className: "flex-grow-1"),
                    Dropdown.Create(
                        className: "settings-dropdown",
                        options: State.options,
                        index: State.index,
                        action: OnIndexChanged
                    )
                })
            : Element.Null;

        [SapTarget]
        private void OnDirtyValue() => SetIndex(Pref.TargetValue);

        [SapTarget]
        private void SetLabel(string v) => SetLabel((RishString)v);

        private void OnIndexChanged(int index)
        {
            Pref.TargetValue = index;

            if (Props.autoSave)
            {
                Pref.Apply();
                Pref.Save();
                // TODO: The UserPref itself should know if it's auto save or not
                PlayerPrefs.Save();
            }
        }
    }

    [RishValueType]
    public struct UserPrefDropdownProps
    {
        public RishString userPrefName;
        public bool autoSave;
    }

    [RishValueType]
    public struct UserPrefDropdownState
    {
        public RishString label;
        public RishList<DropdownOption> options;
        public int index;
    }
}