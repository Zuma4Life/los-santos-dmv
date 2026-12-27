using System;
using System.IO;
using System.Collections.Generic;
using System.Runtime.InteropServices;

// Audio worker driven, no callbacks into an unloaded plugin. Each block owns its PCM until returned.
internal sealed class SpatialSpeech : IDisposable {
 [StructLayout(LayoutKind.Sequential,Pack=2)]
 struct Format { public ushort tag,channels; public uint rate,bytes; public ushort align,bits,extra; }
 [StructLayout(LayoutKind.Sequential)]
 struct Header {public IntPtr data;public uint length,recorded;public IntPtr user;public uint flags,loops;public IntPtr next,reserved;}
 [DllImport("winmm.dll")] static extern uint waveOutOpen(out IntPtr h,uint id,ref Format f,IntPtr cb,IntPtr instance,uint flags);
 [DllImport("winmm.dll")] static extern uint waveOutPrepareHeader(IntPtr h,IntPtr b,int n);
 [DllImport("winmm.dll")] static extern uint waveOutWrite(IntPtr h,IntPtr b,int n);
 [DllImport("winmm.dll")] static extern uint waveOutUnprepareHeader(IntPtr h,IntPtr b,int n);
 [DllImport("winmm.dll")] static extern uint waveOutReset(IntPtr h);
 [DllImport("winmm.dll")] static extern uint waveOutClose(IntPtr h);
 static readonly int size=Marshal.SizeOf(typeof(Header)),flagsAt=(int)Marshal.OffsetOf(typeof(Header),"flags");
 readonly Queue<IntPtr> busy=new Queue<IntPtr>();
 readonly short[] samples,block=new short[1440];
 int pos;
 public bool Voiced{
  get{
   // There are at most two 30 ms buffers queued. Inspect the oldest audible block.
   int start=Math.Max(0,pos-busy.Count*720),end=Math.Min(pos,start+720);
   int sum=0;
   for(int i=start;i<end;i+=4)sum+=Math.Abs((int)samples[i]);
   return end>start&&sum>90*(end-start);
  }
 }
 IntPtr device;
 float pan,gain,rear,lowL,lowR;
 static void Verify(uint result){if(result!=0)throw new IOException("waveOut error "+result);}
 public SpatialSpeech(string file){
  byte[] b=File.ReadAllBytes(file);
  if(b.Length<=44||BitConverter.ToInt16(b,20)!=1||BitConverter.ToInt16(b,22)!=1||
     BitConverter.ToInt32(b,24)!=24000||BitConverter.ToInt16(b,34)!=16||BitConverter.ToInt32(b,40)!=b.Length-44)
   throw new InvalidDataException("Expected mono 24 kHz PCM");
  samples=new short[(b.Length-44)/2];Buffer.BlockCopy(b,44,samples,0,samples.Length*2);
  Format fmt=new Format{tag=1,channels=2,rate=24000,bytes=96000,align=4,bits=16};
  Verify(waveOutOpen(out device,uint.MaxValue,ref fmt,IntPtr.Zero,IntPtr.Zero,0));
 }
 void Drain(bool all){
  while(busy.Count>0){
   IntPtr p=busy.Peek();
   if(!all&&(Marshal.ReadInt32(p,flagsAt)&1)==0)break;
   if(waveOutUnprepareHeader(device,p,size)!=0)break;
   busy.Dequeue();Marshal.FreeHGlobal(p);
  }
 }
 float Sample(int i,int delay){
  return samples[Math.Max(0,i-delay)]*.88f+(i>=156?samples[i-156]*.085f:0);
 }
 public bool Pump(float target,float volume,float behind){
  Drain(false);
  if(pos==0){pan=target;gain=volume;rear=behind;}
  while(pos<samples.Length&&busy.Count<2){
   int n=Math.Min(block.Length/2,samples.Length-pos);
   for(int j=0;j<n;j++,pos++){
    float t=(j+1f)/n,p=pan+(target-pan)*t,v=gain+(volume-gain)*t;
    int d=(int)Math.Round(13*p);
    // Smooth head shadow and high-frequency loss as the listener turns.
    float back=rear+(behind-rear)*t;
    lowL+=(Sample(pos,Math.Max(0,d))-lowL)*(.96f-.37f*back-.28f*Math.Max(0,p));
    lowR+=(Sample(pos,Math.Max(0,-d))-lowR)*(.96f-.37f*back-.28f*Math.Max(0,-p));
    block[j*2]=(short)Math.Max(-32767,Math.Min(32767,lowL*v*(.78f-.24f*p)));
    block[j*2+1]=(short)Math.Max(-32767,Math.Min(32767,lowR*v*(.78f+.24f*p)));
   }
   pan=target;gain=volume;rear=behind;
   IntPtr ptr=Marshal.AllocHGlobal(size+n*4);
   Header header=new Header{data=IntPtr.Add(ptr,size),length=(uint)n*4};
   Marshal.StructureToPtr(header,ptr,false);Marshal.Copy(block,0,header.data,n*2);
   uint rc=waveOutPrepareHeader(device,ptr,size);
   if(rc!=0){Marshal.FreeHGlobal(ptr);Verify(rc);}
   busy.Enqueue(ptr);Verify(waveOutWrite(device,ptr,size));
  }
  return busy.Count>0;
 }
 public void Dispose(){
  if(device==IntPtr.Zero)return;
  waveOutReset(device);Drain(true);waveOutClose(device);device=IntPtr.Zero;
 }
}
