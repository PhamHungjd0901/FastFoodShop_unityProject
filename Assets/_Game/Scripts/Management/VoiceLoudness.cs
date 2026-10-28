using System;
using UnityEngine;
namespace FastFoodPrototype
{
    public enum VoiceLevel { Normal, Medium, High }
    [Serializable] public struct VoiceLoudness
    {
        public float duration, rms, peakRms, longestHigh;
        public VoiceLevel level;
        public bool CanCall(float seconds, float minimumDuration) => duration >= minimumDuration && longestHigh + .001f >= seconds;
    }
    // Fixed audio windows make the result independent of frame rate. A short gap accommodates syllables.
    public sealed class VoiceLevelAnalyzer
    {
        readonly float medium, high, gain, gapLimit;
        float run, gap;
        public VoiceLoudness Result { get; private set; }
        public VoiceLevelAnalyzer(float medium, float high, float gain, float gapLimit)
        { this.medium=medium; this.high=high; this.gain=gain; this.gapLimit=gapLimit; }
        public void Push(float[] samples, int offset, int count, float seconds)
        {
            double energy=0;for(int i=offset;i<offset+count;i++){double v=samples[i]*gain;energy+=v*v;}
            float rms=(float)Math.Sqrt(energy/Math.Max(1,count));var r=Result;
            r.duration+=seconds;r.rms=rms;r.peakRms=Mathf.Max(r.peakRms,rms);
            r.level=rms>=high?VoiceLevel.High:rms>=medium?VoiceLevel.Medium:VoiceLevel.Normal;
            if(r.level==VoiceLevel.High){if(gap>gapLimit)run=0;gap=0;run+=seconds;r.longestHigh=Mathf.Max(r.longestHigh,run);}
            else {gap+=seconds;if(gap>gapLimit)run=0;}
            Result=r;
        }
        public static VoiceLoudness Analyze(float[] samples,int rate,int channels,float medium,float high,float gain,float gap)
        {
            var meter=new VoiceLevelAnalyzer(medium,high,gain,gap);int size=Math.Max(1,rate/20)*channels;
            for(int i=0;i<samples.Length;i+=size){int n=Math.Min(size,samples.Length-i);meter.Push(samples,i,n,(float)n/(rate*channels));}
            return meter.Result;
        }
    }
}
