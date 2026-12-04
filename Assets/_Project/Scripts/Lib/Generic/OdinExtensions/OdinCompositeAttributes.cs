using Sirenix.OdinInspector;
using System;
using System.Collections;
using System.Linq;
using BitCraft.Onboarding.New;

namespace BitCraft
{
    [IncludeMyAttributes]
    [InlineProperty, HideLabel, ShowInInspector]
    public class EmbeddedProperty : Attribute { }

    [IncludeMyAttributes]
    [DisplayAsString(false, EnableRichText = true), HideLabel, ShowInInspector]
    public class PureLabel : Attribute { }
}