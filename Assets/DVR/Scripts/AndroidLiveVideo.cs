#if UNITY_ANDROID && !UNITY_EDITOR
using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace DVR
{
    internal sealed class AndroidLiveVideo : IDisposable
    {
        private const string Plugin = "dvrvideo";
        [DllImport(Plugin)] private static extern IntPtr DvrCreateSurface(IntPtr vm, IntPtr surfaceTexture, IntPtr target, int width, int height);
        [DllImport(Plugin)] private static extern int DvrPresentedFrames(IntPtr session);
        [DllImport(Plugin)] private static extern IntPtr DvrRenderEvent();

        private readonly AndroidJavaObject media;
        private readonly AndroidJavaObject producer;
        private readonly AndroidJavaObject surface;
        private readonly AndroidJavaObject sharedBuffer;
        private IntPtr session;
        private IntPtr renderEvent;
        private readonly UnityEngine.Rendering.CommandBuffer commands = new() { name = "Present DVR video" };
        private readonly bool isMovie;
        private bool paused;
        private string failure;
        public Texture2D Texture { get; private set; }
        public float Aspect { get; private set; } = 16f / 9f;
        public bool Paused => paused;
        public double PlaybackSeconds => media.Call<long>("positionMs") / 1000.0;
        public long DecodedFrames => session == IntPtr.Zero ? 0 : DvrPresentedFrames(session);
        public bool HasFrame => DecodedFrames > 0;
        public bool Ended { get; private set; }
        public string Error => failure ?? (DecodedFrames < 0 ? "Projection texture unavailable" : null);
        /// <summary>Start of the player's shared audio buffer (see DvrPlayer.java), or zero.</summary>
        public IntPtr AudioBuffer { get; }

        public AndroidLiveVideo(string url, string bearer, bool movie)
        {
            isMovie = movie;
            try
            {
                producer = new AndroidJavaObject("android.graphics.SurfaceTexture", false);
                surface = new AndroidJavaObject("android.view.Surface", producer);
                using var unity = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = unity.GetStatic<AndroidJavaObject>("currentActivity");
                media = new AndroidJavaObject("com.lakshya.dvr.DvrPlayer", activity, surface, url, bearer ?? "");
                sharedBuffer = media.Call<AndroidJavaObject>("sharedBuffer");
                AudioBuffer = Address(sharedBuffer.GetRawObject());
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        // The only unsafe code in DVR: Unity 6 returns the direct buffer address as a pointer.
        private static unsafe IntPtr Address(IntPtr buffer) => (IntPtr)AndroidJNI.GetDirectBufferAddress(buffer);

        public void Update()
        {
            var state = media.Call<int>("state");
            if (state == 3) { failure = "Media3 " + media.Call<string>("error"); return; }
            if (state == 2) { Ended = true; return; }
            if (state != 1) return;
            if (session == IntPtr.Zero)
            {
                int width = media.Call<int>("videoWidth");
                int height = media.Call<int>("videoHeight");
                if (width <= 0 || height <= 0) return;
                Aspect = (float)width / height;
                // An adaptive live feed can start small, then switch to HD on the same decoder surface.
                float scale = Mathf.Min(1920f / width, 1080f / height);
                if (isMovie) scale = Mathf.Min(1f, scale);
                Texture = new Texture2D(Mathf.Max(1, Mathf.RoundToInt(width * scale)), Mathf.Max(1, Mathf.RoundToInt(height * scale)),
                    TextureFormat.RGBA32, false, true) { name = "Cinema video", wrapMode = TextureWrapMode.Clamp };
                Texture.Apply(false, true);
                session = DvrCreateSurface(AndroidJNI.GetJavaVM(), producer.GetRawObject(), Texture.GetNativeTexturePtr(), Texture.width, Texture.height);
                if (session == IntPtr.Zero) throw new InvalidOperationException("Could not attach the decoder surface.");
                renderEvent = DvrRenderEvent();
            }
            Submit(1);
        }

        private void Submit(int action)
        {
            commands.Clear();
            commands.IssuePluginEventAndData(renderEvent, action, session);
            Graphics.ExecuteCommandBuffer(commands);
        }

        /// <summary>Device output, used only when Unity's speakers are unavailable.</summary>
        public void SetDeviceVolume(float volume) => media.Call("setDeviceVolume", volume);

        public void TogglePause()
        {
            if (!HasFrame) return;
            media.Call("play", paused);
            paused = !paused;
        }

        public void Seek(float seconds)
        {
            if (!HasFrame) return;
            long duration = media.Call<long>("durationMs");
            if (duration > 0)
                media.Call("seekTo", Math.Max(0, Math.Min(duration - 1, media.Call<long>("positionMs") + (long)(seconds * 1000))));
        }

        public void Dispose()
        {
            AudioBridge.Detach(AudioBuffer);
            if (media != null)
            {
                try { media.Call("release"); }
                finally { media.Dispose(); }
            }
            sharedBuffer?.Dispose();
            if (session != IntPtr.Zero)
            {
                Submit(2);
                session = IntPtr.Zero;
            }
            else producer?.Call("release");
            commands.Dispose();
            surface?.Call("release");
            surface?.Dispose();
            producer?.Dispose();
            if (Texture != null) UnityEngine.Object.Destroy(Texture);
        }
    }
}
#endif

