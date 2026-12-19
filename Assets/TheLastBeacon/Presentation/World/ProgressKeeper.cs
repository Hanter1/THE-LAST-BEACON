using System;
using TheLastBeacon.Domain.World;
using TheLastBeacon.Presentation.Player;
using UnityEngine;

namespace TheLastBeacon.Presentation.World
{
    /// <summary>
    /// Keeps the carried souls, the flask's charges and the lit bonfire in PlayerPrefs between
    /// runs. It stays idle until the title chooses Continue or New game, then writes on every
    /// change and on quit. Continue puts the player at the lit bonfire. A stain is not kept:
    /// quitting before reaching it loses it.
    /// </summary>
    public sealed class ProgressKeeper : MonoBehaviour
    {
        const string SoulsKey = "TheLastBeacon.Save.Souls";
        const string FlaskKey = "TheLastBeacon.Save.FlaskCharges";
        const string BonfireKey = "TheLastBeacon.Save.Bonfire";

        ThirdPersonPlayer _player;
        RespawnSite _site;
        Transform _entrance;
        BonfireInteraction _bonfire;
        int _writtenSouls = -1;
        int _writtenFlask = -1;
        int _writtenBonfire = -1;

        public bool IsActive { get; private set; }

        public static bool HasSave
        {
            get { return PlayerPrefs.HasKey(SoulsKey); }
        }

        public static int SavedSouls
        {
            get { return Mathf.Max(0, PlayerPrefs.GetInt(SoulsKey, 0)); }
        }

        public static int SavedFlaskCharges
        {
            get { return Mathf.Min(FlaskStrengthening.MaxCharges, PlayerPrefs.GetInt(FlaskKey, 0)); }
        }

        public static int SavedBonfire
        {
            get { return Mathf.Max(0, PlayerPrefs.GetInt(BonfireKey, 0)); }
        }

        public static ProgressKeeper Create(
            Transform parent,
            ThirdPersonPlayer player,
            RespawnSite site,
            Transform entrance,
            BonfireInteraction bonfire)
        {
            if (parent == null)
            {
                throw new ArgumentNullException(nameof(parent));
            }

            var item = new GameObject("ProgressKeeper");
            item.transform.SetParent(parent, false);
            var keeper = item.AddComponent<ProgressKeeper>();
            keeper._player = player ?? throw new ArgumentNullException(nameof(player));
            keeper._site = site ?? throw new ArgumentNullException(nameof(site));
            keeper._entrance = entrance;
            keeper._bonfire = bonfire;
            return keeper;
        }

        public void Continue()
        {
            if (IsActive)
            {
                return;
            }

            int souls = SavedSouls;
            if (souls > 0)
            {
                _player.Souls.Gain(souls);
            }

            int charges = SavedFlaskCharges;
            while (_player.Flask.MaxCharges < charges)
            {
                _player.Flask.AddCharge();
            }

            int bonfire = SavedBonfire;
            if (bonfire > 0 && BonfireMarker.Find(bonfire) != null)
            {
                _site.Activate(bonfire);
                if (_bonfire != null)
                {
                    _bonfire.MarkKindled();
                }

                Transform point = CheckpointPose.Resolve(_site, _entrance);
                if (point != null)
                {
                    _player.StartAt(point.position, point.eulerAngles.y);
                }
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
            PlayerPrefs.DeleteKey(FlaskKey);
            PlayerPrefs.DeleteKey(BonfireKey);
            Activate();
        }

        void Activate()
        {
            IsActive = true;
            Write();
        }

        void Update()
        {
            if (IsActive
                && (_player.Souls.Carried != _writtenSouls
                    || _player.Flask.MaxCharges != _writtenFlask
                    || _site.BonfireId != _writtenBonfire))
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
            _writtenSouls = _player.Souls.Carried;
            _writtenFlask = _player.Flask.MaxCharges;
            _writtenBonfire = _site.BonfireId;
            PlayerPrefs.SetInt(SoulsKey, _writtenSouls);
            PlayerPrefs.SetInt(FlaskKey, _writtenFlask);
            PlayerPrefs.SetInt(BonfireKey, _writtenBonfire);
            PlayerPrefs.Save();
        }
    }
}
