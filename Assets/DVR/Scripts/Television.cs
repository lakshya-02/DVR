using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

namespace DVR
{
    public sealed class Television : MonoBehaviour
    {
        [SerializeField] private ScreenSurface picture;
        [SerializeField] private VideoClip demoClip;

        private VideoPlayer player;
        private AudioSource audioOutput;
        private RenderTexture videoTexture;
        private Action<string> report;
        private float deadline;
        private bool waiting;
        private bool movie;
        private bool privateMedia;
        private float volume = 1f;
#if UNITY_ANDROID && !UNITY_EDITOR
        private AndroidLiveVideo live;
        private bool livePicture;
#endif

        public bool HasDemo => demoClip != null;
        internal double PlaybackSeconds
        {
            get
            {
#if UNITY_ANDROID && !UNITY_EDITOR
                if (live != null) return livePicture ? live.PlaybackSeconds : 0;
#endif
                return player != null && player.isPrepared ? player.time : 0;
            }
        }
        internal bool HasPicture
        {
            get
            {
#if UNITY_ANDROID && !UNITY_EDITOR
                if (live != null) return livePicture;
#endif
                return picture.Visible;
            }
        }
        internal long DecodedFrames
        {
            get
            {
#if UNITY_ANDROID && !UNITY_EDITOR
                if (live != null && livePicture) return live.DecodedFrames;
#endif
                return player != null ? player.frame : 0;
            }
        }

        private void Awake()
        {
            picture.Visible = false;
            videoTexture = new RenderTexture(1280, 720, 0, RenderTextureFormat.ARGB32);
            picture.Texture = videoTexture;
            picture.ContentAspect = 16f / 9f;
        }

        /// <param name="timeout">Seconds to wait for the first frame; defaults to 20 for live, 45 for films.</param>
        public void Play(string url, Action<string> onStatus, bool movie = false, string bearer = null, float timeout = 0)
        {
            StartPlayback(url, null, onStatus, movie, bearer, timeout);
        }

        public void PlayDemo(Action<string> onStatus)
        {
            if (demoClip != null) StartPlayback(null, demoClip, onStatus, true, null, 0);
        }

        private void StartPlayback(string url, VideoClip clip, Action<string> onStatus, bool isMovie, string bearer, float timeout)
        {
            Stop();
            movie = isMovie;
            privateMedia = !string.IsNullOrEmpty(bearer);
            report = onStatus;
            // Streamed films may need a slow ranged read of a large MP4 index before the first frame.
            // Callers flipping channels pass a short timeout so dead channels skip like a TV.
            deadline = Time.realtimeSinceStartup + (timeout > 0 ? timeout : isMovie ? 45f : 20f);
            waiting = true;
            report?.Invoke("Connecting…");

#if UNITY_ANDROID && !UNITY_EDITOR
            if (clip == null)
            {
                try
                {
                    live = new AndroidLiveVideo(url, bearer, isMovie);
                    // Speakers carry the sound when the shared buffer is available; otherwise the headset does.
                    if (live.AudioBuffer != IntPtr.Zero) AudioBridge.AttachNative(live.AudioBuffer);
                    else live.SetDeviceVolume(volume);
                }
                catch (Exception error)
                {
                    Fail("Channel unavailable. Try another.", error.Message);
                }

                return;
            }
#endif

            picture.Texture = videoTexture;
            var session = new GameObject("Playback session");
            session.transform.SetParent(transform, false);
            audioOutput = session.AddComponent<AudioSource>();
            audioOutput.playOnAwake = false;
            audioOutput.mute = true;
            audioOutput.spatialBlend = 0;
            // The tap forwards the film's sound to the room speakers and silences this source.
            session.AddComponent<AudioTap>();

            player = session.AddComponent<VideoPlayer>();
            player.playOnAwake = false;
            player.source = clip == null ? VideoSource.Url : VideoSource.VideoClip;
            if (clip == null) player.url = url;
            else player.clip = clip;
            player.renderMode = VideoRenderMode.RenderTexture;
            player.targetTexture = videoTexture;
            player.aspectRatio = VideoAspectRatio.FitInside;
            player.audioOutputMode = VideoAudioOutputMode.AudioSource;
            player.controlledAudioTrackCount = 1;
            player.SetTargetAudioSource(0, audioOutput);
            player.waitForFirstFrame = true;
            player.sendFrameReadyEvents = true;
            player.prepareCompleted += OnPrepared;
            player.frameReady += OnFrame;
            player.errorReceived += OnError;
            player.loopPointReached += OnEnded;
            player.Prepare();
        }

        private void OnPrepared(VideoPlayer source)
        {
            if (source == player) source.Play();
        }

        private void OnFrame(VideoPlayer source, long frame)
        {
            if (source != player || !waiting) return;

            waiting = false;
            source.sendFrameReadyEvents = false;
            picture.Visible = true;
            audioOutput.mute = false;
            Debug.Log($"[DVR] First video frame {frame}, {source.width}x{source.height}, audio tracks {source.audioTrackCount}");
            report?.Invoke("Playing");
        }

        private void OnError(VideoPlayer source, string error)
        {
            if (source == player) Fail("Channel unavailable. Try another.", error);
        }

        private void OnEnded(VideoPlayer source)
        {
            if (source == player) Finish();
        }

        private void Update()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (live != null) UpdateLive();
#endif
            if (waiting && Time.realtimeSinceStartup >= deadline)
                Fail("Connection timed out. Try another.", "First-frame deadline expired");
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private void UpdateLive()
        {
            if (live.Error != null)
            {
                Fail("Channel unavailable. Try another.", live.Error);
                return;
            }

            if (live.Ended) { Finish(); return; }

            try
            {
                live.Update();
                if (!waiting || !live.HasFrame) return;

                picture.Texture = live.Texture;
                picture.ContentAspect = live.Aspect;   // the screen shader letterboxes
                picture.Visible = true;
                if (live.AudioBuffer == IntPtr.Zero) live.SetDeviceVolume(volume);
                Debug.Log($"[DVR] Android picture on projection screen {live.Texture.width}x{live.Texture.height}");
                livePicture = true;
                waiting = false;
                report?.Invoke("Playing");
            }
            catch (Exception error)
            {
                Fail("Channel unavailable. Try another.", error.Message);
            }
        }
#endif

        private void Finish()
        {
            var callback = report;
            Stop();
            callback?.Invoke(movie ? "Film ended. Play again or eject." : "Stream ended. Retry or choose another.");
        }

        public void TogglePause()
        {
            if (!movie || !HasPicture) return;
#if UNITY_ANDROID && !UNITY_EDITOR
            if (live != null)
            {
                live.TogglePause();
                report?.Invoke(live.Paused ? "Paused" : "Playing");
                return;
            }
#endif
            if (player.isPlaying) { player.Pause(); report?.Invoke("Paused"); }
            else { player.Play(); report?.Invoke("Playing"); }
        }

        public void SeekRelative(float seconds)
        {
            if (!movie || !HasPicture) return;
#if UNITY_ANDROID && !UNITY_EDITOR
            if (live != null) { live.Seek(seconds); return; }
#endif
            if (player.canSetTime) player.time = Math.Max(0, Math.Min(player.length - 0.1, player.time + seconds));
        }

        public void ChangeVolume(float delta)
        {
            volume = Mathf.Clamp01(volume + delta);
            AudioBridge.Volume = volume;
#if UNITY_ANDROID && !UNITY_EDITOR
            if (live != null && live.AudioBuffer == IntPtr.Zero) live.SetDeviceVolume(volume);
#endif
        }

        private void Fail(string message, string detail)
        {
            var callback = report;
            Stop();
            Debug.LogWarning(privateMedia ? "[DVR] Private media playback failed." : $"[DVR] {detail}");
            callback?.Invoke(message);
        }

        public void Stop()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            var previousLive = live;
            live = null;
            livePicture = false;
            previousLive?.Dispose();
#endif
            var previous = player;
            player = null;
            waiting = false;
            report = null;
            if (picture != null)
            {
                picture.Visible = false;
                picture.ContentAspect = 16f / 9f;
                picture.Texture = videoTexture;
            }
            if (previous == null) return;

            audioOutput.mute = true;
            previous.prepareCompleted -= OnPrepared;
            previous.frameReady -= OnFrame;
            previous.errorReceived -= OnError;
            previous.loopPointReached -= OnEnded;
            previous.Stop();
            previous.targetTexture = null;
            Destroy(previous.gameObject);
            audioOutput = null;
        }

        private void OnApplicationPause(bool paused)
        {
            if (!paused || report == null) return;
            var notify = report;
            Stop();
            notify("Playback stopped. Select the title to resume viewing.");
        }

        private void OnDisable() => Stop();

        private void OnDestroy()
        {
            if (videoTexture == null) return;
            videoTexture.Release();
            Destroy(videoTexture);
        }
    }
}

