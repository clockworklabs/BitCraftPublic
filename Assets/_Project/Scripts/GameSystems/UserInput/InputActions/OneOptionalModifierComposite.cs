using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.Layouts;

#if UNITY_EDITOR
[InitializeOnLoad]
#endif
[InputControlLayout(displayName = "One Optional Modifier")]
public class OneOptionalModifierComposite : InputBindingComposite<float>
{
    [InputControl(layout = "Button")] public int modifier;
    [InputControl(layout = "Button")] public int button;

    private static InputControl[] _allModifiers;

#if UNITY_EDITOR
    static OneOptionalModifierComposite()
    {
        Initialize();
    }
#endif

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void BeforeSceneLoad()
    {
        Initialize();
    }

    private static void Initialize()
    {
        InputSystem.RegisterBindingComposite<OneOptionalModifierComposite>();
        _allModifiers = InputSystem.devices.SelectMany(inputDevice => inputDevice.allControls.Where(inputControl => inputControl is DiscreteButtonControl && inputControl.usages.Any(y => y == "Modifier"))).ToArray();
    }

    private static int GetPressedModiferCount() => _allModifiers.Count(modifier => modifier.IsPressed());

    private int GetRequiredModifierCount() => modifier != 0 ? 1 : 0;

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

        if (modifier != 0 && !context.ReadValueAsButton(modifier))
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