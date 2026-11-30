using System;
using NAudio.Wave;

namespace MP3Player
{
    internal sealed class TrackSamples : ISampleProvider
    {
        private const int FadeMilliseconds = 10;
        private readonly ISampleProvider source;
        private readonly int fadeFrames;
        private volatile bool fadingOut;
        private int fadeInFrame;
        private int fadeOutFrame;

        public TrackSamples(ISampleProvider source)
        {
            this.source = source;
            fadeFrames = Math.Max(2, WaveFormat.SampleRate * FadeMilliseconds / 1000);
        }

        public WaveFormat WaveFormat => source.WaveFormat;

        public void BeginFadeOut()
        {
            fadingOut = true;
        }

        public int Read(float[] buffer, int offset, int count)
        {
            bool fadeOut = fadingOut;
            int channels = WaveFormat.Channels;
            if (fadeOut)
            {
                // Signal end of stream once the fade is queued, so WASAPI can drain it.
                count = Math.Min(count, (fadeFrames - fadeOutFrame) * channels);
                if (count == 0)
                    return 0;
            }

            int read = source.Read(buffer, offset, count);
            float lastFadeFrame = fadeFrames - 1;
            float fadeInGain = fadeInFrame / lastFadeFrame;
            for (int sample = offset; sample < offset + read; sample += channels)
            {
                if (!fadeOut && fadeInFrame == fadeFrames - 1)
                    break;

                float gain = fadeOut
                    ? fadeInGain * (1f - fadeOutFrame++ / lastFadeFrame)
                    : fadeInFrame++ / lastFadeFrame;
                for (int channel = 0; channel < channels; channel++)
                    buffer[sample + channel] *= gain;
            }
            return read;
        }
    }
}
