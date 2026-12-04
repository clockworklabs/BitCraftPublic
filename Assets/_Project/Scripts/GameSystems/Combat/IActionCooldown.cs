public interface IActionCooldown
{
    float RemainingCooldownPercentById(ulong actionEntityId, bool ignoreGlobalCooldown);
}