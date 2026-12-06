using UnityEngine;

namespace ChainStrike
{
    /// <summary>Plays the bank's effects at a point, loud enough to be heard from the fixed level camera.</summary>
    public static class Sfx
    {
        static SfxBank bank;
        static bool loaded;

        static SfxBank Bank
        {
            get
            {
                if (!loaded) { bank = Resources.Load<SfxBank>("SfxBank"); loaded = true; }
                return bank;
            }
        }

        public static void Explosion(Vector3 at) => Play(Pick(Bank?.explosion), at, 1f, Random.Range(0.92f, 1.05f));
        public static void ChainSnap(Vector3 at) => Play(Pick(Bank?.chainSnap), at, 0.8f, Random.Range(1.1f, 1.3f));
        public static void GlassBreak(Vector3 at) => Play(Pick(Bank?.glassBreak), at, 0.9f, Random.Range(1.6f, 1.9f));
        public static void WoodCrack(Vector3 at) => Play(Bank?.woodCrack, at, 0.9f, Random.Range(0.85f, 1.0f));
        public static void BulletImpact(Vector3 at) => Play(Pick(Bank?.bulletImpact), at, 0.7f, Random.Range(0.95f, 1.1f));
        public static void HeavyImpact(Vector3 at) => Play(Bank?.heavyImpact, at, 0.8f, Random.Range(0.9f, 1.1f));
        public static void VaultOpen(Vector3 at) => Play(Bank?.vaultOpen, at, 0.9f, 1f);
        public static void PlatformClick(Vector3 at) => Play(Bank?.platformClick, at, 0.45f, 1.2f);

        static AudioClip Pick(AudioClip[] clips) => clips == null || clips.Length == 0 ? null : clips[Random.Range(0, clips.Length)];

        static void Play(AudioClip clip, Vector3 at, float volume, float pitch)
        {
            if (clip == null) return;
            var go = new GameObject("Ses " + clip.name);
            go.transform.position = at;
            var src = go.AddComponent<AudioSource>();
            src.clip = clip;
            src.volume = volume;
            src.pitch = pitch;
            src.spatialBlend = 0.5f;  // a little left/right placement, but never too quiet to hear
            src.minDistance = 12f;
            src.maxDistance = 60f;
            src.Play();
            Object.Destroy(go, clip.length / Mathf.Max(0.1f, pitch) + 0.2f);
        }
    }
}
