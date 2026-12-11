using System.Collections.Generic;
using UnityEngine;

namespace Petble.Activities
{
    /// <summary>Small local feedback cues for the residency prototype.</summary>
    [DisallowMultipleComponent]
    public sealed class Trilha2FeedbackAudio : MonoBehaviour
    {
        public enum Cue { ActivitySuccess, Reward, Victory, SessionEnded }

        private readonly Dictionary<Cue, AudioClip> clips=new Dictionary<Cue, AudioClip>();
        private AudioSource source;

        public void Play(Cue cue)
        {
            if(!Application.isPlaying)return;
            EnsureSource();
            if(!clips.TryGetValue(cue,out var clip))
            {
                clip=CreateClip(cue);
                clips.Add(cue,clip);
            }
            source.PlayOneShot(clip,.28f);
        }

        private void EnsureSource()
        {
            if(source!=null)return;
            source=GetComponent<AudioSource>()??gameObject.AddComponent<AudioSource>();
            source.playOnAwake=false;
            source.spatialBlend=0;
        }

        private static AudioClip CreateClip(Cue cue)
        {
            float duration=cue==Cue.Victory?.72f:cue==Cue.SessionEnded?.42f:.24f;
            int sampleRate=44100,samples=Mathf.CeilToInt(duration*sampleRate);
            var clip=AudioClip.Create($"Trilha2_{cue}",samples,1,sampleRate,false);
            var data=new float[samples];
            float[] notes=cue==Cue.Victory?new[]{523.25f,659.25f,783.99f}:
                cue==Cue.SessionEnded?new[]{392f,293.66f}:cue==Cue.Reward?new[]{659.25f,783.99f}:new[]{440f,554.37f};
            for(int i=0;i<samples;i++)
            {
                float t=(float)i/sampleRate,note=notes[Mathf.Min(notes.Length-1,Mathf.FloorToInt(t/duration*notes.Length))];
                float envelope=Mathf.Sin(Mathf.PI*Mathf.Clamp01(t/duration));
                data[i]=Mathf.Sin(2*Mathf.PI*note*t)*envelope*.35f;
            }
            clip.SetData(data,0);
            return clip;
        }
    }
}
