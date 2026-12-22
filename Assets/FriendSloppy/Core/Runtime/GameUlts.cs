using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace FriendSloppy.Core
{
    public static class FathF
    {
        private sealed class UnityRandomSource : IRandomSource
        {
            public int Range(int min, int max) => UnityEngine.Random.Range(min, max);
            public float Range(float min, float max) => UnityEngine.Random.Range(min, max);
        }

        private static readonly IRandomSource FallbackRandomSource = new UnityRandomSource();
        private static IRandomSource _randomSource;

        /// <summary>
        /// Random source used by GetRandomElement / GetUniqueRandomNumbers. Set by the Networking module
        /// (SeededRandomManager); falls back to UnityEngine.Random when nothing is registered.
        /// </summary>
        public static IRandomSource RandomSource
        {
            get => _randomSource ?? FallbackRandomSource;
            set => _randomSource = value;
        }

        public static IEnumerator DelayedCall(float delay, Action action)
        {
            yield return new WaitForSeconds(delay);
            action?.Invoke();
        }

        public static Vector3 GetRandomPerpendicular(Vector3 input)
        {
            if (input == Vector3.zero)
                throw new ArgumentException("Input vector cannot be zero.", nameof(input));

            Vector3 randomAxis = new Vector3(
                UnityEngine.Random.Range(-1f, 1f),
                UnityEngine.Random.Range(-1f, 1f),
                UnityEngine.Random.Range(-1f, 1f)
            );

            return Vector3.Cross(input, randomAxis).normalized;
        }

        public static Vector3 GetHorizontalProjectionOfVector(Vector3 vector) =>
            new Vector3(vector.x, 0f, vector.z);

        public static Vector3 GetRandomPointInCone(Vector3 origin, Vector3 direction, float angle, float distance)
        {
            direction = direction.normalized;
            float cosHalfAngle = Mathf.Cos(angle * Mathf.Deg2Rad * 0.5f);
            float z = UnityEngine.Random.Range(cosHalfAngle, 1f);
            float azimuth = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
            float radialScale = Mathf.Sqrt(Mathf.Max(0f, 1f - z * z));

            Vector3 localPoint = new Vector3(
                radialScale * Mathf.Cos(azimuth),
                radialScale * Mathf.Sin(azimuth),
                z
            );

            float randomDist = UnityEngine.Random.Range(0f, distance);
            Vector3 worldDir = Quaternion.LookRotation(direction) * localPoint;
            return origin + worldDir * randomDist;
        }

        public static T GetNextElement<T>(this List<T> list, int index)
        {
            if (index < 0 || index >= list.Count - 1) return list[0];
            return list[index + 1];
        }

        public static T GetRandomElement<T>(this List<T> list)
        {
            if (list == null || list.Count == 0)
                throw new ArgumentException("List cannot be null or empty", nameof(list));

            int randomIndex = RandomSource.Range(0, list.Count);
            return list[randomIndex];
        }

        public static void DestroyChildren(this Transform transform)
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                UnityEngine.Object.Destroy(transform.GetChild(i).gameObject);
            }
        }

        public static void DestroyChildrenImmediate(this Transform transform)
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                UnityEngine.Object.DestroyImmediate(transform.GetChild(i).gameObject);
            }
        }

        public static T Next<T>(this T src) where T : struct, Enum
        {
            T[] values = (T[])Enum.GetValues(typeof(T));
            int nextIndex = Array.IndexOf(values, src) + 1;
            return nextIndex != values.Length ? values[nextIndex] : values[0];
        }

        public static T Previous<T>(this T src) where T : struct, Enum
        {
            T[] values = (T[])Enum.GetValues(typeof(T));
            int prevIndex = Array.IndexOf(values, src) - 1;
            return prevIndex >= 0 ? values[prevIndex] : values[values.Length - 1];
        }

        public static float ClampAngleTo90(float angle)
        {
            float wrapped = Mathf.Repeat(angle + 180f, 360f) - 180f;
            return Mathf.Clamp(wrapped, -90f, 90f);
        }

        public static long RoundByFirstNDigits(long value, int firstDigits) =>
            (long)RoundByFirstNDigits((double)value, firstDigits);

        public static double RoundByFirstNDigits(double value, int firstDigits)
        {
            if (value <= 0.0) return value;

            int digitCount = (int)Math.Floor(Math.Log10(Math.Abs(value))) + 1;
            if (firstDigits >= digitCount) return value;

            int scaleExponent = digitCount - firstDigits;
            double scale = Math.Pow(10.0, scaleExponent);
            return Math.Round(value / scale, MidpointRounding.AwayFromZero) * scale;
        }

        public static List<int> GetUniqueRandomNumbers(int count, int min, int max, bool shuffle = false)
        {
            if (min > max)
            {
                Debug.LogError("Min cannot be greater than Max.");
                return null;
            }

            int rangeSize = max - min + 1;
            if (count > rangeSize)
            {
                Debug.LogError($"Count cannot exceed the range size ({rangeSize}).");
                return null;
            }

            List<int> numbers = new List<int>(rangeSize);
            for (int i = min; i <= max; i++)
            {
                numbers.Add(i);
            }

            if (shuffle)
            {
                for (int i = numbers.Count - 1; i > 0; i--)
                {
                    int swapIndex = RandomSource.Range(0, i + 1);
                    (numbers[i], numbers[swapIndex]) = (numbers[swapIndex], numbers[i]);
                }
            }

            return numbers.GetRange(0, count);
        }

        public static void RotateArrayDown<T>(T[] array)
        {
            if (array == null || array.Length <= 1) return;

            T last = array[array.Length - 1];
            for (int i = array.Length - 1; i > 0; i--)
            {
                array[i] = array[i - 1];
            }

            array[0] = last;
        }

        public static Vector3 NearestPointOnFiniteLine(Vector3 start, Vector3 end, Vector3 pnt)
        {
            Vector3 segment = end - start;
            float length = segment.magnitude;
            segment.Normalize();

            float projection = Mathf.Clamp(Vector3.Dot(pnt - start, segment), 0f, length);
            return start + segment * projection;
        }

        public static Vector3 NearestPointToRayOnLine(
            Vector3 start,
            Vector3 end,
            Vector3 origin,
            Vector3 direction,
            out float t,
            out float s)
        {
            Vector3 lineDir = end - start;
            Vector3 offset = start - origin;

            float a = Vector3.Dot(lineDir, lineDir);
            float b = Vector3.Dot(lineDir, direction);
            float c = Vector3.Dot(direction, direction);
            float d = Vector3.Dot(lineDir, offset);
            float e = Vector3.Dot(direction, offset);

            float denom = a * c - b * b;
            if (Mathf.Abs(denom) < 1e-6f)
            {
                t = 0f;
                s = -e / c;
            }
            else
            {
                t = (b * e - c * d) / denom;
                s = (a * e - b * d) / denom;
            }

            t = Mathf.Clamp01(t);
            if (s < 0f) s = 0f;

            return start + lineDir * t;
        }

        public static void Teleport(this Rigidbody rb, Vector3 pos, bool resetVelocity = false)
        {
            RigidbodyInterpolation prevInterpolation = rb.interpolation;
            rb.interpolation = RigidbodyInterpolation.None;
            rb.position = pos;

            if (!rb.isKinematic && resetVelocity)
            {
                rb.linearVelocity = Vector3.zero;
            }

            rb.interpolation = prevInterpolation;
        }

        public static void Rotate(this Rigidbody rb, Quaternion rot, bool resetVelocity = false)
        {
            RigidbodyInterpolation prevInterpolation = rb.interpolation;
            rb.interpolation = RigidbodyInterpolation.None;
            rb.rotation = rot;

            if (!rb.isKinematic && resetVelocity)
            {
                rb.angularVelocity = Vector3.zero;
            }

            rb.interpolation = prevInterpolation;
        }

        public static Color PastelizeColor(this Color color, float saturation = 0.7f, float valueBoost = 0.2f)
        {
            Color.RGBToHSV(color, out float h, out float s, out float v);
            s *= saturation;
            v = Mathf.Lerp(v, 1f, valueBoost);

            Color result = Color.HSVToRGB(h, s, v);
            result.a = color.a;
            return result;
        }

        public static Quaternion LookRotationUpPriority(Vector3 forward, Vector3 up)
        {
            if (up.sqrMagnitude < Mathf.Epsilon) return Quaternion.identity;

            Vector3 upNorm = up.normalized;
            Vector3 forwardOnPlane = Vector3.ProjectOnPlane(forward, upNorm);

            if (forwardOnPlane.sqrMagnitude < Mathf.Epsilon)
            {
                forwardOnPlane = Vector3.Cross(upNorm, Vector3.right);
                if (forwardOnPlane.sqrMagnitude < Mathf.Epsilon)
                {
                    forwardOnPlane = Vector3.Cross(upNorm, Vector3.forward);
                }
            }

            forwardOnPlane.Normalize();
            return Quaternion.LookRotation(forwardOnPlane, upNorm);
        }
    }
}