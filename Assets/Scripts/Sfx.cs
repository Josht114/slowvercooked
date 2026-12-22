using UnityEngine;

namespace Slovercooked
{
    /// <summary>Short beeps made in code, so there are no sound files.</summary>
    public class Sfx : MonoBehaviour
    {
        const int Rate = 44100;
        AudioSource source;
        AudioClip start, pick, serve, cash, ready, bad, buy;
        public bool Muted { get => source.mute; set => source.mute = value; }

        void Awake()
        {
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            start = Clip("Start", .12f, false, 220);
            pick = Clip("Pick up", .09f, false, 520);
            serve = Clip("Serve", .09f, false, 520, 780);
            cash = Clip("Cash", .08f, true, 980, 1310);
            ready = Clip("Ready", .16f, false, 1050, 1050);
            bad = Clip("Bad", .16f, true, 200, 140);
            buy = Clip("Buy", .08f, false, 440, 554, 659, 880);
        }

        public void Sizzle() => source.PlayOneShot(start, .5f);
        public void Pick() => source.PlayOneShot(pick, .4f);
        public void Serve() => source.PlayOneShot(serve, .4f);
        public void Cash() => source.PlayOneShot(cash, .4f);
        public void Ready() => source.PlayOneShot(ready, .4f);
        public void Bad() => source.PlayOneShot(bad, .5f);
        public void Buy() => source.PlayOneShot(buy, .5f);

        /// <summary>Notes one after another, each fading out.</summary>
        static AudioClip Clip(string name, float step, bool harsh, params float[] notes)
        {
            float length = step * notes.Length + .15f;
            var data = new float[(int)(length * Rate)];
            for (int n = 0; n < notes.Length; n++)
                for (int i = (int)(n * step * Rate); i < data.Length; i++)
                {
                    float t = i / (float)Rate - n * step, wave = Mathf.Sin(2 * Mathf.PI * notes[n] * t);
                    if (harsh) wave = Mathf.Clamp(wave * 3, -1, 1) * .35f;
                    data[i] += wave * .3f * Mathf.Exp(-t * 18) * Mathf.Min(1, t * 400);
                }
            var clip = AudioClip.Create(name, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
