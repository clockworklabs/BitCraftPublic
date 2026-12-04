using Motion;
using RishUI;
using Roots;

using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class Spritesheet : RishElement<SpritesheetProps, SpritesheetState>, IMountingListener, IPropsListener
    {
        private TweenAnimationId<int> Animation { get; set; }

        void IPropsListener.PropsDidChange()
        {
            SetFrame(Props.frames.start);
            Animation.Stop();
            Animation = DoMotion.Tween(GetFrame, SetFrame, Props.frames.end, Props.frames.count / Props.framesPerSecond, Ease.Linear).SetDelay(Props.delay);
            if (Props.loop)
            {
                Animation.SetLoops(-1);
                if (Props.intervalDelay > 0)
                {
                    Animation.SetInterval(1, Props.intervalDelay);
                }
            }
            Animation.Play();
        }
        void IPropsListener.PropsWillChange() { }

        protected override Element Render() => Image.Create(
            attributes: Props.attributes,
            spriteAddress: Props.useMultipleSprites
                ? $"UI/{Props.spriteAddress}_{State.frame}"
                : $"UI/{Props.spriteAddress}[{State.frame}]",
            scaleMode: Props.scaleMode,
            tintColor: Props.tintColor,
            width: Props.width,
            height: Props.height);

        private int GetFrame() => State.frame;

        void IMountingListener.ElementDidMount() { }

        void IMountingListener.ElementWillUnmount()
        {
            Animation.Stop();
        }
    }

    public readonly struct FramesRange
    {
        public readonly int start;
        public readonly int end;

        public int count => end - start;

        public FramesRange(int start, int end)
        {
            this.start = start;
            this.end = end;
        }
        public FramesRange(int count)
        {
            start = 0;
            end = count - 1;
        }

        public static implicit operator FramesRange((int start, int end) range) => new(range.start, range.end);
        public static implicit operator FramesRange(int count) => new(count);

        public struct Overridable : IOverridable<FramesRange>
        {
            private readonly bool _custom;
            private readonly FramesRange _value;

            public Overridable(FramesRange value)
            {
                _custom = true;
                _value = value;
            }

            public static implicit operator Overridable(FramesRange value) => new(value);

            public static implicit operator Overridable((int start, int end) value) => (FramesRange)value;
            public static implicit operator Overridable(int value) => (FramesRange)value;

            public FramesRange GetValue(FramesRange defaultValue) => _custom ? _value : defaultValue;
        }
    }

    [RishValueType]
    public struct SpritesheetProps
    {
        [Expand]
        public VisualAttributes attributes;

        public RishString spriteAddress;
        public FramesRange frames;
        public bool loop;
        public bool useMultipleSprites;
        [DefaultValue(12)]
        public float framesPerSecond;
        public float delay;
        public float intervalDelay;

        public ScaleMode? scaleMode;
        public Color? tintColor;
        public ImageSize? width;
        public ImageSize? height;
    }

    [RishValueType]
    public struct SpritesheetState
    {
        public int frame;
    }
}