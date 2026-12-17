using System.Collections.Generic;
using UnityEngine;

namespace SalmonHome
{
    public class RiverAudio : MonoBehaviour
    {
        public float MusicGain { get; private set; }
        public float SfxGain { get; private set; }
        public bool Muted { get; private set; }
        public AudioSource MusicSource { get; private set; }
        public AudioSource RiverSource { get; private set; }
        public AudioSource WaterfallSource { get; private set; }
        public AudioSource EagleSource { get; private set; }
        public AudioSource EffectsSource { get; private set; }
        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        bool started, ducked;
        float intensity, nextEagle, lastClick = -10;

        public void Initialize()
        {
            MusicGain=PlayerPrefs.GetFloat("salmon.music",.5f); SfxGain=PlayerPrefs.GetFloat("salmon.sfx",.7f);
            Muted=PlayerPrefs.GetInt("salmon.muted",0)==1;
            foreach(string name in new[]{"music","main_menu","river","splash","stroke","leap","click","bump","tired","checkpoint","home","eagle","waterfall","ending_music"})
                clips[name]=Resources.Load<AudioClip>("UserAudio/"+name);
            MusicSource=Source("JourneyMusic",true); RiverSource=Source("RiverAmbience",true);
            WaterfallSource=Source("NearbyWaterfall",true); EagleSource=Source("EagleCall",false); EffectsSource=Source("SalmonEffects",false);
            MusicSource.clip=clips["main_menu"]; RiverSource.clip=clips["river"]; WaterfallSource.clip=clips["waterfall"];
            ApplyVolumes(true);
            MusicSource.Play();
        }
        AudioSource Source(string name,bool loop)
        {
            var child=new GameObject(name);child.transform.SetParent(transform);
            var source=child.AddComponent<AudioSource>();source.playOnAwake=false;source.loop=loop;source.spatialBlend=0;return source;
        }
        public void Begin()
        {
            started=true;ducked=false;nextEagle=Time.unscaledTime+6;
            MusicSource.clip=clips["music"];MusicSource.loop=true;MusicSource.volume=0;MusicSource.Play();
            if(!RiverSource.isPlaying)RiverSource.Play();
            if(!WaterfallSource.isPlaying)WaterfallSource.Play();
        }
        void Update()
        {
            var game=SalmonGame.Instance;
            if(game)
            {
                bool menu=game.State==SalmonGame.RunState.Title;
                bool ending=game.State==SalmonGame.RunState.Won;
                var desired=clips[menu?"main_menu":ending?"ending_music":"music"];
                if(MusicSource.clip!=desired)
                {MusicSource.clip=desired;MusicSource.loop=!ending;MusicSource.volume=0;MusicSource.Play();}
                if(started&&game.State==SalmonGame.RunState.Playing&&game.World&&game.Salmon)
                {
                    float distance=Vector2.Distance(game.Salmon.transform.position,game.World.BirdPosition);
                    if(distance<12&&Time.unscaledTime>=nextEagle)
                    {
                        nextEagle=Time.unscaledTime+Random.Range(10,15);
                        if(!Muted&&clips["eagle"])EagleSource.PlayOneShot(clips["eagle"]);
                    }
                }
            }
            ApplyVolumes(false);
        }
        public void Play(string sound,float strength=1)
        {
            if(Muted||!clips.TryGetValue(sound,out var clip)||!clip)return;
            // UI callbacks and state changes can request the same click in one frame.
            if(sound=="click") {if(Time.unscaledTime-lastClick<.065f)return;lastClick=Time.unscaledTime;}
            EffectsSource.pitch=1;EffectsSource.PlayOneShot(clip,Mathf.Clamp01(strength));
        }
        public void SetMusic(float value){MusicGain=Mathf.Clamp01(value);PlayerPrefs.SetFloat("salmon.music",MusicGain);ApplyVolumes(true);}
        public void SetSfx(float value){SfxGain=Mathf.Clamp01(value);PlayerPrefs.SetFloat("salmon.sfx",SfxGain);ApplyVolumes(true);}
        public void ToggleMute(){Muted=!Muted;PlayerPrefs.SetInt("salmon.muted",Muted?1:0);PlayerPrefs.Save();ApplyVolumes(true);}
        public void Duck(bool value){ducked=value;}
        public void SetIntensity(float value){intensity=Mathf.Clamp01(value);}
        void ApplyVolumes(bool instant)
        {
            bool menu=SalmonGame.Instance&&SalmonGame.Instance.State==SalmonGame.RunState.Title;
            float gain=Muted?0:1, ambienceDuck=menu?0:ducked?.3f:1;
            float waterfall=0,eagle=0;var game=SalmonGame.Instance;
            if(started&&game&&game.Salmon)
            {
                float x=game.Salmon.transform.position.x,nearest=100;
                for(int i=1;i<RiverWorld.Reaches.Length;i++)nearest=Mathf.Min(nearest,Mathf.Abs(x-RiverWorld.Reaches[i].start));
                waterfall=Mathf.SmoothStep(0,1,Mathf.Clamp01(1-nearest/12));
                if(game.World)eagle=Mathf.Clamp01(1-Vector2.Distance(game.Salmon.transform.position,game.World.BirdPosition)/18);
            }
            Volume(MusicSource,MusicGain*.65f*gain*(ducked?.35f:1),instant);
            Volume(RiverSource,SfxGain*(.48f+intensity*.08f)*gain*ambienceDuck,instant);
            Volume(WaterfallSource,SfxGain*.5f*waterfall*gain*ambienceDuck,instant);
            Volume(EagleSource,SfxGain*.6f*eagle*gain*ambienceDuck,instant);
            if(EffectsSource)EffectsSource.volume=SfxGain*.8f*gain;
        }
        static void Volume(AudioSource source,float target,bool instant)
        {if(source)source.volume=instant?target:Mathf.MoveTowards(source.volume,target,Time.unscaledDeltaTime*.7f);}
    }
}
