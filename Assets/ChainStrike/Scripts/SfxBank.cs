using UnityEngine;

namespace ChainStrike
{
    /// <summary>
    /// The game's sound effects (all from the Infima Low Poly Shooter Pack). The bank lives in
    /// Resources/SfxBank.asset, filled by the editor's AssetSetup.
    /// </summary>
    [CreateAssetMenu(menuName = "Chain Strike/Ses Bankası")]
    public class SfxBank : ScriptableObject
    {
        public AudioClip[] explosion;    // S_Explosion_01..06
        public AudioClip[] chainSnap;    // S_Debris_Metal_01..05
        public AudioClip[] glassBreak;   // S_Debris_Metal_01..05 (higher pitch)
        public AudioClip woodCrack;      // S_Thud
        public AudioClip[] bulletImpact; // S_WEP_Impact_Bullet_01..04 (bullet on armour, vault, platform)
        public AudioClip heavyImpact;    // S_Tank_Impact (a guard crushed or knocked down)
        public AudioClip vaultOpen;      // S_TargetGoUp
        public AudioClip platformClick;  // S_TargetGoDown (the moving platform reaching an end)
    }
}
