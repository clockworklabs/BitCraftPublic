using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using UnityEngine;

namespace BitCraft.VFX
{
    public class SetPetParticlesToOwnerEyeColor : MonoBehaviour
    {
        [SerializeField]
        private List<ParticleSystem> particles;

        [SerializeField]
        private VfxInstance _instance;

        private void OnEnable()
        {
            StartCoroutine(EnableSequence());
        }

        private IEnumerator EnableSequence()
        {
            // Wait a frame so EmittingGameObject can be set.
            yield return null;
            ChangeColor();
        }

        private void ChangeColor()
        {
            if (_instance == null)
            {
                return;
            }

            var pet = _instance.EmittingGameObject.GetComponentInParent<PetEntity>();
            if (pet == null || pet.Owner == null)
            {
                return;
            }

            var patternDesc = pet.Owner.Vault?.Collectibles.Where(c => c.Activated)
                .Select(c => c.CollectibleDefinition)
                .FirstOrDefault(c => c != null && c.CollectibleType == CollectibleType.MaskPattern);

            if (patternDesc == null || !AttachmentPart.StringToHDR(patternDesc.Emission, out var emissionColor))
            {
                return;
            }

            Color.RGBToHSV(emissionColor, out var h, out _, out _);
            var particleColor = Color.HSVToRGB(h, 0.6f, 0.9f);

            foreach (var p in particles)
            {
                var main = p.main;
                main.startColor = particleColor;
            }
        }
    }
}