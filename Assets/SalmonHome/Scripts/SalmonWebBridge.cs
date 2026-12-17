using System.Runtime.InteropServices;
using UnityEngine;

namespace SalmonHome
{
    public static class SalmonWebBridge
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void SalmonJourneyComplete(float seconds, int leaps, int setbacks);
#endif
        public static void Complete(float seconds, int leaps, int setbacks)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            SalmonJourneyComplete(seconds, leaps, setbacks);
#endif
        }
    }
}
