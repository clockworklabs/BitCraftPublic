using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.Layouts;

#if UNITY_EDITOR
[InitializeOnLoad]
#endif
[InputControlLayout(displayName = "Two Optional Modifiers")]
public class TwoOptionalModifiersComposite : InputBindingComposite<float>
{
    [InputControl(layout = "Button")] public int modifier1;
    [InputControl(layout = "Button")] public int modifier2;
    [InputControl(layout = "Button")] public int button;

    private static InputControl[] _allModifiers;

#if UNITY_EDITOR
    static TwoOptionalModifiersComposite()
    {
        Initialize();
    }
#endif

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void BeforeSceneLoad()
    {
        Initialize();
        _allModifiers = InputSystem.devices.SelectMany(inputDevice => inputDevice.allControls.Where(inputControl => inputControl is DiscreteButtonControl && inputControl.usages.Any(y => y == "Modifier"))).ToArray();
    }

    private static void Initialize()
    {
        InputSystem.RegisterBindingComposite<TwoOptionalModifiersComposite>();
    }

    private static int GetPressedModiferCount() => _allModifiers.Count(modifier => modifier.IsPressed());

    private int GetRequiredModifierCount()
    {
        var requiredModifierCount = 0;

        if (modifier1 != 0)
        {
            requiredModifierCount++;
        }

        if (modifier2 != 0)
        {
            requiredModifierCount++;
        }

        return requiredModifierCount;
    }

    public override float ReadValue(ref InputBindingCompositeContext context)
    {
        var buttonValue = context.ReadValue<float>(button);
        if (buttonValue == 0f)
        {
            return 0f;
        }

        if (GetPressedModiferCount() != GetRequiredModifierCount())
        {
            return 0f;
        }

        if (modifier1 != 0 && !context.ReadValueAsButton(modifier1))
        {
            return 0f;
        }

        if (modifier2 != 0 && !context.ReadValueAsButton(modifier2))
        {
            return 0f;
        }

        return buttonValue;
    }

    public override float EvaluateMagnitude(ref InputBindingCompositeContext context)
    {
        return ReadValue(ref context);
    }
}