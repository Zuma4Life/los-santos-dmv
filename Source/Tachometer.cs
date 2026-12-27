using System;
public sealed class Tachometer {
 public bool Fallback {get;private set;}
 public int Rpm {get;private set;}
 static readonly int[] top={42,48,80,118,160,198,238};
 int sampleAt,unchanged;
 float anchor,initialSpeed,filtered;
 bool stuck;
 public void Update(int now,bool running,float raw,float kmh,int gear,float throttle){
  if(!running){Rpm=sampleAt=unchanged=0;filtered=0;Fallback=stuck=false;return;}
  bool valid=raw>=.08f&&raw<=1.02f;
  if(!valid||sampleAt==0||Math.Abs(raw-anchor)>.004f){
   unchanged=now;anchor=raw;initialSpeed=kmh;stuck=false;
  }else if(now-unchanged>=1200&&Math.Abs(kmh-initialSpeed)>5)stuck=true;
  Fallback=!valid||stuck||raw<=.205f&&kmh>14||raw>.9f&&kmh<1&&throttle<.05f;
  float target;
  if(!Fallback)target=800+5700*Math.Max(0,Math.Min(1,(raw-.2f)/.8f));
  else{
   if(gear<0||gear>=top.Length)gear=kmh<34?1:kmh<63?2:kmh<93?3:kmh<128?4:5;
   target=Math.Min(6500,Math.Max(800,6500*kmh/top[gear])+throttle*650);
  }
  float blend=sampleAt==0?1:1-(float)Math.Exp(-Math.Max(0,now-sampleAt)/95.0);
  filtered+=(target-filtered)*blend;sampleAt=now;
  Rpm=25*(int)Math.Round(filtered/25f);
 }
}
