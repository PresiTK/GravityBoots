using UnityEngine;
using UnityEngine.Audio;

[CreateAssetMenu(menuName = "GravityBoots/Audio Library")]
public class AudioLibrary : ScriptableObject
{
    public const string ResourcePath = "AudioLibrary";

    public AudioMixer mixer;
    public AudioMixerGroup musicGroup;
    public AudioMixerGroup sfxGroup;

    [Header("Parámetros expuestos del mezclador")]
    public string masterParameter = "MasterVolume";
    public string musicParameter = "MusicVolume";
    public string sfxParameter = "SFXVolume";

    [Header("Clips")]
    public AudioClip music;
    public AudioClip gravitySwitch;
    public AudioClip glassBreak;
    public AudioClip death;
    public AudioClip uiClick;
    public AudioClip blackHole;
    [Tooltip("Segundo del clip con el golpe fuerte: coincide con la aparición del agujero negro.")]
    public float blackHolePeak;
    public AudioClip whiteHole;
    [Tooltip("Segundo del clip con el golpe fuerte: coincide con el lanzamiento por el agujero blanco.")]
    public float whiteHolePeak;
    public AudioClip spikeDeath;
    [Tooltip("Bucle que suena mientras estás en el aire.")]
    public AudioClip air;
    [Tooltip("Un paso por clip; se elige uno al azar en cada pisada de la animación de andar.")]
    public AudioClip[] steps;

    [Header("Minijuego de revivir")]
    public AudioClip shoot;
    public AudioClip killCell;
}
