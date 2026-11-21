using System;
using System.IO;
using UnityEditor;
using UnityEngine;
namespace HighLevelWar.Editor
{
    /// <summary>Original deterministic synthesis; no sampled or third-party recording is embedded.</summary>
    public static class CrownAudioAssets
    {
        private const int Rate=44100;
        private const string Folder="Assets/Resources/Crown/Audio/";
        public static string BuildWindCue(string name,double seconds,bool icy=false)
        {
            if(EditorApplication.isPlaying || seconds<=0 || string.IsNullOrWhiteSpace(name) || Path.GetFileName(name)!=name)
                throw new ArgumentException("Idle Edit Mode, a cue name and a positive duration are required");
            Directory.CreateDirectory(Folder);
            uint random=0x4712AC;double low=0,body=0;
            Write(name,seconds,t=>
            {
                random^=random<<13;random^=random>>17;random^=random<<5;
                double noise=random/(double)uint.MaxValue*2-1;
                low+=.025*(noise-low);body+=.18*(noise-body);
                double envelope=Math.Min(1,t/.18)*Math.Min(1,(seconds-t)/.45);
                double gust=.75+.16*Math.Sin(t*7)+.09*Math.Sin(t*17);
                double ice=icy?(Math.Sin(t*2*Math.PI*2173)+Math.Sin(t*2*Math.PI*3467))*.018*
                    Math.Pow(Math.Max(0,Math.Sin(t*31)),14):0;
                return envelope*(gust*(low*.9+(body-low)*.8)+ice);
            });
            string path=Folder+name+".wav";
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            var importer=(AudioImporter)AssetImporter.GetAtPath(path);var settings=importer.defaultSampleSettings;
            settings.loadType=AudioClipLoadType.DecompressOnLoad;settings.compressionFormat=AudioCompressionFormat.PCM;
            settings.preloadAudioData=true;importer.defaultSampleSettings=settings;importer.SaveAndReimport();
            return path;
        }
        public static string Build()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode only");Directory.CreateDirectory(Folder);
            // Movement and material impacts use sampled foley configured in CrownSound Tasks.
            // Keep the original synthesis IDs so retained cues remain byte-identical.
            (string key,int kind)[] cues={("Select",0),("Confirm",1),("Invalid",2),("Arrow",6),("Heal",9),("Capture",10),("Turn",11),("Victory",12),("Defeat",13)};
            foreach(var cue in cues){int kind=cue.kind;Write("Crown_Sfx_"+cue.key,kind==12?2.2:kind==13?1.8:kind==9?1.1:.38,t=>Effect(kind,t));}
            Write("Crown_Music_Empire",32,t=>Music(t,false));Write("Crown_Music_Republic",32,t=>Music(t,true));
            AssetDatabase.Refresh();foreach(string guid in AssetDatabase.FindAssets("t:AudioClip",new[]{Folder.TrimEnd('/')}))
            {
                var importer=(AudioImporter)AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid));var settings=importer.defaultSampleSettings;
                settings.loadType=AudioClipLoadType.DecompressOnLoad;settings.compressionFormat=AudioCompressionFormat.Vorbis;settings.quality=.8f;settings.preloadAudioData=true;importer.defaultSampleSettings=settings;importer.SaveAndReimport();
            }
            return cues.Length+" original synthesized cues and 2 loopable 32-second arrangements imported";
        }
        private static double Tone(double t,double hz,int harmonics=3)
        {
            double result=0;for(int h=1;h<=harmonics;h++)result+=Math.Sin(2*Math.PI*hz*h*t)/(h*h);return result;
        }
        private static double Envelope(double t,double length,double attack=.015)=>t<0||t>=length?0:Math.Min(1,t/attack)*Math.Pow(1-t/length,1.6);
        private static double Noise(double t)=>Math.Sin(t*17593+Math.Sin(t*6437)*7)*Math.Sin(t*29021);
        private static double Effect(int kind,double t)
        {
            if(kind==0)return Tone(t,740)*Envelope(t,.13)*.22;
            if(kind==1)return (Tone(t,523)+Tone(t,784))*.16*Envelope(t,.25);
            if(kind==2)return Tone(t,147,6)*Envelope(t,.25)*.22;
            if(kind==3)return (Noise(t)*.25+Tone(t,90)*.3)*Envelope(t,.16);
            if(kind==9)return (Tone(t,523)+Tone(t,659)+Tone(t,784))*.12*Envelope(t,1.1,.08);
            if(kind==10)return (Tone(t,392)+Tone(t,587))*.15*Envelope(t,.38,.03);
            if(kind==11)return Tone(t,330)*Envelope(t,.16)*.22+Tone(t-.17,440)*Envelope(t-.17,.19)*.22;
            if(kind==12 || kind==13)
            {
                int[] notes=kind==12?new[]{60,64,67,72}:new[]{60,58,55,48};double result=0;
                for(int i=0;i<4;i++){double n=t-i*.3;result+=Tone(n,440*Math.Pow(2,(notes[i]-69)/12.0),4)*Envelope(n,1,.03)*.18;}return result;
            }
            if(kind==14)return Tone(t,1450,2)*Envelope(t,.32)*.17+Noise(t)*Envelope(t,.1)*.15;
            if(kind==7)return Tone(t,500+t*750,3)*Envelope(t,.38,.02)*.18+Noise(t)*Envelope(t,.26)*.1;
            if(kind==8)return Tone(t,70*Math.Exp(-t*4),5)*Envelope(t,.38)*.4+Noise(t)*Envelope(t,.12)*.23;
            double pitch=kind==4?950:kind==5?700:1200;return Noise(t)*Envelope(t,.18)*.22+Tone(t,pitch*Math.Exp(-t*4),2)*Envelope(t,.3)*.12;
        }
        private static double Music(double t,bool republic)
        {
            double beat=t/.5;int bar=(int)(beat/4)%16;int[] roots={48,43,45,40,41,48,43,43,48,45,41,43,48,41,43,48};int root=roots[bar];
            double local=t%2,result=0;int[] chord={0,7,12};
            foreach(int note in chord){double hz=440*Math.Pow(2,(root+note-69)/12.0);result+=Tone(local,hz,republic?3:6)*Envelope(local,2,.15)*.055;}
            int[] melody={12,14,16,19,16,14,12,7,12,16,19,21,19,16,14,12};int step=(int)beat%16;
            double phrase=t%.5;double freq=440*Math.Pow(2,(root+melody[step]-69)/12.0);
            result+=Tone(phrase,freq,republic?2:4)*Envelope(phrase,.48,republic?.025:.07)*.08;
            double drum=t%.5;result+=Tone(drum,65*Math.Exp(-drum*8),2)*Envelope(drum,.19)*.08;
            if((int)beat%4==2)result+=Noise(drum)*Envelope(drum,.09)*.028;
            return result;
        }
        private static void Write(string name,double seconds,Func<double,double> sample)
        {
            int count=(int)(seconds*Rate);using(var writer=new BinaryWriter(File.Open(Folder+name+".wav",FileMode.Create)))
            {
                writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));writer.Write(36+count*2);writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));writer.Write(16);writer.Write((short)1);writer.Write((short)1);writer.Write(Rate);writer.Write(Rate*2);writer.Write((short)2);writer.Write((short)16);writer.Write(System.Text.Encoding.ASCII.GetBytes("data"));writer.Write(count*2);
                for(int i=0;i<count;i++)writer.Write((short)(Math.Max(-.95,Math.Min(.95,sample((double)i/Rate)))*32767));
            }
        }
    }
}
