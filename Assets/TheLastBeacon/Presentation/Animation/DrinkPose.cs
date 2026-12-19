using System;
using TheLastBeacon.Domain.Combat;
using UnityEngine;

namespace TheLastBeacon.Presentation.Animation
{
    /// <summary>
    /// A sip drawn on top of whatever the animator plays: the free left arm brings a small
    /// glowing flask to the mouth with two-bone IK, and the head tips back at the swallow.
    /// It runs after the animator and only bends bones it finds by name; a rig without
    /// them is left alone.
    /// </summary>
    [DefaultExecutionOrder(10010)]
    public sealed class DrinkPose : MonoBehaviour
    {
        const float RaiseSeconds = 0.3f;
        const float LowerFrom = 0.85f;
        const float ReleaseSeconds = 0.2f;
        const float HeadTilt = 24f;
        const float NeckTilt = 10f;

        HealingFlask _flask;
        Transform _upper;
        Transform _lower;
        Transform _hand;
        Transform _neck;
        Transform _head;
        GameObject _bottle;
        float _weight;
        float _tilt;
        int _tries;

        public float Weight
        {
            get { return _weight; }
        }

        public void Initialize(HealingFlask flask)
        {
            _flask = flask ?? throw new ArgumentNullException(nameof(flask));
        }

        void LateUpdate()
        {
            if (_flask == null || !ResolveBones())
            {
                return;
            }

            float armTarget = 0f;
            float tiltTarget = 0f;
            if (_flask.IsDrinking)
            {
                float t = _flask.DrinkTime;
                armTarget = t < LowerFrom
                    ? Smooth(t / RaiseSeconds)
                    : 1f - Smooth((t - LowerFrom) / (HealingFlask.DrinkSeconds - LowerFrom));
                tiltTarget = Smooth(Mathf.InverseLerp(0.3f, 0.5f, t)) * (1f - Smooth(Mathf.InverseLerp(0.7f, 0.9f, t)));
                _weight = armTarget;
                _tilt = tiltTarget;
            }
            else
            {
                _weight = Mathf.MoveTowards(_weight, 0f, Time.deltaTime / ReleaseSeconds);
                _tilt = Mathf.MoveTowards(_tilt, 0f, Time.deltaTime / ReleaseSeconds);
            }

            if (_bottle != null)
            {
                _bottle.SetActive(_weight > 0.05f);
            }

            if (_weight <= 0.001f)
            {
                return;
            }

            Vector3 forward = transform.forward;
            Vector3 right = transform.right;
            Vector3 mouth = _head.position + (forward * 0.15f) + (Vector3.up * 0.02f) - (right * 0.03f);
            ReachArm(Vector3.Lerp(_hand.position, mouth, _weight), right);

            if (_tilt > 0.001f)
            {
                _neck.rotation = Quaternion.AngleAxis(-NeckTilt * _tilt, right) * _neck.rotation;
                _head.rotation = Quaternion.AngleAxis(-HeadTilt * _tilt, right) * _head.rotation;
            }
        }

        void ReachArm(Vector3 target, Vector3 right)
        {
            Vector3 shoulder = _upper.position;
            float upperLength = Vector3.Distance(shoulder, _lower.position);
            float lowerLength = Vector3.Distance(_lower.position, _hand.position);
            Vector3 toTarget = target - shoulder;
            float reach = Mathf.Clamp(toTarget.magnitude, 0.01f, (upperLength + lowerLength) * 0.999f);
            Vector3 along = toTarget.normalized;

            Vector3 hint = (-right * 0.35f) - (Vector3.up * 0.6f);
            Vector3 bend = Vector3.ProjectOnPlane(hint, along);
            if (bend.sqrMagnitude < 0.0001f)
            {
                bend = -Vector3.up;
            }

            bend.Normalize();
            float cos = ((upperLength * upperLength) + (reach * reach) - (lowerLength * lowerLength)) / (2f * upperLength * reach);
            float sin = Mathf.Sqrt(Mathf.Max(0f, 1f - (cos * cos)));
            Vector3 elbow = shoulder + (along * (upperLength * cos)) + (bend * (upperLength * sin));

            _upper.rotation = Quaternion.FromToRotation(_lower.position - shoulder, elbow - shoulder) * _upper.rotation;
            _lower.rotation = Quaternion.FromToRotation(_hand.position - _lower.position, target - _lower.position) * _lower.rotation;
        }

        bool ResolveBones()
        {
            if (_hand != null)
            {
                return true;
            }

            if (_tries > 120)
            {
                return false;
            }

            _tries++;
            _upper = FindNamed(transform, "upperarm_l");
            _lower = FindNamed(transform, "lowerarm_l");
            _hand = FindNamed(transform, "hand_l");
            _neck = FindNamed(transform, "neck_01");
            _head = FindNamed(transform, "Head");
            if (_upper == null || _lower == null || _hand == null || _neck == null || _head == null)
            {
                _hand = null;
                return false;
            }

            _bottle = CreateBottle(_hand);
            return true;
        }

        static GameObject CreateBottle(Transform hand)
        {
            var bottle = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            bottle.name = "Flask";
            UnityEngine.Object.Destroy(bottle.GetComponent<Collider>());
            bottle.transform.SetParent(hand, false);
            bottle.transform.localPosition = new Vector3(0f, 0.07f, 0.03f);
            bottle.transform.localScale = new Vector3(0.05f, 0.06f, 0.05f);
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader != null)
            {
                var material = new Material(shader);
                Color amber = new Color(1f, 0.62f, 0.22f, 1f);
                material.SetColor("_BaseColor", amber);
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", amber * 2.2f);
                bottle.GetComponent<Renderer>().sharedMaterial = material;
            }

            bottle.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            bottle.SetActive(false);
            return bottle;
        }

        static float Smooth(float x)
        {
            x = Mathf.Clamp01(x);
            return x * x * (3f - (2f * x));
        }

        static Transform FindNamed(Transform root, string name)
        {
            if (root.name == name || root.name.EndsWith(":" + name))
            {
                return root;
            }

            for (int i = 0; i < root.childCount; i++)
            {
                Transform found = FindNamed(root.GetChild(i), name);
                if (found != null)
                {
                    return found;
                }
            }

            return null;
        }
    }
}
