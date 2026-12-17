package com.lakshya.dvr;

import android.content.Context;
import android.net.Uri;
import android.os.Handler;
import android.os.HandlerThread;
import android.util.Log;
import android.view.Surface;

import androidx.media3.common.AudioAttributes;
import androidx.media3.common.C;
import androidx.media3.common.MediaItem;
import androidx.media3.common.PlaybackException;
import androidx.media3.common.Player;
import androidx.media3.datasource.DataSpec;
import androidx.media3.datasource.DefaultDataSource;
import androidx.media3.datasource.DefaultHttpDataSource;
import androidx.media3.datasource.HttpDataSource;
import androidx.media3.exoplayer.DefaultRenderersFactory;
import androidx.media3.exoplayer.ExoPlayer;
import androidx.media3.exoplayer.audio.AudioSink;
import androidx.media3.exoplayer.audio.DefaultAudioSink;
import androidx.media3.exoplayer.audio.ForwardingAudioSink;
import androidx.media3.exoplayer.audio.TeeAudioProcessor;
import androidx.media3.exoplayer.source.DefaultMediaSourceFactory;
import androidx.media3.common.audio.AudioProcessor;

import java.io.IOException;
import java.nio.ByteBuffer;
import java.nio.ByteOrder;
import java.util.HashMap;
import java.util.Map;

/**
 * Media3 playback for DVR. Video renders into the Surface supplied by Unity's native copy path.
 * Decoded audio is mirrored into a direct buffer that Unity's audio thread reads without JNI, while
 * the device output stays muted so the ExoPlayer audio clock still paces the video.
 *
 * Shared buffer layout (native byte order): eight longs, then RING_FRAMES interleaved stereo floats.
 *   0 frames written   1 sample rate     2 anchor frame   3 anchor PTS (us)
 *   4 audio clock (us) 5 playing (0/1)   6 generation     7 reserved
 */
public final class DvrPlayer {
    public static final int RING_FRAMES = 1 << 17;
    private static final int HEADER_BYTES = 8 * 8;

    public static final int PREPARING = 0, READY = 1, ENDED = 2, FAILED = 3;

    private final ByteBuffer shared =
            ByteBuffer.allocateDirect(HEADER_BYTES + RING_FRAMES * 2 * 4).order(ByteOrder.nativeOrder());
    private final HandlerThread thread = new HandlerThread("DvrPlayer");
    private final Handler handler;
    private ExoPlayer player;

    private volatile int state = PREPARING;
    private volatile String error;
    private volatile long positionMs, durationMs;
    private volatile int videoWidth, videoHeight;
    private volatile boolean released;

    // Audio thread state.
    private int channels = 2, encoding = C.ENCODING_PCM_16BIT;
    private long written;
    private volatile long inputPtsUs = C.TIME_UNSET;

    public DvrPlayer(final Context context, final Surface surface, final String url, final String bearer) {
        thread.start();
        handler = new Handler(thread.getLooper());
        handler.post(() -> create(context.getApplicationContext(), surface, url, bearer));
    }

    public ByteBuffer sharedBuffer() { return shared; }
    public int state() { return state; }
    public String error() { return error; }
    public long positionMs() { return positionMs; }
    public long durationMs() { return durationMs; }
    public int videoWidth() { return videoWidth; }
    public int videoHeight() { return videoHeight; }

    public void play(final boolean play) { post(() -> player.setPlayWhenReady(play)); }
    public void seekTo(final long ms) { post(() -> player.seekTo(ms)); }
    /** Device output volume. Zero while Unity's speakers carry the sound. */
    public void setDeviceVolume(final float volume) { post(() -> player.setVolume(volume)); }

    public void release() {
        if (released) return;
        released = true;
        handler.post(() -> {
            if (player != null) {
                player.release();
                player = null;
            }
            // Media3 posts its final analytics events after release; let them run before the thread stops.
            handler.postDelayed(thread::quitSafely, 500);
        });
    }

    private void post(Runnable action) {
        if (!released) handler.post(() -> { if (player != null) action.run(); });
    }

    private void create(Context context, Surface surface, String url, String bearer) {
        if (released) return;
        HttpDataSource.Factory http = new DefaultHttpDataSource.Factory()
                .setUserAgent("DVR/1.0 (Quest)")
                .setConnectTimeoutMs(10000)
                .setReadTimeoutMs(15000)
                // Private Drive media must never follow a redirect to another scheme or host.
                .setAllowCrossProtocolRedirects(false);
        if (bearer != null && !bearer.isEmpty()) {
            Map<String, String> headers = new HashMap<>();
            headers.put("Authorization", "Bearer " + bearer);
            http.setDefaultRequestProperties(headers);
            http = new SameHostFactory(http, Uri.parse(url).getHost());
        }

        DefaultRenderersFactory renderers = new DefaultRenderersFactory(context) {
            @Override
            protected AudioSink buildAudioSink(Context c, boolean floatOutput, boolean playbackParams) {
                TeeAudioProcessor tee = new TeeAudioProcessor(new Tap());
                AudioSink sink = new DefaultAudioSink.Builder(c)
                        .setAudioProcessors(new AudioProcessor[] { tee })
                        .build();
                return new ClockSink(sink);
            }
        };

        player = new ExoPlayer.Builder(context, renderers)
                .setMediaSourceFactory(new DefaultMediaSourceFactory(new DefaultDataSource.Factory(context, http)))
                .setAudioAttributes(new AudioAttributes.Builder()
                        .setUsage(C.USAGE_MEDIA).setContentType(C.AUDIO_CONTENT_TYPE_MOVIE).build(), false)
                .setLooper(thread.getLooper())
                .build();
        player.setVideoSurface(surface);
        player.setVolume(0f);
        player.addListener(new Player.Listener() {
            @Override public void onPlaybackStateChanged(int playbackState) {
                if (playbackState == Player.STATE_READY) state = READY;
                else if (playbackState == Player.STATE_ENDED) state = ENDED;
                String phase;
                switch (playbackState) {
                    case Player.STATE_BUFFERING: phase = "BUFFERING"; break;
                    case Player.STATE_READY: phase = "READY"; break;
                    case Player.STATE_ENDED: phase = "ENDED"; break;
                    default: phase = "IDLE"; break;
                }
                Log.i("DvrPlayer", "Media3 state=" + phase);
            }
            @Override public void onPlayerError(PlaybackException e) {
                error = e.getErrorCodeName();
                state = FAILED;
                Log.w("DvrPlayer", "error " + error);
            }
            @Override public void onVideoSizeChanged(androidx.media3.common.VideoSize size) {
                videoWidth = Math.round(size.width * size.pixelWidthHeightRatio);
                videoHeight = size.height;
            }
        });
        player.setMediaItem(MediaItem.fromUri(url));
        player.setPlayWhenReady(true);
        player.prepare();
        pollPosition();
    }

    private void pollPosition() {
        if (released || player == null) return;
        positionMs = Math.max(0, player.getCurrentPosition());
        // Unity attaches its GL copy only once it knows the size, and Media3 reports onVideoSizeChanged
        // only after a frame reaches that surface. Take the size from the selected track to break the wait.
        if (videoWidth == 0) {
            androidx.media3.common.Format format = player.getVideoFormat();
            if (format != null && format.width > 0 && format.height > 0) {
                float ratio = format.pixelWidthHeightRatio > 0 ? format.pixelWidthHeightRatio : 1f;
                videoWidth = Math.round(format.width * ratio);
                videoHeight = format.height;
                Log.i("DvrPlayer", "video track " + videoWidth + "x" + videoHeight);
            }
        }
        long duration = player.getDuration();
        durationMs = duration == C.TIME_UNSET ? 0 : duration;
        shared.putLong(5 * 8, player.isPlaying() ? 1 : 0);
        handler.postDelayed(this::pollPosition, 50);
    }

    /** Records the PTS of each input buffer and the audio clock the renderer reads. */
    private final class ClockSink extends ForwardingAudioSink {
        ClockSink(AudioSink sink) { super(sink); }

        @Override
        public boolean handleBuffer(ByteBuffer buffer, long presentationTimeUs, int count)
                throws InitializationException, WriteException {
            inputPtsUs = presentationTimeUs;
            return super.handleBuffer(buffer, presentationTimeUs, count);
        }

        @Override
        public long getCurrentPositionUs(boolean sourceEnded) {
            long position = super.getCurrentPositionUs(sourceEnded);
            if (position != CURRENT_POSITION_NOT_SET) shared.putLong(4 * 8, position);
            return position;
        }

        @Override
        public void flush() {
            super.flush();
            shared.putLong(6 * 8, shared.getLong(6 * 8) + 1);
        }
    }

    /** Converts tee output to interleaved stereo floats in the ring. */
    private final class Tap implements TeeAudioProcessor.AudioBufferSink {
        @Override
        public void flush(int sampleRateHz, int channelCount, int pcmEncoding) {
            channels = Math.max(1, channelCount);
            encoding = pcmEncoding;
            shared.putLong(1 * 8, sampleRateHz);
            shared.putLong(6 * 8, shared.getLong(6 * 8) + 1);
        }

        @Override
        public void handleBuffer(ByteBuffer input) {
            ByteBuffer data = input.duplicate().order(ByteOrder.nativeOrder());
            if (encoding != C.ENCODING_PCM_16BIT && encoding != C.ENCODING_PCM_FLOAT) return;
            int bytesPerSample = encoding == C.ENCODING_PCM_FLOAT ? 4 : 2;
            int frames = data.remaining() / (bytesPerSample * channels);
            if (frames <= 0) return;
            long pts = inputPtsUs;
            if (pts != C.TIME_UNSET) {
                shared.putLong(2 * 8, written);
                shared.putLong(3 * 8, pts);
            }
            int base = data.position();
            for (int f = 0; f < frames; f++) {
                float left = sample(data, base, f, 0, bytesPerSample);
                float right = channels > 1 ? sample(data, base, f, 1, bytesPerSample) : left;
                if (channels >= 6) {
                    // 5.1 order: FL FR FC LFE BL BR. Fold centre and surrounds into the pair.
                    float centre = sample(data, base, f, 2, bytesPerSample) * 0.707f;
                    left = (left + centre + sample(data, base, f, 4, bytesPerSample) * 0.5f) * 0.6f;
                    right = (right + centre + sample(data, base, f, 5, bytesPerSample) * 0.5f) * 0.6f;
                }
                int slot = HEADER_BYTES + (int) ((written % RING_FRAMES) * 8);
                shared.putFloat(slot, left);
                shared.putFloat(slot + 4, right);
                written++;
            }
            shared.putLong(0, written);
        }

        private float sample(ByteBuffer data, int base, int frame, int channel, int bytesPerSample) {
            int index = base + (frame * channels + channel) * bytesPerSample;
            return bytesPerSample == 4 ? data.getFloat(index) : data.getShort(index) / 32768f;
        }
    }

    /** Wraps the HTTP factory so authorised requests stay on the original host. */
    private static final class SameHostFactory implements HttpDataSource.Factory {
        private final HttpDataSource.Factory inner;
        private final String host;

        SameHostFactory(HttpDataSource.Factory inner, String host) {
            this.inner = inner;
            this.host = host;
        }

        @Override
        public HttpDataSource createDataSource() { return new SameHostSource(inner.createDataSource(), host); }

        @Override
        public HttpDataSource.Factory setDefaultRequestProperties(Map<String, String> properties) {
            inner.setDefaultRequestProperties(properties);
            return this;
        }
    }

    private static final class SameHostSource implements HttpDataSource {
        private final HttpDataSource inner;
        private final String host;

        SameHostSource(HttpDataSource inner, String host) {
            this.inner = inner;
            this.host = host;
        }

        private void require(Uri uri, DataSpec spec) throws HttpDataSourceException {
            if (uri == null || uri.getHost() == null || !uri.getHost().equalsIgnoreCase(host))
                throw new HttpDataSourceException(new IOException("Blocked cross-host request"), spec,
                        PlaybackException.ERROR_CODE_IO_NO_PERMISSION, HttpDataSourceException.TYPE_OPEN);
        }

        @Override public long open(DataSpec spec) throws HttpDataSourceException {
            require(spec.uri, spec);
            long length = inner.open(spec);
            require(inner.getUri(), spec);
            return length;
        }
        @Override public int read(byte[] buffer, int offset, int length) throws HttpDataSourceException {
            return inner.read(buffer, offset, length);
        }
        @Override public Uri getUri() { return inner.getUri(); }
        @Override public void close() throws HttpDataSourceException { inner.close(); }
        @Override public void addTransferListener(androidx.media3.datasource.TransferListener listener) {
            inner.addTransferListener(listener);
        }
        @Override public Map<String, java.util.List<String>> getResponseHeaders() { return inner.getResponseHeaders(); }
        @Override public void setRequestProperty(String name, String value) { inner.setRequestProperty(name, value); }
        @Override public void clearRequestProperty(String name) { inner.clearRequestProperty(name); }
        @Override public void clearAllRequestProperties() { inner.clearAllRequestProperties(); }
        @Override public int getResponseCode() { return inner.getResponseCode(); }
    }
}
