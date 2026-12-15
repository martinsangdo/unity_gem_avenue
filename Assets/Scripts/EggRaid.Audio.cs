using UnityEngine;

public sealed partial class EggRaid
{
    enum Cue { Pickup, Lost, Success, Hatch, Crack, Coral, Alert, Rock, Pet, Travel, Upgrade, Tap,
        Grass, Sand, Timber, Stone, Snow, Stroke }
    static readonly string[] Themes={"Harbor","Tidal","Mangroves","Cliffs","Caldera","Beaver","Snowcap","Moonflower"};
    readonly AudioClip[] cues=new AudioClip[(int)Cue.Stroke+1];
    AudioSource effects,steps,music,outgoing;
    int musicRegion;
    float fade,duckUntil,nextStep,strideProgress;
    bool musicStarted,alternateStep;

    AudioSource AudioChannel(bool loop=false)
    {
        var source=gameObject.AddComponent<AudioSource>();
        source.playOnAwake=false;
        source.loop=loop;
        source.spatialBlend=0;
        source.mute=!soundOn;
        return source;
    }

    void InitializeAudio()
    {
        view.gameObject.AddComponent<AudioListener>();
        effects=AudioChannel();
        steps=AudioChannel();
        steps.priority=192;
        music=AudioChannel(true);
        outgoing=AudioChannel(true);
        foreach(Cue cue in System.Enum.GetValues(typeof(Cue)))
            cues[(int)cue]=Resources.Load<AudioClip>("Sounds/"+cue);
    }

    void SelectTheme()
    {
        if(musicRegion==CurrentLevel) return;
        bool travel=musicRegion!=0;
        musicRegion=CurrentLevel;
        strideProgress=0;
        steps.Stop();
        // Keep just two channels, even when several crossings happen in quick succession.
        if(musicStarted) (music,outgoing)=(outgoing,music);
        music.Stop();
        music.volume=0;
        music.clip=Resources.Load<AudioClip>("Music/"+Themes[musicRegion-1]);
        fade=0;
        musicStarted=false;
        // The fourth hatch can automatically sail to the islands during its reward phrase.
        if(travel && Time.unscaledTime>=duckUntil) PlayCue(Cue.Travel);
    }

    void TickMusic(float dt)
    {
        if(!soundOn || suspended) return;
        if(!musicStarted)
        {
            if(!music.clip) return;
            music.Play();
            musicStarted=true;
        }
        if(outgoing.clip)
        {
            outgoing.volume=Mathf.MoveTowards(outgoing.volume,0,dt*.55f);
            if(outgoing.volume==0)
            {
                outgoing.Stop();
                outgoing.clip=null;
            }
        }
        // Paused menus keep a quiet backing. Instrument notes and warnings get priority.
        bool menu=settingsOpen || friendsOpen || editingDisplay || satchelOpen || routeMenu;
        float gain=Time.unscaledTime<duckUntil ? .12f : menu ? .18f : .34f;
        fade=Mathf.MoveTowards(fade,1,dt*1.25f);
        float target=gain*fade;
        float current=music.volume;
        if(current!=target)
            music.volume=Mathf.MoveTowards(current,target,dt*(target<current ? 3f : .54f));
    }

    void DuckMusic(float seconds)=>duckUntil=Mathf.Max(duckUntil,Time.unscaledTime+seconds);

    void PlayCue(Cue cue)
    {
        if(!soundOn || suspended || !effects) return;
        var clip=cues[(int)cue];
        if(!clip) return;
        if(cue!=Cue.Tap) DuckMusic(Mathf.Min(clip.length,.95f));
        effects.PlayOneShot(clip, cue==Cue.Tap ? .45f : .69f);
    }

    void SoundMovement(float distance,float effort)
    {
        if(!soundOn || distance<=0 || distance>=1 || effort<.09f) return;
        bool rowing=CurrentLevel==6 && Discovery.Aboard;
        strideProgress+=distance/(rowing ? 2.65f : 4*Mathf.Lerp(.215f,.37f,effort));
        if(strideProgress<1) return;
        strideProgress-=1;
        if(Time.time<nextStep) return;
        nextStep=Time.time+(rowing ? .4f : .18f);
        Cue surface=CurrentLevel switch
        {
            1 when (runner.position-home).sqrMagnitude<7=>Cue.Timber,
            1=>Cue.Grass, 2=>Cue.Sand, 3=>Cue.Timber,
            6=>rowing?Cue.Stroke:Cue.Timber, 7=>Cue.Snow, _=>Cue.Stone
        };
        alternateStep=!alternateStep;
        steps.pitch=alternateStep?1.045f:.95f;
        steps.clip=cues[(int)surface];
        steps.volume=rowing ? .42f : .23f;
        if(steps.clip) steps.Play();
    }

    void SilenceEffects()
    {
        effects.Stop();
        steps.Stop();
        Discovery?.StopInstruments();
    }

    void UpdateSoundSwitch()
    {
        effects.mute=steps.mute=music.mute=outgoing.mute=!soundOn;
        if(soundOn) return;
        SilenceEffects();
        music.Stop();
        outgoing.Stop();
        outgoing.clip=null;
        musicStarted=false;
        music.volume=fade=duckUntil=0;
    }

    void SuspendAudio(bool paused)
    {
        if(paused)
        {
            SilenceEffects();
            music.Pause();
            outgoing.Pause();
        }
        else if(soundOn)
        {
            if(musicStarted) music.UnPause();
            if(outgoing.clip) outgoing.UnPause();
        }
    }
}
