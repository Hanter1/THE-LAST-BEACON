using UnityEditor;
using UnityEngine;

namespace TheLastBeacon.EditorTools
{
    public static class ForgottenShoreBeaconApproach
    {
        public static void Dress()
        {
            var tower = GameObject.Find("ForgottenShore/Environment/Lighthouse");
            var spawn = GameObject.Find("EnemySpawn");
            if (tower == null || spawn == null)
                return;

            Transform previous = tower.transform.Find("BeaconApproach");
            if (previous != null)
                Object.DestroyImmediate(previous.gameObject);

            Vector3 foot = tower.transform.position;
            Vector3 direction = Vector3.ProjectOnPlane(spawn.transform.position - foot, Vector3.up).normalized;
            var group = new GameObject("BeaconApproach").transform;
            group.SetParent(tower.transform, false);
            group.rotation = Quaternion.LookRotation(direction);
            const string materials = "Assets/_Project/Art/ForgottenShore/Materials/";
            var wood = DoorWood();
            var iron = AssetDatabase.LoadAssetAtPath<Material>(materials + "Ruin.mat");
            var stone = AssetDatabase.LoadAssetAtPath<Material>(
                "Assets/_Project/Art/Environment/ForgottenShore/Wilds/CoastCliffStone.mat");
            var step = AssetDatabase.LoadAssetAtPath<Material>(materials + "Rock.mat");
            var random = new System.Random(531);
            float Range(float low, float high) => Mathf.Lerp(low, high, (float)random.NextDouble());

            // The masonry courses narrow toward the lantern. A core behind them
            // prevents the sky from showing through their open horizontal seams.
            var core = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.DestroyImmediate(core.GetComponent<Collider>());
            core.name = "Masonry core";
            core.transform.SetParent(group, false);
            core.transform.localPosition = Vector3.up * 15.3f;
            core.transform.localScale = new Vector3(4.88f, 13.75f, 4.88f);
            core.GetComponent<Renderer>().sharedMaterial = stone;

            void Piece(string name, Vector3 position, Vector3 size, Material material, Quaternion rotation)
            {
                var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Object.DestroyImmediate(part.GetComponent<Collider>());
                part.name = name;
                part.transform.SetParent(group, false);
                part.transform.localPosition = position;
                part.transform.localRotation = rotation;
                part.transform.localScale = size;
                part.GetComponent<Renderer>().sharedMaterial = material;
            }

            void Block(string name, float x, float y, float z, float w, float h, float d, Material material) =>
                Piece(name, new Vector3(x, y, z), new Vector3(w, h, d), material, Quaternion.identity);

            // A service entrance built into the stepped plinth, facing the arena path.
            const float face = 5.34f;
            Block("Masonry backing", 0, 1.21f, face - .47f, 2.75f, 2.42f, 1.10f, stone);
            Block("Upper masonry", 0, 2.65f, face - .52f, 1.93f, .79f, .98f, stone);
            for (int i = 0; i < 9; i++)
            {
                float x = (i - 4) * .197f;
                float height = 1.90f + Mathf.Sqrt(Mathf.Max(0, .86f * .86f - x * x));
                Block("Salt-stained door board", x, .15f + height / 2f, face + .09f, .189f, height, .10f, wood);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 5; i++)
                    Block("Dressed jamb", side * (1.07f + Range(-.025f, .025f)), .28f + i * .386f,
                        face + .10f, .37f, .375f, .33f, i % 3 == 0 ? step : stone);
                for (int i = 0; i < 2; i++)
                    Block("Iron hinge", side * .72f, .74f + i * .84f, face + .165f, .33f, .09f, .055f, iron);
            }
            for (int i = 0; i < 10; i++)
            {
                float angle = (i + .5f) * Mathf.PI / 10f;
                var p = new Vector3(Mathf.Cos(angle) * 1.05f, 2.02f + Mathf.Sin(angle) * 1.05f, face + .13f);
                Piece(i is 4 or 5 ? "Crown stone" : "Arch stone", p, new Vector3(.37f, .31f, .35f),
                    i % 4 == 0 ? step : stone, Quaternion.Euler(0, 0, angle * Mathf.Rad2Deg));
            }
            Block("Latch plate", .13f, 1.19f, face + .17f, .14f, .21f, .06f, iron);
            Block("Threshold", 0, .11f, face + .43f, 2.58f, .20f, .81f, step);

            Physics.SyncTransforms();
            for (int row = 0; row < 12; row++)
            {
                float distance = 6.1f + row * .68f;
                float curve = Mathf.Sin(row * .22f) * .49f;
                for (int col = -1; col <= 1; col++)
                {
                    float x = curve + col * .71f + Range(-.065f, .065f);
                    float z = distance + Range(-.07f, .07f);
                    Vector3 point = group.TransformPoint(new Vector3(x, 5f, z));
                    if (!Physics.Raycast(point, Vector3.down, out RaycastHit hit, 8f, ~0, QueryTriggerInteraction.Ignore))
                        continue;
                    var align = Quaternion.FromToRotation(Vector3.up, group.InverseTransformDirection(hit.normal));
                    Piece("Worn approach sett", group.InverseTransformPoint(hit.point) + Vector3.up * .017f,
                        new Vector3(Range(.59f,.70f), .075f, Range(.51f,.64f)), col == 0 ? step : stone,
                        align * Quaternion.Euler(0, Range(-8f,8f), 0));
                }
            }
        }

        static Material DoorWood()
        {
            const string folder = "Assets/_Project/Art/Environment/ForgottenShore/";
            string path = folder + "Materials/BeaconDoorWood.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("TheLastBeacon/WornSurface")) { name = "BeaconDoorWood" };
                AssetDatabase.CreateAsset(material, path);
            }

            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(
                folder + "Camp/Textures/rough_wood/rough_wood_diff_1k.jpg"));
            material.SetColor("_BaseColor", new Color(.66f,.53f,.38f));
            material.SetFloat("_MapStrength", .73f);
            material.SetFloat("_Fill", .33f);
            material.SetFloat("_Tile", 1.12f);
            material.SetFloat("_Smoothness", .14f);
            EditorUtility.SetDirty(material);
            return material;
        }
    }
}
