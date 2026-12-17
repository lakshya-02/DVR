using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace DVR
{
    // Shared programme audio for every speaker. Mixes one stereo block per DSP tick from either the
    // Media3 shared buffer (live, streamed film, Drive) or the managed tap (bundled film).
    public static class AudioBridge
    {
        private const int RingFrames = 1 << 17;   // Must match DvrPlayer.RING_FRAMES.
        private const int HeaderBytes = 64;

        private static readonly object Gate = new();
        private static IntPtr native;
        private static ManagedRing managed;
        private static long generation = -1;
        private static double cursor;
        private static bool synced;
        private static double cachedDsp = -1;
        private static int cachedFrames;
        private static bool cachedFilled;
        private static float[] left = new float[2048], right = new float[2048], scratch = new float[8192];

        public static volatile float Volume = 1;
        /// <summary>Extra delay applied to speakers (seconds). Positive delays sound.</summary>
        public static volatile float LipSync;
        /// <summary>Recent programme level (RMS), for meters and the device probe.</summary>
        public static volatile float Level;
        public static bool Active => native != IntPtr.Zero || managed != null;

        private static int outputRate = 48000;
        private static double outputLatency = 0.04;

        // Main thread: Unity audio settings cannot be read from the audio thread.
        public static void Configure()
        {
            var first = !logged;
            if (!logged)
            {
                logged = true;
                var config = AudioSettings.GetConfiguration();
                if (config.sampleRate != 48000 || config.dspBufferSize != 1024)
                {
                    config.sampleRate = 48000;
                    config.dspBufferSize = 1024;
                    if (!AudioSettings.Reset(config)) Debug.LogWarning("[DVR] Requested audio configuration was unavailable.");
                }
            }
            outputRate = AudioSettings.outputSampleRate;
            AudioSettings.GetDSPBufferSize(out var buffer, out var count);
            outputLatency = (double)buffer * Mathf.Max(2, count) / Mathf.Max(1, outputRate);
            if (!first) return;
            Debug.Log($"[DVR] Audio output {outputRate} Hz, buffer {buffer} x {count}, spatializer '{AudioSettings.GetSpatializerPluginName()}'");
        }

        private static bool logged;

        public static void AttachNative(IntPtr buffer)
        {
            lock (Gate) { native = buffer; managed = null; synced = false; }
        }

        public static void Detach(IntPtr buffer)
        {
            lock (Gate) if (native == buffer) native = IntPtr.Zero;
        }

        public static void AttachManaged(ManagedRing ring)
        {
            lock (Gate) { managed = ring; native = IntPtr.Zero; synced = false; }
        }

        public static void DetachManaged(ManagedRing ring)
        {
            lock (Gate) if (managed == ring) managed = null;
        }

        // Audio thread. Every speaker asks for the same DSP tick; the first request mixes it.
        public static bool Block(double dspTime, int frames, out float[] l, out float[] r)
        {
            lock (Gate)
            {
                l = left;
                r = right;
                if (dspTime == cachedDsp && frames == cachedFrames) return cachedFilled;
                cachedDsp = dspTime;
                cachedFrames = frames;
                if (left.Length < frames) { left = new float[frames]; right = new float[frames]; l = left; r = right; }

                bool filled = native != IntPtr.Zero ? MixNative(frames) : managed != null && MixManaged(frames);
                if (!filled)
                {
                    Array.Clear(left, 0, frames);
                    Array.Clear(right, 0, frames);
                }
                var sum = 0f;
                for (var i = 0; i < frames; i++) sum += left[i] * left[i] + right[i] * right[i];
                Level = Mathf.Lerp(Level, Mathf.Sqrt(sum / (2f * frames)), 0.3f);
                cachedFilled = filled;
                return filled;
            }
        }

        private static bool MixNative(int frames)
        {
            long written = Marshal.ReadInt64(native, 0);
            long rate = Marshal.ReadInt64(native, 8);
            long anchorFrame = Marshal.ReadInt64(native, 16);
            long anchorPts = Marshal.ReadInt64(native, 24);
            long clock = Marshal.ReadInt64(native, 32);
            bool playing = Marshal.ReadInt64(native, 40) != 0;
            long gen = Marshal.ReadInt64(native, 48);
            if (!playing || rate <= 0 || written <= 0) return false;

            // The sample the picture shows now, plus what we will add before it reaches the ear.
            var aheadUs = (outputLatency + LipSync) * 1e6;
            var target = anchorFrame + (clock + aheadUs - anchorPts) * rate / 1e6;
            return Resample(frames, rate, target, written, gen, RingFrames, ReadNative);
        }

        private static bool MixManaged(int frames)
        {
            var ring = managed;
            long written = ring.Written;
            if (written <= 0) return false;
            // The tap runs in the same mixer, so lag it by two blocks to stay behind the writer.
            var target = written - 2.0 * frames;
            return Resample(frames, outputRate, target, written, ring.Generation, ManagedRing.Capacity, ring.Read);
        }

        private delegate void Reader(long frame, int count, float[] into);

        private static bool Resample(int frames, long rate, double target, long written, long gen, int capacity, Reader read)
        {
            if (gen != generation || !synced)
            {
                generation = gen;
                cursor = target;
                synced = true;
            }

            var error = target - cursor;
            if (Math.Abs(error) > 0.1 * rate) cursor = target;
            // Gentle drift correction keeps speakers locked to the picture without audible pitch change.
            var step = rate / (double)outputRate * (1 + Math.Clamp(error / rate * 0.5, -0.004, 0.004));
            var first = (long)Math.Floor(cursor);
            var count = (int)Math.Ceiling(step * frames) + 2;
            if (first < 0 || first < written - capacity + 4 || first + count > written) { cursor = target; return false; }
            if (scratch.Length < count * 2) scratch = new float[count * 2];
            read(first, count, scratch);

            var volume = Volume;
            for (var i = 0; i < frames; i++)
            {
                var position = cursor - first;
                var index = (int)position;
                var t = (float)(position - index);
                var a = index * 2;
                left[i] = (scratch[a] + (scratch[a + 2] - scratch[a]) * t) * volume;
                right[i] = (scratch[a + 1] + (scratch[a + 3] - scratch[a + 1]) * t) * volume;
                cursor += step;
            }
            return true;
        }

        private static void ReadNative(long frame, int count, float[] into)
        {
            var start = (int)(frame % RingFrames);
            var firstPart = Math.Min(count, RingFrames - start);
            Marshal.Copy(native + HeaderBytes + start * 8, into, 0, firstPart * 2);
            if (firstPart < count) Marshal.Copy(native + HeaderBytes, into, firstPart * 2, (count - firstPart) * 2);
        }
    }

    // Programme audio captured from Unity's own VideoPlayer (the bundled film).
    public sealed class ManagedRing
    {
        public const int Capacity = 1 << 15;
        private const int Frames = Capacity;
        private readonly float[] samples = new float[Frames * 2];
        private long written;
        public long Written => System.Threading.Interlocked.Read(ref written);
        public long Generation { get; private set; }

        public void Reset()
        {
            System.Threading.Interlocked.Exchange(ref written, 0);
            Generation++;
        }

        public void Write(float[] data, int channels)
        {
            var frames = data.Length / Math.Max(1, channels);
            var at = written;
            for (var i = 0; i < frames; i++)
            {
                var slot = (int)((at + i) % Frames) * 2;
                samples[slot] = data[i * channels];
                samples[slot + 1] = channels > 1 ? data[i * channels + 1] : data[i * channels];
            }
            System.Threading.Interlocked.Exchange(ref written, at + frames);
        }

        public void Read(long frame, int count, float[] into)
        {
            for (var i = 0; i < count; i++)
            {
                var slot = (int)((frame + i) % Frames) * 2;
                into[i * 2] = samples[slot];
                into[i * 2 + 1] = samples[slot + 1];
            }
        }
    }
}
