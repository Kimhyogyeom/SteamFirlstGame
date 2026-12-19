using RecordedRoom.Audio;
using UnityEngine;

namespace RecordedRoom.World
{
    /// <summary>조명의 밝기에 맞춰 등 표면이 빛나고 웅웅거린다. 꺼지면 같이 꺼진다.</summary>
    [RequireComponent(typeof(Light))]
    public class LampGlow : MonoBehaviour
    {
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        Light lamp;
        Renderer surface;
        AudioSource hum;
        MaterialPropertyBlock block;
        float fullIntensity;
        float shown = -1f;

        public void Init(Renderer tube)
        {
            lamp = GetComponent<Light>();
            surface = tube;
            fullIntensity = Mathf.Max(0.01f, lamp.intensity);
            block = new MaterialPropertyBlock();
            hum = Sfx.Source3D(gameObject, 5f);
            hum.clip = Sfx.Get("lamp_hum");
            hum.loop = true;
            hum.volume = 0.12f;
        }

        void Update()
        {
            float level = lamp.enabled ? lamp.intensity / fullIntensity : 0f;
            if (Mathf.Abs(level - shown) < 0.02f) return;
            shown = level;
            block.SetColor(BaseColorId, Color.Lerp(new Color(0.12f, 0.12f, 0.12f), Color.white, level));
            block.SetColor(EmissionId, lamp.color * (level * 2.2f));
            surface.SetPropertyBlock(block);
            if (level > 0.05f && !hum.isPlaying) hum.Play();
            else if (level <= 0.05f && hum.isPlaying) hum.Stop();
        }
    }
}
