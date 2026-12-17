using UnityEditor;
using UnityEngine;

namespace TheLastBeacon.EditorTools
{
    /// <summary>
    /// Builds the Fallen Guard visual from the CC0 knight and its own Generic avatar.
    /// One animator sits on this rig. The mannequin skeleton is not included.
    /// </summary>
    public static class FallenGuardAssembler
    {
        const string KnightPath = "Assets/TheLastBeacon/Art/Enemies/FallenGuard/KnightCharacter.fbx";
        const string HelmetPath = "Assets/TheLastBeacon/Art/Enemies/FallenGuard/Helmet2.fbx";
        const string PadsPath = "Assets/TheLastBeacon/Art/Enemies/FallenGuard/ShoulderPads.fbx";
        const string SwordPath = "Assets/TheLastBeacon/Art/Enemies/FallenGuard/Sword.fbx";
        const string BodyMatPath = "Assets/TheLastBeacon/Art/Enemies/FallenGuard/FallenGuard.mat";
        const string HelmMatPath = "Assets/TheLastBeacon/Art/Enemies/FallenGuard/FallenGuardHelm.mat";
        const string SwordMatPath = "Assets/TheLastBeacon/Art/Enemies/FallenGuard/GuardSword.mat";
        const string PrefabPath = "Assets/TheLastBeacon/Art/Enemies/Resources/FallenGuard.prefab";
        const string SwordPrefabPath = "Assets/TheLastBeacon/Art/Weapons/Resources/GuardSword.prefab";

        public static string Build()
        {
            PrepareImport();
            var knight = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(KnightPath));
            knight.name = "FallenGuard";
            try
            {
                float span = Span(knight.transform, "Head", "Foot.L", "Foot.R");
                float scale = 1.46f / span;
                knight.transform.localScale = Vector3.one * scale;
                knight.transform.localPosition = new Vector3(0f, -LowestFoot(knight.transform), 0f);

                var body = Darken(knight, BodyMatPath, new Color(0.42f, 0.40f, 0.38f, 1f));
                var helmMat = MakeMaterial(HelmMatPath, new Color(0.46f, 0.48f, 0.52f, 1f), 0.62f, 0.22f);
                var swordMat = MakeMaterial(SwordMatPath, new Color(0.75f, 0.75f, 0.75f, 1f), 0.35f, 0.3f);
                var helmBone = Find(knight.transform, "Head");
                var neckBone = Find(knight.transform, "Neck");
                var helm = ParentProp(HelmetPath, helmBone, helmMat, Vector3.zero, scale);
                var pads = ParentProp(PadsPath, neckBone, body, Vector3.zero, scale);
                FitOver(helm, helmBone.position + new Vector3(0f, 0.22f, 0.02f), 0.42f);
                FitOver(pads, neckBone.position + new Vector3(0f, 0.02f, 0f), 0.62f);
                AttachSingleAnimator(knight);
                SaveSword(swordMat);
                EnsureFolder("Assets/TheLastBeacon/Art/Enemies/Resources");
                PrefabUtility.SaveAsPrefabAsset(knight, PrefabPath);
                string controller = FallenGuardAnimatorBuilder.Build();
                return "scale " + scale.ToString("F3") + " " + controller;
            }
            finally
            {
                Object.DestroyImmediate(knight);
            }
        }

        static void PrepareImport()
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(KnightPath);
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation = true;
            importer.optimizeGameObjects = false;
            ModelImporterClipAnimation[] clips = importer.defaultClipAnimations;
            if (clips != null && clips.Length > 0)
            {
                for (int i = 0; i < clips.Length; i++)
                {
                    string name = clips[i].name;
                    clips[i].loopTime = name.Contains("Idle")
                        || name.EndsWith("Walking")
                        || name.EndsWith("|Run")
                        || name.EndsWith("Run_swordRight");
                    clips[i].lockRootRotation = true;
                    clips[i].lockRootHeightY = true;
                    clips[i].keepOriginalOrientation = true;
                    clips[i].keepOriginalPositionY = true;
                    clips[i].keepOriginalPositionXZ = true;
                }

                importer.clipAnimations = clips;
            }

            importer.SaveAndReimport();
        }

        static void AttachSingleAnimator(GameObject knight)
        {
            Animator[] existing = knight.GetComponentsInChildren<Animator>(true);
            for (int i = 0; i < existing.Length; i++)
            {
                Object.DestroyImmediate(existing[i]);
            }

            Animator animator = knight.AddComponent<Animator>();
            animator.avatar = FindAvatar();
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        }

        static Avatar FindAvatar()
        {
            Object[] assets = AssetDatabase.LoadAllAssetsAtPath(KnightPath);
            for (int i = 0; i < assets.Length; i++)
            {
                var avatar = assets[i] as Avatar;
                if (avatar != null)
                {
                    return avatar;
                }
            }

            throw new System.InvalidOperationException("The knight has no Generic avatar.");
        }

        static float Span(Transform root, string head, string footL, string footR)
        {
            float foot = (Find(root, footL).position.y + Find(root, footR).position.y) * 0.5f;
            return Find(root, head).position.y - foot;
        }

        static float LowestFoot(Transform root)
        {
            return Mathf.Min(Find(root, "Foot.L").position.y, Find(root, "Foot.R").position.y);
        }

        static Material Darken(GameObject knight, string path, Color tint)
        {
            var renderer = knight.GetComponentInChildren<SkinnedMeshRenderer>(true);
            var material = new Material(renderer.sharedMaterial);
            if (material.HasProperty("_BaseColor"))
            {
                material.SetColor("_BaseColor", tint);
            }

            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null)
            {
                Object.DestroyImmediate(existing, true);
            }

            AssetDatabase.CreateAsset(material, path);
            renderer.sharedMaterial = material;
            return material;
        }

        static void FitOver(GameObject prop, Vector3 worldCenter, float scaleMul)
        {
            prop.transform.localScale *= scaleMul;
            Renderer renderer = prop.GetComponentInChildren<Renderer>();
            prop.transform.position += worldCenter - renderer.bounds.center;
        }

        static GameObject ParentProp(string path, Transform bone, Material material, Vector3 localPosition, float characterScale)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var prop = Object.Instantiate(prefab);
            prop.name = prefab.name;
            float imported = prop.transform.localScale.x;
            Quaternion importedRotation = prop.transform.localRotation;
            prop.transform.SetParent(bone, false);
            prop.transform.localPosition = localPosition;
            prop.transform.localRotation = importedRotation;
            float boneScale = Mathf.Max(0.0001f, bone.lossyScale.x);
            float fit = imported * characterScale / boneScale;
            prop.transform.localScale = Vector3.one * fit;
            Renderer[] renderers = prop.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                renderers[i].sharedMaterial = material;
            }

            Collider[] colliders = prop.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < colliders.Length; i++)
            {
                Object.DestroyImmediate(colliders[i]);
            }

            return prop;
        }

        static void SaveSword(Material material)
        {
            var sword = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(SwordPath));
            sword.name = "GuardSword";
            Vector3 importedScale = sword.transform.localScale;
            Renderer blade = sword.GetComponentInChildren<Renderer>();
            float length = Mathf.Max(blade.bounds.size.x, Mathf.Max(blade.bounds.size.y, blade.bounds.size.z));
            float fit = length < 0.01f ? 1f : 1.05f / length;
            sword.transform.localScale = importedScale * fit;
            Vector3 size = blade.bounds.size;
            Vector3 along = Vector3.up;
            if (size.x >= size.y && size.x >= size.z)
            {
                along = Vector3.right;
            }
            else if (size.z >= size.y && size.z >= size.x)
            {
                along = Vector3.forward;
            }

            sword.transform.rotation = Quaternion.FromToRotation(along, Vector3.forward) * sword.transform.rotation;
            sword.transform.position += Vector3.forward * (-blade.bounds.min.z - 0.04f);
            Renderer[] renderers = sword.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                renderers[i].sharedMaterial = material;
            }

            Collider[] colliders = sword.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < colliders.Length; i++)
            {
                Object.DestroyImmediate(colliders[i]);
            }

            PrefabUtility.SaveAsPrefabAsset(sword, SwordPrefabPath);
            Object.DestroyImmediate(sword);
        }

        static Material MakeMaterial(string path, Color color, float metallic, float smoothness)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null)
            {
                Object.DestroyImmediate(existing, true);
            }

            var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Metallic", metallic);
            material.SetFloat("_Smoothness", smoothness);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        static Transform Find(Transform root, string name)
        {
            if (root.name == name)
            {
                return root;
            }

            for (int i = 0; i < root.childCount; i++)
            {
                Transform found = Find(root.GetChild(i), name);
                if (found != null)
                {
                    return found;
                }
            }

            return null;
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
            {
                return;
            }

            string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
            string leaf = System.IO.Path.GetFileName(path);
            AssetDatabase.CreateFolder(parent, leaf);
        }
    }
}
