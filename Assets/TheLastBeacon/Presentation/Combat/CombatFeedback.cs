using System;
using TheLastBeacon.Domain.Combat;
using UnityEngine;

namespace TheLastBeacon.Presentation.Combat
{
    /// <summary>
    /// A short tone, a small flash, and a floating number when a hit lands.
    /// A blocked hit uses a higher tone and a blue flash. A dodge leaves a faint ghost.
    /// There is no particle package. Missing shaders skip the mesh and still play the tone.
    /// </summary>
    public sealed class CombatFeedback : MonoBehaviour
    {
        const float FlashSeconds = 0.12f;
        const float NumberSeconds = 0.55f;
        const float GhostSeconds = 0.16f;

        static AudioClip _hitClip;
        static AudioClip _blockClip;
        static AudioClip _dodgeClip;

        CombatActor _actor;
        AudioSource _audio;
        int _seenHits;
        bool _sawDodge;
        bool _ready;

        public void Initialize(CombatActor actor)
        {
            if (actor == null)
            {
                throw new ArgumentNullException(nameof(actor));
            }

            _actor = actor;
            _seenHits = actor.ReceivedHitCount;
            _audio = gameObject.AddComponent<AudioSource>();
            _audio.playOnAwake = false;
            _audio.spatialBlend = 0.8f;
            _audio.volume = 0.35f;
            _ready = true;
        }

        public void Tick(bool dodgeBurst)
        {
            if (!_ready)
            {
                throw new InvalidOperationException("Combat feedback is not initialized.");
            }

            if (dodgeBurst && !_sawDodge)
            {
                Play(DodgeClip());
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

            if (hit.Blocked)
            {
                Play(BlockClip());
                SpawnFlash(new Color(0.45f, 0.65f, 0.95f));
                return;
            }

            Play(HitClip());
            SpawnFlash(new Color(0.95f, 0.85f, 0.55f));
            SpawnNumber(hit.HealthLost);
        }

        void Play(AudioClip clip)
        {
            if (clip != null && _audio != null)
            {
                _audio.PlayOneShot(clip);
            }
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

        static AudioClip HitClip()
        {
            if (_hitClip == null)
            {
                _hitClip = Tone("hit-tone", 180f, 0.05f);
            }

            return _hitClip;
        }

        static AudioClip BlockClip()
        {
            if (_blockClip == null)
            {
                _blockClip = Tone("block-tone", 420f, 0.04f);
            }

            return _blockClip;
        }

        static AudioClip DodgeClip()
        {
            if (_dodgeClip == null)
            {
                _dodgeClip = Tone("dodge-tone", 140f, 0.06f);
            }

            return _dodgeClip;
        }

        static AudioClip Tone(string name, float frequency, float seconds)
        {
            int rate = 44100;
            int count = Mathf.Max(1, Mathf.RoundToInt(rate * seconds));
            int cursor = 0;
            return AudioClip.Create(
                name,
                count,
                1,
                rate,
                false,
                data =>
                {
                    for (int i = 0; i < data.Length; i++)
                    {
                        int sample = cursor + i;
                        if (sample >= count)
                        {
                            data[i] = 0f;
                            continue;
                        }

                        float time = sample / (float)rate;
                        float envelope = 1f - (sample / (float)count);
                        data[i] = Mathf.Sin((2f * Mathf.PI * frequency * time)) * envelope * 0.45f;
                    }

                    cursor += data.Length;
                },
                position =>
                {
                    cursor = position;
                });
        }
    }
}
