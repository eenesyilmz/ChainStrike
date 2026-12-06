using UnityEngine;

namespace ChainStrike
{
    /// <summary>The player's chosen pistol, attachments and colour, kept between sessions.</summary>
    public struct WeaponLoadout
    {
        public int pistol;
        public int optic;     // -1 = none
        public int muzzle;    // -1 = none
        public int accessory; // -1 = none, 0 = laser, 1 = flashlight
        public int color;

        const string Key = "ChainStrike.Loadout.";

        public static WeaponLoadout Load() => new WeaponLoadout
        {
            pistol = PlayerPrefs.GetInt(Key + "Pistol", 0),
            optic = PlayerPrefs.GetInt(Key + "Optic", -1),
            muzzle = PlayerPrefs.GetInt(Key + "Muzzle", -1),
            accessory = PlayerPrefs.GetInt(Key + "Accessory", -1),
            color = PlayerPrefs.GetInt(Key + "Color", 0),
        };

        public void Save()
        {
            PlayerPrefs.SetInt(Key + "Pistol", pistol);
            PlayerPrefs.SetInt(Key + "Optic", optic);
            PlayerPrefs.SetInt(Key + "Muzzle", muzzle);
            PlayerPrefs.SetInt(Key + "Accessory", accessory);
            PlayerPrefs.SetInt(Key + "Color", color);
            PlayerPrefs.Save();
        }

        public WeaponLoadout Clamped(WeaponCatalog c)
        {
            var l = this;
            l.pistol = Mathf.Clamp(l.pistol, 0, c.pistols.Length - 1);
            l.optic = Mathf.Clamp(l.optic, -1, c.optics.Length - 1);
            l.muzzle = Mathf.Clamp(l.muzzle, -1, c.muzzles.Length - 1);
            l.accessory = Mathf.Clamp(l.accessory, -1, c.accessories.Length - 1);
            l.color = Mathf.Clamp(l.color, 0, c.colors.Length - 1);
            return l;
        }
    }
}
