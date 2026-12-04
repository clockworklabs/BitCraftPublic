using UnityEngine;
using System;

namespace BitCraft
{
    public abstract class CameraState
    {
        protected CameraController Controller { get; }
        // protected Camera Camera { get; }
        protected CameraGestures Gestures { get; }

        public bool HasPlayerAnchor => DeployableEntity.Local != null || Player.Local != null;

        //Only CameraController.LateUpdate checks HasPlayerAnchor first; Enter/Reset and the deferred pan
        //animation callbacks read PlayerPosition directly, so it has to cope with having no anchor at all
        //(logging out, region transfer, player not spawned yet). Holding the last known position keeps the
        //camera where it was instead of throwing every frame or snapping to the world origin.
        private static Vector3 _lastKnownPlayerPosition;
        protected Vector3 PlayerPosition
        {
            get
            {
                if (DeployableEntity.Local != null)
                {
                    _lastKnownPlayerPosition = DeployableEntity.Local.transform.position;
                }
                else if (Player.Local != null)
                {
                    _lastKnownPlayerPosition = Player.Local.transform.position;
                }
                return _lastKnownPlayerPosition;
            }
        }

        public abstract bool CanUpdateCameraPosition();

        public bool ReadyToTransition { get; protected set; }

        protected CameraState(CameraController controller)
        {
            Controller = controller;

            Gestures = controller.Gestures;
        }

        public abstract void Reset();

        public void Enter()
        {
            ReadyToTransition = true;

            EnterState();

            if (!Controller.Transitioning)
            {
                Controller.CameraPosition = TargetPosition();
                Controller.CameraRotation = TargetRotation();
                Controller.CameraProjection = TargetProjection(Controller.CameraAspectRatio);
            }
        }

        public void Exit(bool animate)
        {
            ReadyToTransition = false;
            ExitState(animate);
        }

        public abstract Matrix4x4 TargetProjection(float aspectRatio);
        public abstract Vector3 TargetPosition();
        public abstract Quaternion TargetRotation();
        public abstract Vector3 TargetPositionWithoutSmoothing();

        protected abstract void EnterState();
        protected abstract void ExitState(bool animate);

        public abstract void OnTransitionStep();
        public abstract void OnTransitionComplete();

        public virtual void SnapPositionRotation()
        {

        }

        public virtual void Update()
        {

        }

        public virtual void AddFloatingOriginOffset(Vector3 offset)
        {

        }

    }
}