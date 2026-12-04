using System.Collections;
using System.Collections.Generic;
using BitCraft.Spacetime;
using UnityEngine;

public abstract class DeployableAnimator : MonoBehaviour
{
    public virtual void OnMount(Player player, DeployableEntity deployable)
    {
    }

    public virtual void OnDismount(Player player, DeployableEntity deployable)
    {
    }
}