using System;
using UnityEngine;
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
        private float startedAt, lastProgressAt, nextSampleAt;
        private long lastFrame;
        private bool stalled, diagnosticsPaused;
        private string backend = "VideoPlayer";
        private float volume = 1f;
#if UNITY_ANDROID && !UNITY_EDITOR
        private AndroidLiveVideo live;
        private bool livePicture;
#endif

        public bool HasDemo => demoClip != null;
#if UNITY_EDITOR || (DEVELOPMENT_BUILD && UNITY_ANDROID)
        internal bool FrameProgressStalled => stalled;
#endif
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
            startedAt = Time.realtimeSinceStartup;
            backend = "VideoPlayer";
#if UNITY_ANDROID && !UNITY_EDITOR
            if (clip == null) backend = "Media3";
#endif
            Debug.Log($"[DVR playback] Connecting backend={backend}");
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
                    Fail("Channel unavailable. Try another.", error.GetType().Name);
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
            LogFirstFrame();
            report?.Invoke("Playing");
        }

        private void OnError(VideoPlayer source, string error)
        {
            if (source == player) Fail("Channel unavailable. Try another.", "VideoPlayer decode or input error");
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
            ObserveProgress();
        }

        private void LogFirstFrame()
        {
            ResetProgress();
            Debug.Log($"[DVR playback] First frame backend={backend} startup={lastProgressAt - startedAt:F2}s frame={lastFrame}");
        }

        private void ResetProgress()
        {
            lastFrame = DecodedFrames;
            lastProgressAt = nextSampleAt = Time.realtimeSinceStartup;
            stalled = false;
        }

        private void ObserveProgress()
        {
            if (report == null || waiting || diagnosticsPaused || !HasPicture) return;
            var now = Time.realtimeSinceStartup;
            if (now < nextSampleAt) return;
            nextSampleAt = now + .25f;
            var frame = DecodedFrames;
            if (frame != lastFrame)
            {
                if (stalled) Debug.Log($"[DVR playback] Frame progress resumed backend={backend} frame={frame}");
                lastFrame = frame;
                lastProgressAt = now;
                stalled = false;
            }
            else if (!stalled && now - lastProgressAt >= 5f)
            {
                stalled = true;
                Debug.LogWarning($"[DVR playback] No frame progress backend={backend} frame={frame} seconds={now - lastProgressAt:F1}");
            }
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
                livePicture = true;
                waiting = false;
                LogFirstFrame();
                report?.Invoke("Playing");
            }
            catch (Exception error)
            {
                Fail("Channel unavailable. Try another.", error.GetType().Name);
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
                diagnosticsPaused = live.Paused;
                ResetProgress();
                report?.Invoke(live.Paused ? "Paused" : "Playing");
                return;
            }
#endif
            diagnosticsPaused = player.isPlaying;
            if (diagnosticsPaused) { player.Pause(); report?.Invoke("Paused"); }
            else { player.Play(); report?.Invoke("Playing"); }
            ResetProgress();
        }

        public void SeekRelative(float seconds)
        {
            if (!movie || !HasPicture) return;
            ResetProgress();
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
            var elapsed = Time.realtimeSinceStartup - startedAt;
            Stop();
            Debug.LogWarning($"[DVR playback] Failed backend={backend} elapsed={elapsed:F2}s reason={(privateMedia ? "Private media playback failed" : detail)}");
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
            diagnosticsPaused = stalled = false;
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

