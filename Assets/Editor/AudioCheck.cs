using System;
using System.Reflection;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

// Batch Play Mode, using the game's isolated test save. Check source routing even
// when the batch audio device does not mix samples.
public static class AudioCheck
{
    const string Pending="Sunegg.AudioCheck";
    const BindingFlags Fields=BindingFlags.Instance|BindingFlags.NonPublic;

    public static void Run()
    {
        if(!Application.isBatchMode) throw new InvalidOperationException("Run in batch mode");
        EditorSceneManager.OpenScene("Assets/Scenes/EggRaid.unity");
        SessionState.SetBool(Pending,true);
        EditorApplication.EnterPlaymode();
    }

    [InitializeOnLoadMethod]
    static void Register()=>EditorApplication.update+=Check;

    static void Check()
    {
        if(!SessionState.GetBool(Pending,false) || !EditorApplication.isPlaying || Time.frameCount<4) return;
        SessionState.SetBool(Pending,false);
        var raid=UnityEngine.Object.FindAnyObjectByType<EggRaid>();
        object Get(string name)=>typeof(EggRaid).GetField(name,Fields).GetValue(raid);
        void Set(string name,object value)=>typeof(EggRaid).GetField(name,Fields).SetValue(raid,value);
        void Call(string name,params object[] args)=>typeof(EggRaid).GetMethod(name,Fields).Invoke(raid,args);
        void Require(bool ok,string message){if(!ok) throw new Exception(message);}
        void Visit(int level)
        {
            Set("atSea",level==2);
            Set("expeditionLevel",level<3?0:level);
            Call("ApplyRegion");
            Call("TickMusic",1f/60);
        }
        try
        {
            Set("splashEndsAt",0d);
            var channels=raid.GetComponents<AudioSource>();
            Require(channels.Length==4,"Unexpected audio source count");
            Require(UnityEngine.Object.FindObjectsByType<AudioListener>().Length==1,"Expected one listener");
            foreach(var clip in (AudioClip[])Get("cues"))
                Require(clip && clip.channels==1 && clip.length>0 && clip.length<2,"Missing or invalid event cue");
            void Settle()
            {
                for(int frame=0;frame<90;frame++) Call("TickMusic",1f/60);
            }
            Settle();
            var tracks=new System.Collections.Generic.HashSet<AudioClip>();
            for(int i=1;i<=8;i++)
            {
                Visit(i);
                var current=(AudioSource)Get("music");
                var clip=current.clip;
                Require(current.loop && clip && clip.channels==1 && clip.length>60 &&
                    clip.loadType==AudioClipLoadType.CompressedInMemory && tracks.Add(clip),"Invalid music in region "+i);
                Call("SelectTheme");
                Require(current==(AudioSource)Get("music"),"Same region restarted");
                Call("SoundMovement",.52f,1f);
                Settle();
                Require(current.volume>0 && !((AudioSource)Get("outgoing")).clip,"Unfinished fade in "+i);
            }
            var root=(Transform)Get("trailRoot");
            var instrument=root.GetComponent<AudioSource>();
            instrument.PlayOneShot(Resources.Load<AudioClip>("Sounds/CaveChime"));
            Set("soundOn",false);
            Call("UpdateSoundSwitch");
            foreach(var channel in channels) Require(channel.mute,"Source left unmuted");
            Require(!instrument.isPlaying,"Cavern instrument tail survived mute");
            Visit(1);Visit(8);Visit(1);
            Require(!(bool)Get("musicStarted"),"Music started while muted");
            Set("soundOn",true);
            Call("UpdateSoundSwitch");
            Call("TickMusic",1f/60);
            Require((bool)Get("musicStarted"),"Music failed to resume");
            Call("OnApplicationPause",true);
            Call("OnApplicationPause",false);
            Visit(8);Visit(1);
            Settle();
            Require(!((AudioSource)Get("outgoing")).clip,"Previous theme still assigned");
            Require(raid.GetComponents<AudioSource>().Length==channels.Length,"Source leak on travel");
            Set("ready",false);
            PlayerPrefs.DeleteKey((string)Get("saveKey"));
            Debug.Log("AUDIO PASSED: eight themes, event clips, travel, mute, resume and channel reuse");
            EditorApplication.Exit(0);
        }
        catch(Exception error){Debug.LogException(error);EditorApplication.Exit(1);}
    }
}
