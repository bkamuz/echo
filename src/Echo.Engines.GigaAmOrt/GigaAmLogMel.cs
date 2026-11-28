namespace echo.Engines.GigaAmOrt;

/// <summary>
/// Log-mel features matching GigaAM <c>FeatureExtractor</c> (HTK scale, no centering).
/// Used when the ONNX preprocessor is not bundled with the model package.
/// </summary>
internal static class GigaAmLogMel
{
    private const int SampleRate = 16000;
    private const int NFft = 320;
    private const int WinLength = 320;
    private const int HopLength = 160;
    private const int MelBands = 64;
    private static readonly float[] MelFilterbank = BuildHtkMelFilterbank();

    public static (float[] Features, int FrameCount) Compute(ReadOnlySpan<float> pcm16k)
    {
        if (pcm16k.Length == 0)
        {
            return ([], 0);
        }

        var frameCount = (pcm16k.Length - WinLength) / HopLength + 1;
        if (frameCount <= 0)
        {
            return ([], 0);
        }

        var features = new float[MelBands * frameCount];
        var window = HannWindow(WinLength);
        var fftRe = new float[NFft];
        var fftIm = new float[NFft];
        var power = new float[NFft / 2 + 1];

        for (var frame = 0; frame < frameCount; frame++)
        {
            var offset = frame * HopLength;
            Array.Clear(fftRe);
            Array.Clear(fftIm);
            for (var i = 0; i < WinLength && offset + i < pcm16k.Length; i++)
            {
                fftRe[i] = pcm16k[offset + i] * window[i];
            }

            FftRadix2(fftRe, fftIm);

            for (var bin = 0; bin < power.Length; bin++)
            {
                var re = fftRe[bin];
                var im = fftIm[bin];
                power[bin] = re * re + im * im;
            }

            for (var mel = 0; mel < MelBands; mel++)
            {
                var sum = 0f;
                var rowOffset = mel * power.Length;
                for (var bin = 0; bin < power.Length; bin++)
                {
                    sum += MelFilterbank[rowOffset + bin] * power[bin];
                }

                features[(mel * frameCount) + frame] = MathF.Log(Math.Clamp(sum, 1e-9f, 1e9f));
            }
        }

        return (features, frameCount);
    }

    private static float[] HannWindow(int length)
    {
        var window = new float[length];
        if (length == 1)
        {
            window[0] = 1f;
            return window;
        }

        for (var i = 0; i < length; i++)
        {
            window[i] = 0.5f * (1f - MathF.Cos(2f * MathF.PI * i / (length - 1)));
        }

        return window;
    }

    private static float HzToMelHtk(float hz) => 2595f * MathF.Log10(1f + hz / 700f);

    private static float MelToHzHtk(float mel) => 700f * (MathF.Pow(10f, mel / 2595f) - 1f);

    private static float[] BuildHtkMelFilterbank()
    {
        var numBins = NFft / 2 + 1;
        var fMin = 0f;
        var fMax = SampleRate / 2f;
        var melMin = HzToMelHtk(fMin);
        var melMax = HzToMelHtk(fMax);
        var melPoints = new float[MelBands + 2];
        for (var i = 0; i < melPoints.Length; i++)
        {
            melPoints[i] = melMin + (melMax - melMin) * i / (MelBands + 1);
        }

        var hzPoints = new float[melPoints.Length];
        for (var i = 0; i < hzPoints.Length; i++)
        {
            hzPoints[i] = MelToHzHtk(melPoints[i]);
        }

        var binPoints = new int[hzPoints.Length];
        for (var i = 0; i < binPoints.Length; i++)
        {
            binPoints[i] = (int)MathF.Floor((NFft + 1) * hzPoints[i] / SampleRate);
            binPoints[i] = Math.Clamp(binPoints[i], 0, numBins - 1);
        }

        var filterbank = new float[MelBands * numBins];
        for (var mel = 0; mel < MelBands; mel++)
        {
            var left = binPoints[mel];
            var center = binPoints[mel + 1];
            var right = binPoints[mel + 2];
            if (center == left)
            {
                center = Math.Min(left + 1, numBins - 1);
            }

            if (right == center)
            {
                right = Math.Min(center + 1, numBins - 1);
            }

            for (var bin = left; bin < center && bin < numBins; bin++)
            {
                var weight = center == left
                    ? 1f
                    : (bin - left) / (float)(center - left);
                filterbank[(mel * numBins) + bin] = weight;
            }

            for (var bin = center; bin < right && bin < numBins; bin++)
            {
                var weight = right == center
                    ? 1f
                    : (right - bin) / (float)(right - center);
                filterbank[(mel * numBins) + bin] = weight;
            }
        }

        return filterbank;
    }

    private static void FftRadix2(Span<float> re, Span<float> im)
    {
        var n = re.Length;
        if (n <= 1)
        {
            return;
        }

        var j = 0;
        for (var i = 0; i < n; i++)
        {
            if (i < j)
            {
                (re[i], re[j]) = (re[j], re[i]);
                (im[i], im[j]) = (im[j], im[i]);
            }

            var m = n >> 1;
            while (m >= 1 && j >= m)
            {
                j -= m;
                m >>= 1;
            }

            j += m;
        }

        for (var len = 2; len <= n; len <<= 1)
        {
            var halfLen = len >> 1;
            var angle = -2f * MathF.PI / len;
            var wMulRe = MathF.Cos(angle);
            var wMulIm = MathF.Sin(angle);
            for (var i = 0; i < n; i += len)
            {
                var wRe = 1f;
                var wIm = 0f;
                for (var k = 0; k < halfLen; k++)
                {
                    var uRe = re[i + k];
                    var uIm = im[i + k];
                    var vRe = re[i + k + halfLen] * wRe - im[i + k + halfLen] * wIm;
                    var vIm = re[i + k + halfLen] * wIm + im[i + k + halfLen] * wRe;
                    re[i + k] = uRe + vRe;
                    im[i + k] = uIm + vIm;
                    re[i + k + halfLen] = uRe - vRe;
                    im[i + k + halfLen] = uIm - vIm;

                    var nextWRe = wRe * wMulRe - wIm * wMulIm;
                    wIm = wRe * wMulIm + wIm * wMulRe;
                    wRe = nextWRe;
                }
            }
        }
    }
}