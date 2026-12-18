using System;
using TheLastBeacon.Domain.Combat;
using UnityEngine;

namespace TheLastBeacon.Presentation.Combat
{
    /// <summary>
    /// Particle bursts and a floating number when a hit lands: sparks off armour, drops
    /// and dust off flesh, a bright spray on a block. A dodge leaves a faint ghost.
    /// The sounds come from CharacterSounds. Without the HitFX materials a plain flash stands in.
    /// </summary>
    public sealed class CombatFeedback : MonoBehaviour
    {
        const float FlashSeconds = 0.12f;
        const float NumberSeconds = 0.55f;
        const float GhostSeconds = 0.16f;

        CombatActor _actor;
        bool _armored;
        Transform _opponent;
        HitEffects _effects;
        int _seenHits;
        bool _sawDodge;
        bool _ready;

        public void Initialize(CombatActor actor, bool armored)
        {
            if (actor == null)
            {
                throw new ArgumentNullException(nameof(actor));
            }

            _actor = actor;
            _armored = armored;
            _seenHits = actor.ReceivedHitCount;
            _effects = HitEffects.Create(transform);
            _ready = true;
        }

        public void BindOpponent(Transform opponent)
        {
            _opponent = opponent;
        }

        public void Tick(bool dodgeBurst)
        {
            if (!_ready)
            {
                throw new InvalidOperationException("Combat feedback is not initialized.");
            }

            if (dodgeBurst && !_sawDodge)
            {
                SpawnGhost();
            }

            _sawDodge = dodgeBurst;
            if (_actor.ReceivedHitCount == _seenHits)
            {
                return;
            }

            DamageResult hit = _actor.LastDamage;
            _seenHits = _actor.ReceivedHitCount;
            if (hit.Ignored || (hit.HealthLost <= 0f && !hit.Blocked))
            {
                return;
            }

            Vector3 toward = transform.forward;
            if (_opponent != null)
            {
                Vector3 flat = _opponent.position - transform.position;
                flat.y = 0f;
                if (flat.sqrMagnitude > 0.0001f)
                {
                    toward = flat.normalized;
                }
            }

            Vector3 point = transform.position + (Vector3.up * 1.15f) + (toward * 0.3f);
            Vector3 outward = (toward + (Vector3.up * 0.35f)).normalized;
            if (hit.Blocked)
            {
                if (_effects != null)
                {
                    _effects.Block(point + (Vector3.up * 0.1f), outward);
                }
                else
                {
                    SpawnFlash(new Color(0.45f, 0.65f, 0.95f));
                }

                return;
            }

            if (_effects == null)
            {
                SpawnFlash(new Color(0.95f, 0.85f, 0.55f));
            }
            else if (_armored)
            {
                _effects.Armor(point, outward);
            }
            else
            {
                _effects.Flesh(point, outward);
            }

            SpawnNumber(hit.HealthLost);
        }

        void SpawnFlash(Color color)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null)
            {
                shader = Shader.Find("Universal Render Pipeline/Lit");
            }

            if (shader == null)
            {
                return;
            }

            var flash = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            flash.name = "HitFlash";
            flash.transform.position = transform.position + (Vector3.up * 1.1f);
            flash.transform.localScale = Vector3.one * 0.28f;
            Collider collider = flash.GetComponent<Collider>();
            if (collider != null)
            {
                Destroy(collider);
            }

            var material = new Material(shader);
            if (material.HasProperty("_BaseColor"))
            {
                material.SetColor("_BaseColor", color);
            }
            else
            {
                material.color = color;
            }

            Renderer renderer = flash.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            Destroy(flash, FlashSeconds);
        }

        void SpawnNumber(float amount)
        {
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null)
            {
                return;
            }

            var number = new GameObject("DamageNumber");
            number.transform.position = transform.position + new Vector3(0f, 1.8f, 0f);
            var mesh = number.AddComponent<TextMesh>();
            mesh.font = font;
            mesh.text = Mathf.RoundToInt(amount).ToString();
            mesh.characterSize = 0.12f;
            mesh.anchor = TextAnchor.MiddleCenter;
            mesh.alignment = TextAlignment.Center;
            mesh.color = new Color(0.95f, 0.9f, 0.75f);
            Destroy(number, NumberSeconds);
        }

        void SpawnGhost()
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null)
            {
                return;
            }

            var ghost = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ghost.name = "DodgeGhost";
            ghost.transform.position = transform.position + (Vector3.up * 0.9f);
            ghost.transform.localScale = new Vector3(0.55f, 0.9f, 0.55f);
            Collider collider = ghost.GetComponent<Collider>();
            if (collider != null)
            {
                Destroy(collider);
            }

            var material = new Material(shader);
            var color = new Color(0.55f, 0.8f, 0.9f, 0.35f);
            if (material.HasProperty("_BaseColor"))
            {
                material.SetColor("_BaseColor", color);
            }

            ghost.GetComponent<Renderer>().sharedMaterial = material;
            Destroy(ghost, GhostSeconds);
        }
    }
}
