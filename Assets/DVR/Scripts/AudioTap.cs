using System;
using UnityEngine;

namespace DVR
{
    // Sits on the VideoPlayer's AudioSource: hands its samples to the speakers and silences the source.
    [RequireComponent(typeof(AudioSource))]
    public sealed class AudioTap : MonoBehaviour
    {
        private readonly ManagedRing ring = new();

        private void OnEnable()
        {
            ring.Reset();
            AudioBridge.AttachManaged(ring);
        }

        private void OnDisable() => AudioBridge.DetachManaged(ring);

        private void OnAudioFilterRead(float[] data, int channels)
        {
            ring.Write(data, channels);
            Array.Clear(data, 0, data.Length);
        }
    }
}
