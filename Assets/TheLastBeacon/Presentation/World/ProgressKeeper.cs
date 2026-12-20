using System;
using TheLastBeacon.Domain.World;
using TheLastBeacon.Presentation.Enemy;
using TheLastBeacon.Presentation.Player;
using UnityEngine;

namespace TheLastBeacon.Presentation.World
{
    /// <summary>
    /// Keeps the carried souls, the flask's charges, vigor and endurance, the lit bonfire, the stain
    /// of lost souls, the guard's defeat and the kindled beacon in PlayerPrefs between runs. It stays
    /// idle until the title chooses Continue or New game, then writes on every change and on quit.
    /// Continue puts the player at the lit bonfire, the stain back where the body fell, a defeated
    /// guard out of the world, and a kindled beacon alight.
    /// </summary>
    public sealed class ProgressKeeper : MonoBehaviour
    {
        const string SoulsKey = "TheLastBeacon.Save.Souls";
        const string FlaskKey = "TheLastBeacon.Save.FlaskCharges";
        const string BonfireKey = "TheLastBeacon.Save.Bonfire";
        const string VigorKey = "TheLastBeacon.Save.Vigor";
        const string EnduranceKey = "TheLastBeacon.Save.Endurance";
        const string GuardKey = "TheLastBeacon.Save.GuardFallen";
        const string BeaconKey = "TheLastBeacon.Save.BeaconLit";
        const string OilKey = "TheLastBeacon.Save.LanternOil";
        const string StainKey = "TheLastBeacon.Save.Stain";
        const string StainXKey = "TheLastBeacon.Save.StainX";
        const string StainYKey = "TheLastBeacon.Save.StainY";
        const string StainZKey = "TheLastBeacon.Save.StainZ";

        ThirdPersonPlayer _player;
        RespawnSite _site;
        Transform _entrance;
        BonfireInteraction _bonfire;
        SoulHarvest _harvest;
        TestEnemy _guard;
        bool _guardGone;
        bool _writtenGuard;
        BeaconKindling _beacon;
        bool _writtenBeacon;
        bool _writtenOil;
        int _writtenSouls = -1;
        int _writtenFlask = -1;
        int _writtenBonfire = -1;
        int _writtenVigor = -1;
        int _writtenEndurance = -1;
        int _writtenStain = -1;
        int _writtenStainsLeft = -1;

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

        public static int SavedVigor
        {
            get { return Mathf.Clamp(PlayerPrefs.GetInt(VigorKey, 0), 0, SoulLevel.MaxLevel); }
        }

        public static int SavedEndurance
        {
            get { return Mathf.Clamp(PlayerPrefs.GetInt(EnduranceKey, 0), 0, SoulLevel.MaxLevel); }
        }

        public static bool SavedGuardFallen
        {
            get { return PlayerPrefs.GetInt(GuardKey, 0) == 1; }
        }

        public static bool SavedBeaconLit
        {
            get { return PlayerPrefs.GetInt(BeaconKey, 0) == 1; }
        }

        public static int SavedStain
        {
            get { return Mathf.Max(0, PlayerPrefs.GetInt(StainKey, 0)); }
        }

        public static Vector3 SavedStainPoint
        {
            get
            {
                return new Vector3(
                    PlayerPrefs.GetFloat(StainXKey, 0f),
                    PlayerPrefs.GetFloat(StainYKey, 0f),
                    PlayerPrefs.GetFloat(StainZKey, 0f));
            }
        }

        public static ProgressKeeper Create(
            Transform parent,
            ThirdPersonPlayer player,
            RespawnSite site,
            Transform entrance,
            BonfireInteraction bonfire,
            SoulHarvest harvest,
            TestEnemy guard,
            BeaconKindling beacon)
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
            keeper._harvest = harvest ?? throw new ArgumentNullException(nameof(harvest));
            keeper._guard = guard ?? throw new ArgumentNullException(nameof(guard));
            keeper._beacon = beacon;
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

            _player.Level.RestoreVigor(SavedVigor, _player.Combat);
            _player.Level.RestoreEndurance(SavedEndurance, _player.Combat);

            bool lit = SavedBeaconLit;
            bool guardFallen = SavedGuardFallen || lit;
            if (guardFallen)
            {
                _guardGone = true;
                _guard.gameObject.SetActive(false);
            }

            _beacon?.RestoreQuest(guardFallen, PlayerPrefs.GetInt(OilKey, 0) == 1, lit);
            if (lit && _beacon != null)
            {
                _beacon.LightAtOnce();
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

            int stain = SavedStain;
            if (stain > 0 && !_player.Souls.HasStain)
            {
                _harvest.RestoreStain(stain, SavedStainPoint);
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
            PlayerPrefs.DeleteKey(VigorKey);
            PlayerPrefs.DeleteKey(EnduranceKey);
            PlayerPrefs.DeleteKey(GuardKey);
            PlayerPrefs.DeleteKey(BeaconKey);
            PlayerPrefs.DeleteKey(OilKey);
            PlayerPrefs.DeleteKey(StainKey);
            PlayerPrefs.DeleteKey(StainXKey);
            PlayerPrefs.DeleteKey(StainYKey);
            PlayerPrefs.DeleteKey(StainZKey);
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
                    || _site.BonfireId != _writtenBonfire
                    || _player.Level.Vigor != _writtenVigor
                    || _player.Level.Endurance != _writtenEndurance
                    || GuardFallen() != _writtenGuard
                    || BeaconLit() != _writtenBeacon
                    || HasOil() != _writtenOil
                    || Stain() != _writtenStain
                    || _player.Souls.StainsLeft != _writtenStainsLeft))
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

        bool GuardFallen()
        {
            return _guardGone || _guard.IsDefeated || (_beacon != null && _beacon.GuardQuestCompleted);
        }

        bool BeaconLit()
        {
            return _beacon != null && _beacon.IsLit;
        }

        bool HasOil()
        {
            return _beacon != null && _beacon.HasLanternOil;
        }

        int Stain()
        {
            return _player.Souls.HasStain ? _player.Souls.StainAmount : 0;
        }

        void Write()
        {
            _writtenSouls = _player.Souls.Carried;
            _writtenFlask = _player.Flask.MaxCharges;
            _writtenBonfire = _site.BonfireId;
            _writtenVigor = _player.Level.Vigor;
            _writtenEndurance = _player.Level.Endurance;
            _writtenGuard = GuardFallen();
            _writtenBeacon = BeaconLit();
            _writtenOil = HasOil();
            _writtenStain = Stain();
            _writtenStainsLeft = _player.Souls.StainsLeft;
            PlayerPrefs.SetInt(SoulsKey, _writtenSouls);
            PlayerPrefs.SetInt(FlaskKey, _writtenFlask);
            PlayerPrefs.SetInt(BonfireKey, _writtenBonfire);
            PlayerPrefs.SetInt(VigorKey, _writtenVigor);
            PlayerPrefs.SetInt(EnduranceKey, _writtenEndurance);
            PlayerPrefs.SetInt(GuardKey, _writtenGuard ? 1 : 0);
            PlayerPrefs.SetInt(BeaconKey, _writtenBeacon ? 1 : 0);
            PlayerPrefs.SetInt(OilKey, _writtenOil ? 1 : 0);
            if (_writtenStain > 0)
            {
                Vector3 point = _harvest.DeathPoint;
                PlayerPrefs.SetInt(StainKey, _writtenStain);
                PlayerPrefs.SetFloat(StainXKey, point.x);
                PlayerPrefs.SetFloat(StainYKey, point.y);
                PlayerPrefs.SetFloat(StainZKey, point.z);
            }
            else
            {
                PlayerPrefs.DeleteKey(StainKey);
                PlayerPrefs.DeleteKey(StainXKey);
                PlayerPrefs.DeleteKey(StainYKey);
                PlayerPrefs.DeleteKey(StainZKey);
            }

            PlayerPrefs.Save();
        }
    }
}
