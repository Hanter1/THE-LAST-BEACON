using System;
using TheLastBeacon.Domain.World;
using UnityEngine;

namespace TheLastBeacon.Presentation.World
{
    /// <summary>
    /// Keeps the carried souls in PlayerPrefs between runs. It stays idle until the title
    /// chooses Continue or New game, then writes on every change and on quit. A stain is
    /// not kept: quitting before reaching it loses it.
    /// </summary>
    public sealed class SoulKeeper : MonoBehaviour
    {
        const string SoulsKey = "TheLastBeacon.Save.Souls";

        SoulPurse _purse;
        int _written = -1;

        public bool IsActive { get; private set; }

        public static bool HasSave
        {
            get { return PlayerPrefs.HasKey(SoulsKey); }
        }

        public static int SavedSouls
        {
            get { return Mathf.Max(0, PlayerPrefs.GetInt(SoulsKey, 0)); }
        }

        public static SoulKeeper Create(Transform parent, SoulPurse purse)
        {
            if (parent == null)
            {
                throw new ArgumentNullException(nameof(parent));
            }

            var item = new GameObject("SoulKeeper");
            item.transform.SetParent(parent, false);
            var keeper = item.AddComponent<SoulKeeper>();
            keeper._purse = purse ?? throw new ArgumentNullException(nameof(purse));
            return keeper;
        }

        public void Continue()
        {
            if (IsActive)
            {
                return;
            }

            int saved = SavedSouls;
            if (saved > 0)
            {
                _purse.Gain(saved);
            }

            Activate();
        }

        public void StartNew()
        {
            if (IsActive)
            {
                return;
            }

            PlayerPrefs.DeleteKey(SoulsKey);
            Activate();
        }

        void Activate()
        {
            IsActive = true;
            Write();
        }

        void Update()
        {
            if (IsActive && _purse.Carried != _written)
            {
                Write();
            }
        }

        void OnApplicationQuit()
        {
            if (IsActive)
            {
                Write();
            }
        }

        void Write()
        {
            _written = _purse.Carried;
            PlayerPrefs.SetInt(SoulsKey, _written);
            PlayerPrefs.Save();
        }
    }
}
