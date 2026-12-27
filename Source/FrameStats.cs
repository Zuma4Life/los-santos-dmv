using System;
using System.Diagnostics;
using System.Threading;
using Rage;
public static partial class EntryPoint {
 static int renderedFrames;
 static long frameClock;
 static bool wasSpeaking;
 sealed class FrameStats {
  public double ms,worst;
  public int frames,slowTicks;
  public void Count(double elapsed,int rendered){
   ms+=elapsed;frames+=rendered;worst=Math.Max(worst,elapsed);if(elapsed>=50)slowTicks++;
  }
  public override string ToString(){
   return ms<1?"no samples":String.Format("{0:0.0}s {1:0.0} render/s maxTick={2:0.0}ms ticks50+={3}",ms/1000,frames*1000/ms,worst,slowTicks);
  }
 }
 static FrameStats voiced=new FrameStats(),quiet=new FrameStats();
 static void SuspendStats(){
  frameClock=0;Interlocked.Exchange(ref renderedFrames,0);
  if(player!=null)player.Pause();
 }
 static void ReportFrames(){
  if(voiced.ms+quiet.ms>1000)
   Game.LogTrivial("DMV frame stats | speech "+voiced+" | quiet "+quiet);
  voiced=new FrameStats();quiet=new FrameStats();frameClock=0;
 }
 static void SampleFrames(){
  if(phase<2||phase>4){if(frameClock!=0)ReportFrames();return;}
  long now=Stopwatch.GetTimestamp();
  int count=Interlocked.Exchange(ref renderedFrames,0);
  if(frameClock!=0){
   double dt=(now-frameClock)*1000.0/Stopwatch.Frequency;
   (wasSpeaking?voiced:quiet).Count(dt,count);
   if(voiced.ms+quiet.ms>=30000)ReportFrames();
  }
  frameClock=now;wasSpeaking=player!=null&&player.Active;
 }
}
