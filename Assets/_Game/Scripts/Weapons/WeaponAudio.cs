using Faultline.Core;
using UnityEngine;

namespace Faultline.Weapons
{
    [RequireComponent(typeof(AudioSource))]
    public class WeaponAudio : MonoBehaviour
    {
        [SerializeField] private WeaponController weaponController;

        private AudioSource source;
        private WeaponBase subscribedWeapon;
        private AudioClip synthShotClip;
        private AudioClip synthHitClip;

        private void Awake()
        {
            source = GetComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;

            synthShotClip = GenerateShotClip();
            synthHitClip = GenerateHitClip();
        }

        private void Start()
        {
            if (weaponController == null) weaponController = GetComponent<WeaponController>();
            if (weaponController != null && weaponController.CurrentWeapon != null)
            {
                subscribedWeapon = weaponController.CurrentWeapon;
                subscribedWeapon.OnFired += PlayFireSound;
                subscribedWeapon.OnHitConfirmed += PlayHitSound;
            }
        }

        private void OnDestroy()
        {
            if (subscribedWeapon != null)
            {
                subscribedWeapon.OnFired -= PlayFireSound;
                subscribedWeapon.OnHitConfirmed -= PlayHitSound;
            }
        }

        private void PlayFireSound()
        {
            AudioClip clip = (subscribedWeapon.Data != null && subscribedWeapon.Data.FireClip != null)
                ? subscribedWeapon.Data.FireClip
                : synthShotClip;

            source.pitch = Random.Range(0.95f, 1.05f);
            source.PlayOneShot(clip, 0.45f);
        }

        private void PlayHitSound(HitZone zone, bool isKill)
        {
            source.pitch = isKill ? 1.35f : (zone == HitZone.Head ? 1.2f : 1.0f);
            source.PlayOneShot(synthHitClip, 0.65f);
        }

        private AudioClip GenerateShotClip()
        {
            int sampleRate = 22050;
            int length = sampleRate / 8;
            float[] samples = new float[length];
            System.Random rng = new System.Random(42);

            for (int i = 0; i < length; i++)
            {
                float t = (float)i / length;
                float env = Mathf.Pow(1f - t, 3.2f);
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                float punch = Mathf.Sin(2f * Mathf.PI * 110f * (1f - t * 0.7f) * (i / (float)sampleRate));
                samples[i] = (noise * 0.7f + punch * 0.5f) * env;
            }

            AudioClip clip = AudioClip.Create("SynthShot", length, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private AudioClip GenerateHitClip()
        {
            int sampleRate = 22050;
            int length = sampleRate / 18;
            float[] samples = new float[length];

            for (int i = 0; i < length; i++)
            {
                float t = (float)i / length;
                float env = Mathf.Pow(1f - t, 2.5f);
                samples[i] = Mathf.Sin(2f * Mathf.PI * 1450f * (i / (float)sampleRate)) * env;
            }

            AudioClip clip = AudioClip.Create("SynthHit", length, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
