using FastBoot.Core;
using UnityEngine;

namespace FastBoot
{
    public class FrameSampler : MonoBehaviour
    {
        const float WindowSeconds = 10;

        static FrameSampler instance;

        readonly FrameStats stats = new FrameStats();
        float last;
        float windowStart;
        float stopAt = -1;

        public static void Create()
        {
            if (instance != null)
            {
                return;
            }

            var host = new GameObject("FastBoot.FrameSampler");
            DontDestroyOnLoad(host);
            instance = host.AddComponent<FrameSampler>();
        }

        public static void StopAfter(float seconds)
        {
            if (instance != null)
            {
                instance.stopAt = Time.realtimeSinceStartup + seconds;
            }
        }

        void Start()
        {
            last = windowStart = Time.realtimeSinceStartup;
        }

        void Update()
        {
            float now = Time.realtimeSinceStartup;
            stats.Add((now - last) * 1000);
            last = now;
            bool stopping = stopAt > 0 && now >= stopAt;
            if (now - windowStart >= WindowSeconds || stopping)
            {
                Mod.Log.Info($"[frames] {BootTrace.Phase}: {stats.Summary()}");
                stats.Reset();
                windowStart = now;
            }

            if (stopping)
            {
                instance = null;
                Destroy(gameObject);
            }
        }
    }
}
