/*
    This is a modified version of Unity's CanvasScaler, as found here:
    https://bitbucket.org/Unity-Technologies/ui/src/fadfa14d2a5c?at=4.6
    
    I share it under the same MIT/X11 license.
    
    Modder: Tess Snider, Hidden Achievement
*/

using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace MaterialKit
{
    [RequireComponent(typeof(Canvas))]
    [ExecuteInEditMode]
    [AddComponentMenu("Layout/DP Canvas Scaler")]
    public class DpCanvasScaler : UIBehaviour
    {
        // The log base doesn't have any influence on the results whatsoever, as long as the same base is used everywhere.
        private const float KLogBase = 2;

        // General variables
        private Canvas _mCanvas;

        [Tooltip(
            "The pixels per inch to use for sprites that have a 'Pixels Per Unit' setting that matches the 'Reference Pixels Per Unit' setting.")]
        [SerializeField]
        protected float mDefaultSpriteDPI = 96;

        // World Canvas settings
        [Tooltip("The amount of pixels per unit to use for dynamically created bitmaps in the UI, such as Text.")]
        [SerializeField]
        protected float mDynamicPixelsPerUnit = 1;

        [Tooltip("The DPI to assume if the screen DPI is not known.")]
        [SerializeField]
        protected float mFallbackScreenDPI = 96;

        [NonSerialized]
        private float _mPrevReferencePixelsPerUnit = 100;

        [NonSerialized]
        private float _mPrevScaleFactor = 1;

        [Tooltip(
            "If a sprite has this 'Pixels Per Unit' setting, then one pixel in the sprite will cover one unit in the UI.")]
        [SerializeField]
        protected float mReferencePixelsPerUnit = 100;

        protected DpCanvasScaler() { }

        public float ReferencePixelsPerUnit
        {
            get => mReferencePixelsPerUnit;
            set => mReferencePixelsPerUnit = value;
        }

        public float FallbackScreenDPI
        {
            get => mFallbackScreenDPI;
            set => mFallbackScreenDPI = value;
        }

        public float DefaultSpriteDPI
        {
            get => mDefaultSpriteDPI;
            set => mDefaultSpriteDPI = value;
        }

        public float DynamicPixelsPerUnit
        {
            get => mDynamicPixelsPerUnit;
            set => mDynamicPixelsPerUnit = value;
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            _mCanvas = GetComponent<Canvas>();
            Handle();
        }

        protected override void OnDisable()
        {
            SetScaleFactor(1);
            SetReferencePixelsPerUnit(100);
            base.OnDisable();
        }

        protected virtual void Update()
        {
            Handle();
        }

        protected virtual void Handle()
        {
            if (_mCanvas == null || !_mCanvas.isRootCanvas)
            {
                return;
            }

            if (_mCanvas.renderMode == RenderMode.WorldSpace)
            {
                HandleWorldCanvas();
                return;
            }

            HandleConstantPhysicalSize();
        }

        protected virtual void HandleWorldCanvas()
        {
            SetScaleFactor(mDynamicPixelsPerUnit);
            SetReferencePixelsPerUnit(mReferencePixelsPerUnit);
        }

        protected virtual void HandleConstantPhysicalSize()
        {
            var currentDpi = Screen.dpi;
            var dpi = currentDpi == 0 ? mFallbackScreenDPI : currentDpi;
            float targetDPI = 160;

#if (UNITY_EDITOR && (UNITY_ANDROID || UNITY_IOS))
            targetDPI = 96;
#endif

            SetScaleFactor(dpi / targetDPI);
            SetReferencePixelsPerUnit(mReferencePixelsPerUnit * targetDPI / mDefaultSpriteDPI);
        }

        protected void SetScaleFactor(float scaleFactor)
        {
            if (scaleFactor == _mPrevScaleFactor)
            {
                return;
            }

            _mCanvas.scaleFactor = scaleFactor;
            _mPrevScaleFactor = scaleFactor;
        }

        protected void SetReferencePixelsPerUnit(float referencePixelsPerUnit)
        {
            if (referencePixelsPerUnit == _mPrevReferencePixelsPerUnit)
            {
                return;
            }

            _mCanvas.referencePixelsPerUnit = referencePixelsPerUnit;
            _mPrevReferencePixelsPerUnit = referencePixelsPerUnit;
        }
    }
}