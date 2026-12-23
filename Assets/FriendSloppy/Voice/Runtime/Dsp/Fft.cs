// In-place radix-2 FFT (length must be a power of two). The inverse is already divided by the length.
using System;

namespace FriendSloppy.Voice
{
    public static class Fft
    {
        public static void Transform(float[] re, float[] im, bool inverse)
        {
            int n = re.Length;
            for (int i = 1, j = 0; i < n; i++)
            {
                int bit = n >> 1;
                for (; (j & bit) != 0; bit >>= 1) j ^= bit;
                j |= bit;
                if (i >= j) continue;
                (re[i], re[j]) = (re[j], re[i]);
                (im[i], im[j]) = (im[j], im[i]);
            }

            for (int len = 2; len <= n; len <<= 1)
            {
                double angle = (inverse ? 2 : -2) * Math.PI / len;
                float stepRe = (float)Math.Cos(angle), stepIm = (float)Math.Sin(angle);
                for (int start = 0; start < n; start += len)
                {
                    float wRe = 1f, wIm = 0f;
                    for (int k = start, m = start + len / 2; m < start + len; k++, m++)
                    {
                        float tRe = re[m] * wRe - im[m] * wIm, tIm = re[m] * wIm + im[m] * wRe;
                        re[m] = re[k] - tRe; im[m] = im[k] - tIm;
                        re[k] += tRe; im[k] += tIm;
                        float next = wRe * stepRe - wIm * stepIm;
                        wIm = wRe * stepIm + wIm * stepRe;
                        wRe = next;
                    }
                }
            }

            if (!inverse) return;
            for (int i = 0; i < n; i++) { re[i] /= n; im[i] /= n; }
        }
    }
}
