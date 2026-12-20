using System.Collections.Generic;
using TheLastBeacon.Application.Input;
using TheLastBeacon.Domain.World;
using TheLastBeacon.Presentation.Player;
using UnityEngine;
using UnityEngine.UI;

namespace TheLastBeacon.Presentation.World
{
    /// <summary>A bounded, walkable service room reached through the tower door.</summary>
    internal sealed class BeaconInterior : MonoBehaviour
    {
        static readonly Vector3 Room = new Vector3(0f, 240f, 0f);
        static readonly Vector3 Entry = Room + new Vector3(0f, 0.08f, -1.8f);
        static readonly Vector3 Exit = Room + new Vector3(0f, 0f, -3.4f);
        static readonly Vector3 Oil = Room + new Vector3(-2.6f, 0f, 1.1f);
        static readonly Vector3 Mechanism = Room + new Vector3(0f, 0f, 3.5f);
        List<Material> _materials;
        ThirdPersonPlayer _player;
        IPlayerInput _input;
        Vector3 _door;
        float _returnYaw;
        GameObject _oil;
        Text _objective;
        ShoreQuestProgress _quest;

        public bool IsInside => _player != null && Mathf.Abs(_player.transform.position.y - Room.y) < 5f;

        public static BeaconInterior Create(Transform parent, ThirdPersonPlayer player, IPlayerInput input, ShoreQuestProgress quest, Transform tower, Vector3 door, Vector3 direction)
        {
            var host = new GameObject("Beacon Service Room");
            host.transform.SetParent(parent, false);
            host.transform.position = Room;
            var room = host.AddComponent<BeaconInterior>();
            room._player = player;
            room._input = input;
            room._quest = quest;
            room._materials = new List<Material>();
            room._door = door + Vector3.up * .13f;
            room._returnYaw = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
            room.BuildRoom(tower);
            room.BuildJournal();
            return room;
        }

        public void Enter()
        {
            _player.MoveThroughDoor(Entry, 0f);
        }

        public string InteractInside(bool lit, bool pressed, out bool kindle)
        {
            kindle = false;
            if (Near(Exit, 1.55f))
            {
                if (pressed)
                    Leave();
                return "E  Return to Forgotten Shore";
            }
            if (!_quest.HasLanternOil && !lit && Near(Oil, 1.55f))
            {
                if (pressed && _quest.TryTakeOil())
                    _oil.SetActive(false);
                return "E  Take the lantern oil";
            }
            if (Near(Mechanism, 1.75f))
            {
                if (lit)
                    return "The beacon is burning";
                if (!_quest.HasLanternOil)
                    return "The fuel reservoir is empty";
                if (pressed)
                {
                    Leave();
                    kindle = true;
                }
                return "E  Open the fuel valve";
            }
            return string.Empty;
        }

        public void UpdateJournal(bool guardFallen, bool lit)
        {
            _objective.enabled = !_input.Suspended && !_player.Combat.IsDead;
            _objective.text = lit ? "FORGOTTEN SHORE\nThe coast is lit"
                : !guardFallen ? "I.  CLEAR THE SHORE\nDefeat the Fallen Guard"
                : !IsInside ? "II.  THE LAST BEACON\nEnter the lighthouse"
                : !_quest.HasLanternOil ? "II.  THE LAST BEACON\nFind lantern oil in the service room"
                : "II.  THE LAST BEACON\nRefuel the beacon at the valve";
            if ((lit || _quest.HasLanternOil) && _oil.activeSelf)
                _oil.SetActive(false);
        }

        void Leave() => _player.MoveThroughDoor(_door, _returnYaw);

        bool Near(Vector3 point, float range) =>
            (_player.transform.position - point).sqrMagnitude <= range * range;

        void BuildRoom(Transform tower)
        {
            var masonry = tower.Find("BeaconMasonry")?.GetComponent<Renderer>()?.sharedMaterial;
            var door = tower.Find("BeaconApproach/Salt-stained door board")?.GetComponent<Renderer>()?.sharedMaterial;
            Material stone = MakeMaterial(new Color(.72f, .66f, .57f), .16f, masonry);
            Material flagstone = MakeMaterial(new Color(.50f, .49f, .45f), .21f, masonry);
            Material oak = MakeMaterial(new Color(.59f, .39f, .23f), .20f, door);
            Material iron = MakeMaterial(new Color(.23f, .25f, .27f), .38f);
            Material brass = MakeMaterial(new Color(.64f, .38f, .13f), .48f);
            Material flame = MakeMaterial(new Color(.96f, .53f, .17f), .2f);
            flame.EnableKeyword("_EMISSION");
            flame.SetColor("_EmissionColor", new Color(1.7f, .65f, .18f));

            Block("Foundation", new Vector3(0,-.31f,0), new Vector3(9.6f,.5f,12.6f), flagstone);
            Block("Ceiling", new Vector3(0,4.22f,0), new Vector3(9.6f,.3f,12.6f), stone);
            for (int side = -1; side <= 1; side += 2)
            {
                Block("Masonry side wall", new Vector3(side*4.75f,2f,0), new Vector3(.55f,4.1f,12.6f), stone);
                Block("Masonry end wall", new Vector3(0,2f,side*6.1f), new Vector3(9.6f,4.1f,.55f), stone);
                for (int course = 0; course < 6; course++)
                {
                    for (int z = 0; z < 8; z++)
                    {
                        float offset = (course % 2 == 0 ? -.34f : .34f);
                        Block("Stone course", new Vector3(side*4.43f,.32f+course*.63f,-5.13f+z*1.43f+offset),
                            new Vector3(.15f,.60f,1.39f), (z + course) % 5 == 0 ? flagstone : stone, false);
                    }
                }
            }
            for (int z = -5; z <= 5; z++)
            for (int x = -4; x <= 4; x++)
                Block("Floor flagstone", new Vector3(x,.0f,z*1.07f),
                    new Vector3(.965f,.12f,1.03f), (x*7 + z*3) % 5 == 0 ? stone : flagstone);

            Block("Exit door", new Vector3(0,1.05f,-5.78f), new Vector3(1.51f,2.10f,.22f), oak);
            Block("Exit ironwork", new Vector3(.43f,1f,-5.64f), new Vector3(.19f,.21f,.07f), iron, false);
            Block("Oil store", new Vector3(-3.08f,.46f,1.8f), new Vector3(1.7f,.89f,.83f), oak);
            _oil = Piece(PrimitiveType.Cylinder, "Lantern oil", new Vector3(-2.7f,1.13f,1.8f),
                new Vector3(.30f,.21f,.30f), brass, false);
            var stopper = Piece(PrimitiveType.Cylinder, "Oil stopper", new Vector3(-2.7f,1.36f,1.8f),
                new Vector3(.115f,.043f,.115f), oak, false);
            stopper.transform.SetParent(_oil.transform, true);
            Block("Valve pedestal", new Vector3(0,.68f,4.45f), new Vector3(1.11f,1.30f,.9f), iron);
            Block("Fuel pipe", new Vector3(0,2.74f,4.85f), new Vector3(.26f,2.9f,.28f), iron);
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4f;
                var spoke = Block("Valve wheel", new Vector3(Mathf.Sin(a)*.28f,1.56f+Mathf.Cos(a)*.28f,4.04f),
                    new Vector3(.08f,.55f,.08f), brass, false);
                spoke.transform.localRotation = Quaternion.Euler(0,0,-i*45f);
            }
            const int rimSegments = 16;
            const float wheelRadius = .54f;
            for (int i = 0; i < rimSegments; i++)
            {
                float a = (i + .5f) * 2f * Mathf.PI / rimSegments;
                var rim = Block("Valve rim",
                    new Vector3(Mathf.Cos(a) * wheelRadius, 1.56f + Mathf.Sin(a) * wheelRadius, 4.04f),
                    new Vector3(.221f, .078f, .09f), brass, false);
                rim.transform.localRotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg + 90f);
            }

            Lamp("Store lamp", new Vector3(-2.65f,2.06f,1.72f), flame);
            Lamp("Valve lamp", new Vector3(1.48f,2.13f,4.14f), flame);
            Lamp("Door lamp", new Vector3(1.21f,2.02f,-4.76f), flame);
        }

        GameObject Block(string name, Vector3 position, Vector3 size, Material material, bool solid = true)
            => Piece(PrimitiveType.Cube, name, position, size, material, solid);

        GameObject Piece(PrimitiveType shape, string name, Vector3 position, Vector3 size, Material material, bool solid)
        {
            var block = GameObject.CreatePrimitive(shape);
            block.name = name;
            block.transform.SetParent(transform, false);
            block.transform.localPosition = position;
            block.transform.localScale = size;
            block.GetComponent<Renderer>().sharedMaterial = material;
            if (!solid)
                block.GetComponent<Collider>().enabled = false;
            return block;
        }

        Material MakeMaterial(Color color, float smoothness, Material source = null)
        {
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", smoothness);
            if (source != null && source.HasProperty("_BaseMap"))
                material.SetTexture("_BaseMap", source.GetTexture("_BaseMap"));
            if (source != null && source.HasProperty("_BumpMap") && source.GetTexture("_BumpMap") != null)
            {
                material.SetTexture("_BumpMap", source.GetTexture("_BumpMap"));
                material.SetFloat("_BumpScale", .63f);
                material.EnableKeyword("_NORMALMAP");
            }
            _materials.Add(material);
            return material;
        }

        void Lamp(string name, Vector3 point, Material material)
        {
            var lamp = Block(name, point, new Vector3(.13f,.26f,.13f), material, false);
            var light = lamp.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f,.66f,.34f);
            light.intensity = 2.25f;
            light.range = 7f;
        }

        void BuildJournal()
        {
            var host = new GameObject("Shore Objective");
            host.transform.SetParent(transform, false);
            var canvas = host.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 20;
            var scale = host.AddComponent<CanvasScaler>();
            scale.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scale.referenceResolution = new Vector2(1920, 1080);
            var text = new GameObject("Objective");
            text.transform.SetParent(host.transform, false);
            _objective = text.AddComponent<Text>();
            _objective.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _objective.fontSize = 24;
            _objective.color = new Color(1f, .90f, .72f);
            _objective.alignment = TextAnchor.UpperRight;
            _objective.raycastTarget = false;
            var shadow = text.AddComponent<Shadow>();
            shadow.effectColor = new Color(0,0,0,.9f);
            shadow.effectDistance = new Vector2(1.5f,-1.5f);
            var rect = _objective.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one;
            rect.anchoredPosition = new Vector2(-40,-45);
            rect.sizeDelta = new Vector2(510,100);
        }

        void OnDestroy()
        {
            if (_materials != null)
                foreach (var material in _materials)
                    Destroy(material);
        }
    }
}
