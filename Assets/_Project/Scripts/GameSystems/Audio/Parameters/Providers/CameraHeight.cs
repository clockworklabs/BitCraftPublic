using BitCraft.UI.Randy;
using Sirenix.OdinInspector;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BitCraft.Audio.Params
{
    public class CameraHeight : ParamProvider
    {
        [SerializeField, HideLabel, InlineProperty]
        private Normalizer normalizer = new Normalizer { NormalizationType = Normalizer.Type.Linear01, LinearMin = 5, LinearMax = 100 };

        public override string OutputDescription => $"{normalizer.GetOutputString("the camera height above the local player")}";

        protected override float DefaultTickInterval => 0.2f;

        protected override ParamProvider CreateClone()
        {
            var clone = new CameraHeight();
            clone.normalizer = normalizer;
            return clone;
        }

        protected override void Start()
        {
        }

        protected override void Update(float dt)
        {
            if (CameraController.Instance.ShowingMap || CameraController.Instance.Transitioning)
                return;

            float camY = CameraController.Instance.transform.position.y;
            float playerY = Player.Local.transform.position.y;

            SetParam(normalizer.Normalize(camY - playerY));
        }
    }
}