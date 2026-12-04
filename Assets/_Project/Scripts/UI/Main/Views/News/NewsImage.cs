using System;
using RishUI;
using Roots;
using UnityEngine;
using UnityEngine.Networking;

namespace BitCraft.UI.Randy
{
    public partial class NewsImage : RishElement<NewsImageProps, NewsImageState>, IMountingListener, IPropsListener
    {
        private Texture2D texture;
        private UnityWebRequest request;
        private int version;

        void IMountingListener.ElementDidMount() { }

        void IPropsListener.PropsDidChange() => Load();
        void IPropsListener.PropsWillChange() => Cancel();

        private async void Load()
        {
            var current = ++version;
            SetLoaded(false);
            SetFailed(false);
            var url = NewsService.ImageUrl(Props.url, Props.width);
            if (url == null) { SetFailed(true); return; }
            try
            {
                using var download = UnityWebRequestTexture.GetTexture(url, false);
                request = download;
                download.timeout = 20;
                await NewsService.Send(download);
                if (current != version) return;
                request = null;
                if (download.result != UnityWebRequest.Result.Success)
                {
                    SetFailed(true);
                    return;
                }
                var source = DownloadHandlerTexture.GetContent(download);
                try { texture = Chamfer(source, Props.width, Props.thumbnail); }
                finally { UnityEngine.Object.Destroy(source); }
                SetAspect((float)texture.height / texture.width);
                SetLoaded(true);
            }
            catch (Exception)
            {
                if (current == version) { request = null; SetFailed(true); }
            }
        }

        private static Texture2D Chamfer(Texture2D source, int displayWidth, bool thumbnail)
        {
            var width = Mathf.Min(displayWidth, source.width);
            var height = thumbnail ? Mathf.RoundToInt(width * 190f / displayWidth)
                : Mathf.RoundToInt(width * (float)source.height / source.width);
            height = Mathf.Max(1, height);
            // Read and write the textures' own pixel memory. Managed Color32[] copies of a 1600 px image are
            // several MB each, and the Mono heap keeps that size for the rest of the session.
            var bytesPerPixel = source.format switch
            {
                TextureFormat.RGB24 => 3,
                TextureFormat.RGBA32 => 4,
                _ => 0,
            };
            Color32[] fallbackPixels = null;
            var sourceBytes = default(Unity.Collections.NativeArray<byte>);
            if (bytesPerPixel == 0)
            {
                fallbackPixels = source.GetPixels32();
            }
            else
            {
                sourceBytes = source.GetPixelData<byte>(0);
            }

            var result = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var output = result.GetPixelData<Color32>(0);
            var scale = Mathf.Max((float)width / source.width, (float)height / source.height);
            var cropX = (source.width - width / scale) * 0.5f;
            var cropY = (source.height - height / scale) * 0.5f;
            var corner = (thumbnail ? 10f : 20f) * width / displayWidth;
            for (var y = 0; y < height; y++)
                for (var x = 0; x < width; x++)
                {
                    var sx = Mathf.Clamp((int)(cropX + x / scale), 0, source.width - 1);
                    var sy = Mathf.Clamp((int)(cropY + y / scale), 0, source.height - 1);
                    var sourceIndex = sy * source.width + sx;
                    Color32 color;
                    if (fallbackPixels != null)
                    {
                        color = fallbackPixels[sourceIndex];
                    }
                    else
                    {
                        var offset = sourceIndex * bytesPerPixel;
                        color = new Color32(sourceBytes[offset], sourceBytes[offset + 1], sourceBytes[offset + 2],
                            bytesPerPixel == 4 ? sourceBytes[offset + 3] : (byte)255);
                    }
                    var edge = Mathf.Min(x, width - 1 - x) + Mathf.Min(y, height - 1 - y);
                    color.a = (byte)(color.a * Mathf.Clamp01(edge - corner + 1));
                    output[y * width + x] = color;
                }
            result.Apply(false, true);
            return result;
        }
        private void Cancel()
        {
            version++;
            request?.Abort();
            request = null;
            if (texture != null) UnityEngine.Object.Destroy(texture);
            texture = null;
        }

        void IMountingListener.ElementWillUnmount() => Cancel();

        protected override Element Render()
        {
            var height = Props.thumbnail ? 190 : Props.width * (State.loaded ? State.aspect : 0.45f);
            var style = new Style { width = Props.width, height = height, flexShrink = 0 };
            return State.loaded
                ? Image.Create(texture: texture, scaleMode: Props.thumbnail ? ScaleMode.ScaleAndCrop : ScaleMode.ScaleToFit, style: style)
                : Div.Create(style: style, className: "justify-content-center", children:
                    P.Create(
                        className: Props.thumbnail ? default : new ClassName { "themed", "text-azure" },
                        text: State.failed ? "Image unavailable" : "Loading image…",
                        mini: true));
        }
    }

    [RishValueType]
    public struct NewsImageProps
    {
        public RishString url;
        public int width;
        public bool thumbnail;
    }

    [RishValueType]
    public struct NewsImageState
    {
        public bool loaded;
        public bool failed;
        public float aspect;
    }
}